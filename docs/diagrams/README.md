# SmartBus SL — Master System Architecture & UML Documentation

| Document Attribute | Specification Detail |
| :--- | :--- |
| **Architecture Framework** | ISO/IEC/IEEE 42010:2011 (Systems and Software Engineering — Architecture Description) |
| **Modeling Standard** | OMG Unified Modeling Language (UML) 2.5.1 Specification |
| **Platform Target** | SmartBus SL: Intelligent Transit Fleet Telemetry & Passenger Information System |
| **Target Audience** | Software Engineers, QA Engineers, DevOps, System Auditors, Academic Thesis Examiners |
| **Codebase Verification** | Verified against ASP.NET Core 10, React 18, SQL Server 2022 (14 tables), and Python 3.12 Edge AI |

---

## 1. Architectural Viewpoint Taxonomy

The SmartBus SL architectural documentation is organized according to the **ISO/IEC/IEEE 42010** viewpoint model, segregating concerns into four distinct, cohesive viewpoints:

```
docs/diagrams/
 ├── 1-structural/       [Structural & Physical Viewpoint - System Topology & Packaging]
 ├── 2-database/         [Persistence & Domain Viewpoint - Relational Modeling & Schema]
 ├── 3-behavioral/       [Dynamic Interaction Viewpoint - Sequence & State Machines for Debugging]
 └── 4-requirements/     [Functional Viewpoint - Use Cases & Algorithmic Activity Workflows]
```

---

## 2. Complete Diagram Index & Traceability Matrix

