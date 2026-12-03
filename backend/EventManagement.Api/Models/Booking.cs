namespace EventManagement.Api.Models;
public class Booking {
 public int Id {get;set;}
 public int EventItemId {get;set;}
 public EventItem? EventItem {get;set;}
 public int ParticipantId {get;set;}
 public AppUser? Participant {get;set;}
 public DateTime CreatedAtUtc {get;set;} = DateTime.UtcNow;
 public string Status {get;set;} = "Confirmed";
 public int QueuePosition {get;set;}
}
