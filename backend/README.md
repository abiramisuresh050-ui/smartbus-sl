# SmartBus SL - Backend (ASP.NET Core Web API)

The central RESTful API and domain services powering the SmartBus SL ecosystem. Built with **.NET 10 / ASP.NET Core**, following **Clean Architecture** patterns.

## Architecture

- **`SmartBus.Domain`**: Core domain entities (Bus, Route, Stop, Trip, OccupancyLog, Driver, User), enumerations, and domain exceptions without external dependencies.
- **`SmartBus.Application`**: Business logic, CQRS commands/queries, DTOs, service interfaces, validation rules, and mapping profiles.
- **`SmartBus.Infrastructure`**: EF Core database contexts (SQL Server), repository implementations, identity management, JWT token generation, and external service clients.
- **`SmartBus.API`**: REST API controllers/endpoints, middleware (global error handling, authentication, rate limiting), OpenAPI/Swagger configurations, and SignalR hubs for real-time telemetry streaming.
- **`SmartBus.Tests`**: Unit, integration, and architecture tests.

## Solution Projects

```text
backend/
├── SmartBus.API/            # ASP.NET Core Web API host
├── SmartBus.Application/    # Use cases, interfaces, DTOs
├── SmartBus.Domain/         # Core business entities and rules
├── SmartBus.Infrastructure/ # EF Core, SQL Server, Persistence
├── SmartBus.Tests/          # Unit & integration tests
└── SmartBus.sln             # Visual Studio / .NET Solution
```

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (or LocalDB / SQL Server Express)

### Building the Solution

```bash
cd backend
dotnet build SmartBus.sln
```

### Running the API

```bash
cd SmartBus.API
dotnet run
```

