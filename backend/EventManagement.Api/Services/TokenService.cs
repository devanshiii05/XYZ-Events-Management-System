using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EventManagement.Api.Models;
using Microsoft.IdentityModel.Tokens;
namespace EventManagement.Api.Services;
public class TokenService(IConfiguration config) {
 public string Create(AppUser user) {
  var key=config["Jwt:Key"] ?? throw new InvalidOperationException("JWT key missing");
  var claims=new[]{new Claim(ClaimTypes.NameIdentifier,user.Id.ToString()),new Claim(ClaimTypes.Name,user.Name),new Claim(ClaimTypes.Email,user.Email),new Claim(ClaimTypes.Role,user.Role)};
  var creds=new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),SecurityAlgorithms.HmacSha256);
  var token=new JwtSecurityToken(config["Jwt:Issuer"]??"XYZEvents",config["Jwt:Audience"]??"XYZEventsClient",claims,expires:DateTime.UtcNow.AddHours(4),signingCredentials:creds);
  return new JwtSecurityTokenHandler().WriteToken(token);
 }
}
