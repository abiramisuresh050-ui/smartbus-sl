# SmartBus SL - Research & Technical Documentation

Central research, architectural design, and academic validation repository for the SmartBus SL intelligent transit platform.

---

## 📁 Documentation Contents

```text
docs/
├── testing/                 # Formal academic testing documentation & test matrices
│   └── SmartBus_SL_Software_Testing_Documentation.docx  # University Final-Year Thesis Testing Chapter
│
├── architecture/            # Architectural design specifications
│   └── system-architecture.md  # High-level component interactions, data flows, and edge pipeline
│
├── diagrams/                # ISO/IEC/IEEE 42010 & UML 2.5 Diagram Suite (16 modular specs)
│   ├── README.md            # Master Diagram Index & Viewpoint Taxonomy
│   ├── 1-structural/        # System Architecture, Component Map, Package & Deployment
│   ├── 2-database/          # Domain Class Diagram & Relational Entity-Relationship Diagram (ERD)
│   ├── 3-behavioral/        # Interaction Sequences & State Machines (Ticketing, Trip, SOS, Hysteresis)
│   └── 4-requirements/      # System Use Cases & Algorithmic Activity Diagrams
│
├── research/                # Academic background, transit telemetry literature, and benchmarks
└── screenshots/             # UI portal captures, live map views, and edge vision detections
```

---

## 📄 Academic Software Testing Documentation

The primary validation document prepared for university evaluation is located in `docs/testing/`:

- **Document Title**: *SmartBus SL: Software Testing and System Validation Documentation*
- **File**: [`SmartBus_SL_Software_Testing_Documentation.docx`](testing/SmartBus_SL_Software_Testing_Documentation.docx) (also accessible at root: [`SmartBus_SL_Software_Testing_Documentation.docx`](../SmartBus_SL_Software_Testing_Documentation.docx))
- **Format**: Formal Academic Thesis Chapter (Times New Roman, 12pt, black-only, 1-inch margins, dynamic page numbering)
- **Scope**: Comprehensive functional test cases, API testing matrix, relational database constraint verification, pre-trained YOLOv8 line-crossing evaluation, and summary of all **275 passing automated tests**.

---

## 📐 System Architecture & UML Diagram Suite

The complete architectural specification compliant with **ISO/IEC/IEEE 42010:2011** and **OMG UML 2.5.1** is documented in [`docs/diagrams/`](diagrams/README.md):

- **Master Index**: [`docs/diagrams/README.md`](diagrams/README.md)
- **1. Structural & Deployment**:
  - [1.1 High-Level System Architecture](diagrams/1-structural/1.1-high-level-system-architecture.md)
  - [1.2 Component & Capability Architecture Map](diagrams/1-structural/1.2-component-and-capability-map.md)
  - [1.3 UML Package Diagram](diagrams/1-structural/1.3-uml-package-diagram.md)
  - [1.4 UML Physical Deployment Topology](diagrams/1-structural/1.4-uml-deployment-diagram.md)
- **2. Database & Data Modeling**:
  - [2.1 UML Domain Class Diagram](diagrams/2-database/2.1-uml-domain-class-diagram.md)
  - [2.2 Entity-Relationship Diagram (ERD)](diagrams/2-database/2.2-entity-relationship-diagram.md)
- **3. Behavioral Workflows & Interactions (For Debugging & Thesis)**:
  - [3.1 Sequence: Edge Vision Telemetry Ingestion](diagrams/3-behavioral/3.1-sequence-edge-telemetry-ingestion.md)
  - [3.2 Sequence: Digital QR Ticketing & Contactless Validation](diagrams/3-behavioral/3.2-sequence-qr-ticketing-and-validation.md)
  - [3.3 Sequence: Driver Shift Attendance & Trip Schedule Execution](diagrams/3-behavioral/3.3-sequence-driver-shift-and-trip.md)
  - [3.4 Sequence: Emergency SOS Dispatch & Resolution](diagrams/3-behavioral/3.4-sequence-emergency-sos-dispatch.md)
  - [3.5 State Machine: Digital Ticket Lifecycle](diagrams/3-behavioral/3.5-state-machine-ticket-lifecycle.md)
  - [3.6 State Machine: Trip Schedule Lifecycle](diagrams/3-behavioral/3.6-state-machine-schedule-lifecycle.md)
  - [3.7 State Machine: Crowd Density Hysteresis State Flow](diagrams/3-behavioral/3.7-state-machine-crowd-hysteresis.md)
- **4. Requirements & User Interaction**:
  - [4.1 UML System Use Case Model](diagrams/4-requirements/4.1-uml-system-use-case-diagram.md)
  - [4.2 Activity: Doorway Line-Crossing Decision Flow](diagrams/4-requirements/4.2-activity-line-crossing-algorithm.md)
  - [4.3 Activity: Commuter Ticket Booking & Checkout Flow](diagrams/4-requirements/4.3-activity-commuter-ticket-checkout.md)
