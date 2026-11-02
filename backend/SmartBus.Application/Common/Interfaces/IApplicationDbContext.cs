using Microsoft.EntityFrameworkCore;
using SmartBus.Domain.Entities;

namespace SmartBus.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Admin> Admins { get; }
    DbSet<Driver> Drivers { get; }
    DbSet<Passenger> Passengers { get; }
    DbSet<Route> Routes { get; }
    DbSet<Stop> Stops { get; }
    DbSet<Bus> Buses { get; }
    DbSet<OccupancyLog> OccupancyLogs { get; }
    DbSet<GpsLocation> GpsLocations { get; }
    DbSet<Schedule> Schedules { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

