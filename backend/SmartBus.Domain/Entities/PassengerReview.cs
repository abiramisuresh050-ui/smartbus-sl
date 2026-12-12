namespace SmartBus.Domain.Entities;

public class PassengerReview
{
    public int Id { get; set; }
    public int PassengerId { get; set; }
    public int Rating { get; set; } // 1 to 5
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }

    public Passenger? Passenger { get; set; }
}
