# Architecture

One repository, one ASP.NET Core application, one Angular application, one SQL database. Run locally for now; cloud hosting is deferred with a zero hosting budget. All future hosting must be exclusively personal, never connected to employer accounts or resources. See [ADR 007](decisions/007-local-personal-demo.md).

```text
api/TimeNest.Api/
  Features/          HTTP endpoints, request/response types and feature logic
  Data/              EF Core context, mappings, migrations
  Integrations/      Concrete external provider integrations when implemented
  BackgroundJobs/    Persistent payment/retry work when implemented
web/src/app/
  core/              Shared application services
  shared/            Reusable UI
  features/          Customer, business and checkout experiences
tests/               Backend unit/integration tests and later browser flows
infra/               Azure Bicep added in the deployment milestone
docs/decisions/      Short decisions with consequences
```

Only create folders that contain implemented functionality. The tree describes intended responsibility, not a requirement for empty scaffolding.

## Boundaries

Controllers handle HTTP and validation. EF Core owns persistence. Extract business operations into feature services when they become nontrivial. Do not introduce repositories wrapping every DbSet, mediator pipelines, or separate deployable services without a concrete need.

Angular talks to relative /api URLs. A development proxy reaches the API locally; the optional local package serves the compiled frontend and API on the same origin. A future personal Azure App Service would use that same shape, but no deployment resources or identities are configured now. ASP.NET Core Identity, browser cookies and antiforgery are the accepted identity model; see decisions/002-accounts.md.

SQL Server is the source of truth for bookings and financial state. Stripe is the payment processor. Webhook processing and reconciliation must tolerate retries, out-of-order events, restarts, and partial failure between SQL and Stripe.

Demo data is an explicit opt-in development operation. Never seed automatically in production. Identity is implemented in the accounts slice. Sandbox Connect and customer Checkout are implemented. Signed Stripe webhooks and a periodic worker reconcile pending payments against the provider; customer/business cancellation and a separate durable refund worker are also implemented. Policy is snapshotted on each booking; cancellation, payment and refund records preserve distinct history. Features/Notifications records immutable recipient messages in the same transaction as booking/refund changes. Its SQL rows serve both the owned inbox and a leased email outbox. A Development-only worker writes atomic local mailbox files with bounded retries; no broker or external provider is needed for this demo. Azure deployment, real email delivery, operator tooling and live payments remain later milestones.
