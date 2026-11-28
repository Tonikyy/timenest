# TimeNest

TimeNest helps appointment-based businesses fill cancellations and helps customers find and pay for nearby openings.

This repository restarts the [original web prototype](https://github.com/Tonikyy/tnest-website) with **ASP.NET Core, Angular, and SQL Server**, preserving its original logo, purple palette, and typography. Azure remains the intended future hosting platform.

**Personal project, local demo only.** Cloud hosting is deferred until the pilot is closer, with a current hosting budget of zero. Do not connect this project to employer accounts, infrastructure or billing. Keep its checkout in personal storage outside work OneDrive. See [the deployment decision](docs/decisions/007-local-personal-demo.md).

## Current implementation

- Verified accounts, cookie login/logout and password recovery using a private local email mailbox.
- Owner-managed fictional business profiles and openings.
- Nearby service/date search, reservations and database-enforced protection against double booking.
- Stripe Connect sandbox onboarding and hosted card Checkout, with server-verified payment and recovery.
- Customer/business cancellation, snapshotted policies, full business-cancellation refunds and refund recovery.
- Finnish customer/business booking views and a notification inbox, plus durable local email delivery.
- SQL Server migrations, concurrency/failure integration tests, Angular tests and CI.
- Optional combined local package that serves Angular and the API from one process.

Only fictional businesses and sandbox payments are supported. Real email delivery, an operator recovery UI, Azure deployment and live payments remain future work. No public cloud demo is running.

## Run locally

Prerequisites: .NET 10 SDK, Node.js 24.15+ (24.x) or a compatible Angular 22 Node version, npm, PowerShell 7, and Docker Desktop with Linux containers.

From the repository root:

```powershell
./scripts/setup-local.ps1
dotnet run --project api/TimeNest.Api
```

In another terminal:

```powershell
npm --prefix web ci
npm --prefix web start
```

Open [TimeNest locally](http://localhost:4200). The API runs at http://localhost:5080. [Full setup, sandbox configuration and API reference](docs/local-development.md).

The setup helper creates a random local database password and stores the API connection in .NET user-secrets. Sandbox Stripe credentials are configured separately; no live credentials are used.

To demonstrate the compiled frontend and API together, follow [the local package guide](docs/local-demo.md). Its packaging and smoke scripts create no cloud resources.

Use the [demo readiness and rehearsal checklist](docs/demo-checklist.md) for what is covered, how to prepare fictional data, and which local checks remain.

## Verify

```powershell
dotnet build --configuration Release
dotnet test tests/TimeNest.IntegrationTests --configuration Release
npm --prefix web run build
npm --prefix web test
npm --prefix web run format:check
```

Integration tests start their own SQL Server container and do not modify the local demo database. They use a dedicated database with read-committed snapshot isolation enabled. The package smoke test starts its own temporary local process and verifies honest database-unavailable readiness. See [browser smoke tests](docs/browser-tests.md) for the separate Chromium desktop/mobile suite, which runs the compiled UI against real endpoints and disposable SQL Server.

## Product and architecture

Build a working demo with sandbox payments first, then a real pilot. Customer payments and the platform fee are part of the MVP.

```mermaid
flowchart LR
    Browser[Browser / Angular] --> App[Local ASP.NET Core app]
    App --> SQL[(Local SQL Server)]
    App --> Stripe[Stripe sandbox]
    App --> Mail[Private local mailbox]
```

One backend application with feature folders, one Angular application, and one SQL database. The development frontend uses a local proxy; the optional compiled package serves both from one origin. Identity uses ASP.NET Core Identity and cookies. SQL retains booking/payment/refund/notification history; workers reconcile provider state and recover delivery attempts.

- [MVP scope and milestones](docs/mvp.md)
- [Architecture](docs/architecture.md)
- [Decisions](docs/decisions/README.md)
- [Original brand reference](docs/brand.md)
- [Frontend development](web/README.md)

Separate concerns are delivered in separate PRs; dependent PRs are stacked. Nothing provisions Azure resources, deploys publicly or enables live payments automatically.
