# Local development

## Prerequisites

- .NET 10 SDK (global.json permits newer .NET 10 feature bands).
- PowerShell 7 for the setup helper.
- Docker Desktop running Linux containers, with enough memory for SQL Server (at least 2 GB for SQL Server itself).
- Node.js and npm for the Angular frontend when its PR is included.

## Start SQL Server and seed fictional data

From the repository root:

```powershell
./scripts/setup-local.ps1
dotnet run --project api/TimeNest.Api
```

The helper generates a random local SQL password in ignored .env, stores the connection in .NET user-secrets, starts SQL Server on localhost:14333, applies migrations, and adds fictional sample data.

API: http://localhost:5080. Development OpenAPI: http://localhost:5080/openapi/v1.json.

No credentials are committed. The local developer login is not a deployment credential. Keep .env paired with the Docker database volume; changing the password in .env does not change an existing SQL Server login.

Demo appointments start tomorrow in Europe/Helsinki and span four days. To refresh expired samples, run `dotnet run --project api/TimeNest.Api -- --seed-demo` again. For each fixed, unowned sample business with no future appointments, this appends a fresh batch. Future appointments of any status prevent replenishment. Existing appointments, cancellations, bookings and payment history are never moved, reset or deleted; owned and non-demo businesses are excluded. Missing sample businesses and service categories are added without replacing existing profiles or categories. Run one seed command at a time.

These unowned sample businesses are for discovery only: they do not have Stripe onboarding. To demonstrate payment, sign in with a fictional owner, create a separate business, complete sandbox onboarding and publish a new opening. Refreshing samples does not make them payable or reset an owner's appointments.

## API endpoints

- GET /api/service-types — categories from SQL Server.
- GET /api/vacancies — available future slots, ordered by distance, start time, and ID.
- GET /health/live — process health.
- GET /health/ready — database connection and migrated catalog table.

Search parameters: latitude, longitude, radiusKm (1–100), serviceTypeId, from (inclusive), to (exclusive), page (1–10000), pageSize (1–50). Defaults: Helsinki center, 10 km, first page, 12 results. Send ISO timestamps with an explicit offset. Date input displayed in Finland must be converted using Europe/Helsinki rather than the visitor's machine timezone.

Search is read-only. Account endpoints are described below; business publishing is described below; booking and payment endpoints are not implemented. The API never returns fallback demo data if SQL Server is unavailable.

## Build and test

```powershell
dotnet restore
dotnet build --configuration Release
dotnet test tests/TimeNest.IntegrationTests --configuration Release
```

Integration tests start their own disposable SQL Server using Testcontainers and apply the real migrations. Docker and the .NET SDK are required; tests do not use the development database. The first run downloads the SQL Server image.

The [browser smoke suite](browser-tests.md) additionally requires the compiled frontend and Playwright Chromium. Run it separately using that guide; a whole-solution `dotnet test` runs both suites.

## Migrations

```powershell
dotnet tool restore
dotnet ef migrations add DescriptiveName --project api/TimeNest.Api --output-dir Data/Migrations
dotnet run --project api/TimeNest.Api -- --migrate
```

The migrate/seed switches are restricted to Development. Production migrations will be a controlled deployment step in the Azure milestone.

## Stop local SQL Server

```powershell
docker compose stop
```

This preserves the named data volume. Do not delete it to troubleshoot an unrelated application problem.

## Accounts

Run the setup script again after pulling the accounts PR to apply the Identity migration. Open /account/register, use a fictional email and a 12–128 character password, then open the confirmation link in the newest JSON message under api/TimeNest.Api/.local/mail. This mailbox is local, ignored by Git and never served over HTTP. Treat its links as credentials and do not share or commit it. Forgotten-password and resend-confirmation flows use the same mailbox.

The API provides GET /api/account/me and /api/account/csrf, plus POST register, login, logout, confirm-email, resend-confirmation, forgot-password and reset-password under /api/account. Mutations require the antiforgery cookie and X-XSRF-TOKEN header, including anonymous registration/login. Angular obtains a fresh token before each mutation and uses HttpClient's normal XSRF handling. Tokens are refreshed against the current identity after login/logout.

Local email links default to http://localhost:4200; Accounts:PublicOrigin may override this trusted origin. Outside Development the local sender is disabled and email-dependent account endpoints return 503 until a real delivery implementation is configured. No email is sent to external recipients by this demo setup. See [the account decision](decisions/002-accounts.md) for deployment requirements.

## Business profiles

