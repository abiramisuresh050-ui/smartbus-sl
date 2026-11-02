using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.Schedules.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class ScheduleManagementTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // Seed Routes
        var route100 = new Route
        {
            RouteId = "ROUTE-100",
            RouteNumber = "100",
            Origin = "Panadura",
            Destination = "Colombo Fort",
            TotalDistanceKm = 28.5m,
            EstimatedDurationMin = 75,
            CreatedAtUtc = DateTime.UtcNow
        };

        var route138 = new Route
        {
            RouteId = "ROUTE-138",
            RouteNumber = "138",
            Origin = "Homagama",
            Destination = "Pettah",
            TotalDistanceKm = 24.0m,
            EstimatedDurationMin = 60,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Routes.AddRange(route100, route138);

        // Seed Buses
        var bus1 = new Bus
        {
            BusId = "BUS-100-01",
            RegistrationNumber = "ND-1001",
            Capacity = 54,
            Model = "Ashok Leyland",
            IsActive = true,
            CurrentRouteId = "ROUTE-100",
            CreatedAtUtc = DateTime.UtcNow
        };

        var bus2 = new Bus
        {
            BusId = "BUS-138-01",
            RegistrationNumber = "ND-1381",
            Capacity = 50,
            Model = "Tata Marcopolo",
            IsActive = true,
            CurrentRouteId = "ROUTE-138",
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Buses.AddRange(bus1, bus2);

        // Seed Drivers
        var driver1 = new Driver
        {
            Id = 1,
            DriverNumber = "DRV-100-01",
            FullName = "Sunil Perera",
            NicNumber = "198012345678",
            LicenseNumber = "B-1001234",
            ContactNumber = "0771112233",
            IsActive = true,
            AssignedBusId = "BUS-100-01",
            CreatedAtUtc = DateTime.UtcNow
        };

        var driver2 = new Driver
        {
            Id = 2,
            DriverNumber = "DRV-138-01",
            FullName = "Anura Kumara",
            NicNumber = "198512345678",
            LicenseNumber = "B-1381234",
            ContactNumber = "0774445566",
            IsActive = true,
            AssignedBusId = "BUS-138-01",
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Drivers.AddRange(driver1, driver2);

        // Seed Schedules
        context.Schedules.AddRange(
            new Schedule
            {
                Id = 1,
                RouteId = "ROUTE-100",
                BusId = "BUS-100-01",
                DriverId = 1,
                DepartureTime = new TimeSpan(6, 30, 0),
                ArrivalTime = new TimeSpan(7, 45, 0),
                Direction = "Outbound",
                DaysOfWeek = "Monday,Tuesday,Wednesday,Thursday,Friday",
                TripType = "Peak",
                Status = "Scheduled",
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            },
            new Schedule
            {
                Id = 2,
                RouteId = "ROUTE-100",
                BusId = "BUS-100-01",
                DriverId = 1,
                DepartureTime = new TimeSpan(8, 0, 0),
                ArrivalTime = new TimeSpan(9, 15, 0),
                Direction = "Inbound",
                DaysOfWeek = "Monday,Tuesday,Wednesday,Thursday,Friday",
                TripType = "Regular",
                Status = "Active",
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            },
            new Schedule
            {
                Id = 3,
                RouteId = "ROUTE-138",
                BusId = "BUS-138-01",
                DriverId = 2,
                DepartureTime = new TimeSpan(7, 0, 0),
                ArrivalTime = new TimeSpan(8, 0, 0),
                Direction = "Outbound",
                DaysOfWeek = "Daily",
                TripType = "Regular",
                Status = "Scheduled",
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            }
        );

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task GetAllSchedules_NoFilter_ReturnsAllSchedulesOrderedByDepartureTime()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.GetAllSchedules(db);

        var okResult = Assert.IsType<Ok<List<ScheduleDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(3, okResult.Value.Count);

        // Ordered by departure time: 06:30, 07:00, 08:00
        Assert.Equal("06:30", okResult.Value[0].DepartureTime);
        Assert.Equal("07:00", okResult.Value[1].DepartureTime);
        Assert.Equal("08:00", okResult.Value[2].DepartureTime);
    }

    [Fact]
    public async Task GetAllSchedules_FilterByRoute_ReturnsMatchingOnly()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.GetAllSchedules(db, routeId: "ROUTE-138");

        var okResult = Assert.IsType<Ok<List<ScheduleDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("ROUTE-138", okResult.Value[0].RouteId);
        Assert.Equal("138", okResult.Value[0].RouteNumber);
    }

    [Fact]
    public async Task GetAllSchedules_FilterByStatus_ReturnsMatchingStatus()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.GetAllSchedules(db, status: "Active");

        var okResult = Assert.IsType<Ok<List<ScheduleDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal(2, okResult.Value[0].Id);
        Assert.Equal("Active", okResult.Value[0].Status);
    }

    [Fact]
    public async Task GetAllSchedules_FilterByDirection_ReturnsMatchingDirection()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.GetAllSchedules(db, direction: "Inbound");

        var okResult = Assert.IsType<Ok<List<ScheduleDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("Inbound", okResult.Value[0].Direction);
    }

    [Fact]
    public async Task GetAllSchedules_SearchQuery_MatchesDriverOrBus()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.GetAllSchedules(db, search: "Sunil");

        var okResult = Assert.IsType<Ok<List<ScheduleDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Count); // Sunil Perera drives Schedule 1 and 2
    }

    [Fact]
    public async Task GetScheduleOptions_ReturnsActiveRoutesBusesAndDrivers()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.GetScheduleOptions(db);

        var okResult = Assert.IsType<Ok<ScheduleOptionsDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Routes.Count);
        Assert.Equal(2, okResult.Value.Buses.Count);
        Assert.Equal(2, okResult.Value.Drivers.Count);
    }

    [Fact]
    public async Task GetScheduleById_Existing_ReturnsScheduleDto()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.GetScheduleById(1, db);

        var okResult = Assert.IsType<Ok<ScheduleDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(1, okResult.Value.Id);
        Assert.Equal("ROUTE-100", okResult.Value.RouteId);
        Assert.Equal("100", okResult.Value.RouteNumber);
        Assert.Equal("BUS-100-01", okResult.Value.BusId);
        Assert.Equal("ND-1001", okResult.Value.BusRegistrationNumber);
        Assert.Equal("Sunil Perera", okResult.Value.DriverName);
        Assert.Equal("06:30", okResult.Value.DepartureTime);
        Assert.Equal("07:45", okResult.Value.ArrivalTime);
    }

    [Fact]
    public async Task GetScheduleById_NonExistent_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.GetScheduleById(999, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task GetScheduleById_InvalidId_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.GetScheduleById(0, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task CreateSchedule_ValidData_CalculatesArrivalTimeAutomatically()
    {
        using var db = CreateDbContext();

        // ROUTE-138 estimated duration is 60 mins
        var request = new CreateScheduleRequest
        {
            RouteId = "ROUTE-138",
            DepartureTime = "09:30",
            ArrivalTime = null, // Should auto-calculate to 10:30
            Direction = "Outbound",
            TripType = "Regular",
            DaysOfWeek = "Daily"
        };

        var result = await AdminScheduleEndpoints.CreateSchedule(request, db);

        var createdResult = Assert.IsType<Created<ScheduleDto>>(result);
        Assert.NotNull(createdResult.Value);
        Assert.Equal("ROUTE-138", createdResult.Value.RouteId);
        Assert.Equal("09:30", createdResult.Value.DepartureTime);
        Assert.Equal("10:30", createdResult.Value.ArrivalTime);
        Assert.Equal("Scheduled", createdResult.Value.Status);
    }

    [Fact]
    public async Task CreateSchedule_ExplicitArrivalTime_UsesSuppliedArrivalTime()
    {
        using var db = CreateDbContext();

        var request = new CreateScheduleRequest
        {
            RouteId = "ROUTE-100",
            DepartureTime = "14:00",
            ArrivalTime = "15:20",
            Direction = "Inbound",
            TripType = "Express"
        };

        var result = await AdminScheduleEndpoints.CreateSchedule(request, db);

        var createdResult = Assert.IsType<Created<ScheduleDto>>(result);
        Assert.NotNull(createdResult.Value);
        Assert.Equal("14:00", createdResult.Value.DepartureTime);
        Assert.Equal("15:20", createdResult.Value.ArrivalTime);
        Assert.Equal("Express", createdResult.Value.TripType);
    }

    [Fact]
    public async Task CreateSchedule_NonExistentRoute_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var request = new CreateScheduleRequest
        {
            RouteId = "NON-EXISTENT",
            DepartureTime = "08:00"
        };

        var result = await AdminScheduleEndpoints.CreateSchedule(request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task CreateSchedule_NonExistentBus_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var request = new CreateScheduleRequest
        {
            RouteId = "ROUTE-100",
            BusId = "BUS-DOES-NOT-EXIST",
            DepartureTime = "08:00"
        };

        var result = await AdminScheduleEndpoints.CreateSchedule(request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task CreateSchedule_NonExistentDriver_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var request = new CreateScheduleRequest
        {
            RouteId = "ROUTE-100",
            DriverId = 9999,
            DepartureTime = "08:00"
        };

        var result = await AdminScheduleEndpoints.CreateSchedule(request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task CreateSchedule_InvalidTimeFormat_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var request = new CreateScheduleRequest
        {
            RouteId = "ROUTE-100",
            DepartureTime = "not-a-time"
        };

        var result = await AdminScheduleEndpoints.CreateSchedule(request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task UpdateSchedule_ValidData_UpdatesSuccessfully()
    {
        using var db = CreateDbContext();

        var request = new UpdateScheduleRequest
        {
            RouteId = "ROUTE-100",
            BusId = "BUS-100-01",
            DriverId = 1,
            DepartureTime = "06:45",
            ArrivalTime = "08:00",
            Direction = "Outbound",
            TripType = "Morning Peak",
            Status = "Active",
            IsActive = true
        };

        var result = await AdminScheduleEndpoints.UpdateSchedule(1, request, db);

        var okResult = Assert.IsType<Ok<ScheduleDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("06:45", okResult.Value.DepartureTime);
        Assert.Equal("08:00", okResult.Value.ArrivalTime);
        Assert.Equal("Morning Peak", okResult.Value.TripType);
        Assert.Equal("Active", okResult.Value.Status);
    }

    [Fact]
    public async Task UpdateSchedule_NonExistent_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var request = new UpdateScheduleRequest
        {
            RouteId = "ROUTE-100",
            DepartureTime = "06:45"
        };

        var result = await AdminScheduleEndpoints.UpdateSchedule(999, request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task UpdateScheduleStatus_ValidStatus_UpdatesStatus()
    {
        using var db = CreateDbContext();

        var request = new UpdateScheduleStatusRequest
        {
            Status = "Completed"
        };

        var result = await AdminScheduleEndpoints.UpdateScheduleStatus(1, request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var inDb = await db.Schedules.FindAsync(1);
        Assert.NotNull(inDb);
        Assert.Equal("Completed", inDb.Status);
    }

    [Fact]
    public async Task UpdateScheduleStatus_NonExistent_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var request = new UpdateScheduleStatusRequest
        {
            Status = "Cancelled"
        };

        var result = await AdminScheduleEndpoints.UpdateScheduleStatus(999, request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task DeleteSchedule_Existing_DeletesSuccessfully()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.DeleteSchedule(1, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var deleted = await db.Schedules.FindAsync(1);
        Assert.Null(deleted);
    }

    [Fact]
    public async Task DeleteSchedule_NonExistent_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await AdminScheduleEndpoints.DeleteSchedule(999, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }
}

