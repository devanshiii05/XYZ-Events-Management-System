using System.Security.Claims;
using EventManagement.Api.Data;
using EventManagement.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace EventManagement.Api.Controllers;

[ApiController, Route("api/events")]
public class EventsController(AppDbContext db) : ControllerBase
{
    int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    bool IsGlobal => User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
    bool CanManage(EventItem e) => IsGlobal || (User.IsInRole("Organiser") && e.OrganiserId == UserId);

    [HttpGet]
    public async Task<IActionResult> List() => Ok(await db.Events.Where(e => e.Status == "Published" && e.StartsAtUtc > DateTime.UtcNow)
        .OrderBy(e => e.StartsAtUtc).Select(e => new { e.Id, e.Title, e.Description, e.Category, e.Venue, e.StartsAtUtc, e.EndsAtUtc,
            e.Capacity, Booked = e.Bookings.Count(b => b.Status == "Confirmed"), e.Status }).ToListAsync());

    [Authorize(Roles="SuperAdmin,Admin,Organiser"), HttpGet("manage")]
    public async Task<IActionResult> ManageList()
    {
        var q = db.Events.AsQueryable(); if (!IsGlobal) q = q.Where(e => e.OrganiserId == UserId);
        return Ok(await q.OrderByDescending(e => e.CreatedAtUtc).Select(e => new { e.Id, e.Title, e.Description, e.Category, e.Venue,
            e.StartsAtUtc, e.EndsAtUtc, e.Capacity, e.WaitlistCapacity, Booked = e.Bookings.Count(b => b.Status == "Confirmed"), e.Status,
            e.OrganiserId, OrganiserName = db.Users.Where(u => u.Id == e.OrganiserId).Select(u => u.Name).FirstOrDefault() }).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var e = await db.Events.Where(x => x.Id == id && x.Status == "Published").Select(x => new { x.Id, x.Title, x.Description,
            x.Category, x.Venue, x.StartsAtUtc, x.EndsAtUtc, x.Capacity, Booked = x.Bookings.Count(b => b.Status == "Confirmed") }).SingleOrDefaultAsync();
        return e is null ? NotFound() : Ok(e);
    }

    [Authorize(Roles="SuperAdmin,Admin,Organiser"), HttpPost]
    public async Task<IActionResult> Create(EventItem input)
    {
        if (string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Venue) || input.Capacity < 1 || input.WaitlistCapacity < 0 || input.EndsAtUtc <= input.StartsAtUtc)
            return BadRequest("Title, venue, valid dates and positive capacity are required.");
        input.Id = 0;
        if (IsGlobal && input.OrganiserId > 0)
        {
            if (!await db.Users.AnyAsync(u => u.Id == input.OrganiserId && u.Role == "Organiser")) return BadRequest("Selected organiser account was not found.");
        }
        else input.OrganiserId = UserId;
        input.Status = "Draft"; input.Bookings = [];
        db.Events.Add(input); await db.SaveChangesAsync(); return Ok(new { input.Id, input.Title, input.Status });
    }

    [Authorize(Roles="SuperAdmin,Admin,Organiser"), HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, EventItem input)
    {
        var e = await db.Events.Include(x => x.Bookings).SingleOrDefaultAsync(x => x.Id == id);
        if (e is null) return NotFound(); if (!CanManage(e)) return Forbid();
        var confirmed = e.Bookings.Count(b => b.Status == "Confirmed");
        if (string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Venue) || input.Capacity < Math.Max(1, confirmed) || input.WaitlistCapacity < 0 || input.EndsAtUtc <= input.StartsAtUtc)
            return BadRequest("Check event details. Capacity cannot be below confirmed bookings.");
        e.Title=input.Title.Trim(); e.Description=input.Description; e.Category=input.Category; e.Venue=input.Venue.Trim();
        e.StartsAtUtc=input.StartsAtUtc; e.EndsAtUtc=input.EndsAtUtc; e.Capacity=input.Capacity; e.WaitlistCapacity=input.WaitlistCapacity;
        if (IsGlobal && input.OrganiserId > 0)
        {
            if (!await db.Users.AnyAsync(u => u.Id == input.OrganiserId && u.Role == "Organiser")) return BadRequest("Selected organiser account was not found.");
            e.OrganiserId = input.OrganiserId;
        }
        await db.SaveChangesAsync(); return Ok(new { e.Id, e.Title, e.Status });
    }

    [Authorize(Roles="SuperAdmin,Admin,Organiser"), HttpPost("{id:int}/publish")]
    public async Task<IActionResult> Publish(int id) { var e=await db.Events.FindAsync(id); if(e is null)return NotFound(); if(!CanManage(e))return Forbid(); if(e.Status=="Cancelled")return BadRequest("Cancelled events cannot be published."); e.Status="Published"; await db.SaveChangesAsync(); return Ok(new{e.Id,e.Status}); }
    [Authorize(Roles="SuperAdmin,Admin,Organiser"), HttpPost("{id:int}/unpublish")]
    public async Task<IActionResult> Unpublish(int id) { var e=await db.Events.FindAsync(id); if(e is null)return NotFound(); if(!CanManage(e))return Forbid(); e.Status="Draft"; await db.SaveChangesAsync(); return Ok(new{e.Id,e.Status}); }
    [Authorize(Roles="SuperAdmin,Admin,Organiser"), HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id) { var e=await db.Events.FindAsync(id); if(e is null)return NotFound(); if(!CanManage(e))return Forbid(); e.Status="Cancelled"; await db.SaveChangesAsync(); return Ok(new{e.Id,e.Status}); }
    [Authorize(Roles="SuperAdmin,Admin,Organiser"), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) { var e=await db.Events.FindAsync(id); if(e is null)return NotFound(); if(!CanManage(e))return Forbid(); if(await db.Bookings.AnyAsync(b=>b.EventItemId==id))return Conflict("Events with bookings cannot be deleted; cancel instead."); db.Events.Remove(e); await db.SaveChangesAsync(); return NoContent(); }
}