A verified account can create one fictional business at /business. Name, address, city and explicit map coordinates are required; coordinates drive nearby search. GET /api/business returns only the caller's profile (or JSON null). POST creates a profile and PUT edits it, with antiforgery protection. The server assigns ownership and demo status; callers cannot set either.

A filtered unique SQL index enforces one business per owner even for concurrent requests. Existing seeded businesses retain null owners and cannot be claimed through this API. PUT requires the base64 version returned by GET; stale edits return 409. Reload the profile explicitly before retrying so another edit is not silently overwritten. Business deletion and owner transfer are outside this MVP slice.
## Demo vacancy publishing

Open /business/vacancies after creating a profile. Publish, edit and cancel fictional openings; the customer search reads the same SQL records. Only future Available slots can be edited or cancelled. Held/booked slots are rejected rather than changing a reservation's details. Cancellation retains the row, status and UTC cancellation timestamp; repeated cancellation is harmless.

GET /api/business/vacancies lists only the caller's slots (page 1–10000, pageSize 1–50; default 12), with future dates first. POST publishes, PUT /{id} edits and POST /{id}/cancel cancels. Mutations require authentication and CSRF. Edits/cancellations carry the base64 rowversion returned by the list; conflicts return 409, and another owner's IDs return 404.

Publication fields: title, description, serviceTypeId, date (YYYY-MM-DD), time (HH:mm:ss, whole minutes), durationMinutes (5–480), priceCents (positive integer EUR cents). The server converts Europe/Helsinki calendar input to UTC and rejects past, nonexistent spring-transition, and ambiguous autumn-transition times. Choose an unambiguous time rather than silently choosing a DST offset.

Publishing is limited to demo businesses. All profiles created by this batch are marked demo by the server. Stripe sandbox onboarding is described below; no booking, checkout, charge, refund or real-business publishing is enabled here.

## Stripe sandbox onboarding

The backend provides GET /api/business/payments and POST /api/business/payments/onboarding-link. Both require a signed-in owner; POST also requires the standard antiforgery token. Open /business/payments from either business screen. The Finnish page supports start/resume, incomplete/ready status, signed-out recovery and explicit retries. Existing demo publication remains available independently of onboarding.

Configure a Connect-enabled Stripe sandbox in the Stripe Dashboard. Use only fictional test business information. Store its secret locally with .NET user-secrets under `Stripe:SecretKey` (sk_test_ prefix); do not put it in appsettings, source, screenshots, chat or command output. To avoid storing the key in PowerShell command history:

```powershell
$stripeSecret = Read-Host 'Stripe sandbox secret key' -MaskInput
@{ 'Stripe:SecretKey' = $stripeSecret } | ConvertTo-Json -Compress |
  dotnet user-secrets set --project api/TimeNest.Api
Remove-Variable stripeSecret
dotnet user-secrets set 'Stripe:PublicOrigin' 'http://localhost:4200' --project api/TimeNest.Api
dotnet run --project api/TimeNest.Api -- --migrate
dotnet run --project api/TimeNest.Api
```

The configured origin must be HTTPS, with no path, credentials, query or fragment. Local loopback HTTP is accepted only in Development/Testing. Keep the same sandbox paired with its database; use a separate database when switching Stripe sandboxes. Do not use live keys. No webhook secret or publishable key is needed for this hosted onboarding slice.

GET returns noBusiness, unavailable (no key configured), notStarted, pendingCreation, recoveryRequired, incomplete or ready. Ready requires submitted details, charges enabled, payouts enabled and active transfers from the current Stripe account. Provider failures return 503, never a fabricated ready status. Onboarding status does not enable bookings or payments.

A link is generated just in time for the authenticated owner. It returns to /business/payments?stripe=return; expired/used links return to ?stripe=refresh. Neither query changes account status. The UI offers an explicit continue button to request a fresh link. Never share or store these URLs.

### Recover an uncertain account creation

For v2 attempts younger than 29 days, retry the onboarding POST: it uses the original idempotency key and payload. If Stripe created the account but the response or SQL association failed, the retry recovers that same account. Link failures leave the existing association intact.

After 29 days, automated v2 creation stops. Unresolved attempts created by the older v1 implementation are held for reconciliation immediately; they are never automatically reissued through v2. Pause onboarding requests for the affected business. In the original Stripe sandbox, find the creation request with idempotency key `timenest-connect-v2-{BusinessId in N format}` (`timenest-connect-v1-...` for legacy attempts) and the account with metadata `timenest_business_id` equal to that same 32-character ID. Verify the sandbox, FI/Express account and metadata before linking it. With a backup and a database transaction, update only the matching pending StripeConnections row where AccountId IS NULL to the verified account ID; require exactly one affected row. The unique account-ID index prevents associating one account with two businesses. Resume and confirm GET retrieves the account successfully.

