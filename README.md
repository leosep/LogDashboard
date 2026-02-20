# Log Dashboard Application

An enterprise-grade log dashboard application with centralized logging, monitoring, and audit capabilities.

## Features

- **Log Ingestion API** - Receive and store log entries from multiple applications
- **Dashboard UI** - View, filter, and search log entries with pagination
- **Role-Based Access Control (RBAC)** - Three roles: Admin, Auditor, Viewer
- **Audit Logging** - Track all user actions for banking compliance
- **Soft Delete** - Records are marked as deleted rather than physically removed
- **SQL Server & Redis Support** - Enterprise data storage and caching

## Tech Stack

- **.NET 9.0** - Modern cross-platform framework
- **ASP.NET Core MVC** - Web application framework
- **Entity Framework Core 9.0** - ORM with SQL Server
- **Serilog** - Structured logging
- **Identity** - Authentication and authorization
- **Redis** - Distributed caching (optional)

## Getting Started

### Prerequisites

- .NET 9.0 SDK
- SQL Server (LocalDB or full SQL Server)
- Visual Studio 2022 or VS Code

### Configuration

1. Update `appsettings.json` with your database connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=LogDashboardDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;"
  }
}
```

2. Set the API key for the log ingestion endpoint (via environment variable or appsettings):

```json
{
  "ApiKeySettings": {
    "ApiKey": "your-secure-api-key"
  }
}
```

3. (Optional) Configure Redis connection:

```json
{
  "ConnectionStrings": {
    "RedisConnection": "localhost:6379"
  }
}
```

### Database Setup

The application will automatically create and migrate the database on first run. Default admin credentials:

- Email: `admin@logdashboard.local`
- Password: `ChangeMe123!` (change in production!)

### Running the Application

```bash
cd LogDashboardApp
dotnet run
```

The application will be available at:
- Web UI: `https://localhost:7204`
- API: `https://7204/api/logingestion`

## API Endpoints

### Log Ingestion (API - JSON)

**POST** `/api/logingestion`

Add a new log entry.

**Headers:**
- `X-Api-Key`: Your API key (required)
- `Content-Type`: application/json

**Request Body:**
```json
{
  "applicationName": "MyApplication",
  "logLevel": "Information",
  "message": "User logged in successfully",
  "exception": null,
  "stackTrace": null,
  "properties": "{\"userId\": \"123\"}",
  "machineName": "SERVER-01"
}
```

**Response:** 200 OK

### Health Check

**GET** `/health?tags=self` - Application health check

**GET** `/health?tags=db` - Database health check

## Project Structure

```
LogDashboardApp/
├── Controllers/          # MVC Controllers
├── Data/                 # DbContext and migrations
├── Filters/              # Action filters (API Key Auth)
├── Infrastructure/       # Azure Key Vault config
├── Models/               # Domain models and DTOs
├── Repositories/         # Data access layer
├── Services/             # Business services (Audit, Role seeding)
├── Views/                # Razor views
├── wwwroot/              # Static files
├── Program.cs            # Application entry point
└── appsettings.json     # Configuration
```

## Roles

| Role | Permissions |
|------|-------------|
| Admin | Full access to all features |
| Auditor | Read-only access with audit log viewing |
| Viewer | Read-only access to dashboard |

## Security Features

- API Key authentication for log ingestion
- Role-based authorization for web UI
- Password requirements: 12+ chars, uppercase, lowercase, digits, symbols
- Account lockout after 5 failed attempts
- HTTPS enforcement in production
- Security headers (X-Frame-Options, X-XSS-Protection, etc.)
- Audit logging for compliance

## Development

### Running Tests

```bash
dotnet test
```

### Building for Production

```bash
dotnet publish -c Release -o ./publish
```

### Docker

```bash
cd docker
docker-compose up -d
```

## License

MIT License
