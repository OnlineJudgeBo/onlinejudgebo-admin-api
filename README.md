# Patito admin API

English · [Español](README.es.md)

Backend of the admin panel, the public website and Patito IDE. It holds the logic for users, problems, contests, courses, submissions, reports and the judge files.

It uses .NET 8, ASP.NET Core, Entity Framework Core and MariaDB.

## Running the API

You need the .NET 8 SDK and a MariaDB database with the judge schema.

```bash
dotnet restore OnlineJudgeAdmin.sln
dotnet run --project OnlineJudge/src/Presentation/OnlineJudgeAdminApi/OnlineJudgeAdminApi.csproj
```

Swagger is enabled in development at `/swagger`. The port comes from `launchSettings.json`, `ASPNETCORE_URLS` or the configuration used at startup.

## Dependencies

The API needs MariaDB to start with real data. It also uses the shared problems folder when test cases are uploaded or edited.

The other projects connect like this:

```text
patito-admin-front ─┐
patito-client-web ──├─> API ─> MariaDB
patito-ide ─────────┘
```

The judge ([`patito-sandbox-kernel`](https://github.com/OnlineJudgeBo/patito-sandbox-kernel)) is not needed to start the API, but it is needed for submissions to get a verdict.

To start the whole platform use [`patito-production-deploy`](https://github.com/OnlineJudgeBo/patito-production-deploy):

```bash
docker compose up -d --build
```

Compose waits for MariaDB to be ready before starting this API.

## Configuration

The base files are:

```text
OnlineJudge/src/Presentation/OnlineJudgeAdminApi/appsettings.json
OnlineJudge/src/Presentation/OnlineJudgeAdminApi/appsettings.Development.json
```

They configure:

| Section | Environment variable | Use |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | main judge database |
| `ConnectionStrings:ScheduleConnection` | `ConnectionStrings__ScheduleConnection` | database of the schedules module |
| `Jwt:Issuer` | `Jwt__Issuer` | issuer accepted in tokens |
| `Jwt:Audience` | `Jwt__Audience` | token audience |
| `Jwt:Key` | `Jwt__Key` | signing key; must be secret |
| `Base:Url` | `Base__Url` | public URL of the web client |
| `Base:BucketName` | `Base__BucketName` | bucket used by the S3 integration |
| `FileSettings:ProblemsFilePath` | `FileSettings__ProblemsFilePath` | shared folder with the problems |

ASP.NET Core turns `:` into `__` in environment variables. For example, `Jwt:Key` becomes `Jwt__Key`.

In Docker they can be passed as environment variables:

```env
ConnectionStrings__DefaultConnection=server=localhost;database=jol;user=patito;pwd=...
Jwt__Key=a-long-and-secure-key
FileSettings__ProblemsFilePath=/home/judge/data
```

Real passwords must not be left in `appsettings.json`.

### Email per site

One API serves several domains (sites). The welcome, password recovery, role granted and hidden username emails are sent with the configuration of the site where the user signed up or made the request (`siteId`). Every `Email:` key can be overridden per site in `Email:Sites:{siteId}:`. If it is missing, the global one is used:

```env
# Global (and fallback)
Email__Smtp__Host=smtp.gmail.com
Email__Smtp__Port=587
Email__Smtp__UseSsl=true
Email__Smtp__Username=account@gmail.com
Email__Smtp__Password=...
Email__Smtp__From__Email=account@gmail.com
Email__Smtp__From__Name=Juez Virtual
Email__AppName=Juez Virtual
Email__Welcome__PortalUrl=https://judge.example.bo/oj/login.php

# Site 2: its own sender, brand and link
Email__Sites__2__Smtp__Username=no-reply@other.bo
Email__Sites__2__Smtp__Password=...
Email__Sites__2__Smtp__From__Email=no-reply@other.bo
Email__Sites__2__Smtp__From__Name=Other Judge
Email__Sites__2__AppName=Other Judge
Email__Sites__2__Welcome__PortalUrl=https://other.bo/oj/login.php
```

Available keys: `Smtp:Host`, `Smtp:Port`, `Smtp:UseSsl`, `Smtp:Username`, `Smtp:Password`, `Smtp:From:Email`, `Smtp:From:Name`, `AppName`, `Welcome:Subject`, `Welcome:PortalUrl`, `PasswordRecovery:Subject` and `AdminUrl` (link to the panel in the role granted email; optional). With Gmail as SMTP server the real sender is always the authenticated account, so each domain needs its own `Smtp:Username`.

Docker also uses `ASPNETCORE_ENVIRONMENT` and `ASPNETCORE_URLS`. The first one picks the environment and the second one sets the address and port the API listens on.

## Architecture

The solution is split into four parts:

```text
HTTP -> Presentation -> Application -> Domain
                         |
                         v
                   Infrastructure -> MariaDB, S3 and files
```

- **Domain** holds the models and interfaces. It knows nothing about ASP.NET or Entity Framework.
- **Application** implements the use cases and works against those interfaces.
- **Infrastructure** connects the interfaces to MariaDB, S3, the filesystem and Patito IDE.
- **Presentation** receives HTTP, validates the request and calls the matching service.

`Program.cs` registers the concrete implementations. That is why the API knows the infrastructure projects, but the application services do not depend on them.

A request usually goes through:

```text
Controller -> Service -> Repository -> DbContext -> MariaDB
```

Controllers must stay short. Do not put EF Core queries or business rules inside them.

### Rules checked automatically

`ArchitectureTests` fails in `dotnet test` when one of these rules is broken:

- `Domain/Models` depends on no other project, and `Domain/Abstractions` only on `Models`.
- `Application` only depends on `Domain`.
- Each `Infrastructure` project only depends on `Domain`.
- `Core` does not use network, email, web, database or cloud libraries (`HttpClient`, `SmtpClient`, ASP.NET, EF Core, AWS).
- Controllers do not receive repositories, infrastructure classes, concrete services or `IHttpClientFactory`; only interfaces from `Domain/Abstractions`.

If a service needs something external (an API, email, disk), declare an interface in
`Domain/Abstractions/Infrastructure`, implement it in an `Infrastructure` project and register it in `Program.cs`.

## Project structure

```text
.
├── OnlineJudge/
│   ├── src/
│   │   ├── Core/
│   │   │   ├── Domain/
│   │   │   │   ├── Models/         business models
│   │   │   │   └── Abstractions/   repositories and services
│   │   │   └── Application/
│   │   │       ├── Services/       use cases
│   │   │       └── Validators/     validation
│   │   ├── Infrastructure/
│   │   │   ├── ...Database/       EF Core and repositories
│   │   │   ├── ...AwsS3/          S3 storage
│   │   │   ├── ...FileSystem.../  local files
│   │   │   ├── ...IdeIntegration/ connection with the IDE
│   │   │   ├── ...Email/          SMTP email
│   │   │   ├── ...Http/           OpenRouter, downloads and control-server
│   │   │   └── ...Boca/           BOCA package reader
│   │   └── Presentation/
│   │       └── OnlineJudgeAdminApi/
│   │           ├── Controllers/    HTTP endpoints
│   │           ├── DataTransferObjects/
│   │           ├── Mappers/
│   │           └── Program.cs      startup and DI
│   └── Tests/                         unit tests
├── docs/                                  structure notes
├── scripts/database/                      database scripts
├── Dockerfile
└── OnlineJudgeAdmin.sln
```

## Tests

```bash
dotnet build OnlineJudgeAdmin.sln
dotnet test OnlineJudgeAdmin.sln
```

The list of routes is in [`ENDPOINTS.md`](ENDPOINTS.md). To decide where new code goes, see [`docs/PROJECT_STRUCTURE_GUIDELINES.md`](docs/PROJECT_STRUCTURE_GUIDELINES.md).

## Docker

```bash
docker build -t patito-admin-api .
docker run --rm -p 8088:8080 patito-admin-api
```

The container needs the connection strings, the JWT settings and the problems volume.
