# Local demo readiness

The core publish → discover → pay → confirm → cancel → refund journey is implemented. A successful Stripe sandbox payment was recorded on 2026-11-27; business cancellation, full sandbox refund and notifications were exercised on 2026-11-28. See [recorded verification](local-development.md). This is a working local demo, not a live-money pilot or public deployment.

The [2026-11-28 merged-main QA run and Finnish demo recording](local-demo-qa.md) adds fresh automated checks, two paid sandbox journeys and genuine local-mailbox account verification/recovery. Its readiness decision is limited to a guided local demonstration.

## What is covered

| Area | Evidence | Remaining limit |
| --- | --- | --- |
| Accounts, verification/password recovery, publishing, editing, discovery, unbooked cancellation | Real Angular/API/SQL browser journeys at desktop and mobile widths | Chromium only; hosted payment remains a separate check |
| Keyboard navigation, form errors, narrow layouts, cancellation focus | Browser/component regressions and [recorded local walkthrough](usability-walkthrough.md) | Screen-reader, zoom/forced-color and unfamiliar-participant checks remain |
| Reservation, ownership, concurrency, payment and refund recovery | SQL Server integration tests and Angular tests | Simulated provider transport does not prove hosted Stripe behavior |
| Hosted onboarding, payment, full refund | Recorded real Stripe sandbox runs with fictional data | Not repeated automatically in CI |
| Hosted decline, failed/successful 3DS, natural expiry, unpaid abandonment and real webhook delivery | [2026-11-28 failure verification](stripe-sandbox-verification.md), including confirmation/refund without browser return | Workers remained enabled; this does not isolate webhook-only processing |
| Onboarding early return/resume and later card capability loss/restoration | Real hosted sandbox onboarding, provider state reads and server-side reservation/Checkout refusal | Regulatory verification blocks and payout-only capability loss were not exercised |
| Booking/cancellation/refund notifications | SQL lease/retry tests, Angular inbox tests and recorded worker/mailbox run | No internet email provider or operator UI |
| Combined package | Windows/Linux build and HTTP smoke, including database-unavailable readiness | Not deployed to Azure |
| Expired discovery samples | Repeatable additive seed and SQL preservation test | Unowned sample businesses cannot accept payments |

Run the [API/Angular checks](../README.md#verify), [browser suite](browser-tests.md) and optional [package smoke](local-demo.md) before a demonstration. CI should be green for the revision being shown. A passing browser smoke covers its listed journey only; it must not be reported as a Stripe payment test.

## Prepare a demonstration

1. Use the personal checkout, Docker/SQL Server and local configuration from [setup](local-development.md). Keep the existing database paired with its Stripe sandbox. Use two browser profiles or a private window to separate owner and customer sessions.
2. Register fictional owner/customer accounts and use the private local mailbox to verify them. The local demo retains registration; pre-created accounts are a future hosted-demo decision. Never commit passwords, verification links, cookie exports or mailbox files.
3. Create an owner-managed fictional business at a known Helsinki location and check its sandbox onboarding status. Publish a new opening at least two hours ahead and priced at EUR 45. The application requires more than 40 minutes before the appointment and a price above its platform fee. Seeded unowned businesses are discovery examples, not payable businesses.
4. If only discovery samples have expired, run `dotnet run --project api/TimeNest.Api -- --seed-demo`. It appends samples without changing existing appointments/history. Do not reset the database to refresh dates. Create an owner's new payable appointment through the business UI.
5. Start both dev servers, or use the combined package with both trusted frontend origins set as documented. Complete/reconcile pending Checkout attempts before changing frontend ports. Check API readiness and choose the same frontend origin in both browser sessions.

## Rehearse the paid journey

- [ ] Customer finds the owner's new opening using location, service and date filters, then reserves it. Start Checkout within four minutes and use only Stripe-provided sandbox card data.
- [ ] Return to TimeNest and wait for server-verified confirmation. Verify the owner sees the booking and both accounts receive confirmation in the inbox and local notification mailbox.
- [ ] Business cancels the paid booking. Show the separate cancellation and refund statuses; wait for verified full refund, including the platform fee. Verify both recipients' cancellation/refund messages.
- [ ] On another new paid sandbox booking, rehearse customer cancellation: the snapshotted new policy gives no automatic refund. Make the policy visible before payment; do not reuse an older booking carrying the original full-refund policy as evidence of the new policy.
- [ ] Rehearse an unpaid abandonment separately. Do not assume that closing a browser or reaching a local deadline proves payment is impossible. Provider reconciliation controls release.
- [ ] At desktop and mobile widths, check the paid-booking details and inbox; test keyboard focus and error recovery. The automated publishing smoke does not cover those screens.

Keep run notes with date, revision and pass/fail/untested outcomes, without secrets or personal details. These boxes are a repeatable rehearsal checklist, not a claim that the current session executed them.

## Remaining local verification

The [sandbox failure-path run](stripe-sandbox-verification.md) records the tested revision, observed results and repeat procedure. Remaining checks are:

- Real delayed refund failure and production webhook retry delivery remain beyond the recorded sandbox run. Automated SQL tests cover the application's failure/retry transitions with simulated provider transport.
- The [agent-operated keyboard/accessibility walkthrough](usability-walkthrough.md), including local-mailbox verification and password recovery, is recorded. Still run an unfamiliar-person session and real screen-reader/zoom checks; automated scans and viewport checks are not a full usability audit.

These checks may reveal fixes; keep them in separate PRs with the observed failure and evidence. An operator recovery UI is still absent. Existing manual recovery procedures remain in [local development](local-development.md); operational tooling is required before a real pilot, not a reason to add cloud services to this local demo.

## Deferred scope and old issues

Azure, public hosting, live payments, real email, saved-search alerts and calendar/staff integrations remain deferred. Address autocomplete/map search is also not implemented: the current UI offers preset areas or browser geolocation, and the owner enters coordinates. This is sufficient for a controlled local demo; easier location entry is a usability follow-up, not an existing feature.

Many original issues remain open and contain superseded technology choices. Use the [MVP](mvp.md) and [ADRs](decisions/README.md) for scope: cookies/ASP.NET Core Identity replace the old MSAL assumptions, and the combined local package replaces immediate Azure hosting. Open issue count is not a count of missing demo features. In particular, #30 onboarding and #41 transactional notifications have landed; #11–15/#20 cloud work and #21–23 saved-search infrastructure are deferred. Reconcile issue acceptance criteria separately instead of treating an old issue title as authorization to provision resources.
