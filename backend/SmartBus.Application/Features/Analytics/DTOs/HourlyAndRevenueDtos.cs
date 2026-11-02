namespace SmartBus.Application.Features.Analytics.DTOs;

public class HourlyPeakLoadDto
{
    public int Hour { get; set; }
    public string HourLabel { get; set; } = string.Empty; // "06:00", "07:00", etc.
    public int PassengerCount { get; set; }
    public decimal AverageOccupancyPercent { get; set; }
    public bool IsPeakPeriod { get; set; }
}

public class RevenueAnalyticsDto
{
    public decimal TotalRevenueLkr { get; set; }
    public int TotalTicketsSold { get; set; }
    public decimal AverageFareLkr { get; set; }

    public List<DailyRevenuePointDto> DailyTrend { get; set; } = new();
    public List<RouteRevenueDto> RouteRevenue { get; set; } = new();
    public List<PaymentCategoryDto> PaymentCategories { get; set; } = new();
    public List<TicketTypeBreakdownDto> TicketTypeBreakdown { get; set; } = new();
}

public class DailyRevenuePointDto
{
    public string DateLabel { get; set; } = string.Empty; // "Mon", "Oct 28"
    public string FullDate { get; set; } = string.Empty;
    public decimal RevenueLkr { get; set; }
    public int TicketsCount { get; set; }
}

public class RouteRevenueDto
{
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public decimal RevenueLkr { get; set; }
    public int TicketsCount { get; set; }
    public decimal RevenueSharePercent { get; set; }
}

public class PaymentCategoryDto
{
    public string CategoryName { get; set; } = string.Empty; // "Digital QR Ticket", "Contactless Tap-to-Pay"
    public decimal RevenueLkr { get; set; }
    public int TransactionCount { get; set; }
    public decimal Percentage { get; set; }
}

public class TicketTypeBreakdownDto
{
    public string TicketType { get; set; } = string.Empty; // "SingleRide", "RoundTrip", "DayPass", "WeeklyPass"
    public int SoldCount { get; set; }
    public decimal RevenueLkr { get; set; }
    public decimal Percentage { get; set; }
}

public class DriverComplianceDto
{
    public int TotalDriversCount { get; set; }
    public int ActiveDriversToday { get; set; }
    public decimal AverageOnTimePerformancePercent { get; set; }
    public decimal AverageComplianceScore { get; set; }

    public List<DriverComplianceItemDto> Drivers { get; set; } = new();
}

public class DriverComplianceItemDto
{
    public int DriverId { get; set; }
    public string DriverNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? AssignedBusRegistration { get; set; }
    public int TotalShiftsToday { get; set; }
    public int CompletedShifts { get; set; }
    public int DelayedShifts { get; set; }
    public decimal OnTimeRatePercent { get; set; }
    public int PassengersTransported { get; set; }
    public decimal ComplianceScorePercent { get; set; }
    public string Status { get; set; } = "On Duty"; // On Duty, Off Duty, Standby
}

