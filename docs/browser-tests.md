# Local browser smoke tests

These tests run the compiled Angular app and real ASP.NET Core endpoints through Kestrel on an ephemeral loopback port, with a disposable SQL Server container. They do not connect to the local demo database, read Development user-secrets, or contact Stripe. Email verification uses genuine Identity tokens captured by an in-memory test mailbox. External browser requests are blocked.

With Docker running, .NET 10, Node 24 and PowerShell 7 installed, run from the repository root:

```powershell
npm --prefix web ci
npm --prefix web run build
dotnet build tests/TimeNest.BrowserTests --configuration Release
./tests/TimeNest.BrowserTests/bin/Release/net10.0/playwright.ps1 install chromium
dotnet test tests/TimeNest.BrowserTests --configuration Release --no-build
```

Stop the Angular dev server before `npm ci` on Windows. On Linux, install browser system dependencies with `install --with-deps chromium`. CI runs this suite in the `browser-smoke` job. Run the API suite independently with `dotnet test tests/TimeNest.IntegrationTests`; running `dotnet test` for the whole solution also requires the frontend build and Chromium above.

Each publishing desktop/mobile case creates a fictional owner through the UI, verifies email, signs in, creates a business, publishes and edits an opening, then finds it from a separate visitor session. It checks the sign-in requirement for reservation and business management, cancels the unbooked opening through the owner UI, verifies it disappears from customer search, and signs out. Discovery must fit both 1280- and 390-pixel widths. Failed API calls are not replaced with fake successful responses.

The account journey runs at 1280 and 320 pixels. It checks invalid-field focus and error descriptions, registration, rejection of unverified sign-in, resending confirmation, genuine mailbox verification/reset links, removal of bearer tokens from the address bar, password recovery, revocation of an existing session, rejection of reused reset links and the old password, successful new-password sign-in, long-email reflow, and logout. It uses keyboard submission as well as pointer navigation.

The navigation journey runs at 1280 and 320 pixels. It checks descriptive page titles, heading focus, keyboard access to the content skip link on a nested route, next-field Tab order, client navigation, browser Back and preservation of field focus during query-only navigation. The [recorded walkthrough](usability-walkthrough.md) also covers manual discovery, booking and inbox checks.

This suite does **not** cover hosted Stripe Checkout, payment confirmation, paid cancellation/refunds, notification delivery, geolocation permissions, a full keyboard/screen-reader audit, or browser engines other than Chromium. Existing SQL Server/Angular tests cover payment state transitions and recovery; actual Stripe sandbox verification remains a separate manual run. Browser smoke passing is not proof of live-payment readiness.

No screenshots or network traces are recorded by default, so account passwords, cookies and verification links are not uploaded as CI artifacts. Test containers and browser/server instances are disposed after each suite.
