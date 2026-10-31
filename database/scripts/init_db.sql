-- =====================================================================
-- SmartBus SL Database Initialization Script (Microsoft SQL Server)
-- =====================================================================

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'SmartBusDb')
BEGIN
    CREATE DATABASE [SmartBusDb];
END
GO

USE [SmartBusDb];
GO

-- 1. Routes Table
IF OBJECT_ID(N'[dbo].[Routes]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Routes] (
        [RouteId] NVARCHAR(50) NOT NULL PRIMARY KEY,
        [RouteNumber] NVARCHAR(20) NOT NULL,
        [Origin] NVARCHAR(100) NOT NULL,
        [Destination] NVARCHAR(100) NOT NULL,
        [TotalDistanceKm] DECIMAL(8, 2) NOT NULL,
        [EstimatedDurationMin] INT NOT NULL,
        [CreatedAtUtc] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END
GO

-- 2. Stops Table
IF OBJECT_ID(N'[dbo].[Stops]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Stops] (
        [StopId] NVARCHAR(50) NOT NULL PRIMARY KEY,
        [Name] NVARCHAR(100) NOT NULL,
        [Latitude] DECIMAL(9, 6) NOT NULL,
        [Longitude] DECIMAL(9, 6) NOT NULL,
        [SequenceOrder] INT NOT NULL,
        [RouteId] NVARCHAR(50) NOT NULL,
        CONSTRAINT [FK_Stops_Routes] FOREIGN KEY ([RouteId]) REFERENCES [dbo].[Routes]([RouteId]) ON DELETE CASCADE
    );
END
GO

-- 3. Buses Table
IF OBJECT_ID(N'[dbo].[Buses]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Buses] (
        [BusId] NVARCHAR(50) NOT NULL PRIMARY KEY,
        [RegistrationNumber] NVARCHAR(20) NOT NULL UNIQUE,
        [Capacity] INT NOT NULL DEFAULT 54,
        [Model] NVARCHAR(50) NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        [CurrentRouteId] NVARCHAR(50) NULL,
        [CreatedAtUtc] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT [FK_Buses_Routes] FOREIGN KEY ([CurrentRouteId]) REFERENCES [dbo].[Routes]([RouteId]) ON DELETE SET NULL
    );
END
GO

-- 4. Occupancy Logs Table
IF OBJECT_ID(N'[dbo].[OccupancyLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[OccupancyLogs] (
        [LogId] BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [BusId] NVARCHAR(50) NOT NULL,
        [InCount] INT NOT NULL,
        [OutCount] INT NOT NULL,
        [CurrentOccupancy] INT NOT NULL,
        [OccupancyRate] DECIMAL(5, 2) NOT NULL,
        [CrowdLevel] NVARCHAR(20) NOT NULL,
        [RecordedAtUtc] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT [FK_OccupancyLogs_Buses] FOREIGN KEY ([BusId]) REFERENCES [dbo].[Buses]([BusId]) ON DELETE CASCADE
    );
END
GO

-- 5. GPS Locations Table
IF OBJECT_ID(N'[dbo].[GpsLocations]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[GpsLocations] (
        [LocationId] BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [BusId] NVARCHAR(50) NOT NULL,
        [Latitude] DECIMAL(9, 6) NOT NULL,
        [Longitude] DECIMAL(9, 6) NOT NULL,
        [SpeedKmh] DECIMAL(5, 2) NOT NULL DEFAULT 0.0,
        [RecordedAtUtc] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT [FK_GpsLocations_Buses] FOREIGN KEY ([BusId]) REFERENCES [dbo].[Buses]([BusId]) ON DELETE CASCADE
    );
END
GO

