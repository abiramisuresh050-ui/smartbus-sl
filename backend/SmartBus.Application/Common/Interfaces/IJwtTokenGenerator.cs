using SmartBus.Domain.Entities;

namespace SmartBus.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateToken(Admin admin);
    string GenerateToken(Driver driver);
    string GenerateToken(Passenger passenger);
}
