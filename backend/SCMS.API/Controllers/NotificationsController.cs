using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _svc;
    public NotificationsController(INotificationService svc) { _svc = svc; }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] bool? unread = null)
        => Ok(await _svc.GetAsync(CurrentUserId(), page, pageSize, unread));

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount() => Ok(await _svc.UnreadCountAsync(CurrentUserId()));

    [HttpPatch("{id}/read")]
    public async Task<IActionResult> Read(Guid id) { await _svc.MarkReadAsync(id, CurrentUserId()); return NoContent(); }

    [HttpPatch("read-all")]
    public async Task<IActionResult> ReadAll() { await _svc.MarkAllReadAsync(CurrentUserId()); return NoContent(); }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id) { await _svc.DeleteAsync(id, CurrentUserId()); return NoContent(); }

    [HttpPost("announcements")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner")]
    public async Task<IActionResult> Announce([FromBody] AnnounceRequest r) { await _svc.CreateAnnouncementAsync(r.Title, r.Message, null); return NoContent(); }
}

public class AnnounceRequest { public string Title { get; set; } = string.Empty; public string Message { get; set; } = string.Empty; }