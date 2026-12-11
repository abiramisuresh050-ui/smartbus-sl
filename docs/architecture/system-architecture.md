# SmartBus SL - System Architecture & Living Design Diagrams

This document serves as the central architectural reference, engineering blueprint, and visual debugging guide for the **SmartBus SL** intelligent public transit telemetry platform.

It maintains **Phase 1 Living Diagrams** rendered in standard [Mermaid](https://mermaid.js.org/) syntax for immediate reference during feature development, code inspection, and bug tracing.

---

## 📋 Complete Documentation Diagram Taxonomy

```text
┌────────────────────────────────────────────────────────────────────────────────────────┐
│                        SMARTBUS SL COMPLETE DOCUMENTATION DIAGRAMS                     │
└────────────────────────────────────────────────────────────────────────────────────────┘
     │
     ├── 1. Structural & Architectural Diagrams (Macro & Design View)
     │   ├── 1.1 High-Level System Architecture Diagram (4-Tier Architecture Overview) [LIVING]
     │   ├── 1.2 Component & Capability Architecture Map (C4 Component Model) [LIVING]
     │   ├── 1.3 UML Package Diagram (Clean Architecture Layer Dependency Inversion)
     │   └── 1.4 UML Deployment Diagram (Physical Compute Nodes, Mobile Sensor & LAN)
     │
     ├── 2. Database & Data Modeling Diagrams (Persistence View)
     │   ├── 2.1 UML Domain Class Diagram (14 Core Entities, Types & Navigations) [LIVING]
     │   └── 2.2 Entity-Relationship Diagram [ERD] (SQL Server Tables, PK/FK & Cascades) [LIVING]
     │
     ├── 3. Dynamic Workflows & Interaction Diagrams (Behavioral & Debugging View)
     │   ├── 3.1 UML Sequence: Edge Vision Telemetry Ingestion (IP Webcam -> API -> UI) [LIVING]
     │   ├── 3.2 UML Sequence: Digital QR Ticketing & Contactless Boarding Validation [LIVING]
     │   ├── 3.3 UML Sequence: Driver Shift Attendance & GPS Waypoint Progression
     │   ├── 3.4 UML Sequence: Driver Emergency SOS Alert Dispatch & Admin Resolution
     │   ├── 3.5 UML State Machine: Digital Ticket Lifecycle (Active -> Used / Expired)
     │   ├── 3.6 UML State Machine: Trip Schedule Lifecycle (Scheduled -> InTransit -> Completed)
     │   └── 3.7 State Transition: Crowd Density Hysteresis Categorization (3% Buffer)
     │
     ├── 4. Requirements & Functional Flow Diagrams (User & Algorithmic View)
         ├── 4.1 UML System Use Case Diagram (Admin, Driver, Passenger, Camera Sensor)
         ├── 4.2 UML Activity Diagram: Doorway Line-Crossing Decision Flow
     │   └── 4.3 UML Activity Diagram: Commuter Mobile Ticket Purchase & Wallet Checkout
     │
     └── 5. Arrival Time Estimation (Algorithmic View)
         ├── 5.1 Runtime ETA Formula [LIVING]
         └── 5.2 Offline ETA Model Experiment (not part of the running system)
```

---

## 1. Structural & Architectural Diagrams

### 1.1 High-Level 4-Tier System Architecture
Visualizes the four major physical and logical layers of SmartBus SL, highlighting the communication protocols and network boundaries linking them.

```mermaid
flowchart TD
    subgraph Tier1["1. Presentation Layer (Single-Page Application)"]
        UI_Web["React 18 + Vite Web Client\n(Tailwind CSS, Leaflet Maps, Lucide Icons)\n• Admin Fleet Control Portal\n• Driver Cockpit & Validator\n• Passenger Route Finder & QR Tickets"]
    end

    subgraph Tier2["2. Application & API Layer (Central Backend Server)"]
        API_Server["ASP.NET Core 10 Web API (Clean Architecture)\n• 22 Minimal API Endpoint Groups\n• JWT Bearer Authentication & RBAC Engine\n• Hosted Fleet Simulation Background Service\n• Entity Framework Core 10 Data Layer"]
    end

    subgraph Tier3["3. Persistence Layer (Relational Database)"]
        DB_SQL[("Microsoft SQL Server 2022 (SmartBusDb)\n• 14 Relational Tables\n• Transactional Integrity & Cascading Deletes\n• High-Frequency Telemetry & Financial Ledgers")]
    end

    subgraph Tier4["4. Edge Vision & Sensor Tier (On-Vehicle IoT)"]
        Edge_Daemon["Python 3.12 Edge Vision Daemon\n(OpenCV Stream Processing)\n• Pre-trained YOLOv8 Nano (Person Detection)\n• ByteTrack Multi-Object Tracking\n• Doorway Line Crossing & 3% Hysteresis"]
        Hardware_Cam["Android Smartphone (IP Webcam v1.15+)\n• Live 1080p/720p Video (MJPEG/RTSP)\n• /sensors.json (GNSS GPS, Speed, Battery, Lux)"]
    end

    %% Network Connections
    Hardware_Cam -->|HTTP / RTSP Stream & Sensor JSON| Edge_Daemon
    Edge_Daemon -->|HTTP POST JSON Telemetry\n/api/buses/{id}/occupancy\n/api/buses/{id}/location| API_Server
    UI_Web <-->|HTTP/1.1 REST (Axios)\nBearer JWT Tokens & JSON DTOs| API_Server
    API_Server <-->|ADO.NET / TDS Protocol\nEF Core 10 SqlServer Provider| DB_SQL
```

---

### 1.2 Component & Capability Architecture Map (C4 Model)
Maps user personas to frontend views, API controllers, domain logic, and database tables. Use this map to instantly identify which files to modify when developing features or fixing bugs.

```mermaid
flowchart TD
    subgraph Personas["User Personas & IoT Actors"]
        User_Admin["Fleet Administrator"]
        User_Driver["Transit Driver"]
        User_Pax["Public Commuter"]
        Actor_Cam["Android Mobile Camera"]
    end

    subgraph Frontend["Frontend SPA Modules (frontend/src/)"]
        subgraph Pages_Admin["Admin Portal (/admin/*)"]
            P_Fleet["AdminBusesPage & AdminRoutesPage"]
            P_Sched["AdminSchedulesPage & AdminRosterPage"]
            P_Track["AdminTrackingPage (Leaflet Map)"]
            P_Analytics["AdminAnalyticsPage & AdminIncidentsPage"]
        end
        subgraph Pages_Driver["Driver Cockpit (/driver/*)"]
            P_Cockpit["DriverDashboardPage (Trip Execution)"]
            P_Validator["DriverValidatorPage (QR Scanner)"]
            P_Profile["DriverProfilePage & Attendance"]
        end
        subgraph Pages_Pax["Passenger Portal (/passenger/*)"]
            P_Home["PassengerHomePage (Corridor Finder)"]
            P_Tickets["PassengerTicketsPage (QR Token View)"]
            P_Wallet["PassengerProfilePage (Balance & Top-up)"]
        end
    end

    subgraph BackendAPI["ASP.NET Core Minimal APIs (SmartBus.API/Endpoints/)"]
        EP_Admin["AdminBusEndpoints\nAdminRouteEndpoints\nAdminScheduleEndpoints\nAdminAnalyticsEndpoints\nAdminIncidentEndpoints"]
        EP_Driver["DriverAuthEndpoints\nDriverTripEndpoints\nDriverAttendanceEndpoints\nDriverValidatorEndpoints\nDriverIncidentEndpoints"]
        EP_Pax["PassengerAuthEndpoints\nPassengerTransitEndpoints\nPassengerTicketEndpoints\nPassengerProfileEndpoints"]
        EP_Telemetry["BusTelemetryEndpoints\nAdminTrackingEndpoints\nAdminSimulationEndpoints"]
    end

    subgraph AppServices["Application Logic & Security (SmartBus.Application & Infrastructure)"]
        S_Auth["JwtTokenGenerator (HS256)\nBCrypt.Net-Next (Password Hashing)"]
        S_TicketSec["TicketSecurityHelper (HMAC-SHA256 Signatures)"]
        S_SimHosted["FleetSimulationHostedService (Background C# Runner)"]
        S_DbContext["SmartBusDbContext (IApplicationDbContext)"]
    end

    subgraph EdgeAI["Edge Vision Pipeline (ai-engine/)"]
        E_Detector["detector.py (YOLOv8 Nano, Class 0)"]
        E_Tracker["tracker.py (ByteTrack IoU Associator)"]
        E_Counter["counter.py (15px Loitering Filter & Clamping)"]
        E_Webcam["ip_webcam.py (/sensors.json GPS Parser)"]
        E_Client["backend_client.py (Requests HTTP Session)"]
    end

    subgraph Tables["SQL Server Relational Tables (database/)"]
        T_Fleet[("Buses, Routes, Stops, Schedules")]
        T_Users[("Admins, Drivers, DriverAttendances")]
        T_Pax[("Passengers, PassengerFavorites")]
        T_Finance[("Tickets, WalletTransactions")]
        T_Telemetry[("OccupancyLogs, GpsLocations, TransitIncidents")]
    end

    %% Mappings
    User_Admin --> Pages_Admin
    User_Driver --> Pages_Driver
    User_Pax --> Pages_Pax
    Actor_Cam --> E_Webcam --> E_Detector --> E_Tracker --> E_Counter --> E_Client

    Pages_Admin --> EP_Admin & EP_Telemetry
    Pages_Driver --> EP_Driver
    Pages_Pax --> EP_Pax
    E_Client --> EP_Telemetry

    EP_Admin & EP_Driver & EP_Pax & EP_Telemetry --> S_Auth & S_TicketSec & S_SimHosted & S_DbContext

    S_DbContext --> T_Fleet & T_Users & T_Pax & T_Finance & T_Telemetry
```

---

## 2. Database & Data Modeling Diagrams

### 2.1 UML Domain Class Diagram (14 Core Entities)
Illustrates the C# domain models located in `backend/SmartBus.Domain/Entities/`, their data types, and navigation properties.

```mermaid
classDiagram
    class Route {
        +string RouteId
        +string RouteNumber
        +string Origin
        +string Destination
        +decimal TotalDistanceKm
        +int EstimatedDurationMin
        +DateTime CreatedAtUtc
        +List~Stop~ Stops
        +List~Bus~ Buses
    }

    class Stop {
        +string StopId
        +string Name
        +decimal Latitude
        +decimal Longitude
        +int SequenceOrder
        +string RouteId
        +Route Route
    }

    class Bus {
        +string BusId
        +string RegistrationNumber
        +int Capacity
        +string Model
        +bool IsActive
        +string CurrentRouteId
        +Route CurrentRoute
        +Driver AssignedDriver
        +List~OccupancyLog~ OccupancyLogs
        +List~GpsLocation~ GpsLocations
    }

    class Driver {
        +int Id
        +string DriverNumber
        +string FullName
        +string NicNumber
        +string LicenseNumber
        +string ContactNumber
        +string PasswordHash
        +bool MustChangePassword
        +bool IsActive
        +string AssignedBusId
        +Bus AssignedBus
        +List~DriverAttendance~ Attendances
    }

    class Passenger {
        +int Id
        +string FullName
        +string Email
        +string PhoneNumber
        +decimal WalletBalance
        +string PasswordHash
        +bool IsActive
        +DateTime CreatedAtUtc
        +List~Ticket~ Tickets
        +List~WalletTransaction~ Transactions
        +List~PassengerFavorite~ Favorites
    }

    class Schedule {
        +int ScheduleId
        +string RouteId
        +string BusId
        +int DriverId
        +string DepartureTime
        +string EstimatedArrivalTime
        +string Direction
        +string Status
        +string CurrentStopId
        +string NextStopId
        +int DelayMinutes
        +Route Route
        +Bus Bus
        +Driver Driver
    }

    class Ticket {
        +int TicketId
        +string TicketNumber
        +int PassengerId
        +int ScheduleId
        +string OriginStopId
        +string DestinationStopId
        +decimal FareAmount
        +string Status
        +string QrCodeData
        +DateTime PurchaseDateUtc
        +DateTime ValidatedAtUtc
        +Passenger Passenger
        +Schedule Schedule
    }

    class WalletTransaction {
        +int TransactionId
        +int PassengerId
        +decimal Amount
        +string Type
        +decimal BalanceAfter
        +string Description
        +DateTime CreatedAtUtc
        +Passenger Passenger
    }

    class OccupancyLog {
        +long LogId
        +string BusId
        +int InCount
        +int OutCount
        +int CurrentOccupancy
        +decimal OccupancyRate
        +string CrowdLevel
        +DateTime RecordedAtUtc
        +Bus Bus
    }

    class GpsLocation {
        +long LocationId
        +string BusId
        +decimal Latitude
        +decimal Longitude
        +decimal SpeedKmh
        +DateTime RecordedAtUtc
        +Bus Bus
    }

    class TransitIncident {
        +int IncidentId
        +string IncidentNumber
        +string BusId
        +int DriverId
        +string RouteId
        +string Severity
        +string Category
        +string Title
        +decimal Latitude
        +decimal Longitude
        +string Status
        +DateTime CreatedAtUtc
    }

    class DriverAttendance {
        +int AttendanceId
        +int DriverId
        +DateTime Date
        +DateTime CheckInTimeUtc
        +DateTime CheckOutTimeUtc
        +string Status
        +Driver Driver
    }

    Route "1" *-- "*" Stop : contains (Cascade)
    Route "1" o-- "*" Bus : operates on (Set Null)
    Bus "1" o-- "0..1" Driver : assigned to (Set Null)
    Bus "1" *-- "*" OccupancyLog : logs (Cascade)
    Bus "1" *-- "*" GpsLocation : tracks (Cascade)
    Passenger "1" *-- "*" Ticket : purchases (Cascade)
    Passenger "1" *-- "*" WalletTransaction : audits (Cascade)
    Driver "1" *-- "*" DriverAttendance : logs (Cascade)
    Schedule "*" --> "1" Route : follows
    Schedule "*" --> "1" Bus : utilizes
    Ticket "*" --> "1" Schedule : references
```

---

### 2.2 Relational Entity-Relationship Diagram (SQL Server Schema & Foreign Keys)
Visualizes database constraints and cascading delete rules configured in `SmartBus.Infrastructure/Data/SmartBusDbContext.cs` and `database/scripts/init_db.sql`.

```mermaid
erDiagram
    Admins {
        int Id PK
        nvarchar Username UK
        nvarchar Email UK
        nvarchar PasswordHash
        nvarchar Role
        bit IsActive
    }

    Routes {
        nvarchar RouteId PK
        nvarchar RouteNumber
        nvarchar Origin
        nvarchar Destination
        decimal TotalDistanceKm
        int EstimatedDurationMin
    }

    Stops {
        nvarchar StopId PK
        nvarchar RouteId FK
        nvarchar Name
        decimal Latitude
        decimal Longitude
        int SequenceOrder
    }

    Buses {
        nvarchar BusId PK
        nvarchar CurrentRouteId FK
        nvarchar RegistrationNumber UK
        int Capacity
        bit IsActive
    }

    Drivers {
        int Id PK
        nvarchar AssignedBusId FK
        nvarchar DriverNumber UK
        nvarchar FullName
        nvarchar NicNumber UK
        nvarchar LicenseNumber UK
        bit MustChangePassword
    }

    Passengers {
        int Id PK
        nvarchar FullName
        nvarchar Email UK
        nvarchar PhoneNumber UK
        decimal WalletBalance
        nvarchar PasswordHash
    }

    Schedules {
        int ScheduleId PK
        nvarchar RouteId FK
        nvarchar BusId FK
        int DriverId FK
        nvarchar DepartureTime
        nvarchar EstimatedArrivalTime
        nvarchar Status
    }

    Tickets {
        int TicketId PK
        int PassengerId FK
        int ScheduleId FK
        nvarchar TicketNumber UK
        decimal FareAmount
        nvarchar Status
        nvarchar QrCodeData
    }

    WalletTransactions {
        int TransactionId PK
        int PassengerId FK
        decimal Amount
        nvarchar Type
        decimal BalanceAfter
    }

    OccupancyLogs {
        bigint LogId PK
        nvarchar BusId FK
        int InCount
        int OutCount
        int CurrentOccupancy
        decimal OccupancyRate
        nvarchar CrowdLevel
    }

    GpsLocations {
        bigint LocationId PK
        nvarchar BusId FK
        decimal Latitude
        decimal Longitude
        decimal SpeedKmh
    }

    TransitIncidents {
        int IncidentId PK
        nvarchar BusId FK
        int DriverId FK
        nvarchar Severity
        nvarchar Category
        nvarchar Status
    }

    DriverAttendances {
        int AttendanceId PK
        int DriverId FK
        datetime2 CheckInTimeUtc
        datetime2 CheckOutTimeUtc
        nvarchar Status
    }

    Routes ||--|{ Stops : "FK_Stops_Routes [CASCADE]"
    Routes ||--o{ Buses : "FK_Buses_Routes [SET NULL]"
    Buses ||--o{ Drivers : "FK_Drivers_Buses [SET NULL]"
    Buses ||--|{ OccupancyLogs : "FK_OccupancyLogs_Buses [CASCADE]"
    Buses ||--|{ GpsLocations : "FK_GpsLocations_Buses [CASCADE]"
    Routes ||--|{ Schedules : "FK_Schedules_Routes"
    Buses ||--|{ Schedules : "FK_Schedules_Buses"
    Drivers ||--|{ Schedules : "FK_Schedules_Drivers"
    Passengers ||--|{ Tickets : "FK_Tickets_Passengers [CASCADE]"
    Passengers ||--|{ WalletTransactions : "FK_WalletTransactions_Passengers [CASCADE]"
    Drivers ||--|{ DriverAttendances : "FK_DriverAttendances_Drivers [CASCADE]"
    Schedules ||--|{ Tickets : "FK_Tickets_Schedules"
```

---

## 3. Dynamic Workflows & Interaction Diagrams (Debugging Guides)

### 3.1 UML Sequence: Edge Vision Telemetry & Occupancy Ingestion
Use this sequence diagram to trace image frame processing, loitering displacement filters, hysteresis classification, API ingestion, and live Leaflet UI updates.

```mermaid
sequenceDiagram
    autonumber
    participant Cam as Android IP Webcam (Node 1)
    participant Edge as Python Edge Daemon (Node 2)
    participant API as ASP.NET Core API (/api/buses/*)
    participant DB as SQL Server (SmartBusDb)
    participant UI as React Admin/Passenger Map

    Note over Cam,Edge: Periodic 30 FPS Stream & Sensor Polling
    Cam->>Edge: Stream video frame (MJPEG / RTSP)
    Cam->>Edge: Poll /sensors.json (GPS Lat, Long, Speed, Battery)
    
    Edge->>Edge: detector.py: Run YOLOv8 Nano (Class 0 'person', conf=0.45)
    Edge->>Edge: tracker.py: ByteTrack associates bounding boxes via IoU
    
    Note over Edge: Virtual Doorway Line Crossing (counter.py)
    Edge->>Edge: Centroid crosses doorway threshold (line_y = 0.5)
    Edge->>Edge: Verify vertical displacement >= 15.0 px (Stationary Loitering Filter)
    Edge->>Edge: Increment in_count or out_count (Deduplicate Track ID)
    Edge->>Edge: Compute Net Occupancy & Apply 3% Hysteresis ("Low", "Moderate", "Crowded")
    
    Note over Edge,API: HTTP Telemetry Dispatch (backend_client.py)
    Edge->>API: POST /api/buses/BUS-750-01/occupancy<br/>{"inDelta": 12, "outDelta": 2}
    API->>API: BusTelemetryEndpoints: Math.Max(0, current + in - out) [Clamping]
    API->>DB: INSERT INTO OccupancyLogs (InCount, OutCount, CurrentOccupancy, CrowdLevel)
    API->>DB: UPDATE Buses SET CurrentOccupancy = 10
    DB-->>API: Transaction Committed
    API-->>Edge: 200 OK {"busId":"BUS-750-01","currentOccupancy":10,"crowdLevel":"Low"}

    Edge->>API: POST /api/buses/BUS-750-01/location<br/>{"latitude": 6.9344, "longitude": 79.8540, "speedKmh": 32.5}
    API->>DB: INSERT INTO GpsLocations (Latitude, Longitude, SpeedKmh)
    DB-->>API: Transaction Committed
    API-->>Edge: 200 OK {"status":"Recorded"}

    Note over API,UI: Real-Time UI Polling & Map Rendering
    UI->>API: GET /api/admin/tracking/live
    API->>DB: Query active buses, latest GpsLocation, and latest OccupancyLog
    DB-->>API: Return bus records
    API-->>UI: 200 OK [LiveBusTelemetryDto]
    UI->>UI: Update Leaflet marker position & render Crowd Level badge
```

---

### 3.2 UML Sequence: Digital QR Ticketing & Contactless Boarding Validation
Use this sequence diagram to debug wallet balance deductions, HMAC cryptographic token generation, and driver contactless QR scanning at bus doorways.

```mermaid
sequenceDiagram
    autonumber
    actor Pax as Passenger (Commuter)
    participant App as React Passenger UI
    participant API as ASP.NET Core API
    participant DB as SQL Server (SmartBusDb)
    actor Driver as Transit Driver
    participant Cockpit as Driver Validator UI

    Pax->>App: Open Passenger Portal $\rightarrow$ Select Route 750 (Fare: 120 LKR)
    Pax->>App: Click "Purchase Ticket"
    App->>API: POST /api/passenger/tickets/purchase<br/>Headers: Authorization: Bearer <Pax_JWT><br/>Payload: {"scheduleId": 10, "originStopId": "STOP-01", "destinationStopId": "STOP-03"}

    API->>API: Extract PassengerId from JWT ClaimTypes.NameIdentifier
    API->>DB: Query Passenger WHERE Id = PassengerId
    DB-->>API: Return Passenger (WalletBalance: 500.00 LKR)

    alt Insufficient Wallet Balance (WalletBalance < FareAmount)
        API-->>App: 400 Bad Request {"message": "Insufficient wallet balance. Please top up."}
        App->>Pax: Display top-up prompt banner
    else Sufficient Wallet Balance
        API->>DB: BEGIN TRANSACTION
        API->>DB: UPDATE Passengers SET WalletBalance = WalletBalance - 120.00 (New: 380.00)
        API->>DB: INSERT INTO WalletTransactions (Amount: -120.00, Type: "Debit", BalanceAfter: 380.00)
        
        Note over API: TicketSecurityHelper: Compute HMAC-SHA256 Token
        API->>API: Hash = HMAC-SHA256(TicketNumber + PassengerId + ScheduleId, SystemKey)
        API->>API: Generate QrCodeData = Base64(TicketData + Hash)
        
        API->>DB: INSERT INTO Tickets (TicketNumber, Status: "Active", QrCodeData, FareAmount: 120.00)
        API->>DB: COMMIT TRANSACTION
        DB-->>API: Transaction Committed
        API-->>App: 200 OK [TicketDto with QrCodeData]
        App->>App: QrCodeView.jsx: Render high-contrast SVG QR boarding token
    end

    Note over Pax,Cockpit: Physical Boarding at Vehicle Doorway
    Pax->>Cockpit: Present phone screen with SVG QR code to driver/scanner
    Driver->>Cockpit: Scan QR code via camera/barcode scanner
    Cockpit->>API: POST /api/driver/validator/scan<br/>Headers: Authorization: Bearer <Driver_JWT><br/>Payload: {"qrToken": "<scanned_token_string>"}

    API->>API: TicketSecurityHelper: Decouple token & verify HMAC signature
    alt Signature Verification Failed (Tampered Token)
        API-->>Cockpit: 400 Bad Request {"message": "Invalid QR ticket signature. Fraudulent token."}
        Cockpit->>Driver: Display Red "REJECTED - INVALID TICKET" Alert
    else Valid Cryptographic Signature
        API->>DB: Query Ticket WHERE TicketNumber = extracted_number
        DB-->>API: Return Ticket entity
        
        alt Ticket Status != "Active" (Already Used or Expired)
            API-->>Cockpit: 400 Bad Request {"message": "Ticket has already been used on 2026-11-03 at 08:14 UTC."}
            Cockpit->>Driver: Display Orange "ALREADY USED" Alert
        else Ticket Status == "Active"
            API->>DB: UPDATE Tickets SET Status = "Used", ValidatedAtUtc = UtcNow, ValidatedByDriverId = DriverId
            DB-->>API: Changes Saved
            API-->>Cockpit: 200 OK {"status": "Approved", "passengerName": "Nuwan Silva", "route": "750"}
            Cockpit->>Driver: Display Green "BOARDING APPROVED" Banner with Audio Beep
        end
    end
```

---

## 5. Arrival Time Estimation

### 5.1 Runtime ETA Formula
Used by the passenger endpoints. Implemented in `PassengerTransitHelpers.CalculateDynamicEta`.

```mermaid
flowchart TD
    A["Bus stop sequence vs. target stop sequence"] -->|Bus is past the target| B["Departed (no ETA)"]
    A -->|Same stop| C["0 min, AtStation"]
    A -->|Bus is before the target| D["schedule = round(stopsRemaining / totalStops x max(routeDuration, totalStops x 3))"]
    D --> E{"Speed > 10 km/h and distance > 0?"}
    E -->|No| G["eta = schedule"]
    E -->|Yes| F["live = round(distance / speed x 60) + stopsRemaining\neta = round(0.6 x live + 0.4 x schedule)"]
    F --> H["eta = max(1, eta)\nArrivingSoon if eta <= 3, else EnRoute"]
    G --> H
```

Distance is the straight-line (Haversine) distance from the bus's latest GPS position to the target stop.

### 5.2 Offline ETA Model Experiment
Separate from the running system: no API endpoint loads the model.

```mermaid
flowchart LR
    CSV["Kandy route 654 CSVs\n(data/raw/kandy, not committed)"] --> CONV["convert_kandy.py\nclean and build segments"]
    CONV --> SEG["eta_segments_kandy.csv"]
    SEG --> TRAIN["train_kandy.py\ndate split 70/15/15\nmodel selection on validation MAE"]
    TRAIN --> RES["eta_results_kandy.csv"]
    TRAIN --> MODEL["models/eta_model_kandy.joblib"]
```

A second pipeline (`export_segments.py` and `train.py`) does the same from the fleet simulator's database records; it has only been checked on a short run. See `ai-engine/README.md`.

---

## 🛠️ How to Use These Diagrams for Debugging & Development

| Scenario / Problem | Recommended Diagram | Debugging Procedure |
| :--- | :--- | :--- |
| **API returns 400 Bad Request on purchase** | **Diagram 3.2** | Trace Step 4 $\rightarrow$ verify if `Passenger.WalletBalance >= FareAmount` and ensure the EF Core transaction committed. |
| **QR code rejected by driver scanner** | **Diagram 3.2** | Trace Step 16 $\rightarrow$ check if `TicketSecurityHelper` signature salt matches between ticket generation and validator endpoints. |
| **Bus marker missing or stale on map** | **Diagram 3.1** | Trace Step 9 $\rightarrow$ check if `ip_webcam.py` is receiving sensor JSON and verify that `POST /api/buses/{id}/location` returns 200 OK. |
| **Crowd count badge flickers rapidly** | **Diagram 3.1** | Trace Step 7 $\rightarrow$ check `counter.py` hysteresis logic; verify the 3.0% classification buffer is active. |
| **Database cascade delete fails** | **Diagram 2.2** | Check the foreign key relationships; verify whether the relation is `ON DELETE CASCADE` (e.g. Stops) or `ON DELETE SET NULL` (e.g. Buses). |
| **Adding a new feature** | **Diagram 1.2** | Locate your target capability, identify the owning controller and service, and ensure the UI connects through the established JWT authorization scheme. |
