# SmartBus SL — Master System Architecture & UML Documentation

| Document Attribute | Specification Detail |
| :--- | :--- |
| **Architecture Framework** | ISO/IEC/IEEE 42010:2011 (Systems and Software Engineering — Architecture Description) |
| **Modeling Standards** | OMG Unified Modeling Language (UML) 2.5.1 & PlantUML Specification |
| **Rendering Support** | Dual Implementation: **Interactive Mermaid** (Web/GitHub) & **PlantUML** (A4 Portrait Print / Thesis) |
| **Platform Target** | SmartBus SL: Intelligent Transit Fleet Telemetry & Passenger Information System |
| **Target Audience** | Software Engineers, QA Engineers, DevOps, System Auditors, Academic Thesis Examiners |
| **Codebase Verification** | Verified against ASP.NET Core 10, React 18, SQL Server 2022 (14 tables), and Python 3.12 Edge AI |

---

## 1. Architectural Viewpoint Taxonomy

The SmartBus SL architectural documentation is organized according to the **ISO/IEC/IEEE 42010** viewpoint model, segregating concerns into four distinct viewpoints:

```
docs/diagram-codes/
 ├── 1-structural/       [Structural & Physical Viewpoint - System Topology & Packaging]
 ├── 2-database/         [Persistence & Domain Viewpoint - Relational Modeling & Schema]
 ├── 3-behavioral/       [Dynamic Interaction Viewpoint - Sequence & State Machines for Debugging]
 ├── 4-requirements/     [Functional Viewpoint - Use Cases & Algorithmic Activity Workflows]
 ├── 5-data-flow/        [Data Flow Architecture & Operational Flowcharts - DFDs & Processes]
 └── 6-wireframes/       [User Interface Layout Blueprints & Production Interaction Wireframes]
```

---

## 2. Complete Diagram Index & Traceability Matrix

