# 🏥 MediCare – Clinic Management & Appointment System

A full-stack clinic management platform designed to digitize and simplify the entire clinic journey — from patient registration and appointment booking to check-in, medical consultation, prescriptions, and payment.

MediCare connects patients, doctors, receptionists, and managers through a centralized system with dedicated dashboards, role-based permissions, appointment management, medical records, and real-time notifications.

**Live Demo:** [Open MediCare](https://caremediclinic.runasp.net/)

**Repository:** [GitHub – MediCare](https://github.com/essam-Mo7amed/MediCare-Clinic-Management-Appointment-System)

---

## 📌 Table of Contents

- [Project Overview](#-project-overview)
- [Live Demo](#-live-demo)
- [User Roles](#-user-roles)
- [Complete System Workflow](#-complete-system-workflow)
- [Key Features](#-key-features)
- [System Architecture](#-system-architecture)
- [Technologies Used](#-technologies-used)
- [Security](#-security)
- [Project Structure](#-project-structure)
- [Run Locally](#-run-locally)
- [Testing](#-testing)
- [Documentation](#-documentation)
- [Deployment](#-deployment)
- [Important Notes](#-important-notes)

---

## 🎯 Project Overview

Traditional clinic operations often involve disconnected processes for appointments, patient information, doctor schedules, consultations, and prescriptions.

MediCare provides an integrated solution that brings these operations together in one platform.

The system is designed around four main user roles:

- **Patient:** Discover doctors, book appointments, and access medical records.
- **Doctor:** Manage consultations, document medical notes, and create prescriptions.
- **Receptionist:** Manage patient check-ins and daily clinic operations.
- **Manager:** Oversee staff, doctor approvals, clinic settings, and reports.

The platform supports both English and Arabic interfaces, including right-to-left navigation.

---

## 🌐 Live Demo

**Website:** https://caremediclinic.runasp.net/

| Page | Link |
|---|---|
| Home | [Open Website](https://caremediclinic.runasp.net/) |
| Sign In / Register | [Account Access](https://caremediclinic.runasp.net/#/access) |
| Doctor Directory | [Find a Doctor](https://caremediclinic.runasp.net/#/directory) |
| Arabic User Guide | [TRY_AR.md](https://github.com/essam-Mo7amed/MediCare-Clinic-Management-Appointment-System/blob/main/docs/TRY_AR.md) |

### Try the Hosted Website

Visitors can explore the public website and create a patient account using fictional information.

1. Open [MediCare](https://caremediclinic.runasp.net/).
2. Navigate to **Sign In / Register**.
3. Select **Create Account → Patient**.
4. Enter fictional registration information.
5. Sign in using the newly created account.
6. Explore the available patient features.

**Important:** Appointment booking requires an available doctor and specialty. If the directory is empty, booking cannot be completed until the clinic has approved doctors and configured specialties.

### Demo Manager Account

A manager demonstration account is available for administrative walkthroughs.

Manager access details should be shared separately with authorized reviewers rather than published in this public README.

---
### 🔑 Demo Manager Account

Use the following demonstration credentials to sign in as a Manager and explore the administrative features of MediCare.

| Field | Credentials |
|---|---|
| **Email** | `manager@medicare.example` |
| **Password** | `P@ssword1234` |
| **Role** | Manager |

**[Sign in as Manager](https://caremediclinic.runasp.net/#/access)**

After signing in, you can explore:

- Doctor applications and approval.
- Staff and specialization management.
- Clinic settings.
- Reports and statistics.
- PDF and Excel report exports.

> **Note:** This is a shared demonstration account intended for reviewing the academic project. Please do not modify critical settings or personal account information.

## 👥 User Roles

MediCare uses Role-Based Access Control (RBAC) to provide each user with the appropriate dashboard and permissions.

### 1. Patient

Patients can:

- Register and securely log in.
- Browse the doctor directory.
- Search for doctors by specialization and location.
- View doctor profiles and available appointment slots.
- Book appointments.
- View and manage their appointments.
- Access their medical records.
- View consultation notes and released prescriptions.
- Receive notifications and track relevant updates.

### 2. Doctor

Doctors can:

- Submit an application to join the clinic.
- Manage their professional profile after approval.
- View their assigned consultations.
- Access relevant patient information.
- Record consultation notes.
- Create and manage prescriptions.
- Review patient medical history.
- Manage their working hours and availability.

### 3. Receptionist

Receptionists support the clinic's daily operations through:

- Patient lookup and registration.
- Managing the check-in desk.
- Viewing the daily waiting list.
- Checking patients in for their appointments.
- Registering patients and booking appointments when needed.
- Supporting the flow of patients through the clinic.

### 4. Manager

Managers have administrative responsibilities, including:

- Reviewing and approving doctor applications.
- Managing doctors and clinic staff.
- Managing clinic specializations and settings.
- Overseeing appointments and clinic operations.
- Accessing reports and statistics.
- Exporting reports in PDF and Excel formats.
- Monitoring the overall clinic workflow.

---

## 🔄 Complete System Workflow

MediCare follows the complete patient journey inside a clinic.

### Step 1 – Registration and Authentication

- Patients create their accounts.
- Doctors can submit applications to join the clinic.
- Managers and authorized staff access their assigned accounts.
- The system verifies user identity and permissions.

### Step 2 – Doctor Discovery and Appointment Booking

- Patients browse available doctors.
- They search by specialization and location.
- They view doctor profiles and available time slots.
- They select a suitable appointment.
- The system validates availability and prevents scheduling conflicts.
- Once confirmed, the appointment is recorded.

### Step 3 – Reception and Check-in

- The receptionist opens the check-in desk.
- The system displays the daily waiting list.
- The receptionist locates the patient's appointment.
- The patient is checked in.
- The visit becomes available for the doctor's consultation workflow.

### Step 4 – Medical Consultation

- Doctors access their assigned checked-in visits.
- They review relevant patient information.
- They document consultation notes.
- They record the diagnosis and treatment details supported by the consultation workflow.

### Step 5 – Prescriptions and Medical Records

- Doctors create prescriptions.
- Consultation information is saved in the patient's medical history.
- Released records and prescriptions become accessible to the patient.

### Step 6 – Payment and Visit Completion

- The clinic handles the payment process through the visit workflow.
- The visit information and associated records are maintained in the system.
- The appointment progresses through its applicable lifecycle.

### Step 7 – Management and Reporting

- Managers monitor clinic activity.
- They review staff and doctor information.
- They manage doctor applications and approvals.
- They access operational reports.
- They export reports for further review.

---

## ✨ Key Features

### Appointment Management
- Doctor availability and scheduling.
- Appointment booking and management.
- Working hours and vacation management.
- Appointment conflict prevention.
- Appointment lifecycle management.

### Doctor & Specialization Management
- Doctor applications and approval workflow.
- Doctor profiles and professional information.
- Specialization management.
- Doctor search and filtering.
- Working hours and availability configuration.

### Patient Management
- Secure patient registration.
- Patient profiles.
- Appointment history.
- Medical records.
- Prescriptions.

### Medical Consultation
- Consultation management.
- Medical notes.
- Prescription creation.
- Patient medical history.

### Reception Management
- Daily waiting list.
- Patient check-in.
- Patient lookup.
- Reception-assisted booking.

### Notifications
- Real-time notifications using SignalR.
- User-specific notification delivery.
- Updates related to clinic activities.

### Reports and Analytics
- Clinic operational reports.
- Dashboard statistics.
- PDF and Excel exports.

---

## 🏗️ System Architecture

MediCare follows a layered backend architecture with a separate React frontend.

**Frontend Layer**
- React application.
- User dashboards and role-specific interfaces.
- API communication.
- Client-side routing.

**Backend Layer**
- ASP.NET Core Web API.
- Authentication and authorization.
- Business logic and validation.
- Application services.
- Data access.

**Database Layer**
- SQL Server.
- Entity Framework Core.
- Database migrations.
- Relational data management.

**Real-Time Communication**
- SignalR for real-time notifications.

### High-Level Architecture

```mermaid
flowchart TD
    A[React Frontend] --> B[ASP.NET Core Web API]

    B --> C[Authentication & Authorization]
    B --> D[Business Logic & Services]
    B --> E[Validation]

    D --> F[Entity Framework Core]
    F --> G[(SQL Server Database)]

    B --> H[SignalR]
    H --> A
```

---

## 🛠️ Technologies Used

| Technology | Purpose |
|---|---|
| C# | Backend programming |
| ASP.NET Core 10 | RESTful Web API |
| React | Frontend development |
| Vite | Frontend development server and build |
| SQL Server | Relational database |
| Entity Framework Core | ORM and database operations |
| ASP.NET Core Identity | User management and authentication |
| JWT | Token-based authentication |
| SignalR | Real-time communication |
| HTML5 / CSS3 / JavaScript | Frontend technologies |
| Git & GitHub | Version control |

---

## 🔐 Security

Security is an essential part of MediCare.

The system includes:

- Authentication using ASP.NET Core Identity.
- JWT-based authentication.
- Role-Based Access Control.
- Protected API endpoints.
- Authorization based on user roles.
- Server-side validation.
- Secure password handling.
- Separation of sensitive configuration from source code.

Users can only access resources and operations permitted by their assigned roles.

---

## 📂 Project Structure

The repository is organized into backend, frontend, documentation, and development tools.

```text
MediCare/
│
├── DepiProject/          # ASP.NET Core Backend
│
├── Frontend/             # React Application
│
├── docs/                 # Project Documentation
│
├── Documents/            # Project Documents
│
├── Infographic/          # Project Infographic
│
├── tools/                # Development and Demo Tools
│
├── DepiProject.sln
├── package.json
└── README.md
```

*See the repository for the complete project structure.*

---

## 💻 Run Locally

MediCare provides a dedicated local demo environment with preconfigured sample data and accounts for all four roles.

### Prerequisites

Install the following:

- [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 22.12+ or 24](https://nodejs.org/en/download)
- SQL Server Express LocalDB

### 1. Clone the Repository

```bash
git clone https://github.com/essam-Mo7amed/MediCare-Clinic-Management-Appointment-System.git
```

Navigate to the project directory:

```bash
cd MediCare-Clinic-Management-Appointment-System
```

### 2. Start the Local Demo

Open PowerShell in the repository root and execute:

```powershell
pwsh -NoProfile -File ./tools/New-DemoClinic.ps1 -Start
```

This command:

- Creates an isolated demo database.
- Seeds sample clinic data.
- Generates demonstration accounts.
- Builds the frontend.
- Starts the backend and frontend services.

### 3. Access the Application

Once the services are running, open:

http://127.0.0.1:55144/#/access

### 4. Access Demo Accounts

Open the private `accounts.json` file generated by the launcher.

It contains the login credentials for the four demonstration roles:

- Patient
- Doctor
- Receptionist
- Manager

Use the generated credentials to explore each role.

**Never share or commit `accounts.json` to GitHub.**

### 5. Explore the Complete Workflow

| Role | Starting Point | What to Explore |
|---|---|---|
| Patient | Find a Doctor | Browse doctors and book an appointment |
| Receptionist | Check-in Desk | View the waiting list and check in patients |
| Doctor | Consultations | Complete a consultation and create prescriptions |
| Manager | Settings & Staff | Review doctor applications and explore reports |

For the best demonstration, use separate browser profiles when testing multiple roles simultaneously.

### 6. Stop the Demo

Press:

```text
Ctrl + C
```

To resume the same demo database, use the exact `Start-DemoClinic.ps1` command printed by the launcher.

Running `New-DemoClinic.ps1` again creates a new database and new demonstration credentials.

---

## 🧪 Testing

The project includes automated and manual testing to verify the main application workflows.

### Automated Testing

Backend tests:

```bash
dotnet test DepiProject.sln -c Release -m:1
```

Frontend checks:

```bash
npm ci
npm run lint
npm test
npm run build
```

Run the frontend commands from the frontend project directory containing `package.json`.

### Manual Testing

The project includes 41 workflow checks covering major application scenarios.

[View Manual Testing Documentation](https://github.com/essam-Mo7amed/MediCare-Clinic-Management-Appointment-System/blob/main/docs/MANUAL_TESTING.md)

---

## 📚 Documentation

Additional technical and user documentation is available in the repository.

| Document | Description |
|---|---|
| [Arabic Trial Guide](docs/TRY_AR.md) | Arabic guide for trying the application |
| [Architecture](docs/ARCHITECTURE.md) | System architecture |
| [Business Rules](docs/BUSINESS_RULES.md) | Main application rules |
| [Manual Testing](docs/MANUAL_TESTING.md) | 41 manual workflow checks |
| [Manual Acceptance Guide](docs/MANUAL_ACCEPTANCE_GUIDE.md) | Acceptance testing |
| [Demo Clinic](docs/DEMO_CLINIC.md) | Local demo setup |
| [Deployment Guide](docs/MONSTERASP.md) | Hosting and deployment |
| [Release Operations](docs/RELEASE.md) | Release and operational information |
| [Handover](docs/HANDOVER.md) | Project handover information |

---

## 🚀 Deployment

The application is deployed and accessible through MonsterASP.NET hosting.

**Live Application:**

https://caremediclinic.runasp.net/

The deployment includes the React frontend and ASP.NET Core backend.

For deployment configuration and operational instructions, see:

[MonsterASP.NET Deployment Guide](docs/MONSTERASP.md)

[Release Operations](docs/RELEASE.md)

---

## ⚠️ Important Notes

- MediCare is an academic demonstration project.
- Use fictional information only.
- Never enter real patient medical information or upload personal medical documents.
- Never reuse personal passwords.
- Public demo availability and sample data may differ from the local demonstration environment.
- The local demo disables external email, SMS, and AI integrations.
- Manager and staff credentials must be handled securely and should not be published in the repository.

---

## 👨‍💻 Development Team

MediCare was developed as a collaborative full-stack project as part of the DEPI program.

The project brings together backend development, frontend development, database design, authentication, scheduling, medical records, and real-time communication.

**Built with:** C# · ASP.NET Core · React · SQL Server · Entity Framework Core · SignalR

[View the GitHub Repository](https://github.com/essam-Mo7amed/MediCare-Clinic-Management-Appointment-System)

[Open the Live Application](https://caremediclinic.runasp.net/)
