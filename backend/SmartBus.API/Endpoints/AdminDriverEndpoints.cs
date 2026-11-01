using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Drivers.DTOs;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public static class AdminDriverEndpoints
{
    public static IEndpointRouteBuilder MapAdminDriverEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/drivers")
            .RequireAuthorization("RequireAdminRole")
            .WithTags("Admin Drivers");

        group.MapGet("/", GetAllDrivers)
            .WithName("GetAllDrivers")
            .WithSummary("Retrieve all certified drivers with search and status filtering");

        group.MapGet("/buses", GetAvailableBuses)
            .WithName("GetAvailableBusesForDrivers")
            .WithSummary("Retrieve available fleet buses for assignment");

        group.MapGet("/{id:int}", GetDriverById)
            .WithName("GetDriverById")
            .WithSummary("Retrieve driver details by ID");

        group.MapPost("/", CreateDriver)
            .WithName("CreateDriver")
            .WithSummary("Register a new driver");

        group.MapPut("/{id:int}", UpdateDriver)
            .WithName("UpdateDriver")
            .WithSummary("Update driver details and bus assignment");

        group.MapDelete("/{id:int}", DeleteDriver)
            .WithName("DeleteDriver")
            .WithSummary("Delete a driver record by ID");

        group.MapPatch("/{id:int}/toggle-status", ToggleDriverStatus)
            .WithName("ToggleDriverStatus")
            .WithSummary("Toggle active/inactive status for a driver");

        return app;
    }

    public static async Task<IResult> GetAllDrivers(
        IApplicationDbContext db,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] string? busId = null)
    {
        var query = db.Drivers
            .AsNoTracking()
            .Include(d => d.AssignedBus)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(d =>
                d.FullName.ToLower().Contains(term) ||
                d.DriverNumber.ToLower().Contains(term) ||
                d.NicNumber.ToLower().Contains(term) ||
                d.LicenseNumber.ToLower().Contains(term) ||
                d.ContactNumber.ToLower().Contains(term));
        }

        if (isActive.HasValue)
        {
            query = query.Where(d => d.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(busId))
        {
            var cleanBusId = busId.Trim();
            query = query.Where(d => d.AssignedBusId == cleanBusId);
        }

        var drivers = await query
            .OrderBy(d => d.DriverNumber)
            .Select(d => new DriverDto
            {
                Id = d.Id,
                DriverNumber = d.DriverNumber,
                FullName = d.FullName,
                NicNumber = d.NicNumber,
                LicenseNumber = d.LicenseNumber,
                ContactNumber = d.ContactNumber,
                Email = d.Email,
                IsActive = d.IsActive,
                CreatedAtUtc = d.CreatedAtUtc,
                UpdatedAtUtc = d.UpdatedAtUtc,
                AssignedBusId = d.AssignedBusId,
                AssignedBusRegistration = d.AssignedBus != null ? d.AssignedBus.RegistrationNumber : null
            })
            .ToListAsync();

        return Results.Ok(drivers);
    }

    public static async Task<IResult> GetAvailableBuses(IApplicationDbContext db)
    {
        var buses = await db.Buses
            .AsNoTracking()
            .OrderBy(b => b.BusId)
            .Select(b => new
            {
                BusId = b.BusId,
                RegistrationNumber = b.RegistrationNumber,
                Model = b.Model,
                Capacity = b.Capacity,
                IsActive = b.IsActive
            })
            .ToListAsync();

        return Results.Ok(buses);
    }

    public static async Task<IResult> GetDriverById(int id, IApplicationDbContext db)
    {
        var driver = await db.Drivers
            .AsNoTracking()
            .Include(d => d.AssignedBus)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (driver is null)
        {
            return Results.NotFound(new { message = $"Driver with ID {id} was not found." });
        }

        var dto = new DriverDto
        {
            Id = driver.Id,
            DriverNumber = driver.DriverNumber,
            FullName = driver.FullName,
            NicNumber = driver.NicNumber,
            LicenseNumber = driver.LicenseNumber,
            ContactNumber = driver.ContactNumber,
            Email = driver.Email,
            IsActive = driver.IsActive,
            CreatedAtUtc = driver.CreatedAtUtc,
            UpdatedAtUtc = driver.UpdatedAtUtc,
            AssignedBusId = driver.AssignedBusId,
            AssignedBusRegistration = driver.AssignedBus?.RegistrationNumber
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> CreateDriver(CreateDriverRequest request, IApplicationDbContext db)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            return Results.BadRequest(new { message = "Full name is required." });

        if (string.IsNullOrWhiteSpace(request.DriverNumber))
            return Results.BadRequest(new { message = "Driver number is required." });

        if (string.IsNullOrWhiteSpace(request.NicNumber))
            return Results.BadRequest(new { message = "NIC number is required." });

        if (string.IsNullOrWhiteSpace(request.LicenseNumber))
            return Results.BadRequest(new { message = "License number is required." });

        if (string.IsNullOrWhiteSpace(request.ContactNumber))
            return Results.BadRequest(new { message = "Contact number is required." });

        var driverNumber = request.DriverNumber.Trim();
        var nic = request.NicNumber.Trim();
        var license = request.LicenseNumber.Trim();

        if (await db.Drivers.AnyAsync(d => d.DriverNumber == driverNumber))
        {
            return Results.Conflict(new { message = $"Driver number '{driverNumber}' is already registered." });
        }

        if (await db.Drivers.AnyAsync(d => d.NicNumber == nic))
        {
            return Results.Conflict(new { message = $"Driver with NIC '{nic}' is already registered." });
        }

        if (await db.Drivers.AnyAsync(d => d.LicenseNumber == license))
        {
            return Results.Conflict(new { message = $"Driver with License number '{license}' is already registered." });
        }

        string? busId = null;
        string? busRegistration = null;
        if (!string.IsNullOrWhiteSpace(request.AssignedBusId))
        {
            busId = request.AssignedBusId.Trim();
            var bus = await db.Buses.FirstOrDefaultAsync(b => b.BusId == busId);
            if (bus is null)
            {
                return Results.BadRequest(new { message = $"Bus with ID '{busId}' does not exist." });
            }
            busRegistration = bus.RegistrationNumber;
        }

        var isDefaultPassword = string.IsNullOrWhiteSpace(request.Password);
        var rawPassword = isDefaultPassword ? "Driver@123" : request.Password!.Trim();
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(rawPassword);

        var driver = new Driver
        {
            DriverNumber = driverNumber,
            FullName = request.FullName.Trim(),
            NicNumber = nic,
            LicenseNumber = license,
            ContactNumber = request.ContactNumber.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            PasswordHash = passwordHash,
            MustChangePassword = isDefaultPassword,
            IsActive = request.IsActive,
            AssignedBusId = busId,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Drivers.Add(driver);
        await db.SaveChangesAsync();

        var dto = new DriverDto
        {
            Id = driver.Id,
            DriverNumber = driver.DriverNumber,
            FullName = driver.FullName,
            NicNumber = driver.NicNumber,
            LicenseNumber = driver.LicenseNumber,
            ContactNumber = driver.ContactNumber,
            Email = driver.Email,
            IsActive = driver.IsActive,
            CreatedAtUtc = driver.CreatedAtUtc,
            UpdatedAtUtc = driver.UpdatedAtUtc,
            AssignedBusId = driver.AssignedBusId,
            AssignedBusRegistration = busRegistration
        };

        return Results.Created($"/api/admin/drivers/{driver.Id}", dto);
    }

    public static async Task<IResult> UpdateDriver(int id, UpdateDriverRequest request, IApplicationDbContext db)
    {
        var driver = await db.Drivers
            .Include(d => d.AssignedBus)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (driver is null)
        {
            return Results.NotFound(new { message = $"Driver with ID {id} was not found." });
        }

        if (string.IsNullOrWhiteSpace(request.FullName))
            return Results.BadRequest(new { message = "Full name is required." });

        if (string.IsNullOrWhiteSpace(request.NicNumber))
            return Results.BadRequest(new { message = "NIC number is required." });

        if (string.IsNullOrWhiteSpace(request.LicenseNumber))
            return Results.BadRequest(new { message = "License number is required." });

        if (string.IsNullOrWhiteSpace(request.ContactNumber))
            return Results.BadRequest(new { message = "Contact number is required." });

        var nic = request.NicNumber.Trim();
        var license = request.LicenseNumber.Trim();

        if (await db.Drivers.AnyAsync(d => d.Id != id && d.NicNumber == nic))
        {
            return Results.Conflict(new { message = $"Driver with NIC '{nic}' is already registered." });
        }

        if (await db.Drivers.AnyAsync(d => d.Id != id && d.LicenseNumber == license))
        {
            return Results.Conflict(new { message = $"Driver with License number '{license}' is already registered." });
        }

        if (!string.IsNullOrWhiteSpace(request.DriverNumber))
        {
            var driverNumber = request.DriverNumber.Trim();
            if (await db.Drivers.AnyAsync(d => d.Id != id && d.DriverNumber == driverNumber))
            {
                return Results.Conflict(new { message = $"Driver number '{driverNumber}' is already registered." });
            }
            driver.DriverNumber = driverNumber;
        }

        string? busId = null;
        string? busRegistration = null;
        if (!string.IsNullOrWhiteSpace(request.AssignedBusId))
        {
            busId = request.AssignedBusId.Trim();
            var bus = await db.Buses.FirstOrDefaultAsync(b => b.BusId == busId);
            if (bus is null)
            {
                return Results.BadRequest(new { message = $"Bus with ID '{busId}' does not exist." });
            }
            busRegistration = bus.RegistrationNumber;
        }

        driver.FullName = request.FullName.Trim();
        driver.NicNumber = nic;
        driver.LicenseNumber = license;
        driver.ContactNumber = request.ContactNumber.Trim();
        driver.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        driver.IsActive = request.IsActive;
        driver.AssignedBusId = busId;
        driver.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();

        var dto = new DriverDto
        {
            Id = driver.Id,
            DriverNumber = driver.DriverNumber,
            FullName = driver.FullName,
            NicNumber = driver.NicNumber,
            LicenseNumber = driver.LicenseNumber,
            ContactNumber = driver.ContactNumber,
            Email = driver.Email,
            IsActive = driver.IsActive,
            CreatedAtUtc = driver.CreatedAtUtc,
            UpdatedAtUtc = driver.UpdatedAtUtc,
            AssignedBusId = driver.AssignedBusId,
            AssignedBusRegistration = busRegistration
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> DeleteDriver(int id, IApplicationDbContext db)
    {
        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.Id == id);
        if (driver is null)
        {
            return Results.NotFound(new { message = $"Driver with ID {id} was not found." });
        }

        db.Drivers.Remove(driver);
        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            id = id,
            message = $"Driver '{driver.FullName}' ({driver.DriverNumber}) deleted successfully."
        });
    }

    public static async Task<IResult> ToggleDriverStatus(int id, IApplicationDbContext db)
    {
        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.Id == id);
        if (driver is null)
        {
            return Results.NotFound(new { message = $"Driver with ID {id} was not found." });
        }

        driver.IsActive = !driver.IsActive;
        driver.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            id = driver.Id,
            driverNumber = driver.DriverNumber,
            fullName = driver.FullName,
            isActive = driver.IsActive,
            message = $"Driver '{driver.FullName}' status changed to {(driver.IsActive ? "Active" : "Inactive")}."
        });
    }
}
