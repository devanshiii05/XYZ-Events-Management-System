namespace EventManagement.Api.Models;
public class EventItem {
 public int Id {get;set;}
 public string Title {get;set;} = "";
 public string Description {get;set;} = "";
 public string Category {get;set;} = "";
 public string Venue {get;set;} = "";
 public DateTime StartsAtUtc {get;set;}
 public DateTime EndsAtUtc {get;set;}
 public int Capacity {get;set;}
 public int WaitlistCapacity {get;set;} = 20;
 public string Status {get;set;} = "Draft";
 public int OrganiserId {get;set;}
 public DateTime CreatedAtUtc {get;set;} = DateTime.UtcNow;
 public List<Booking> Bookings {get;set;} = [];
}
