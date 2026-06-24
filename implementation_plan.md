# Employee Management & Attendance System

An advanced, enterprise-grade ASP.NET Core MVC & Web API application designed for managing employees, role-based access, attendance tracking, leave requests, payroll calculations, audit logging, and reporting.

## Architectural Overview

To ensure the codebase is clean, maintainable, and directly executable out of the box, we will build a single cohesive ASP.NET Core project with the following structure:
- **`Data/`**: Database context (`AppDbContext`), seeding logic, and EF Core migrations.
- **`Models/`**: Domain models (Employee, Role, Attendance, Leave, Payroll, AuditLog) with database annotations.
- **`Services/`**: Business logic implementations (AuthService, AttendanceService, LeaveService, PayrollService, AuditLogService, ReportingService).
- **`Controllers/`**: 
  - MVC Controllers for Web UI pages.
  - API Controllers (`/api/...`) for programmatic access, returning JSON and secured via JWT.
- **`Views/`**: Rich, responsive, and visually appealing web pages using Razor, Vanilla CSS, and modern UI paradigms.
- **`DTOs/`**: Data Transfer Objects for API inputs/outputs.
- **`Middleware/`**: Global exception handling, Audit logging middleware.

To make the system **directly executable** without requiring external SQL Server or MySQL setup, we will use **SQLite** as the default database. However, the database configuration will be modular, allowing seamless switching to SQL Server/MySQL by updating connection strings.

---

## Technical Specifications & Features

### 1. Security & Authentication
- **Role-Based Access Control (RBAC)**:
  - **Admin**: Full access to all modules, system configurations, audit logs.
  - **HR**: Manage employees, leaves, payroll, view reports.
  - **Employee**: Update profile, check-in/out, view own leave balance, payroll, and attendance history.
- **Dual Authentication**:
  - **Cookie Authentication** for standard web browser access.
  - **JWT (JSON Web Token) Authentication** for API endpoints.
- **Failed Login Lockout**:
  - Locking accounts for 15 minutes after 3 consecutive failed login attempts (pattern from knowledge base).

### 2. Employee Management
- Registration, updating status (Active/Suspended/Terminated), profile management.
- Dynamic search, pagination, and filtering.

### 3. Attendance Tracking & Geolocation
- Check-in/out endpoints with coordinate validation (lat/lon).
- Enforcing distance checks (e.g., must be within 200m of the office location using the **Haversine formula**).
- Status-based tracking (Office Work, Physical Meeting, Remote).
- Auto-calculation of working hours, regular hours, and overtime hours.

### 4. Leave Management
- Leave types (Sick, Casual, Annual).
- Application workflow: Request -> Review (HR/Admin) -> Approve/Reject.
- Balance reconciliation (automatic deduction from balance upon approval).

### 5. Payroll Calculation
- Calculation of basic pay, overtime rates, deductions (for unapproved leaves/absenteeism), and net salary.
- Generating monthly payroll slips.

### 6. Audit Logging & Reporting
- Database audit logs mapping changes to employee files, leave status, and administrative updates.
- Exporting attendance, leave, and payroll reports to CSV/Excel format.

---

## Database Design

```mermaid
erDiagram
    EMPLOYEE ||--o{ ATTENDANCE : tracks
    EMPLOYEE ||--o{ LEAVE : requests
    EMPLOYEE ||--o{ PAYROLL : receives
    EMPLOYEE ||--o{ AUDIT_LOG : triggers
    EMPLOYEE }|--|| ROLE : belongs_to

    EMPLOYEE {
        int Id PK
        string FirstName
        string LastName
        string Email
        string PasswordHash
        string Role
        string Status
        double OfficeLatitude
        double OfficeLongitude
        int FailedLoginAttempts
        datetime LockoutEnd
    }

    ATTENDANCE {
        int Id PK
        int EmployeeId FK
        datetime Date
        datetime CheckInTime
        datetime CheckOutTime
        double CheckInLatitude
        double CheckInLongitude
        string Status
        double WorkHours
    }

    LEAVE {
        int Id PK
        int EmployeeId FK
        string Type
        datetime StartDate
        datetime EndDate
        string Status
        string Reason
    }

    PAYROLL {
        int Id PK
        int EmployeeId FK
        int Month
        int Year
        decimal BaseSalary
        decimal OvertimePay
        decimal Deductions
        decimal NetSalary
        datetime ProcessedDate
    }

    AUDIT_LOG {
        int Id PK
        string Action
        string Details
        string PerformedBy
        datetime Timestamp
    }
```

---

## Proposed Changes

### New Project Setup

#### [NEW] [EmployeeAttendanceSystem.csproj](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/EmployeeAttendanceSystem.csproj)
The main C# project file targeting `.net8.0` with the following NuGet dependencies:
- `Microsoft.EntityFrameworkCore.Sqlite`
- `Microsoft.EntityFrameworkCore.Design`
- `Microsoft.AspNetCore.Authentication.JwtBearer`
- `System.IdentityModel.Tokens.Jwt`
- `EPPlus` (for Excel generation)

#### [NEW] [Program.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Program.cs)
Configuring service lifecycles, database connectivity, Authentication (Cookie & JWT schemas), Authorization policies, and middleware routing.

#### [NEW] [AppDbContext.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Data/AppDbContext.cs)
EF Core DbContext managing models mapping and initial database seed logic (creating default Admin, HR, and Employee users).

#### [NEW] Models and DTOs
- [Employee.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Models/Employee.cs)
- [Attendance.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Models/Attendance.cs)
- [Leave.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Models/Leave.cs)
- [Payroll.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Models/Payroll.cs)
- [AuditLog.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Models/AuditLog.cs)

#### [NEW] Services
- [AuthService.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Services/AuthService.cs)
- [AttendanceService.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Services/AttendanceService.cs)
- [LeaveService.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Services/LeaveService.cs)
- [PayrollService.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Services/PayrollService.cs)
- [ReportingService.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Services/ReportingService.cs)

#### [NEW] Controllers
- [AccountController.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Controllers/AccountController.cs) (MVC Login/Logout)
- [HomeController.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Controllers/HomeController.cs) (Dashboard UI router)
- [EmployeeController.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Controllers/EmployeeController.cs) (Admin/HR Management UI)
- [AttendanceController.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Controllers/AttendanceController.cs) (Tracking UI & API check-in/out)
- [LeaveController.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Controllers/LeaveController.cs) (Leave requests workflow)
- [PayrollController.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Controllers/PayrollController.cs) (Salary calculations)
- [ReportController.cs](file:///Users/abhinav/Desktop/C#%20Learning/EmployeeAttendanceSystem/Controllers/ReportController.cs) (Exports controller)

#### [NEW] Views
Beautiful, premium, glassmorphism-inspired dashboard and management pages in `Views/` utilizing responsive styling and dynamic components.

---

## Verification Plan

### Automated Verification
We will verify compilation, database migration, and project run via CLI commands:
- `dotnet build` to ensure zero compilation warnings or errors.
- `dotnet ef database update` or custom DbContext initialization check on startup.
- `dotnet run` to launch the dev server.

### Manual Verification
1. Access the web interface at `http://localhost:5000` (or configured port).
2. Log in using default Admin credentials (seeded on startup).
3. Test CRUD operations on Employees.
4. Log in as an Employee, perform Check-In (validating Geolocation proximity with sample coords).
5. Verify audit logging by querying audit trail from Admin dashboard.
6. Trigger Excel report generation and inspect file.
