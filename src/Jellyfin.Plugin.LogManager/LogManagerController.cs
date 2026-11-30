// SPDX-License-Identifier: GPL-3.0-only
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.LogManager;

[ApiController]
[Route("LogManager")]
[Authorize(Policy = "RequiresElevation")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LogManagerController(LogFileCatalog catalog, ExportService exports, ILogger<LogManagerController> logger) : ControllerBase
{
    private Guid Owner() => Guid.TryParse(User.FindFirst("Jellyfin-UserId")?.Value, out var id) && id != Guid.Empty ? id : throw new LogManagerException("user-identity-required", 403);
    [HttpGet("Files")]
    public IActionResult Files()
    {
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        // Jellyfin's global DTO naming differs from this plugin's JS contract.
        try { return new JsonResult(catalog.List(Owner()), ExportService.Json); }
        catch (LogManagerException e) { return StatusCode(e.Status, new { code = e.Code }); }
    }

    [HttpPost("Exports")]
    [RequestSizeLimit(65536)]
    public IActionResult Export([FromBody] ExportRequest request)
    {
        try { return new StreamingResult(exports, exports.Prepare(Owner(), request), logger); }
        catch (LogManagerException e) { return StatusCode(e.Status, new { code = e.Code }); }
    }

    private sealed class StreamingResult(ExportService service, ExportPlan plan, ILogger logger) : IActionResult
    {
        public async Task ExecuteResultAsync(ActionContext context)
        {
            using (plan)
            {
                var http = context.HttpContext;
                http.Response.ContentType = plan.Format == "zip" ? "application/zip" : "text/plain; charset=utf-8";
                http.Response.Headers.CacheControl = "no-store";
                http.Response.Headers["X-Content-Type-Options"] = "nosniff";
                http.Response.Headers.ContentDisposition = $"attachment; filename=\"jellyfin-logs-{DateTime.UtcNow:yyyyMMdd-HHmmss}.{(plan.Format == "zip" ? "zip" : "txt")}\"";
                try { await service.WriteAsync(plan, http.Response.Body, http.RequestAborted).ConfigureAwait(false); }
                catch (OperationCanceledException)
                {
                    logger.LogDebug("Log Manager export stopped; reason=cancelled-or-timeout"); http.Abort();
                }
                catch (Exception e) when (e is IOException or InvalidOperationException)
                {
                    logger.LogWarning("Log Manager export stopped; reason=output-failed"); http.Abort();
                }
            }
        }
    }
}
