namespace SmartBus.Application.Features.Schedules.DTOs;

public class UpdateScheduleStatusRequest
{
    public string Status { get; set; } = "Scheduled"; // Scheduled, Active, Completed, Cancelled, Delayed
}