If creation provably never reached Stripe, an operator can reset CreationStartedAt after checking the sandbox request logs and accounts. For a legacy v1 attempt proven to have been rejected before creating an account, also set CreationApiVersion to 2 and snapshot the verified owner email into ContactEmail. Do not do this if a legacy account might exist; associate that verified account instead. If its outcome remains uncertain, leave it pending and investigate; do not delete the row, rotate its key, change sandboxes or create another account. There is deliberately no public endpoint for attaching arbitrary account IDs.

### Validation

The test suite uses a simulated HTTP transport behind the actual Stripe SDK plus a disposable SQL Server. No Stripe credentials are required and no external accounts are created by tests. A real sandbox run on 2026-11-27 verified v2 account creation, hosted onboarding with fictional identity data and Stripe's test bank account, return to TimeNest, and server-verified ready status. After configuring a different sandbox, repeat that check. Also check an early return and fresh-link resume, and verify revoked capabilities no longer show ready; those paths are covered by simulated tests but were not exercised against Stripe in this run. See [ADR 003](decisions/003-stripe-sandbox-onboarding.md).

## Customer Checkout

Apply the migrations, run the API and Angular, and use a verified customer account different from the business owner. Only fictional businesses with ready Stripe sandbox accounts can be booked. The API rechecks the recipient's current capabilities before reservation and before the first Checkout attempt.

- POST /api/bookings with vacancyId reserves an available slot; retries by its customer reuse the active booking.
- GET /api/bookings?page=1 and GET /api/bookings/{id} expose only the current customer's bookings.
- POST /api/bookings/{id}/checkout starts/resumes the same Stripe session.
- POST /api/bookings/{id}/refresh reconciles provider state, then returns the booking.
- POST /api/payments/stripe/webhook accepts Stripe-signed platform Checkout events. It is the only payment mutation exempt from cookie CSRF.

Customer mutations require the normal antiforgery token. Prices, fee, recipient and redirects never come from customer input. Stripe:ApplicationFeeCents defaults to 500; the advertised price must exceed the fee. Checkout is card-only with adaptive pricing disabled so the EUR snapshot remains authoritative. Start Checkout within four minutes of reservation; sessions expire 35 minutes after reservation. Open slots must start more than 40 minutes away.

For local webhook forwarding, install the official Stripe CLI.

With Stripe CLI 1.55.15 (the version verified locally), run `./scripts/listen-stripe-sandbox.ps1`. It uses this project's existing `Stripe:SecretKey` from Development user-secrets, requires `sk_test_`, saves the listener signing secret as `Stripe:WebhookSecret`, and redacts secrets from terminal output. Restart the API after the helper reports that the secret is saved and leave the listener running. It forwards platform Checkout and refund events only, to a loopback endpoint. Stop with Ctrl+C; the helper restores the previous process environment. The saved signing secret remains local for the next session. For a portable CLI installation, pass `-StripeExecutable <path-to-stripe.exe>`; use `-ForwardTo http://localhost:<port>/api/payments/stripe/webhook` for a different local API port. No Dashboard webhook endpoint or public tunnel is created.

For manual configuration instead, select the same sandbox and run:

```powershell
stripe listen --forward-to http://localhost:5080/api/payments/stripe/webhook --events-from '@self' --events checkout.session.completed,checkout.session.expired,checkout.session.async_payment_succeeded,checkout.session.async_payment_failed,refund.created,refund.updated,refund.failed
```

Store the listener's signing secret locally as Stripe:WebhookSecret using a masked prompt and the JSON user-secrets technique above. Do not paste it into chat or commit it. Restart the API after configuration. The webhook validates the original request bytes, signature and timestamp, rejects live/connected-account events, and retrieves the current session and expanded PaymentIntent. Browser query parameters and event names cannot confirm a booking.

A background worker scans durable pending rows every 30 seconds outside Testing. It shares the webhook/refresh transition logic and recovers payments even when the browser never returns or webhook delivery fails. Payment status and vacancy transition commit together. Duplicate/concurrent/out-of-order requests cannot confirm twice or revert a terminal booking. Recovery reads must verify the session identity, sandbox, amount, currency, fee and recipient.

### Uncertain Checkout creation

