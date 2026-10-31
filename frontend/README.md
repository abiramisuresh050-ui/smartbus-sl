# SmartBus SL - Frontend Application

The user-facing web dashboard for the SmartBus SL intelligent public transport management system. Built with **React**, **Vite**, and **Tailwind CSS**.

## Features

- **Passenger Live Tracking**: Real-time map view of active buses, route paths, live occupancy rates, and predicted ETAs.
- **Admin & Fleet Dashboard**: Comprehensive overview of bus fleets, driver assignments, route analytics, and crowd level heatmaps.
- **Driver Portal**: Route updates, vehicle status reports, and stop-by-stop passenger occupancy insights.

## Project Structure

```text
frontend/
├── src/
│   ├── components/       # Reusable UI components (Navbar, BusCard, OccupancyBadge, MapView)
│   ├── pages/            # View pages (Dashboard, LiveTracking, RouteDetails, Admin)
│   ├── layouts/          # Layout wrappers (MainLayout, DashboardLayout)
│   ├── services/         # API integration services (busApi, occupancyApi, authApi)
│   ├── hooks/            # Custom React hooks (useBusLocation, useOccupancy)
│   ├── contexts/         # React Context providers (AuthContext, FleetContext)
│   ├── types/            # TypeScript / JSDoc model definitions
│   └── utils/            # Helper functions (date formatters, geo calculations)
├── public/               # Static assets (favicons, logos, marker icons)
├── package.json
└── README.md
```

## Getting Started

### Prerequisites

- Node.js (v18 or newer)
- npm or yarn

### Installation

```bash
cd frontend
npm install
```

### Development

Run the local development server:

```bash
npm run dev
```

### Build

Compile production-ready static assets:

```bash
npm run build
```

