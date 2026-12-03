using System.Security.Cryptography;
using System.Text;
using EventManagement.Api.Data;
using EventManagement.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Api.Controllers;

[ApiController, Authorize(Roles = "SuperAdmin,Admin"), Route("api/admin")]
public class AdminController(AppDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var now = DateTime.UtcNow;
        return Ok(new {
            totalEvents = await db.Events.CountAsync(),
            publishedEvents = await db.Events.CountAsync(e => e.Status == "Published"),
            totalBookings = await db.Bookings.CountAsync(b => b.Status == "Confirmed" || b.Status == "Waitlisted"),
            confirmedBookings = await db.Bookings.CountAsync(b => b.Status == "Confirmed"),
            waitlistedBookings = await db.Bookings.CountAsync(b => b.Status == "Waitlisted"),
            totalParticipants = await db.Users.CountAsync(u => u.Role == "Participant"),
            totalOrganisers = await db.Users.CountAsync(u => u.Role == "Organiser"),
            upcomingEvents = await db.Events.CountAsync(e => e.StartsAtUtc > now && e.Status == "Published")
        });
    }

    [HttpGet("bookings")]
    public async Task<IActionResult> Bookings() => Ok(await db.Bookings.AsNoTracking().OrderByDescending(b => b.CreatedAtUtc)
        .Select(b => new { b.Id, b.Status, b.QueuePosition, b.CreatedAtUtc, ParticipantName = b.Participant!.Name,
            ParticipantEmail = b.Participant.Email, EventId = b.EventItem!.Id, EventTitle = b.EventItem.Title,
            EventStartsAtUtc = b.EventItem.StartsAtUtc }).ToListAsync());

    [HttpGet("users")]
    public async Task<IActionResult> Users() => Ok(await db.Users.AsNoTracking().OrderBy(u => u.Role).ThenBy(u => u.Name)
        .Select(u => new { u.Id, u.Name, u.Email, u.Role, u.CreatedAtUtc }).ToListAsync());

    public record CreateUserRequest(string Name, string Email, string Password, string Role);
    [HttpPost("users")]
    public async Task<IActionResult> CreateUser(CreateUserRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Name) || string.IsNullOrWhiteSpace(r.Email) || !r.Email.Contains('@') || string.IsNullOrWhiteSpace(r.Password) || r.Password.Length < 12)
            return BadRequest("Name, valid email and password of at least 12 characters are required.");
        if (r.Role is not ("Organiser" or "Participant")) return BadRequest("Only Organiser or Participant accounts can be created here.");
        var email = r.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email)) return Conflict("Email already exists.");
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(r.Password, salt, 210000, HashAlgorithmName.SHA256, 32);
        var user = new AppUser { Name = r.Name.Trim(), Email = email, Role = r.Role, PasswordHash = $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}" };
        db.Users.Add(user); await db.SaveChangesAsync();
        return Ok(new { user.Id, user.Name, user.Email, user.Role, user.CreatedAtUtc });
    }

    [HttpPut("users/{id:int}/role")]
    public async Task<IActionResult> SetRole(int id, [FromBody] string role)
    {
        if (role is not ("Organiser" or "Participant")) return BadRequest("Allowed roles: Organiser, Participant.");
        var user = await db.Users.FindAsync(id); if (user is null) return NotFound();
        if (user.Role is "SuperAdmin" or "Admin") return BadRequest("The super admin role cannot be changed here.");
        user.Role = role; await db.SaveChangesAsync(); return Ok(new { user.Id, user.Name, user.Email, user.Role });
    }
}