A missing session ID after a recorded attempt is an uncertain provider outcome, not proof that no payment is possible. Retries reuse the stored request payload, origin, absolute expiry and idempotency key timenest-checkout-v1-{bookingId in N format}. After 23 hours without an association, automatic creation stops and the payment requires recovery. A failed/expired creation request may also require reconciliation if its outcome cannot be recovered within the provider's replay window. Keep the reservation held.

Pause work for that booking. In the same sandbox, inspect its idempotency key and timenest_booking_id metadata, verify the session and all snapshotted payment details, and associate only that verified session with the existing payment row in a transaction. Require exactly one updated row and preserve the unique session/payment-intent indexes. Set status back to Creating so reconciliation retrieves the association. Never delete payment history or create a replacement session for an uncertain attempt. A delayed signed webhook can also recover an unassociated session using its verified provider metadata and snapshot checks.

A reservation with no recorded provider attempt can be released after expiry. Once an attempt exists, only verified expired/unpaid sessions release slots; open, processing, unreachable or mismatched sessions retain the hold. Pressing Back or returning from Checkout does not cancel a payment or free a slot. The cancellation and refund additions are described below.

### Customer payment verification (2026-11-27)

A real local browser run used a verified fictional customer to discover and reserve a payable demo opening, continue to Stripe-hosted sandbox Checkout, pay EUR 45 with Stripe's test Visa, and return to a server-verified Confirmed booking. The server checked the EUR 5 application fee and connected-account recipient. No live payment was made. Webhook signature/duplicate/order/failure behavior was verified in SQL Server integration tests; real Stripe webhook forwarding was not configured for this run. The customer return refresh performed the real reconciliation. Cancellation/refunds, real-provider declines/3DS and a real timed Checkout expiry remain unverified here.
## Cancellation and refund recovery

New reservations snapshot the last-minute policy: customer cancellation before the start does not automatically refund payment. Business cancellation refunds the complete amount, including the fee. The cancellation migration assigns the original policy to existing bookings. Customer and business mutations require ownership and CSRF.

POST /api/bookings/{id}/cancel cancels a confirmed booking. POST /api/bookings/{id}/abandon requests cancellation of an unpaid hold; it does not cancel a payment that won the race. GET /api/business/bookings and /{id} show owned bookings; POST /{id}/cancel closes the appointment and queues its refund.

Refunds are processed every 30 seconds when the sandbox key is configured. Forward refund.created, refund.updated and refund.failed as well as the existing checkout.session events to /api/payments/stripe/webhook, using the signing secret for that endpoint. The webhook retrieves current provider state and checks booking metadata, PaymentIntent, amount, currency and destination-transfer reversal before accepting success. The polling worker provides recovery when a callback is missed, including checks for 35 days after success is first observed because bank failures can arrive later. A long queue or pending period does not shorten that window, and duplicate observations do not extend it. The monitoring migration gives existing successful refunds a full window from migration time.

Queued means the obligation is recorded; Pending means Stripe has not completed it. Succeeded means Stripe reports successful processing, not a promise that the customer bank has already posted the credit. Failed and RecoveryRequired need operator attention. Cancellation remains recorded regardless of refund progress. No provider error body, payment URL or secret is logged.

The create request uses one persisted attempt and stable key. An unknown attempt older than 23 hours is never blindly recreated. Inspect the sandbox payment and its refunds in Stripe: compare the exact PaymentIntent, booking metadata, EUR amount and transfer/fee reversal. If the existing refund is found, resend its signed refund.created or refund.updated event to recover the association. Never clear the attempt or invent a new key to bypass ambiguity. Failed refunds and manual replacements require an explicit recovery decision preserving the old history; this demo does not provide an operator retry UI or automated replacement refund. Keep unresolved obligations visible.

Stripe can hold card refunds pending when the available balance is insufficient; cancellation must not label these completed. For local failure and race coverage, run dotnet test against the SQL Server test container. No live payments are enabled.

### Verified sandbox cancellation and refund

On 2026-11-28, the migration preserved the original full-refund-before-start policy on the previously paid EUR 45 sandbox booking. In the real browser, its fictional business owner opened the owned booking, reviewed the full-refund confirmation, and cancelled it. The UI first displayed a queued refund. The actual hosted background worker then submitted the Stripe sandbox refund with destination-transfer reversal and application-fee refund; the UI subsequently displayed a verified successful EUR 45 refund, including the EUR 5 fee. Desktop and 390-CSS-pixel mobile layouts were inspected. No real money moved.

