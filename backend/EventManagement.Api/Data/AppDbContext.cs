using EventManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
namespace EventManagement.Api.Data;
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options) {
 public DbSet<AppUser> Users => Set<AppUser>();
 public DbSet<EventItem> Events => Set<EventItem>();
 public DbSet<Booking> Bookings => Set<Booking>();
 protected override void OnModelCreating(ModelBuilder b) {
  b.Entity<AppUser>().HasIndex(x=>x.Email).IsUnique();
  b.Entity<EventItem>().Property(x=>x.Title).HasMaxLength(180);
  b.Entity<Booking>().HasIndex(x=>new{x.EventItemId,x.ParticipantId});
  b.Entity<Booking>().HasOne(x=>x.EventItem).WithMany(x=>x.Bookings).HasForeignKey(x=>x.EventItemId);
  b.Entity<Booking>().HasOne(x=>x.Participant).WithMany().HasForeignKey(x=>x.ParticipantId);
 }
}
