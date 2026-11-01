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

-- 1. Admins Table
IF OBJECT_ID(N'[dbo].[Admins]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Admins] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Username] NVARCHAR(100) NOT NULL UNIQUE,
        [Email] NVARCHAR(150) NOT NULL UNIQUE,
        [PasswordHash] NVARCHAR(256) NOT NULL,
        [FullName] NVARCHAR(150) NOT NULL,
        [Role] NVARCHAR(50) NOT NULL DEFAULT N'Admin',
        [IsActive] BIT NOT NULL DEFAULT 1,
        [CreatedAtUtc] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        [LastLoginAtUtc] DATETIME2 NULL
    );
END
GO

-- 2. Routes Table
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

-- 3. Stops Table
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

-- 4. Buses Table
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

-- 5. Occupancy Logs Table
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

-- 6. GPS Locations Table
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

-- 7. Drivers Table
IF OBJECT_ID(N'[dbo].[Drivers]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Drivers] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [DriverNumber] NVARCHAR(50) NOT NULL UNIQUE,
        [FullName] NVARCHAR(150) NOT NULL,
        [NicNumber] NVARCHAR(20) NOT NULL UNIQUE,
        [LicenseNumber] NVARCHAR(50) NOT NULL UNIQUE,
        [ContactNumber] NVARCHAR(30) NOT NULL,
        [Email] NVARCHAR(150) NULL,
        [PasswordHash] NVARCHAR(256) NOT NULL DEFAULT '',
        [MustChangePassword] BIT NOT NULL DEFAULT 1,
        [IsActive] BIT NOT NULL DEFAULT 1,
        [CreatedAtUtc] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        [UpdatedAtUtc] DATETIME2 NULL,
        [LastLoginAtUtc] DATETIME2 NULL,
        [AssignedBusId] NVARCHAR(50) NULL,
        CONSTRAINT [FK_Drivers_Buses] FOREIGN KEY ([AssignedBusId]) REFERENCES [dbo].[Buses]([BusId]) ON DELETE SET NULL
    );
END
ELSE
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Drivers]') AND name = 'PasswordHash')
    BEGIN
        ALTER TABLE [dbo].[Drivers] ADD [PasswordHash] NVARCHAR(256) NOT NULL CONSTRAINT [DF_Drivers_PasswordHash] DEFAULT ('');
    END

    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Drivers]') AND name = 'MustChangePassword')
    BEGIN
        ALTER TABLE [dbo].[Drivers] ADD [MustChangePassword] BIT NOT NULL CONSTRAINT [DF_Drivers_MustChangePassword] DEFAULT (1);
    END

    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Drivers]') AND name = 'LastLoginAtUtc')
    BEGIN
        ALTER TABLE [dbo].[Drivers] ADD [LastLoginAtUtc] DATETIME2 NULL;
    END
END
GO

-- 8. Passengers Table (Public Customers / Commuters)
IF OBJECT_ID(N'[dbo].[Passengers]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Passengers] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [FullName] NVARCHAR(150) NOT NULL,
        [Email] NVARCHAR(150) NOT NULL UNIQUE,
        [PhoneNumber] NVARCHAR(30) NOT NULL UNIQUE,
        [NicNumber] NVARCHAR(20) NULL,
        [PasswordHash] NVARCHAR(256) NOT NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        [CreatedAtUtc] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        [UpdatedAtUtc] DATETIME2 NULL,
        [LastLoginAtUtc] DATETIME2 NULL
    );
END
GO
