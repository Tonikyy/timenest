# 007: Keep the personal demo local

Status: accepted on 2026-11-28; supersedes the immediate Azure deployment milestone.

TimeNest is a completely personal project. It must not use employer tenants, subscriptions, identities, secrets, infrastructure, storage or billing. The repository checkout should live in personal storage outside employer OneDrive. No company account may be selected merely because it is the default in local tools.

The cloud hosting budget is currently zero. Keep the application and SQL Server local until the pilot is closer. Do not provision Azure resources, configure deployment identities, set up OIDC trust, create paid email services or enable automatic cloud deployment now. The optional combined local package is still useful for demonstrating the app without a separate Angular dev server.

Retain local verification/reset mailbox messages and the signed-in notification inbox. When an initial hosted demo is explicitly resumed, use pre-created demo accounts and in-app notifications; real email registration, password reset and notification delivery remain a separate later decision. This does not disable the current local registration flow or bypass verification for ordinary accounts.

The intended future stack remains ASP.NET Core, Angular, Azure SQL and one Azure App Service serving the frontend and API from the same origin. No public demo URL or cloud readiness is claimed. Before resuming deployment, explicitly choose a personal subscription, region and spending limit, then validate security, account bootstrap, secret storage, controlled migrations, persistent keys, monitoring and recovery.

Issues #11-15 and #20 remain deferred cloud backlog. The local package and smoke checks supply groundwork only; they do not satisfy live deployment, budget alerts, Azure monitoring or public-link acceptance criteria. No existing cloud issue is marked complete by this decision.
