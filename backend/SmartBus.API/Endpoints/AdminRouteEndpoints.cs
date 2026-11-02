using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Routes.DTOs;
using SmartBus.Domain.Entities;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.API.Endpoints;

public static class AdminRouteEndpoints
{
    public static IEndpointRouteBuilder MapAdminRouteEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/routes")
            .RequireAuthorization("RequireAdminRole")
            .WithTags("Admin Routes");

        // List all routes with search & metrics
        group.MapGet("/", GetAllRoutes)
            .WithName("GetAllRoutes")
            .WithSummary("Retrieve all transit routes with stops and assigned fleet bus counts");

        // Get single route by ID with ordered stops and assigned buses
        group.MapGet("/{id}", GetRouteById)
            .WithName("GetRouteById")
            .WithSummary("Retrieve specific route with ordered waypoint stops and active fleet buses");

        // Create new route
        group.MapPost("/", CreateRoute)
            .WithName("CreateRoute")
            .WithSummary("Create a new transit route corridor");

        // Update route details
        group.MapPut("/{id}", UpdateRoute)
            .WithName("UpdateRoute")
            .WithSummary("Update route details, corridor endpoints, or distance/duration");

        // Delete route
        group.MapDelete("/{id}", DeleteRoute)
            .WithName("DeleteRoute")
            .WithSummary("Delete a transit route and its waypoint stops");

        // Add waypoint stop to route
        group.MapPost("/{id}/stops", AddStopToRoute)
            .WithName("AddStopToRoute")
            .WithSummary("Add a waypoint station stop to an existing route");

        // Update waypoint stop
        group.MapPut("/{id}/stops/{stopId}", UpdateStop)
            .WithName("UpdateStop")
            .WithSummary("Update waypoint stop details or sequence position");

        // Delete waypoint stop
        group.MapDelete("/{id}/stops/{stopId}", DeleteStop)
            .WithName("DeleteStop")
            .WithSummary("Remove a waypoint stop from a route");

        // Reorder stops sequence
        group.MapPut("/{id}/stops/reorder", ReorderStops)
            .WithName("ReorderStops")
            .WithSummary("Reorder waypoint stops sequence for a route");