| ID | Diagram Title | Standard / UML Type | Architectural Layer | Markdown Specification | PlantUML Source (.puml) | Phase |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **1.1** | High-Level System Architecture | IEEE 42010 Macro View | 4-Tier Distributed System | [1.1-high-level-system-architecture.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.1-high-level-system-architecture.md) | [`1.1-high-level-system-architecture.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.1-high-level-system-architecture.puml) | Living (Phase 1) |
| **1.2** | Component & Capability Map | UML Component | Frontend, API, AI, Persistence | [1.2-component-and-capability-map.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.2-component-and-capability-map.md) | [`1.2-component-and-capability-map.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.2-component-and-capability-map.puml) | Living (Phase 1) |
| **1.3** | UML Package Architecture | UML 2.5 Package | C# Clean Architecture / Modules | [1.3-uml-package-diagram.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.3-uml-package-diagram.md) | [`1.3-uml-package-diagram.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.3-uml-package-diagram.puml) | Thesis (Phase 2) |
| **1.4** | UML Physical Deployment Topology | UML 2.5 Deployment | Hardware, LAN, Ports, Clouds | [1.4-uml-deployment-diagram.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.4-uml-deployment-diagram.md) | [`1.4-uml-deployment-diagram.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.4-uml-deployment-diagram.puml) | Thesis (Phase 2) |
| **2.1** | UML Domain Class Model | UML 2.5 Class | Application Domain (14 Entities) | [2.1-uml-domain-class-diagram.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/2-database/2.1-uml-domain-class-diagram.md) | [`2.1-uml-domain-class-diagram.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/2-database/2.1-uml-domain-class-diagram.puml) | Living (Phase 1) |
| **2.2** | Relational Database Schema (ERD) | Crow's Foot ERD | Microsoft SQL Server 2022 | [2.2-entity-relationship-diagram.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/2-database/2.2-entity-relationship-diagram.md) | [`2.2-entity-relationship-diagram.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/2-database/2.2-entity-relationship-diagram.puml) | Living (Phase 1) |
| **3.1** | Edge Telemetry Ingestion Sequence | UML 2.5 Sequence | IP Webcam -> YOLOv8 -> API -> DB | [3.1-sequence-edge-telemetry-ingestion.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.1-sequence-edge-telemetry-ingestion.md) | [`3.1-sequence-edge-telemetry-ingestion.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.1-sequence-edge-telemetry-ingestion.puml) | Living (Phase 1) |
| **3.2** | QR Ticketing & Validation Sequence | UML 2.5 Sequence | Commuter Portal -> HMAC -> Scanner | [3.2-sequence-qr-ticketing-and-validation.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.2-sequence-qr-ticketing-and-validation.md) | [`3.2-sequence-qr-ticketing-and-validation.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.2-sequence-qr-ticketing-and-validation.puml) | Living (Phase 1) |
| **3.3** | Driver Shift & Trip Execution Sequence| UML 2.5 Sequence | Attendance, Waypoints, GPS, Trip | [3.3-sequence-driver-shift-and-trip.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.3-sequence-driver-shift-and-trip.md) | [`3.3-sequence-driver-shift-and-trip.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.3-sequence-driver-shift-and-trip.puml) | Thesis (Phase 2) |
| **3.4** | Emergency SOS Dispatch Sequence | UML 2.5 Sequence | Panic Button -> Incident Triage | [3.4-sequence-emergency-sos-dispatch.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.4-sequence-emergency-sos-dispatch.md) | [`3.4-sequence-emergency-sos-dispatch.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.4-sequence-emergency-sos-dispatch.puml) | Thesis (Phase 2) |
| **3.5** | Digital Ticket Lifecycle State Machine | UML 2.5 State | `Active` -> `Validated` / `Expired` | [3.5-state-machine-ticket-lifecycle.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.5-state-machine-ticket-lifecycle.md) | [`3.5-state-machine-ticket-lifecycle.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.5-state-machine-ticket-lifecycle.puml) | Living (Phase 1) |
| **3.6** | Trip Schedule Lifecycle State Machine | UML 2.5 State | `Scheduled` -> `Active` -> `Completed`| [3.6-state-machine-schedule-lifecycle.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.6-state-machine-schedule-lifecycle.md) | [`3.6-state-machine-schedule-lifecycle.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.6-state-machine-schedule-lifecycle.puml) | Living (Phase 1) |
| **3.7** | Crowd Density Hysteresis State Machine| UML 2.5 State | Schmitt Trigger (`3%` Buffer) | [3.7-state-machine-crowd-hysteresis.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.7-state-machine-crowd-hysteresis.md) | [`3.7-state-machine-crowd-hysteresis.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.7-state-machine-crowd-hysteresis.puml) | Living (Phase 1) |
| **4.1** | UML System Use Case Model | UML 2.5 Use Case | Actor Boundaries (`<<include>>`/`<<extend>>`)| [4.1-uml-system-use-case-diagram.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/4-requirements/4.1-uml-system-use-case-diagram.md) | [`4.1-uml-system-use-case-diagram.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/4-requirements/4.1-uml-system-use-case-diagram.puml) | Thesis (Phase 2) |
| **4.2** | Line-Crossing Algorithm Activity Flow | UML 2.5 Activity | Centroid Filtering & Boundary Clamp | [4.2-activity-line-crossing-algorithm.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/4-requirements/4.2-activity-line-crossing-algorithm.md) | [`4.2-activity-line-crossing-algorithm.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/4-requirements/4.2-activity-line-crossing-algorithm.puml) | Living (Phase 1) |
| **4.3** | Commuter Ticket Checkout Activity Flow | UML 2.5 Activity | Route Selection -> Wallet Debit -> QR| [4.3-activity-commuter-ticket-checkout.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/4-requirements/4.3-activity-commuter-ticket-checkout.md) | [`4.3-activity-commuter-ticket-checkout.puml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/4-requirements/4.3-activity-commuter-ticket-checkout.puml) | Living (Phase 1) |
| **5.1** | Context Diagram (DFD Level 0) | Data Flow Diagram | System Boundary & External Entities | [5.1-dfd-level-0-context-diagram.drawio.xml](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/5-data-flow/5.1-dfd-level-0-context-diagram.drawio.xml) | [`5.1-dfd-level-0-context-diagram.drawio.xml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/5-data-flow/5.1-dfd-level-0-context-diagram.drawio.xml) | Thesis (Phase 2) |
| **5.2** | System Overview (DFD Level 1) | Data Flow Diagram | 6 Core Processes & 5 SQL Data Stores | [5.2-dfd-level-1-system-overview.drawio.xml](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/5-data-flow/5.2-dfd-level-1-system-overview.drawio.xml) | [`5.2-dfd-level-1-system-overview.drawio.xml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/5-data-flow/5.2-dfd-level-1-system-overview.drawio.xml) | Thesis (Phase 2) |
| **5.3** | Subsystem Decomposition (DFD Level 2) | Data Flow Diagram | Edge AI Pipeline & QR Ticket Engine | [5.3-dfd-level-2-subsystems.drawio.xml](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/5-data-flow/5.3-dfd-level-2-subsystems.drawio.xml) | [`5.3-dfd-level-2-subsystems.drawio.xml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/5-data-flow/5.3-dfd-level-2-subsystems.drawio.xml) | Thesis (Phase 2) |
| **5.4** | Master Operational Transit Flowchart | ISO 5807 Flowchart | Commuter App & Driver Validation Swimlanes | [5.4-flowchart-master-transit-operations.drawio.xml](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagram-codes/5-data-flow/5.4-flowchart-master-transit-operations.drawio.xml) | [`5.4-flowchart-master-transit-operations.drawio.xml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagram-codes/5-data-flow/5.4-flowchart-master-transit-operations.drawio.xml) | Living (Phase 1) |
| **6.1** | Commuter Mobile PWA Wireframes | UI/UX Wireframe Blueprint | Screen 1: Live Transit Map & Route Search; Screen 2: Fare Checkout & QR Ticket Wallet | [6.1-commuter-mobile-pwa-wireframes.svg](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagram-codes/6-wireframes/6.1-commuter-mobile-pwa-wireframes.svg) | [`6.1-commuter-mobile-pwa-wireframes.drawio.xml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagram-codes/6-wireframes/6.1-commuter-mobile-pwa-wireframes.drawio.xml) | Thesis (Phase 2) |
| **6.2** | Driver In-Cabin Tablet Terminal Wireframes | UI/UX Wireframe Blueprint | Screen 3: Real-Time Telemetry & Crowd Occupancy; Screen 4: Optical QR Ticket Scanner | [6.2-driver-tablet-terminal-wireframes.svg](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagram-codes/6-wireframes/6.2-driver-tablet-terminal-wireframes.svg) | [`6.2-driver-tablet-terminal-wireframes.drawio.xml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagram-codes/6-wireframes/6.2-driver-tablet-terminal-wireframes.drawio.xml) | Thesis (Phase 2) |
| **6.3** | Central Fleet Dispatch Console Wireframes | UI/UX Wireframe Blueprint | Screen 5: Fleet GIS Live Map; Screen 6: Crisis Emergency SOS Resolution Console | [6.3-admin-dispatch-console-wireframes.svg](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagram-codes/6-wireframes/6.3-admin-dispatch-console-wireframes.svg) | [`6.3-admin-dispatch-console-wireframes.drawio.xml`](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagram-codes/6-wireframes/6.3-admin-dispatch-console-wireframes.drawio.xml) | Thesis (Phase 2) |