| ID | Diagram Title | Standard / UML Type | Architectural Layer | Primary File Link | Phase |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **1.1** | High-Level System Architecture | IEEE 42010 Macro View (`flowchart TD`) | 4-Tier Distributed System | [1.1-high-level-system-architecture.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.1-high-level-system-architecture.md) | Living (Phase 1) |
| **1.2** | Component & Capability Map | UML Component (`flowchart TB`) | Frontend, API, AI, Persistence | [1.2-component-and-capability-map.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.2-component-and-capability-map.md) | Living (Phase 1) |
| **1.3** | UML Package Architecture | UML 2.5 Package (`flowchart TB`) | C# Clean Architecture / Modules | [1.3-uml-package-diagram.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.3-uml-package-diagram.md) | Thesis (Phase 2) |
| **1.4** | UML Physical Deployment Topology | UML 2.5 Deployment (`flowchart TD`) | Hardware, LAN, Ports, Clouds | [1.4-uml-deployment-diagram.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/1-structural/1.4-uml-deployment-diagram.md) | Thesis (Phase 2) |
| **2.1** | UML Domain Class Model | UML 2.5 Class (`classDiagram`) | Application Domain (14 Entities) | [2.1-uml-domain-class-diagram.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/2-database/2.1-uml-domain-class-diagram.md) | Living (Phase 1) |
| **2.2** | Relational Database Schema (ERD) | Crow's Foot ERD (`erDiagram`) | Microsoft SQL Server 2022 | [2.2-entity-relationship-diagram.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/2-database/2.2-entity-relationship-diagram.md) | Living (Phase 1) |
| **3.1** | Edge Telemetry Ingestion Sequence | UML 2.5 Sequence (`sequenceDiagram`) | IP Webcam -> YOLOv8 -> API -> DB | [3.1-sequence-edge-telemetry-ingestion.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.1-sequence-edge-telemetry-ingestion.md) | Living (Phase 1) |
| **3.2** | QR Ticketing & Validation Sequence | UML 2.5 Sequence (`sequenceDiagram`) | Commuter Portal -> HMAC -> Scanner | [3.2-sequence-qr-ticketing-and-validation.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.2-sequence-qr-ticketing-and-validation.md) | Living (Phase 1) |
| **3.3** | Driver Shift & Trip Execution Sequence| UML 2.5 Sequence (`sequenceDiagram`) | Attendance, Waypoints, GPS, Trip | [3.3-sequence-driver-shift-and-trip.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.3-sequence-driver-shift-and-trip.md) | Thesis (Phase 2) |
| **3.4** | Emergency SOS Dispatch Sequence | UML 2.5 Sequence (`sequenceDiagram`) | Panic Button -> Incident Triage | [3.4-sequence-emergency-sos-dispatch.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.4-sequence-emergency-sos-dispatch.md) | Thesis (Phase 2) |
| **3.5** | Digital Ticket Lifecycle State Machine | UML 2.5 State (`stateDiagram-v2`) | `Active` -> `Validated` / `Expired` | [3.5-state-machine-ticket-lifecycle.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.5-state-machine-ticket-lifecycle.md) | Living (Phase 1) |
| **3.6** | Trip Schedule Lifecycle State Machine | UML 2.5 State (`stateDiagram-v2`) | `Scheduled` -> `Active` -> `Completed`| [3.6-state-machine-schedule-lifecycle.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.6-state-machine-schedule-lifecycle.md) | Living (Phase 1) |
| **3.7** | Crowd Density Hysteresis State Machine| UML 2.5 State (`stateDiagram-v2`) | Schmitt Trigger (`3%` Buffer) | [3.7-state-machine-crowd-hysteresis.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/3-behavioral/3.7-state-machine-crowd-hysteresis.md) | Living (Phase 1) |
| **4.1** | UML System Use Case Model | UML 2.5 Use Case (`flowchart LR`) | Actor Boundaries (`<<include>>`/`<<extend>>`)| [4.1-uml-system-use-case-diagram.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/4-requirements/4.1-uml-system-use-case-diagram.md) | Thesis (Phase 2) |
| **4.2** | Line-Crossing Algorithm Activity Flow | UML 2.5 Activity (`flowchart TD`) | Centroid Filtering & Boundary Clamp | [4.2-activity-line-crossing-algorithm.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/4-requirements/4.2-activity-line-crossing-algorithm.md) | Living (Phase 1) |
| **4.3** | Commuter Ticket Checkout Activity Flow | UML 2.5 Activity (`flowchart TD`) | Route Selection -> Wallet Debit -> QR| [4.3-activity-commuter-ticket-checkout.md](file:///home/nisshan/Desktop/abi-esoft-projects/smartbus-sl/docs/diagrams/4-requirements/4.3-activity-commuter-ticket-checkout.md) | Living (Phase 1) |

---

## 3. How to View and Render Diagrams

All diagrams are authored in pure **Mermaid syntax** embedded within GitHub Flavored Markdown (`.md`) files. They can be viewed and rendered seamlessly across environments:

1. **GitHub Repository Web UI**: GitHub natively parses and renders all `mermaid` code blocks into interactive SVG diagrams.
2. **VS Code & Antigravity IDE**: Use built-in Markdown Preview or install the *Markdown Preview Mermaid Support* extension.
3. **Mermaid Live Editor**: Copy the fenced code block into [mermaid.live](https://mermaid.live) for instant interactive editing or SVG/PNG export.
4. **Documentation Generators**: Compatible with MkDocs (`mkdocs-material` + `pymdownx.superfences`), DocFX, and Docusaurus.

---

## 4. Architectural Ground Truth & Synchronization Rules

When making future changes to the SmartBus SL codebase, keep these diagrams synchronized:
- If a database table or column is altered in `backend/SmartBus.Domain/Entities/`, update **Diagram 2.1 (Domain Class)** and **Diagram 2.2 (ERD)**.
- If an API route or DTO signature changes in `backend/SmartBus.API/Endpoints/`, update the corresponding sequence diagram (**3.1**, **3.2**, **3.3**, or **3.4**).
- If computer vision thresholds (line position, displacement filter, hysteresis percentage) change in `ai-engine/crowd-analysis/counter.py`, update **Diagram 3.7 (Hysteresis)** and **Diagram 4.2 (Line-Crossing Activity)**.

