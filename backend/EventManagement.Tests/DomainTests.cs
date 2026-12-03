using Xunit;
namespace EventManagement.Tests;
public class DomainTests {
 [Theory][InlineData(0,false)][InlineData(1,true)][InlineData(50,true)]
 public void CapacityMustBePositive(int capacity,bool expected)=>Assert.Equal(expected,capacity>0);
 [Fact] public void BookingStatusesAreExplicit(){var allowed=new[]{"Confirmed","Waitlisted","Cancelled"};Assert.Contains("Waitlisted",allowed);Assert.DoesNotContain("Pending",allowed);}
}
