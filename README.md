# MediCare academic release candidate

MediCare uses a React/Vite SPA, ASP.NET Core 10 Web API, ASP.NET Identity and EF Core SQL Server. The Manager approves doctors and provisions staff. Receptionists register patients, book visits and record attendance and payments. Doctors manage their assigned consultations and clinical content. Patients book and manage appointments and view their released records, prescriptions and invoices.

## Deployment

[Publish the website and database on MonsterASP.NET](docs/MONSTERASP.md). The GitHub release artifact includes the IIS website ZIP and a separate SQL migration script.

## Test the release

[Create an isolated Arabic demo clinic](docs/DEMO_CLINIC.md) and use the [offline checklist](docs/MANUAL_TESTING.md) for 41 manual workflows. The language control switches the layout and common screens between English and Arabic without signing out. Some specialist forms, provider messages and validation errors remain in English.

## Local setup

Use Windows, SQL Server Express LocalDB, .NET 10 SDK, EF CLI 10.0.15, Node 22.12+ and npm. From the repository root run `dotnet restore DepiProject.sln` and `npm ci`. In a private local session set `ConnectionStrings__DefaultConnection` to a dedicated synthetic database, `Jwt__Key` and `Otp__HashKey` to separate random secrets of at least 32 bytes, and `ClinicalDocuments__StoragePath` to a private per-database directory. For a new empty database configure the initial Manager as described below.

```powershell
dotnet tool install --tool-path ./.tools dotnet-ef --version 10.0.15
./.tools/dotnet-ef database update --project MediCare.Data --startup-project DepiProject
dotnet run --project DepiProject --no-launch-profile --urls http://localhost:5001
# Second terminal
npm run dev
```

Set ASPNETCORE_ENVIRONMENT to Development locally for Swagger. The frontend uses /api and /api/hubs/notifications. During development Vite proxies those paths. The release package serves both plus the React assets from the API host. Hash-based navigation starts at /#/workspace. Public web files belong in wwwroot only.

## Architecture and verification

Controllers live in DepiProject. MediCare.Services owns business rules, scheduling, AppointmentFactory and persistence contracts. MediCare.Data implements the repositories, clinical store, EF Unit of Work and database migrations. Program.cs composes dependencies. See [architecture](docs/ARCHITECTURE.md), [business rules](docs/BUSINESS_RULES.md), [manual acceptance](docs/MANUAL_ACCEPTANCE_GUIDE.md) and [release operations](docs/RELEASE.md).

Run `dotnet test DepiProject.sln -c Release -m:1`, `npm run lint`, `npm test` and `npm run build`. Integration tests create their own LocalDB catalogs. See [handover](docs/HANDOVER.md) for delivery status.
