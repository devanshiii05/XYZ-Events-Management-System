using System.Security.Claims;
using EventManagement.Api.Data;
using EventManagement.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace EventManagement.Api.Controllers;

[ApiController, Authorize, Route("api/bookings")]
public class BookingsController(AppDbContext db) : ControllerBase
{
    int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    bool IsManager => User.IsInRole("SuperAdmin") || User.IsInRole("Admin") || User.IsInRole("Organiser");

    [HttpPost("{eventId:int}")]
    public async Task<IActionResult> Book(int eventId)
    {
        if (!User.IsInRole("Participant")) return Forbid();
        // A write transaction serializes capacity checks and inserts on SQLite.
        await using var tx = await db.Database.BeginTransactionAsync();
        var e = await db.Events.SingleOrDefaultAsync(x => x.Id == eventId && x.Status == "Published");
        if (e is null) return NotFound("Published event not found.");
        if (e.StartsAtUtc <= DateTime.UtcNow) return BadRequest("Event has already started.");
        if (await db.Bookings.AnyAsync(b => b.EventItemId == eventId && b.ParticipantId == UserId && (b.Status == "Confirmed" || b.Status == "Waitlisted")))
            return Conflict("You already have an active booking.");
        var confirmed = await db.Bookings.CountAsync(b => b.EventItemId == eventId && b.Status == "Confirmed");
        var waiting = await db.Bookings.CountAsync(b => b.EventItemId == eventId && b.Status == "Waitlisted");
        var status = confirmed < e.Capacity ? "Confirmed" : "Waitlisted";
        if (status == "Waitlisted" && waiting >= e.WaitlistCapacity) return Conflict("Event and waitlist are full.");
        var booking = new Booking { EventItemId=e.Id, ParticipantId=UserId, Status=status, QueuePosition=status=="Waitlisted" ? waiting+1 : 0 };
        db.Bookings.Add(booking); await db.SaveChangesAsync(); await tx.CommitAsync();
        return Ok(new { booking.Id, booking.EventItemId, booking.Status, booking.QueuePosition });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id)
    {
        var b=await db.Bookings.Include(x=>x.EventItem).SingleOrDefaultAsync(x=>x.Id==id); if(b is null)return NotFound();
        if(b.ParticipantId!=UserId && !IsManager)return Forbid();
        if(User.IsInRole("Organiser") && b.EventItem!.OrganiserId!=UserId)return Forbid();
        if(b.Status is not ("Confirmed" or "Waitlisted"))return Conflict("Booking is not active.");
        var wasConfirmed=b.Status=="Confirmed"; b.Status="Cancelled";
        if(wasConfirmed)
        {
            var next=await db.Bookings.Where(x=>x.EventItemId==b.EventItemId&&x.Status=="Waitlisted").OrderBy(x=>x.QueuePosition).ThenBy(x=>x.CreatedAtUtc).FirstOrDefaultAsync();
            if(next is not null){next.Status="Confirmed";next.QueuePosition=0;}
        }
        await db.SaveChangesAsync(); return NoContent();
    }

    [Authorize(Roles="Participant"), HttpGet("mine")]
    public async Task<IActionResult> Mine() => Ok(await db.Bookings.Where(b=>b.ParticipantId==UserId).OrderByDescending(b=>b.CreatedAtUtc)
        .Select(b=>new { b.Id,b.Status,b.QueuePosition,b.CreatedAtUtc,Event=new { b.EventItem!.Id,b.EventItem.Title,b.EventItem.StartsAtUtc,b.EventItem.Venue } }).ToListAsync());
}
