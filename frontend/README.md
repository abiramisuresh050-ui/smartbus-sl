# SmartBus SL - Frontend Web Application (React + Vite)

The modern, responsive Single-Page Application (SPA) powering the user interfaces of the SmartBus SL platform. Built with **React 18**, **Vite**, **Tailwind CSS**, and **Leaflet**, the client provides role-isolated portals for commuters, drivers, and transit administrators.

---

## 🏛️ Application Architecture & Portals

```text
frontend/
├── src/
│   ├── pages/                   # Single-Page Application route views
│   │   ├── admin/               # 12 Administrator views (Buses, Routes, Schedules, Tracking, etc.)
│   │   ├── driver/              # 4 Driver views (Cockpit, QR Validator, Profile, Login)
│   │   ├── passenger/           # 5 Commuter views (Dashboard, Digital Tickets, Wallet, Register, Login)
│   │   └── PassengerHomePage.jsx# Public landing and corridor discovery portal
│   │
│   ├── components/              # Reusable UI widgets
│   │   ├── QrCodeView.jsx       # High-contrast SVG QR code renderer for digital tickets
│   │   ├── TransitReceiptModal  # Downloadable/printable transaction receipts
│   │   ├── ServiceAlertBanner   # Live public transit disruption warnings
│   │   ├── SimulationControlBar # Admin simulation pause/step/speed runner
│   │   └── *ProtectedRoute.jsx  # Role-based route guards (Admin, Driver, Passenger)
│   │
│   ├── contexts/                # Authentication & session state management
│   │   ├── AuthContext.jsx      # Admin session & JWT token management
│   │   ├── DriverAuthContext    # Driver session & MustChangePassword flag enforcement
│   │   └── PassengerAuthContext # Commuter session & wallet balance listener
│   │
│   ├── services/                # Axios API client modules connecting to backend endpoints
│   ├── layouts/                 # Shell layouts (AdminLayout, DriverLayout, PassengerLayout)
│   ├── types/                   # JSDoc type specifications
│   └── utils/                   # Formatting, currency (LKR), date, and geo utilities
│
├── public/                      # Static branding and marker icons
├── package.json                 # Dependencies and build scripts
└── vite.config.js               # Vite build configuration and proxy rules
```

---

## 👥 Implemented User Portals

### 1. Public Passenger & Commuter Portal (`/passenger`)
- **Station Arrival Boards & Stop Finder**: Search transit corridors, locate stops, and view approaching buses.
- **Digital QR Ticketing**: Contactless ticket purchasing with automated fare calculation based on origin/destination stops.
- **In-App Digital Wallet**: View balance in LKR, top up funds via simulated payment references, and review transaction ledgers.
- **Anti-Tamper Boarding Pass**: High-contrast QR token display with embedded HMAC cryptographic signatures.

### 2. Driver Cockpit & Contactless Validator (`/driver`)
- **Shift Attendance**: Quick check-in/out button logging driver attendance with UTC timestamps.
- **Live Trip Execution**: Active trip dashboard tracking route stop waypoints, delay minutes, and passenger counts.
- **Contactless QR Validator**: Doorway ticket scanner validating passenger QR codes and enforcing single-use policies.
- **Emergency SOS Dispatch**: One-touch SOS button broadcasting critical vehicle alerts with real-time GNSS coordinates.

### 3. Administrator Fleet Control Center (`/admin`)
- **Corridor & Stop Sequencing**: Manage transit routes, assign GPS waypoints, and reorder stops dynamically.
- **Fleet Asset Registry**: Provision buses, set seating capacities, and pair vehicles with active drivers.
- **Timetable Scheduling**: Automated estimated arrival time calculation based on corridor segment durations.
- **Live Fleet Tracking Map**: Interactive Leaflet map displaying active buses, live occupancy badges, and delay breadcrumbs.
- **Crowding Analytics & Heatmaps**: Route-level load curves, peak hourly passenger trends, and driver compliance reports.

---

## ⚙️ Prerequisites & Environment Setup

### 1. Prerequisites
- **Node.js**: v18.0.0 or newer (v20+ recommended).
- **npm**: v9.0.0 or newer (included with Node.js).

### 2. Environment Configuration
Create a `.env` file in the `frontend/` directory (or rely on the default fallback):

```bash
# frontend/.env
VITE_API_URL=http://localhost:5000/api
```

---

## 🚀 Installation & Running the Application

### 1. Install Dependencies
```bash
cd frontend
npm install
```

### 2. Launch Local Development Server
```bash
npm run dev
```

The application will start with Hot Module Replacement (HMR) enabled:
- **Local URL**: `http://localhost:3000`
- **Network URL**: Accessible across your local Wi-Fi network for mobile device testing.

### Testing on a phone
Phone browsers allow GPS and the camera only over HTTPS.

1. Connect the phone and the laptop to the same Wi-Fi.
2. Start the backend as usual (it stays on `http://localhost:5000`).
3. In `frontend/`, run `npm run dev:https`.
4. On the phone, open `https://<laptop-LAN-IP>:3000` (find the IP: Windows `ipconfig`, look for *IPv4 Address*; macOS System Settings > Wi-Fi > Details).
5. Accept the certificate warning ("Advanced" → "Proceed"). The certificate is self-signed, for local testing only.

If the page does not load, allow the port through the firewall (Windows: accept the **Allow access** prompt for Node.js, or add an inbound rule for TCP 3000 in Windows Defender Firewall; macOS: allow incoming connections for Node when asked). Some public or campus Wi-Fi networks block devices from reaching each other; use a phone hotspot instead.

### 3. Test Credentials
- **Admin**: `admin` / `Admin@1234!`
- **Driver**: `DRV-750-01` / `Driver@1234!`
- **Passenger**: Self-registration available via `/passenger/register`

---

## 📦 Building for Production

Compile minified production assets using Vite's Rollup pipeline:

```bash
cd frontend
npm run build
```

### Production Build Verification
The build transforms 1,708 modules into optimized bundles in approximately 3.35 seconds:
- **`dist/index.html`**: ~0.54 kB (gzip: 0.35 kB)
- **`dist/assets/*.css`**: ~77.8 kB (gzip: 16.7 kB)
- **`dist/assets/*.js`**: ~905.6 kB (gzip: 219.5 kB)

Preview the production build locally:
```bash
npm run preview
```
