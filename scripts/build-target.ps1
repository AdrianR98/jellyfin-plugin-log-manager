[CmdletBinding()]
param([ValidateSet('10','12')][string]$JellyfinPlatform='10',[string]$SdkDirectory,[switch]$Test)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$solution=Join-Path $root 'Jellyfin.Plugin.LogManager.sln'
$context=$root
$dotnet=(Get-Command dotnet).Source
if ($JellyfinPlatform -eq '12') {
    if (-not $SdkDirectory) { $SdkDirectory=Join-Path $root '../jellyfin-plugin-audio-transcoding-control/.local/dotnet10' }
    $dotnet=Join-Path ([IO.Path]::GetFullPath($SdkDirectory)) 'dotnet.exe'
    if (-not (Test-Path -LiteralPath $dotnet)) { throw 'Supply the existing local .NET 10 SDK with -SdkDirectory.' }
    $context=Join-Path $root '.local/sdk-context12'
    New-Item -ItemType Directory -Force -Path $context | Out-Null
    '{"sdk":{"version":"10.0.404","rollForward":"disable"}}' | Set-Content -LiteralPath (Join-Path $context 'global.json') -Encoding utf8
}
Push-Location -LiteralPath $context
try {
    & $dotnet build $solution -c Release "-p:JellyfinPlatform=$JellyfinPlatform" --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Target build failed.' }
    if ($Test) {
        & $dotnet test $solution -c Release "-p:JellyfinPlatform=$JellyfinPlatform" --no-build --no-restore --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Target tests failed.' }
    }
} finally { Pop-Location }
