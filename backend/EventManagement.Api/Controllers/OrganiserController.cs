using System.Security.Claims;
using EventManagement.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Api.Controllers;

[ApiController, Authorize(Roles = "Organiser"), Route("api/organiser")]
public class OrganiserController(AppDbContext db) : ControllerBase
{
    int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var events = db.Events.Where(e => e.OrganiserId == UserId);
        return Ok(new {
            totalEvents = await events.CountAsync(),
            publishedEvents = await events.CountAsync(e => e.Status == "Published"),
            confirmedBookings = await db.Bookings.CountAsync(b => b.EventItem!.OrganiserId == UserId && b.Status == "Confirmed"),
            waitlistedBookings = await db.Bookings.CountAsync(b => b.EventItem!.OrganiserId == UserId && b.Status == "Waitlisted")
        });
    }

    [HttpGet("bookings")]
    public async Task<IActionResult> Bookings() => Ok(await db.Bookings.AsNoTracking()
        .Where(b => b.EventItem!.OrganiserId == UserId).OrderByDescending(b => b.CreatedAtUtc)
        .Select(b => new { b.Id, b.Status, b.QueuePosition, b.CreatedAtUtc, ParticipantName = b.Participant!.Name,
            ParticipantEmail = b.Participant.Email, EventId = b.EventItem!.Id, EventTitle = b.EventItem.Title,
            EventStartsAtUtc = b.EventItem.StartsAtUtc }).ToListAsync());
}