---

## 3. How to Render Diagrams for A4 Portrait Documentation

All diagrams provide both **Mermaid** and **PlantUML** specifications.

### 3.1 PlantUML Rendering (Recommended for A4 Portrait Thesis & Papers)
All `.puml` files are pre-configured with:
- **Natural A4 Portrait Proportions**: Bounded to at most 3 classes/entities per row and 5–6 lifelines across so diagrams fit 1-inch Word/LaTeX margins naturally at 1:1 native pixel resolution (**zero downscaling blur** and **zero IDE over-zooming**).
- `!pragma layout smetana`: Self-contained rendering without requiring external Graphviz `dot` binaries.
- Clean publication typography (`skinparam shadowing false`, crisp borders, non-crossing edge routing).

**Methods to Render PlantUML**:
1. **Online Web Renderers**:
   - [PlantText UML Editor](https://www.planttext.com/) — Paste the `.puml` code and export directly as high-resolution PNG or SVG.
   - [PlantUML Official Web Server](http://www.plantuml.com/plantuml/uml/)
2. **VS Code / Antigravity IDE**:
   - Install the extension `jebbs.plantuml`.
   - Open any `.puml` file and press `Alt+D` to preview live.
   - Right-click and choose **Export Current Diagram** $\rightarrow$ **PNG** or **SVG**.
3. **Batch CLI Export (CI/CD Pipeline)**:
   ```bash
   plantuml -tpng docs/diagrams/*/*.puml
   ```

### 3.2 Mermaid Rendering (Web & GitHub Browsing)
- Renders natively in GitHub, GitLab, and IDE Markdown previews directly from the `.md` files.

### 3.3 Draw.io (.xml) & SVG Rendering (DFDs, Flowcharts & Wireframes)
All files in `docs/diagram-codes/5-data-flow/` and `docs/diagram-codes/6-wireframes/` are standardized Draw.io XML models and high-resolution SVG vector mockups configured for publication and thesis reporting:
- Open [draw.io / diagrams.net](https://app.diagrams.net).
- Go to **File $\rightarrow$ Open from $\rightarrow$ Device...** and choose any `.drawio.xml` file, or select **Arrange $\rightarrow$ Insert $\rightarrow$ Advanced $\rightarrow$ From Text / XML** and paste the XML content.
- Export as high-resolution PDF, PNG, or SVG for thesis and report insertion.
- Direct vector-to-raster compilation is supported via `ffmpeg` (`librsvg` engine):
  ```bash
  ffmpeg -y -i docs/diagram-codes/6-wireframes/6.1-commuter-mobile-pwa-wireframes.svg -update 1 docs/diagrams-img/6.1-commuter-mobile-pwa-wireframes.png
  ```

---

## 4. Architectural Ground Truth & Synchronization Rules

When making future changes to the SmartBus SL codebase, keep these diagrams synchronized:
- If a database table or column is altered in `backend/SmartBus.Domain/Entities/`, update **Diagram 2.1 (Domain Class)** and **Diagram 2.2 (ERD)** (`.md` and `.puml`).
- If an API route or DTO signature changes in `backend/SmartBus.API/Endpoints/`, update the corresponding sequence diagram (**3.1**, **3.2**, **3.3**, or **3.4**).
- If computer vision thresholds (line position, displacement filter, hysteresis percentage) change in `ai-engine/crowd-analysis/counter.py`, update **Diagram 3.7 (Hysteresis)** and **Diagram 4.2 (Line-Crossing Activity)**.
