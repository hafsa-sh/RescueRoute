# RescueRoute — Emergency Resource Coordination System

RescueRoute is a web-based emergency resource coordination platform developed using ASP.NET Core MVC. It connects requesters, volunteers, coordinators, and administrators to facilitate the organized management of emergency assistance requests and available resources.

The platform provides role-based access, priority management, volunteer recommendations, real-time notifications, progress tracking, and centralized administrative monitoring.

> RescueRoute is an academic project and is not a replacement for official emergency response services.

## Project Objectives

- Provide a centralized platform for submitting emergency assistance requests.
- Connect requesters with suitable and available volunteers.
- Support coordinators in reviewing priorities and assigning resources.
- Track volunteer responses and assistance progress.
- Provide real-time updates to relevant users.
- Enable administrators to manage users and monitor system activities.

## User Roles

| Role | Responsibilities |
|------|-----------------|
| Requester | Submit emergency requests, track progress, and confirm completion. |
| Volunteer | Manage availability, declare available resources, accept or reject assignments, and update progress. |
| Coordinator | Review requests, manage priorities, recommend suitable volunteers, and assign volunteers. |
| Administrator | Manage user accounts, roles, account status, volunteer information, resource demand, and activity reports. |

## Key Features

### Emergency Request Management

- Emergency request submission
- Assistance category selection
- Urgency and location information
- Coordinator-based priority review
- Separate pending, active, and completed request pages
- Request history and completion confirmation

### Volunteer Management

- Volunteer availability management
- Resource and location information
- Assignment acceptance and rejection
- Work progress updates
- Progress notes
- Completion reporting

### Intelligent Volunteer Recommendations

Volunteers are recommended according to:

- Availability status
- Account eligibility
- Existing active assignments
- Resource compatibility
- Geographical distance

The system uses the Haversine formula to estimate geographical distance and prioritizes resource compatibility when ranking suitable volunteers.

### Coordinator Dashboard

- Priority-based emergency request queues
- Volunteer recommendations and assignment
- Request status management
- Priority review
- Volunteer directory
- Assignment and completion monitoring

### Administrative Portal

- User management
- Username updates
- Role management
- Account locking and unlocking
- User search and filtering
- Volunteer directory
- Resource monitoring
- Activity reports
- Dashboard statistics

### Authentication and Authorization

- ASP.NET Core Identity
- User registration and login
- Password management
- Role-based authorization
- Claim-based authorization
- Policy-based authorization
- Authentication cookie validation
- Account lockout management
- Anti-forgery token protection

### Real-Time Communication

ASP.NET Core SignalR provides real-time notifications for:

- Newly submitted emergency requests
- Request status changes
- Volunteer assignments
- Coordinator priority updates
- Request completion confirmation

### Performance and User Experience

- In-memory caching
- Session-based status filters
- AJAX and jQuery
- Dynamic dashboard statistics
- Reusable partial views and view components
- Responsive Bootstrap-based design
- Custom request logging middleware
- Interactive location maps using Leaflet and OpenStreetMap

## Technology Stack

| Category | Technology |
|----------|------------|
| Programming Language | C# |
| Backend Framework | ASP.NET Core MVC (.NET 8) |
| Frontend | HTML5, CSS3, JavaScript, Bootstrap |
| View Engine | Razor |
| Database | Microsoft SQL Server, Azure SQL Database |
| ORM | Entity Framework Core |
| Data Access | Dapper, ADO.NET |
| Authentication | ASP.NET Core Identity |
| Real-Time Communication | SignalR |
| Asynchronous Requests | AJAX, jQuery |
| Caching | IMemoryCache |
| Location Services | Leaflet, OpenStreetMap |
| Unit Testing | xUnit, EF Core InMemory |
| Deployment | IIS, Microsoft Azure App Service |
| Version Control | Git and GitHub |
| Development Environment | Visual Studio 2022 |

## System Architecture

RescueRoute follows the Model-View-Controller architecture with the Repository Pattern and Dependency Injection.

```mermaid
flowchart TD
    A[User Browser] --> B[Middleware Pipeline]
    B --> C[Authentication and Authorization]
    C --> D[MVC Controllers]
    D --> E[Repositories]
    E --> F[ApplicationDbContext]
    F --> G[SQL Server Database]
    D --> H[Razor Views]
    H --> A
    D --> I[SignalR Notification Hub]
    I --> A
```

## Emergency Request Workflow

```mermaid
flowchart TD
    A[Requester Submits Request] --> B[Pending Review]
    B --> C[Coordinator Reviews Priority]
    C --> D[Volunteer Recommendation]
    D --> E[Volunteer Assignment]
    E --> F{Volunteer Response}
    F -->|Rejected| C
    F -->|Accepted| G[Work In Progress]
    G --> H[Volunteer Marks Work Completed]
    H --> I[Requester Confirms Completion]
    I --> J[Request Completed]
```

