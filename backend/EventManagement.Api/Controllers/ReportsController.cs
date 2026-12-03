using System.Security.Claims;
using EventManagement.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace EventManagement.Api.Controllers;

[ApiController, Authorize(Roles="SuperAdmin,Admin,Organiser"), Route("api/reports")]
public class ReportsController(AppDbContext db):ControllerBase
{
    bool IsGlobal => User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
    int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    IQueryable<EventManagement.Api.Models.EventItem> ScopedEvents() => IsGlobal ? db.Events : db.Events.Where(e => e.OrganiserId == UserId);

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var events = ScopedEvents();
        var ids = events.Select(e => e.Id);
        return Ok(new {
            totalEvents = await events.CountAsync(),
            publishedEvents = await events.CountAsync(e => e.Status == "Published"),
            confirmedBookings = await db.Bookings.CountAsync(b => ids.Contains(b.EventItemId) && b.Status == "Confirmed"),
            waitlistedBookings = await db.Bookings.CountAsync(b => ids.Contains(b.EventItemId) && b.Status == "Waitlisted"),
            cancelledBookings = await db.Bookings.CountAsync(b => ids.Contains(b.EventItemId) && b.Status == "Cancelled"),
            totalParticipants = await db.Bookings.Where(b => ids.Contains(b.EventItemId) && b.Status == "Confirmed").Select(b => b.ParticipantId).Distinct().CountAsync()
        });
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> Attendance() => Ok(await ScopedEvents().OrderBy(e => e.StartsAtUtc).Select(e => new {
        e.Id, e.Title, e.Status, e.StartsAtUtc, e.Capacity,
        confirmed = e.Bookings.Count(b => b.Status == "Confirmed"),
        waitlisted = e.Bookings.Count(b => b.Status == "Waitlisted"),
        cancelled = e.Bookings.Count(b => b.Status == "Cancelled"),
        availableSeats = e.Capacity - e.Bookings.Count(b => b.Status == "Confirmed")
    }).ToListAsync());
}
