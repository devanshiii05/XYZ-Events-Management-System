using System.Security.Cryptography;
using System.Text;
using EventManagement.Api.Data;
using EventManagement.Api.Models;
using EventManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace EventManagement.Api.Controllers;
[ApiController,Route("api/auth")]
public class AuthController(AppDbContext db,TokenService tokens) : ControllerBase {
 public record RegisterRequest(string Name,string Email,string Password);
 public record LoginRequest(string Email,string Password);
 [HttpPost("register")]
 public async Task<IActionResult> Register(RegisterRequest r) {
  if(string.IsNullOrWhiteSpace(r.Name)||!r.Email.Contains('@')||string.IsNullOrWhiteSpace(r.Password)||r.Password.Length<8) return BadRequest("Name, valid email and password (8+ chars) required.");
  var email=r.Email.Trim().ToLowerInvariant();
  if(await db.Users.AnyAsync(x=>x.Email==email)) return Conflict("Email already registered.");
  var user=new AppUser{Name=r.Name.Trim(),Email=email,PasswordHash=Hash(r.Password),Role="Participant"};
  db.Users.Add(user); await db.SaveChangesAsync();
  return Ok(new {token=tokens.Create(user),user=new{user.Id,user.Name,user.Email,user.Role}});
 }
 [HttpPost("login")]
 public async Task<IActionResult> Login(LoginRequest r) {
  var user=await db.Users.SingleOrDefaultAsync(x=>x.Email==r.Email.Trim().ToLowerInvariant());
  if(user is null||!Verify(r.Password,user.PasswordHash)) return Unauthorized("Invalid email or password.");
  return Ok(new {token=tokens.Create(user),user=new{user.Id,user.Name,user.Email,user.Role}});
 }
 static string Hash(string password){var salt=RandomNumberGenerator.GetBytes(16);var hash=Rfc2898DeriveBytes.Pbkdf2(password,salt,210000,HashAlgorithmName.SHA256,32);return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";}
 static bool Verify(string password,string stored){try{var p=stored.Split('.');var salt=Convert.FromBase64String(p[0]);var expected=Convert.FromBase64String(p[1]);var actual=Rfc2898DeriveBytes.Pbkdf2(password,salt,210000,HashAlgorithmName.SHA256,32);return CryptographicOperations.FixedTimeEquals(actual,expected);}catch{return false;}}
}
