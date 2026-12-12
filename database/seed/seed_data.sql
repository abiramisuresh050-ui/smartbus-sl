-- =====================================================================
-- SmartBus SL Seed Data (Route 750 Sample Transit Network)
-- =====================================================================

USE [SmartBusDb];
GO

-- 1. Insert Route 750 (Colombo Fort to Athurugiriya)
IF NOT EXISTS (SELECT 1 FROM [dbo].[Routes] WHERE [RouteId] = N'ROUTE-750')
BEGIN
    INSERT INTO [dbo].[Routes] ([RouteId], [RouteNumber], [Origin], [Destination], [TotalDistanceKm], [EstimatedDurationMin])
    VALUES (N'ROUTE-750', N'750', N'Colombo Fort', N'Athurugiriya', 21.50, 65);
END
GO

-- 2. Insert Bus Stops for Route 750
IF NOT EXISTS (SELECT 1 FROM [dbo].[Stops] WHERE [RouteId] = N'ROUTE-750')
BEGIN
    INSERT INTO [dbo].[Stops] ([StopId], [Name], [Latitude], [Longitude], [SequenceOrder], [RouteId])
    VALUES 
    (N'STOP-750-01', N'Colombo Fort Main Station', 6.9344, 79.8519, 1, N'ROUTE-750'),
    (N'STOP-750-02', N'Maradana Junction', 6.9272, 79.8652, 2, N'ROUTE-750'),
    (N'STOP-750-03', N'Borella Junction', 6.9147, 79.8778, 3, N'ROUTE-750'),
    (N'STOP-750-04', N'Rajagiriya Flyover', 6.9082, 79.8943, 4, N'ROUTE-750'),
    (N'STOP-750-05', N'Battaramulla Clock Tower', 6.9015, 79.9205, 5, N'ROUTE-750'),
    (N'STOP-750-06', N'Malabe Junction', 6.9048, 79.9542, 6, N'ROUTE-750'),
    (N'STOP-750-07', N'Athurugiriya Central Terminal', 6.8772, 79.9915, 7, N'ROUTE-750');
END
GO

-- 3. Insert Buses
IF NOT EXISTS (SELECT 1 FROM [dbo].[Buses] WHERE [BusId] = N'BUS-750-01')
BEGIN
    INSERT INTO [dbo].[Buses] ([BusId], [RegistrationNumber], [Capacity], [Model], [IsActive], [CurrentRouteId])
    VALUES 
    (N'BUS-750-01', N'ND-4521', 54, N'Ashok Leyland Viking', 1, N'ROUTE-750'),
    (N'BUS-750-02', N'WP-8932', 54, N'Tata Marcopolo', 1, N'ROUTE-750');
END
GO

-- 4. Insert Drivers (Default Password for testing: Driver@123)
IF NOT EXISTS (SELECT 1 FROM [dbo].[Drivers] WHERE [DriverNumber] = N'DRV-750-01')
BEGIN
    INSERT INTO [dbo].[Drivers] ([DriverNumber], [FullName], [NicNumber], [LicenseNumber], [ContactNumber], [Email], [PasswordHash], [MustChangePassword], [IsActive], [AssignedBusId])
    VALUES 
    (N'DRV-750-01', N'Kamal Silva', N'198214502391', N'B3456789', N'+94771234567', N'kamal.silva@smartbus.lk', N'$2a$11$IyHx3q1cwkHh.tuGk.PPhuykJPurXUBVl/5S.YUY1cCNIA.EqkhXK', 0, 1, N'BUS-750-01'),
    (N'DRV-750-02', N'Nimal Fernando', N'198829304122', N'B9876543', N'+94719876543', N'nimal.fernando@smartbus.lk', N'$2a$11$IyHx3q1cwkHh.tuGk.PPhuykJPurXUBVl/5S.YUY1cCNIA.EqkhXK', 0, 1, N'BUS-750-02');
END
GO

-- 5. Insert Sample Registered Passenger (Customer)
IF NOT EXISTS (SELECT 1 FROM [dbo].[Passengers] WHERE [Email] = N'abiramisuresh050@gmail.com')
BEGIN
    INSERT INTO [dbo].[Passengers] ([FullName], [Email], [PhoneNumber], [NicNumber], [PasswordHash], [IsActive])
    VALUES 
    (N'Abirami Suresh', N'abiramisuresh050@gmail.com', N'+94741045032', N'199512345678', N'$2a$11$O880RAg/ZQKY7Gfn7Zu6KuR1M1WvgcP4Lc7xKUejgzl02GFPa59nK', 1);
END
GO