## Project Structure

```text
RescueRoute/
├── Areas/
│   └── Identity/
├── Controllers/
│   ├── AdminController.cs
│   ├── CoordinatorController.cs
│   ├── RequesterController.cs
│   ├── VolunteerController.cs
│   └── HomeController.cs
├── Data/
│   ├── ApplicationDbContext.cs
│   └── Migrations/
├── Helpers/
├── Hubs/
│   └── NotificationHub.cs
├── Middleware/
│   └── RequestLoggingMiddleware.cs
├── Models/
├── Repositories/
│   └── Interfaces/
├── ViewComponents/
├── ViewModels/
├── Views/
├── wwwroot/
├── RescueRoute.Tests/
│   ├── EmergencyRequestRepositoryTests.cs
│   └── RescueRoute.Tests.csproj
├── Program.cs
├── appsettings.json
├── RescueRoute.csproj
└── RescueRoute.sln
```

## Web Technologies Concepts Implemented

- Model-View-Controller Architecture
- HTTP GET and POST Requests
- Routing
- Razor Syntax and Tag Helpers
- Model Binding and Validation
- Entity Framework Core
- Database Migrations
- ADO.NET and Dapper
- ASP.NET Core Identity
- Authentication and Authorization
- Role-Based Authorization
- Claim-Based Authorization
- Policy-Based Authorization
- Dependency Injection
- Repository Pattern
- Generic Repository
- ViewModels
- ViewBag, ViewData and TempData
- Layouts and Partial Views
- View Components
- AJAX and jQuery
- Session Management
- In-Memory Caching
- SignalR
- Custom Middleware
- Unit Testing
- Local IIS Deployment
- Azure Deployment

## Unit Testing

The project includes a separate xUnit testing project for the CRUD operations of `EmergencyRequestRepository`.

| Test | Operation | Result |
|------|-----------|--------|
| AddAsync_ShouldCreateRequest | Create | Passed |
| GetByIdAsync_ShouldReturnRequest | Read | Passed |
| UpdateAsync_ShouldUpdateRequest | Update | Passed |
| DeleteAsync_ShouldRemoveRequest | Delete | Passed |

**Recorded Test Results**

- Total Tests: 4
- Passed: 4
- Failed: 0
- Pass Rate: 100%

Tests use an isolated EF Core InMemory database without modifying the application's SQL Server database. These tests validate repository-level CRUD functionality; they do not replace SQL Server integration testing.

Run the tests using:

```bash
dotnet test RescueRoute.sln
```

## Installation and Local Setup

### Prerequisites

- Visual Studio 2022
- .NET 8 SDK
- Microsoft SQL Server or SQL Server Express
- Git

### 1. Clone the Repository

Clone this repository and open `RescueRoute.sln` in Visual Studio.

### 2. Restore Dependencies

```bash
dotnet restore RescueRoute.sln
```

### 3. Configure the Database

Configure `DefaultConnection` for your local SQL Server instance.

Example local development connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=RescueRouteDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

Keep production database credentials in secure configuration or environment variables rather than committing them to the repository.

### 4. Apply Database Migrations

Open Package Manager Console in Visual Studio.

Select RescueRoute as the default project and execute:

```powershell
Update-Database
```

Ensure that the connection string targets your intended local development database before applying migrations.

### 5. Run the Application

```bash
dotnet run --project RescueRoute.csproj
```

Alternatively, start the application using Visual Studio.

Application roles and role permissions are initialized during application startup. Administrator accounts must be provisioned through an authorized administrative setup.

## Deployment

RescueRoute has been deployed using:

- Internet Information Services (IIS)
- Microsoft Azure App Service
- Azure SQL Database

### Hosted Application

[Visit RescueRoute on Azure](https://rescueroute-app-a6b8djb8csfcfxha.centralindia-01.azurewebsites.net)

The hosted application and the local development version may differ while a new deployment is being prepared or verified.

## Security and Project Limitations

- RescueRoute is an academic demonstration, not a live emergency service.
- Resource information is declared by volunteers and is not independently verified.
- Volunteer distance recommendations represent geographical distance rather than actual road travel time.
- A suitable volunteer is recommended, but the coordinator remains responsible for assignment decisions.
- Demo email confirmation must be restricted to local development. Public deployment requires a real email verification mechanism.
- The project requires additional production security, reliability, and integration testing before real-world use.

## Future Enhancements

- Production-ready email verification
- Verified volunteer registration
- Advanced reporting and analytics
- Route-based distance and travel-time estimation
- SMS and email notifications
- Mobile application integration
- Additional automated and integration tests

## Developer

**Hafsa Shahbaz**

Software Engineering Student

Developed as an academic project for the Web Technologies course.

---

**RescueRoute — Connecting help when it matters most.**