The new no-automatic-refund customer policy, unpaid cancellation/payment races, provider failures, duplicate callbacks and refund-state failures are covered by automated SQL Server/SDK and Angular tests. Real Stripe webhook forwarding, actual bank settlement and real-provider delayed failures remain unverified; the actual sandbox run exercised worker-driven recovery without a browser return.

## Booking notification mailbox

Apply migrations before starting the API. Verified booking confirmation, paid cancellation and refund outcomes create durable customer/business notification records. The Development worker checks every five seconds and processes up to 20 messages per pass. It writes JSON to `api/TimeNest.Api/.local/mail/notifications/{notificationId in N format}.json`, outside the web root and ignored by Git. These are local artifacts, not delivered internet emails. No credentials are needed. Account verification messages remain in the parent mailbox directory.

Messages include Finnish subject/body, the snapshotted verified recipient address, event time and booking link. `Accounts:PublicOrigin` supplies the trusted frontend origin (default `http://localhost:4200`); HTTPS or local loopback HTTP is accepted, without credentials, path, query or fragment. Do not serve or commit mailbox files. Historical bookings are not backfilled.

Each attempt has a two-minute SQL lease and a 30-second send timeout. A failed attempt retries after 30, 60, 120 and 240 seconds; five attempts end in Failed. An expired lease is reclaimable, including after restart. The fifth abandoned lease becomes Failed instead of remaining pending forever. Earlier pending messages block later messages for that booking/recipient; other bookings can continue. Failed and Unavailable are terminal email states and do not hide inbox records. Outside Development the local sender is disabled and no attempts are consumed.

For local troubleshooting, inspect Notifications by ID for EmailStatus, EmailAttempts, NextAttemptAt and LeaseExpiresAt. Logs contain safe IDs, not addresses or message content. Fix disk permissions, available space or trusted-origin configuration first. Wait for any lease to expire. To retry an exhausted message, an operator may reset only that verified Failed row to Pending, EmailAttempts = 0 and NextAttemptAt = current UTC time in a database transaction. Preserve its ID, recipient and message snapshot. A matching final mailbox file is reused after a lost acknowledgement; a mismatching file causes an honest failure and needs inspection. Never delete booking/payment history or generate a replacement ID as a retry. This is an operator procedure, not a public API.

The local file sender deduplicates concurrent writes through atomic rename. This does not establish exactly-once delivery for a future real email provider. Real provider delivery, Azure hosting, email bounce handling and operator UI remain separate work. See [ADR 006](decisions/006-booking-notifications.md).

## Signed-in notification inbox

Open `/notifications` from the account, booking or business navigation. Customers and business owners see their own messages, newest first, with 20 per page and an unread count. The booking link opens the current owned booking details; a historical notification is not a replacement for current payment/refund status. Marking read is explicit and independent of email delivery. An expired session clears the private list and offers sign-in. No historical booking backfill is performed.

`GET /api/notifications?page=1` is authenticated and returns only display fields, total/unread counts and paging metadata. `POST /api/notifications/{id}/read` requires the existing CSRF flow and recipient ownership; it preserves the first read timestamp and returns 404 for another recipient or an unknown ID. Responses are not cacheable.

### Verified notification flow (2026-11-28)

A new fictional EUR 45 booking was paid through real Stripe-hosted sandbox Checkout. Server reconciliation recorded confirmation messages for its customer and owner; the running Development worker wrote both local mailbox files. The customer opened the actual inbox and marked the confirmation read. The owner then cancelled through the owned API, producing cancellation messages with a queued refund. The real refund worker completed the full sandbox refund, including the EUR 5 platform fee, and produced refund-success messages. Exactly six local artifacts were present: one per recipient and event. No live money moved or real email provider was used.

The customer inbox displayed the three events in reverse order, preserved the read marker and linked to current booking details. Desktop and 390-pixel mobile layouts were inspected; mobile had no horizontal overflow. Automated SQL Server tests cover concurrency, rollback, retry/lease recovery, failures and API ownership; Angular tests cover read failures, session expiry, paging and safe text rendering. Real webhook forwarding and real internet email delivery remain unverified and out of this step's scope.

### Sandbox failure verification follow-up

The later 2026-11-28 run adds real webhook forwarding, hosted decline/3DS and unpaid-abandonment evidence. See [sandbox failure verification](stripe-sandbox-verification.md) for the exact tested revision, results, repeat steps and remaining limits. The dated records above describe their original runs; their limitations are not a claim that later checks never occurred.
