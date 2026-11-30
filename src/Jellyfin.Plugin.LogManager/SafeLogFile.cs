// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Jellyfin.Plugin.LogManager;

internal sealed record FileState(string Identity, long Length, DateTime CreatedUtc, DateTime ModifiedUtc);

// Validate the OPEN handle before reading. Pre-open path checks alone cannot prevent a symlink swap.
internal static class SafeLogFile
{
    internal static bool ValidName(string name) => name.Length is > 0 and <= 240 && name == Path.GetFileName(name) &&
        !name.Any(c => char.IsControl(c) || "/\\:%".Contains(c)) && name != "." && name != ".." &&
        (name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".log", StringComparison.OrdinalIgnoreCase));

    internal static FileStream Open(string root, string name, out FileState state)
    {
        if (!ValidName(name)) throw new LogManagerException("invalid-file-name");
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0) throw new LogManagerException("linked-log-directory");
        var path = Path.Combine(root, name);
        if ((File.GetAttributes(path) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0) throw new LogManagerException("linked-or-nonregular-file");
        if (OperatingSystem.IsLinux())
        {
            // O_NOFOLLOW + O_NONBLOCK: reject links and FIFOs without blocking before fstat.
            var descriptor = open(path, 0x80000 | 0x20000 | 0x800);
            if (descriptor < 0) throw new IOException("safe-open-failed");
            var handle = new SafeFileHandle(new IntPtr(descriptor), true);
            try { state = Inspect(handle, root); return new FileStream(handle, FileAccess.Read, 65536, isAsync: false); }
            catch { handle.Dispose(); throw; }
        }
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 65536, FileOptions.Asynchronous | FileOptions.SequentialScan);
        try
        {
            state = Inspect(stream.SafeFileHandle, root);
            return stream;
        }
        catch { stream.Dispose(); throw; }
    }

    internal static FileState Inspect(SafeFileHandle handle, string root)
    {
        if (OperatingSystem.IsWindows())
        {
            if (!GetFileInformationByHandle(handle, out var info)) throw new IOException("handle-inspection-failed");
            var name = new StringBuilder(32768);
            var length = GetFinalPathNameByHandleW(handle, name, (uint)name.Capacity, 0);
            if (length == 0 || length >= name.Capacity || (info.Attributes & 0x410) != 0) throw new LogManagerException("unsafe-open-handle");
            var final = name.ToString();
            if (final.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) final = @"\\" + final[8..];
            else if (final.StartsWith(@"\\?\", StringComparison.Ordinal)) final = final[4..];
            if (!string.Equals(Path.GetDirectoryName(final), root, StringComparison.OrdinalIgnoreCase)) throw new LogManagerException("outside-log-directory");
            return new($"{info.Volume:X8}-{info.IndexHigh:X8}{info.IndexLow:X8}-{info.Created.High:X8}{info.Created.Low:X8}",
                ((long)info.SizeHigh << 32) | info.SizeLow, ToDate(info.Created), ToDate(info.Written));
        }
        if (OperatingSystem.IsLinux())
        {
            var path = File.ResolveLinkTarget("/proc/self/fd/" + handle.DangerousGetHandle().ToInt64(), true)?.FullName;
            if (path is null || !string.Equals(Path.GetDirectoryName(path), root, StringComparison.Ordinal)) throw new LogManagerException("outside-log-directory");
            var data = new byte[256];
            if (statx(handle.DangerousGetHandle().ToInt32(), "", 0x1000, 0xfff, data) != 0) throw new IOException("handle-inspection-failed");
            if ((BitConverter.ToUInt16(data, 28) & 0xf000) != 0x8000) throw new LogManagerException("nonregular-file");
            DateTime Stamp(int offset) => DateTimeOffset.FromUnixTimeSeconds(BitConverter.ToInt64(data, offset)).UtcDateTime.AddTicks(BitConverter.ToUInt32(data, offset + 8) / 100);
            var created = (BitConverter.ToUInt32(data, 0) & 0x800) != 0 ? Stamp(80) : DateTime.UnixEpoch;
            return new($"{BitConverter.ToUInt32(data, 136):X}-{BitConverter.ToUInt32(data, 140):X}-{BitConverter.ToUInt64(data, 32):X}-{created.Ticks:X}",
                checked((long)BitConverter.ToUInt64(data, 40)), created, Stamp(112));
        }
        throw new LogManagerException("unsupported-file-safety-platform", 501);
    }

    private static DateTime ToDate(NativeTime value) => DateTime.FromFileTimeUtc(((long)value.High << 32) | value.Low);
    [StructLayout(LayoutKind.Sequential)] private struct NativeTime { public uint Low, High; }
    [StructLayout(LayoutKind.Sequential)] private struct FileInfoNative
    {
        public uint Attributes; public NativeTime Created, Accessed, Written;
        public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
    }
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInfoNative info);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle, StringBuilder path, uint size, uint flags);
    [DllImport("libc", SetLastError = true)]
    private static extern int statx(int fd, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, uint mask, [Out] byte[] buffer);
    [DllImport("libc", SetLastError = true)]
    private static extern int open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);
}
