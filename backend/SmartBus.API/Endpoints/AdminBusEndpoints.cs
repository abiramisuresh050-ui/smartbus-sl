using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Buses.DTOs;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public static class AdminBusEndpoints
{
    public static IEndpointRouteBuilder MapAdminBusEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/buses")
            .RequireAuthorization("RequireAdminRole")
            .WithTags("Admin Buses");

        // List all fleet buses with optional filtering
        group.MapGet("/", GetAllBuses)
            .WithName("GetAllBuses")
            .WithSummary("Retrieve all transit fleet buses with route & driver associations");

        // List routes for bus assignment dropdown
        group.MapGet("/routes", GetAvailableRoutes)
            .WithName("GetAvailableRoutesForBuses")
            .WithSummary("Retrieve available transit routes for bus assignment");

        // Get single bus details
        group.MapGet("/{id}", GetBusById)
            .WithName("GetBusById")
            .WithSummary("Retrieve specific fleet bus by identifier");

        // Register new bus
        group.MapPost("/", CreateBus)
            .WithName("CreateBus")
            .WithSummary("Register a new transit vehicle in the fleet");

        // Update bus details
        group.MapPut("/{id}", UpdateBus)
            .WithName("UpdateBus")
            .WithSummary("Update vehicle details, capacity, or assigned corridor route");

        // Toggle active status
        group.MapPatch("/{id}/toggle-status", ToggleBusStatus)
            .WithName("ToggleBusStatus")
            .WithSummary("Toggle active/decommission status for a transit bus");

        // Delete bus
        group.MapDelete("/{id}", DeleteBus)
            .WithName("DeleteBus")
            .WithSummary("Remove a transit bus record from the fleet");

        return app;
    }

    public static async Task<IResult> GetAllBuses(
        IApplicationDbContext db,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] string? routeId = null)
    {
        var query = db.Buses
            .AsNoTracking()
            .Include(b => b.CurrentRoute)
            .Include(b => b.Drivers)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(b =>
                b.BusId.ToLower().Contains(term) ||
                b.RegistrationNumber.ToLower().Contains(term) ||
                (b.Model != null && b.Model.ToLower().Contains(term)) ||
                (b.CurrentRoute != null && b.CurrentRoute.RouteNumber.ToLower().Contains(term)));
        }

        if (isActive.HasValue)
        {
            query = query.Where(b => b.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(routeId))
        {
            var cleanRouteId = routeId.Trim();
            query = query.Where(b => b.CurrentRouteId == cleanRouteId);
        }

        var buses = await query
            .OrderBy(b => b.BusId)
            .Select(b => new BusDto
            {
                BusId = b.BusId,
                RegistrationNumber = b.RegistrationNumber,
                Capacity = b.Capacity,
                Model = b.Model,
                IsActive = b.IsActive,
                CreatedAtUtc = b.CreatedAtUtc,
                CurrentRouteId = b.CurrentRouteId,
                CurrentRouteNumber = b.CurrentRoute != null ? b.CurrentRoute.RouteNumber : null,
                CurrentRouteName = b.CurrentRoute != null ? $"{b.CurrentRoute.Origin} ↔ {b.CurrentRoute.Destination}" : null,
                AssignedDriversCount = b.Drivers.Count(d => d.IsActive),
                AssignedDriverNames = b.Drivers.Where(d => d.IsActive).Select(d => d.FullName).ToList()
            })
            .ToListAsync();

        return Results.Ok(buses);
    }

    public static async Task<IResult> GetAvailableRoutes(IApplicationDbContext db)
    {
        var routes = await db.Routes
            .AsNoTracking()
            .OrderBy(r => r.RouteNumber)
            .Select(r => new RouteOptionDto
            {
                RouteId = r.RouteId,
                RouteNumber = r.RouteNumber,
                Origin = r.Origin,
                Destination = r.Destination
            })
            .ToListAsync();

        return Results.Ok(routes);
    }

    public static async Task<IResult> GetBusById(string id, IApplicationDbContext db)
    {
        var bus = await db.Buses
            .AsNoTracking()
            .Include(b => b.CurrentRoute)
            .Include(b => b.Drivers)
            .FirstOrDefaultAsync(b => b.BusId == id);

        if (bus is null)
        {
            return Results.NotFound(new { message = $"Bus with identifier '{id}' not found." });
        }

        return Results.Ok(CreateDto(bus));
    }

    public static async Task<IResult> CreateBus(
        CreateBusRequest request,
        IApplicationDbContext db)
    {
        // 1. Validate Bus Identifier
        if (string.IsNullOrWhiteSpace(request.BusId))
        {
            return Results.BadRequest(new { message = "Bus identifier is required (e.g. 'BUS-750-03')." });
        }

        var cleanBusId = request.BusId.Trim().ToUpperInvariant();

        // 2. Validate Registration Plate
        if (string.IsNullOrWhiteSpace(request.RegistrationNumber))
        {
            return Results.BadRequest(new { message = "Vehicle registration plate number is required (e.g. 'ND-5510')." });
        }

        var cleanReg = request.RegistrationNumber.Trim().ToUpperInvariant();

        // 3. Validate Passenger Capacity
        if (request.Capacity is < 1 or > 120)
        {
            return Results.BadRequest(new { message = "Passenger capacity must be between 1 and 120 seats." });
        }

        // 4. Check Unique BusId
        if (await db.Buses.AnyAsync(b => b.BusId.ToUpper() == cleanBusId))
        {
            return Results.Conflict(new { message = $"A fleet vehicle with identifier '{cleanBusId}' already exists." });
        }

        // 5. Check Unique Registration Plate Number
        if (await db.Buses.AnyAsync(b => b.RegistrationNumber.ToUpper() == cleanReg))
        {
            return Results.Conflict(new { message = $"A vehicle with registration plate '{cleanReg}' is already registered in the fleet." });
        }

        // 6. Validate Assigned Route (if provided)
        string? cleanRouteId = null;
        if (!string.IsNullOrWhiteSpace(request.CurrentRouteId))
        {
            cleanRouteId = request.CurrentRouteId.Trim();
            var routeExists = await db.Routes.AnyAsync(r => r.RouteId == cleanRouteId);
            if (!routeExists)
            {
                return Results.BadRequest(new { message = $"Transit route with ID '{cleanRouteId}' does not exist." });
            }
        }

        // 7. Instantiate and Persist
        var bus = new Bus
        {
            BusId = cleanBusId,
            RegistrationNumber = cleanReg,
            Model = string.IsNullOrWhiteSpace(request.Model) ? null : request.Model.Trim(),
            Capacity = request.Capacity,
            CurrentRouteId = cleanRouteId,
            IsActive = request.IsActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Buses.Add(bus);
        await db.SaveChangesAsync();

        // Reload route relationship for complete DTO
        if (bus.CurrentRouteId != null)
        {
            bus.CurrentRoute = await db.Routes.AsNoTracking().FirstOrDefaultAsync(r => r.RouteId == bus.CurrentRouteId);
        }

        return Results.Created($"/api/admin/buses/{bus.BusId}", CreateDto(bus));
    }

    public static async Task<IResult> UpdateBus(
        string id,
        UpdateBusRequest request,
        IApplicationDbContext db)
    {
        var bus = await db.Buses
            .Include(b => b.CurrentRoute)
            .Include(b => b.Drivers)
            .FirstOrDefaultAsync(b => b.BusId == id);

        if (bus is null)
        {
            return Results.NotFound(new { message = $"Bus with identifier '{id}' not found." });
        }

        // 1. Validate Registration Plate
        if (string.IsNullOrWhiteSpace(request.RegistrationNumber))
        {
            return Results.BadRequest(new { message = "Vehicle registration plate number is required." });
        }

        var cleanReg = request.RegistrationNumber.Trim().ToUpperInvariant();

        // 2. Validate Passenger Capacity
        if (request.Capacity is < 1 or > 120)
        {
            return Results.BadRequest(new { message = "Passenger capacity must be between 1 and 120 seats." });
        }

        // 3. Check Registration Uniqueness excluding current bus
        if (await db.Buses.AnyAsync(b => b.BusId != id && b.RegistrationNumber.ToUpper() == cleanReg))
        {
            return Results.Conflict(new { message = $"Another vehicle with registration plate '{cleanReg}' already exists in the fleet." });
        }

        // 4. Validate Route (if assigned)
        string? cleanRouteId = null;
        if (!string.IsNullOrWhiteSpace(request.CurrentRouteId))
        {
            cleanRouteId = request.CurrentRouteId.Trim();
            var routeExists = await db.Routes.AnyAsync(r => r.RouteId == cleanRouteId);
            if (!routeExists)
            {
                return Results.BadRequest(new { message = $"Transit route with ID '{cleanRouteId}' does not exist." });
            }
        }

        // 5. Apply Updates
        bus.RegistrationNumber = cleanReg;
        bus.Model = string.IsNullOrWhiteSpace(request.Model) ? null : request.Model.Trim();
        bus.Capacity = request.Capacity;
        bus.CurrentRouteId = cleanRouteId;
        bus.IsActive = request.IsActive;

        await db.SaveChangesAsync();

        // Reload route reference if route changed
        if (bus.CurrentRouteId != null)
        {
            bus.CurrentRoute = await db.Routes.AsNoTracking().FirstOrDefaultAsync(r => r.RouteId == bus.CurrentRouteId);
        }
        else
        {
            bus.CurrentRoute = null;
        }

        return Results.Ok(CreateDto(bus));
    }

    public static async Task<IResult> ToggleBusStatus(string id, IApplicationDbContext db)
    {
        var bus = await db.Buses.FirstOrDefaultAsync(b => b.BusId == id);
        if (bus is null)
        {
            return Results.NotFound(new { message = $"Bus with identifier '{id}' not found." });
        }

        bus.IsActive = !bus.IsActive;
        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = $"Vehicle '{bus.BusId}' ({bus.RegistrationNumber}) status updated to {(bus.IsActive ? "Active" : "Decommissioned")}.",
            busId = bus.BusId,
            isActive = bus.IsActive
        });
    }

    public static async Task<IResult> DeleteBus(string id, IApplicationDbContext db)
    {
        var bus = await db.Buses
            .Include(b => b.Drivers)
            .FirstOrDefaultAsync(b => b.BusId == id);

        if (bus is null)
        {
            return Results.NotFound(new { message = $"Bus with identifier '{id}' not found." });
        }

        // If active drivers are currently assigned, unassign them safely
        foreach (var driver in bus.Drivers)
        {
            driver.AssignedBusId = null;
        }

        db.Buses.Remove(bus);
        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = $"Bus '{bus.BusId}' ({bus.RegistrationNumber}) was removed from the fleet."
        });
    }

    private static BusDto CreateDto(Bus bus) => new()
    {
        BusId = bus.BusId,
        RegistrationNumber = bus.RegistrationNumber,
        Capacity = bus.Capacity,
        Model = bus.Model,
        IsActive = bus.IsActive,
        CreatedAtUtc = bus.CreatedAtUtc,
        CurrentRouteId = bus.CurrentRouteId,
        CurrentRouteNumber = bus.CurrentRoute?.RouteNumber,
        CurrentRouteName = bus.CurrentRoute != null ? $"{bus.CurrentRoute.Origin} ↔ {bus.CurrentRoute.Destination}" : null,
        AssignedDriversCount = bus.Drivers?.Count(d => d.IsActive) ?? 0,
        AssignedDriverNames = bus.Drivers?.Where(d => d.IsActive).Select(d => d.FullName).ToList() ?? new List<string>()
    };
}