        return app;
    }

    public static async Task<IResult> GetAllRoutes(
        IApplicationDbContext db,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null)
    {
        var query = db.Routes
            .AsNoTracking()
            .Include(r => r.Stops)
            .Include(r => r.Buses)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(r =>
                r.RouteId.ToLower().Contains(term) ||
                r.RouteNumber.ToLower().Contains(term) ||
                r.Origin.ToLower().Contains(term) ||
                r.Destination.ToLower().Contains(term));
        }

        var routes = await query.ToListAsync();

        var routeDtos = routes.Select(r => new RouteDto
        {
            RouteId = r.RouteId,
            RouteNumber = r.RouteNumber,
            Origin = r.Origin,
            Destination = r.Destination,
            TotalDistanceKm = r.TotalDistanceKm,
            EstimatedDurationMin = r.EstimatedDurationMin,
            CreatedAtUtc = r.CreatedAtUtc,
            StopsCount = r.Stops.Count,
            ActiveBusesCount = r.Buses.Count(b => b.IsActive),
            Stops = r.Stops.OrderBy(s => s.SequenceOrder).Select(s => new StopDto
            {
                StopId = s.StopId,
                Name = s.Name,
                Latitude = s.Latitude,
                Longitude = s.Longitude,
                SequenceOrder = s.SequenceOrder,
                RouteId = s.RouteId
            }).ToList(),
            AssignedBuses = r.Buses.Select(b => new RouteAssignedBusDto
            {
                BusId = b.BusId,
                RegistrationNumber = b.RegistrationNumber,
                Model = b.Model,
                Capacity = b.Capacity,
                IsActive = b.IsActive
            }).ToList()
        });

        routeDtos = (sortBy?.ToLower()) switch
        {
            "distance" => routeDtos.OrderBy(r => r.TotalDistanceKm),
            "duration" => routeDtos.OrderBy(r => r.EstimatedDurationMin),
            "stops" => routeDtos.OrderByDescending(r => r.StopsCount),
            "buses" => routeDtos.OrderByDescending(r => r.ActiveBusesCount),
            "number" => routeDtos.OrderBy(r => r.RouteNumber),
            _ => routeDtos.OrderBy(r => r.RouteNumber)
        };

        return Results.Ok(routeDtos.ToList());
    }

    public static async Task<IResult> GetRouteById(string id, IApplicationDbContext db)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return Results.BadRequest(new { message = "Route identifier is required." });
        }

        var cleanId = id.Trim();
        var route = await db.Routes
            .AsNoTracking()
            .Include(r => r.Stops)
            .Include(r => r.Buses)
            .FirstOrDefaultAsync(r => r.RouteId == cleanId);

        if (route is null)
        {
            return Results.NotFound(new { message = $"Route '{id}' was not found." });
        }

        var dto = new RouteDto
        {
            RouteId = route.RouteId,
            RouteNumber = route.RouteNumber,
            Origin = route.Origin,
            Destination = route.Destination,
            TotalDistanceKm = route.TotalDistanceKm,
            EstimatedDurationMin = route.EstimatedDurationMin,
            CreatedAtUtc = route.CreatedAtUtc,
            StopsCount = route.Stops.Count,
            ActiveBusesCount = route.Buses.Count(b => b.IsActive),
            Stops = route.Stops.OrderBy(s => s.SequenceOrder).Select(s => new StopDto
            {
                StopId = s.StopId,
                Name = s.Name,
                Latitude = s.Latitude,
                Longitude = s.Longitude,
                SequenceOrder = s.SequenceOrder,
                RouteId = s.RouteId
            }).ToList(),
            AssignedBuses = route.Buses.Select(b => new RouteAssignedBusDto
            {
                BusId = b.BusId,
                RegistrationNumber = b.RegistrationNumber,
                Model = b.Model,
                Capacity = b.Capacity,
                IsActive = b.IsActive
            }).ToList()
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> CreateRoute(CreateRouteRequest request, IApplicationDbContext db)
    {
        if (request is null)
        {
            return Results.BadRequest(new { message = "Invalid route creation payload." });
        }

        if (string.IsNullOrWhiteSpace(request.RouteNumber))
        {
            return Results.BadRequest(new { message = "Route number is required." });
        }

        if (string.IsNullOrWhiteSpace(request.Origin))
        {
            return Results.BadRequest(new { message = "Origin location is required." });
        }

        if (string.IsNullOrWhiteSpace(request.Destination))
        {
            return Results.BadRequest(new { message = "Destination location is required." });
        }

        if (request.TotalDistanceKm <= 0)
        {
            return Results.BadRequest(new { message = "Total distance must be greater than 0 km." });
        }

        if (request.EstimatedDurationMin <= 0)
        {
            return Results.BadRequest(new { message = "Estimated duration must be greater than 0 minutes." });
        }

        var cleanRouteNumber = request.RouteNumber.Trim();
        var cleanOrigin = request.Origin.Trim();
        var cleanDestination = request.Destination.Trim();

        var routeId = string.IsNullOrWhiteSpace(request.RouteId)
            ? $"ROUTE-{cleanRouteNumber.ToUpper().Replace(" ", "-")}"
            : request.RouteId.Trim().ToUpper();

        // Check for duplicate RouteId
        var idExists = await db.Routes.AnyAsync(r => r.RouteId.ToLower() == routeId.ToLower());
        if (idExists)
        {
            return Results.Conflict(new { message = $"A route with ID '{routeId}' already exists." });
        }

        // Check for duplicate RouteNumber
        var numberExists = await db.Routes.AnyAsync(r => r.RouteNumber.ToLower() == cleanRouteNumber.ToLower());
        if (numberExists)
        {
            return Results.Conflict(new { message = $"A route with number '{cleanRouteNumber}' already exists." });
        }

        var route = new Route
        {
            RouteId = routeId,
            RouteNumber = cleanRouteNumber,
            Origin = cleanOrigin,
            Destination = cleanDestination,
            TotalDistanceKm = Math.Round(request.TotalDistanceKm, 2),
            EstimatedDurationMin = request.EstimatedDurationMin,
            CreatedAtUtc = DateTime.UtcNow
        };

        if (request.InitialStops != null && request.InitialStops.Count > 0)
        {
            var seq = 1;
            foreach (var stopReq in request.InitialStops)
            {
                if (string.IsNullOrWhiteSpace(stopReq.Name)) continue;

                var stopId = string.IsNullOrWhiteSpace(stopReq.StopId)
                    ? $"STOP-{route.RouteId}-{seq:D2}"
                    : stopReq.StopId.Trim().ToUpper();

                var stop = new Stop
                {
                    StopId = stopId,
                    RouteId = route.RouteId,
                    Name = stopReq.Name.Trim(),
                    Latitude = stopReq.Latitude,
                    Longitude = stopReq.Longitude,
                    SequenceOrder = stopReq.SequenceOrder > 0 ? stopReq.SequenceOrder : seq
                };

                route.Stops.Add(stop);
                seq++;
            }
        }

        db.Routes.Add(route);
        await db.SaveChangesAsync();

        var responseDto = new RouteDto
        {
            RouteId = route.RouteId,
            RouteNumber = route.RouteNumber,
            Origin = route.Origin,
            Destination = route.Destination,
            TotalDistanceKm = route.TotalDistanceKm,
            EstimatedDurationMin = route.EstimatedDurationMin,
            CreatedAtUtc = route.CreatedAtUtc,
            StopsCount = route.Stops.Count,
            ActiveBusesCount = 0,
            Stops = route.Stops.OrderBy(s => s.SequenceOrder).Select(s => new StopDto
            {
                StopId = s.StopId,
                Name = s.Name,
                Latitude = s.Latitude,
                Longitude = s.Longitude,
                SequenceOrder = s.SequenceOrder,
                RouteId = s.RouteId
            }).ToList()
        };

        return Results.Created($"/api/admin/routes/{route.RouteId}", responseDto);
    }

    public static async Task<IResult> UpdateRoute(string id, UpdateRouteRequest request, IApplicationDbContext db)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return Results.BadRequest(new { message = "Route identifier is required." });
        }

        if (request is null)
        {
            return Results.BadRequest(new { message = "Invalid update payload." });
        }

        if (string.IsNullOrWhiteSpace(request.RouteNumber))
        {
            return Results.BadRequest(new { message = "Route number is required." });
        }

        if (string.IsNullOrWhiteSpace(request.Origin))
        {
            return Results.BadRequest(new { message = "Origin location is required." });
        }

        if (string.IsNullOrWhiteSpace(request.Destination))
        {
            return Results.BadRequest(new { message = "Destination location is required." });
        }

        if (request.TotalDistanceKm <= 0)
        {
            return Results.BadRequest(new { message = "Total distance must be greater than 0 km." });
        }

        if (request.EstimatedDurationMin <= 0)
        {
            return Results.BadRequest(new { message = "Estimated duration must be greater than 0 minutes." });
        }

        var cleanId = id.Trim();
        var route = await db.Routes
            .Include(r => r.Stops)
            .Include(r => r.Buses)
            .FirstOrDefaultAsync(r => r.RouteId == cleanId);

        if (route is null)
        {
            return Results.NotFound(new { message = $"Route '{id}' was not found." });
        }

        var cleanRouteNumber = request.RouteNumber.Trim();
        // Check if route number conflict with another route
        var conflict = await db.Routes.AnyAsync(r =>
            r.RouteId != cleanId &&
            r.RouteNumber.ToLower() == cleanRouteNumber.ToLower());

        if (conflict)
        {
            return Results.Conflict(new { message = $"Another route with number '{cleanRouteNumber}' already exists." });
        }

        route.RouteNumber = cleanRouteNumber;
        route.Origin = request.Origin.Trim();
        route.Destination = request.Destination.Trim();
        route.TotalDistanceKm = Math.Round(request.TotalDistanceKm, 2);
        route.EstimatedDurationMin = request.EstimatedDurationMin;

        await db.SaveChangesAsync();

        var dto = new RouteDto
        {
            RouteId = route.RouteId,
            RouteNumber = route.RouteNumber,
            Origin = route.Origin,
            Destination = route.Destination,
            TotalDistanceKm = route.TotalDistanceKm,
            EstimatedDurationMin = route.EstimatedDurationMin,
            CreatedAtUtc = route.CreatedAtUtc,
            StopsCount = route.Stops.Count,
            ActiveBusesCount = route.Buses.Count(b => b.IsActive),
            Stops = route.Stops.OrderBy(s => s.SequenceOrder).Select(s => new StopDto
            {
                StopId = s.StopId,
                Name = s.Name,
                Latitude = s.Latitude,
                Longitude = s.Longitude,
                SequenceOrder = s.SequenceOrder,
                RouteId = s.RouteId
            }).ToList(),
            AssignedBuses = route.Buses.Select(b => new RouteAssignedBusDto
            {
                BusId = b.BusId,
                RegistrationNumber = b.RegistrationNumber,
                Model = b.Model,
                Capacity = b.Capacity,
                IsActive = b.IsActive
            }).ToList()
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> DeleteRoute(string id, IApplicationDbContext db)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return Results.BadRequest(new { message = "Route identifier is required." });
        }

        var cleanId = id.Trim();
        var route = await db.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.RouteId == cleanId);

        if (route is null)
        {
            return Results.NotFound(new { message = $"Route '{id}' was not found." });
        }

        // Safely unassign any buses currently mapped to this route
        var assignedBuses = await db.Buses.Where(b => b.CurrentRouteId == cleanId).ToListAsync();
        foreach (var bus in assignedBuses)
        {
            bus.CurrentRouteId = null;
        }

        // Remove waypoint stops
        if (route.Stops.Any())
        {
            db.Stops.RemoveRange(route.Stops);
        }

        db.Routes.Remove(route);
        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = $"Route '{route.RouteNumber}' ({route.Origin} ↔ {route.Destination}) and its waypoint stops were successfully deleted."
        });
    }

    public static async Task<IResult> AddStopToRoute(string id, CreateStopRequest request, IApplicationDbContext db)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return Results.BadRequest(new { message = "Route identifier is required." });
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Name))
        {
            return Results.BadRequest(new { message = "Stop name is required." });
        }

        if (request.Latitude < -90 || request.Latitude > 90)
        {
            return Results.BadRequest(new { message = "Latitude must be between -90 and 90 degrees." });
        }

        if (request.Longitude < -180 || request.Longitude > 180)
        {
            return Results.BadRequest(new { message = "Longitude must be between -180 and 180 degrees." });
        }

        var cleanRouteId = id.Trim();
        var routeExists = await db.Routes.AnyAsync(r => r.RouteId == cleanRouteId);
        if (!routeExists)
        {
            return Results.NotFound(new { message = $"Route '{id}' was not found." });
        }

        var existingStops = await db.Stops
            .Where(s => s.RouteId == cleanRouteId)
            .OrderBy(s => s.SequenceOrder)
            .ToListAsync();

        var stopId = string.IsNullOrWhiteSpace(request.StopId)
            ? $"STOP-{cleanRouteId}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}"
            : request.StopId.Trim().ToUpper();

        // Check uniqueness of stopId
        var stopExists = await db.Stops.AnyAsync(s => s.StopId.ToLower() == stopId.ToLower());
        if (stopExists)
        {
            return Results.Conflict(new { message = $"Stop ID '{stopId}' already exists." });
        }

        var sequence = request.SequenceOrder > 0
            ? request.SequenceOrder
            : (existingStops.Count > 0 ? existingStops.Max(s => s.SequenceOrder) + 1 : 1);

        var stop = new Stop
        {
            StopId = stopId,
            RouteId = cleanRouteId,
            Name = request.Name.Trim(),
            Latitude = Math.Round(request.Latitude, 6),
            Longitude = Math.Round(request.Longitude, 6),
            SequenceOrder = sequence
        };

        db.Stops.Add(stop);
        await db.SaveChangesAsync();

        var dto = new StopDto
        {
            StopId = stop.StopId,
            Name = stop.Name,
            Latitude = stop.Latitude,
            Longitude = stop.Longitude,
            SequenceOrder = stop.SequenceOrder,
            RouteId = stop.RouteId
        };

        return Results.Created($"/api/admin/routes/{cleanRouteId}/stops/{stop.StopId}", dto);
    }

    public static async Task<IResult> UpdateStop(string id, string stopId, UpdateStopRequest request, IApplicationDbContext db)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(stopId))
        {
            return Results.BadRequest(new { message = "Route ID and Stop ID are required." });
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Name))
        {
            return Results.BadRequest(new { message = "Stop name is required." });
        }

        if (request.Latitude < -90 || request.Latitude > 90)
        {
            return Results.BadRequest(new { message = "Latitude must be between -90 and 90 degrees." });
        }

        if (request.Longitude < -180 || request.Longitude > 180)
        {
            return Results.BadRequest(new { message = "Longitude must be between -180 and 180 degrees." });
        }

        var cleanRouteId = id.Trim();
        var cleanStopId = stopId.Trim();

        var stop = await db.Stops.FirstOrDefaultAsync(s => s.StopId == cleanStopId && s.RouteId == cleanRouteId);
        if (stop is null)
        {
            return Results.NotFound(new { message = $"Stop '{stopId}' was not found on route '{id}'." });
        }

        stop.Name = request.Name.Trim();
        stop.Latitude = Math.Round(request.Latitude, 6);
        stop.Longitude = Math.Round(request.Longitude, 6);
        if (request.SequenceOrder > 0)
        {
            stop.SequenceOrder = request.SequenceOrder;
        }

        await db.SaveChangesAsync();

        var dto = new StopDto
        {
            StopId = stop.StopId,
            Name = stop.Name,
            Latitude = stop.Latitude,
            Longitude = stop.Longitude,
            SequenceOrder = stop.SequenceOrder,
            RouteId = stop.RouteId
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> DeleteStop(string id, string stopId, IApplicationDbContext db)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(stopId))
        {
            return Results.BadRequest(new { message = "Route ID and Stop ID are required." });
        }

        var cleanRouteId = id.Trim();
        var cleanStopId = stopId.Trim();

        var stop = await db.Stops.FirstOrDefaultAsync(s => s.StopId == cleanStopId && s.RouteId == cleanRouteId);
        if (stop is null)
        {
            return Results.NotFound(new { message = $"Stop '{stopId}' was not found on route '{id}'." });
        }

        db.Stops.Remove(stop);
        await db.SaveChangesAsync();

        return Results.Ok(new { message = $"Waypoint stop '{stop.Name}' was removed from route '{id}'." });
    }

    public static async Task<IResult> ReorderStops(string id, ReorderStopsRequest request, IApplicationDbContext db)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return Results.BadRequest(new { message = "Route identifier is required." });
        }

        if (request is null || request.StopIds == null || request.StopIds.Count == 0)
        {
            return Results.BadRequest(new { message = "Ordered list of stop IDs is required." });
        }

        var cleanRouteId = id.Trim();
        var stops = await db.Stops.Where(s => s.RouteId == cleanRouteId).ToListAsync();

        var order = 1;
        foreach (var stopId in request.StopIds)
        {
            var match = stops.FirstOrDefault(s => s.StopId.Equals(stopId.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                match.SequenceOrder = order++;
            }
        }

        await db.SaveChangesAsync();

        var updatedStops = stops.OrderBy(s => s.SequenceOrder).Select(s => new StopDto
        {
            StopId = s.StopId,
            Name = s.Name,
            Latitude = s.Latitude,
            Longitude = s.Longitude,
            SequenceOrder = s.SequenceOrder,
            RouteId = s.RouteId
        }).ToList();

        return Results.Ok(updatedStops);
    }
}
