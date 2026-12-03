using System.Text;
using System.Security.Cryptography;
using EventManagement.Api.Data;
using EventManagement.Api.Models;
using EventManagement.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=events.db"));
builder.Services.AddScoped<TokenService>();
builder.Services.AddCors(o => o.AddPolicy("frontend", p => p.WithOrigins(builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"]).AllowAnyHeader().AllowAnyMethod()));
var key = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Configure Jwt:Key (32+ chars).");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => {
    o.TokenValidationParameters = new TokenValidationParameters { ValidateIssuer=true, ValidateAudience=true, ValidateIssuerSigningKey=true, ValidIssuer=builder.Configuration["Jwt:Issuer"] ?? "XYZEvents", ValidAudience=builder.Configuration["Jwt:Audience"] ?? "XYZEventsClient", IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)) };
});
builder.Services.AddAuthorization();
var app = builder.Build();
using (var scope=app.Services.CreateScope()) {
    var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    if (app.Environment.IsDevelopment())
    {
        var adminEmail = builder.Configuration["SeedAdmin:Email"];
        var adminPassword = builder.Configuration["SeedAdmin:Password"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword) && adminPassword.Length >= 12)
        {
            var normalizedEmail = adminEmail.Trim().ToLowerInvariant();
            if (!db.Users.Any(u => u.Email == normalizedEmail))
            {
                var salt = RandomNumberGenerator.GetBytes(16);
                var hash = Rfc2898DeriveBytes.Pbkdf2(adminPassword, salt, 210000, HashAlgorithmName.SHA256, 32);
                db.Users.Add(new AppUser
                {
                    Name = builder.Configuration["SeedAdmin:Name"] ?? "XYZ Events Administrator",
                    Email = normalizedEmail,
                    PasswordHash = $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}",
                    Role = "SuperAdmin"
                });
                db.SaveChanges();
            }
            else
            {
                var seeded = db.Users.Single(u => u.Email == normalizedEmail);
                if (seeded.Role == "Admin") { seeded.Role = "SuperAdmin"; db.SaveChanges(); }
            }
        }
    }
}
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseCors("frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status="Healthy", service="XYZ Events API" }));
app.MapControllers();
app.Run();
