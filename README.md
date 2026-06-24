# Enterprise Employee Management & Attendance System

An advanced, production-ready corporate workforce management portal built with C# and .NET 10. The application leverages a clean, modern SaaS design style (slate colors, clean panels, responsive grids) and implements professional architectural patterns for security, business rule engines, and dual-portal interfaces.

---

## 🚀 Key Features

* **Dual-Portal Interface**: Unified layouts allowing Admin/HR users to manage company records while maintaining full self-service capabilities (marking attendance, submitting leave requests, and printing payslips).
* **Geolocation-Restricted Time Clock**: Haversine formula calculates coordinates to ensure office check-ins only succeed within a **200m radius** of the designated office headquarters.
* **Intelligent Payroll Engine**: Calculates monthly basic pay scales, overtime allocations (hours exceeding 8.0/day at a 1.5x multiplier), and automated absenteeism deductions.
* **Security & Failed-Attempt Lockouts**: Implements the Shield pattern by locking user accounts for 15 minutes after 3 consecutive failed login attempts.
* **Dynamic Alert Notifications**: Real-time AJAX bell notification dropdown loading the 7 most recent system security audit trails directly in the navbar.
* **System Audit Explorer**: Full-featured log management grid displaying performed actions, timestamps, and request security details (client IP address and browser User Agent strings).
* **Data Reporting**: Excel (.xlsx) and CSV document exports for workforce attendance logs and processed payroll spreadsheets.

---

## 🛠️ Technology Stack

* **Core Framework**: .NET 10 (ASP.NET Core MVC & Web API)
* **ORM / Database**: Entity Framework Core & SQLite
* **Authentication**: Dual-layer security (Cookie Authentication for MVC, JWT Bearer tokens for APIs)
* **Reporting Services**: EPPlus (Spreadsheet generation)
* **Styling & UI**: Bootstrap 5, FontAwesome 6, Custom SaaS Slate stylesheet

---

## 📦 Directory Structure

```text
EmployeeAttendanceSystem/
├── Controllers/         # MVC Controllers & API Endpoints
│   ├── Api/             # Programmatic JSON API Endpoints (Auth, Attendance, Notifications)
│   └── Account/Employee # Management routes
├── Models/              # Domain Entity Models (Employee, Attendance, Leave, Payroll, AuditLog)
├── DTOs/                # Data Transfer Objects for Auth & Geolocation
├── Data/                # Database Context & initial seeding records
├── Services/            # Decoupled business engines (Auth, Geolocation, Payroll, Reports)
├── Middleware/          # Global Exception logging & request middleware
├── Views/               # Differentiated Views for Employees & Admin dashboards
└── wwwroot/             # Static Assets (custom site.css & Javascript handlers)
```

---

## ⚙️ Project Setup & Seeding

The application is configured to automatically create, migrate, and seed the local SQLite database on startup.

1. Make sure you have the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download) installed on your system.
2. Clone or locate the workspace directory:
   ```bash
   cd "/Users/abhinav/Desktop/C# Learning/EmployeeAttendanceSystem"
   ```
3. Restore packages and build:
   ```bash
   dotnet build
   ```

---

## 🏃 Run the Application

Start the web host using the `http` profile:
```bash
dotnet run --launch-profile http
```
The application will begin hosting the web portal locally at:
* **http://localhost:5089**

---

## 🔑 Default Seed Credentials

Use these pre-configured user credentials to explore different role workflows:

| Role | Email | Password | Allowed Capabilities |
| :--- | :--- | :--- | :--- |
| **System Administrator** | `admin@company.com` | `Admin@123` | Log views, employee registrations, time tracking, payroll processing |
| **HR Manager** | `hr@company.com` | `HR@123` | Staff leave approvals, payroll, employee database edits |
| **Standard Employee** | `emp@company.com` | `Emp@123` | Check-in/out dashboard, personal leaves requests, payslips |
# EmployeeAttendanceSystem
