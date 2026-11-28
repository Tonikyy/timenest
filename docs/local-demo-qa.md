# Local demo QA and recording — 2026-11-28

## Readiness decision

Ready for a **guided local demonstration** using fictional accounts and Stripe sandbox payments. This run found no new blocking application defect in the exercised journeys. It is not evidence of public deployment, live-payment readiness or complete accessibility conformance.

Tested merged revision: `6a268450179d284b390c7fdcdb9feb8705d54039` (PRs #53–#57 merged). Windows, Chromium, local Angular/API/SQL Server and the existing personal Stripe sandbox were used. Existing booking/payment history was preserved; new fictional appointments and accounts were added. No employer resources, cloud hosting or internet email provider were used.

## Fresh automated checks

| Check | Result | Boundary |
| --- | --- | --- |
| Angular production build and Prettier | Passed | Build/format verification, not a usability assessment |
| Angular tests | 79 passed, 9 files | One local Vitest worker to avoid the previously observed worker-startup issue |
| API integration tests | 135 passed | Disposable SQL Server; provider transport simulated by the tests |
| Chromium browser suite | 6 passed | Publishing, account recovery and navigation at desktop/mobile widths; real API and disposable SQL |

The test projects were rebuilt in Release with `-p:BuildProjectReferences=false` against the already-built unchanged API, then run with `--no-build` to avoid replacing the running local API executable on Windows. The frontend was rebuilt before the browser suite. Test data did not replace the persistent demo database.

The combined-package smoke was **not rerun locally** during recording. The reviewed stack head `0dfa3f221ee8d85e8c796abf1e6785cede9d08fb` has the same Git tree as the tested merged revision. Its [API workflow](https://github.com/Tonikyy/timenest/actions/runs/46182131713) and [Web workflow](https://github.com/Tonikyy/timenest/actions/runs/46182131707), including the package checks recorded during review, passed. This is inspected CI evidence, not a fresh local package run.

## Fresh real-service walkthrough

| Journey | Observed result |
| --- | --- |
| Owner publishes a new EUR 45 opening | Passed through the UI with the existing fictional, sandbox-ready business. |
| Customer filters by service/date, opens details and reserves | Passed through the UI. The price and last-minute cancellation policy were visible before Checkout. |
| Hosted sandbox payment | Passed with Stripe's published test card. TimeNest reached server-verified `Confirmed`; the owner saw the paid booking. A signed Checkout completion event returned HTTP 200. |
| Business cancels the paid booking | Passed through the UI. Cancellation and refund remained separate records; the full EUR 45 refund, including the EUR 5 platform fee, reached `Succeeded`. Real refund events returned HTTP 200. |
| Notifications | Customer and owner each received confirmation, cancellation and refund inbox items. All six corresponding local notification emails were written. Marking the customer's refund notification read persisted after reload; its link opened the cancelled/refunded booking. |
| Declined payment, then retry | A separate real Checkout attempt returned Stripe HTTP 402 and left TimeNest `Pending` with no confirmation timestamp. Retrying the same Checkout with the successful test card reached `Confirmed`. See the assertion limitation below. |
| Customer cancels that second paid booking | Passed through the UI. The booking became `Cancelled`, cancellation actor was `Customer`, refund amount was zero and no refund record was created under `LastMinuteNoRefund`. |
| Registration and email verification | Passed with a new fictional account. Empty submission focused the email field. Login was rejected before verification; a genuine local-mailbox link confirmed the email and login then succeeded. |
| Password recovery | Passed through the UI and a genuine local-mailbox reset link. The old password failed and the new password succeeded. Confirmation/reset query tokens were removed from the address bar. |

The first paid journey was UI-driven from publication through refund. Existing owner/customer sessions were established through the real login API for recording setup. The second opening/reservation/Checkout was created through the real API; hosted decline/retry and customer cancellation were then exercised in the browser. The video does not show that second setup as a separate UI publication journey.

The decline script expected a particular Finnish error sentence and timed out because that locator did not match the hosted page. The provider's HTTP 402 and the unchanged pending booking were observed; **the exact visible decline wording was not verified in this run**. The successful retry was verified. The earlier [sandbox failure-path run](stripe-sandbox-verification.md) remains the evidence for the wider hosted decline/3DS/expiry cases; those cases were not all repeated here.

## Finnish demo video

The local recording covers discovery, owner publication, reservation, sandbox payment, business cancellation/full refund, inbox notifications, customer cancellation without automatic refund, registration/verification and password recovery. It uses Finnish captions with no narration. Waiting time is trimmed; screen outcomes come from the real application and sandbox, not mocked successful responses.

The MP4 and companion Finnish subtitles are local ignored artifacts under `output/playwright/demo/` (`TimeNest-esittely-fi.mp4` and `TimeNest-esittely-fi.srt`). They are delivered separately from Git. Viewport-only recording excludes browser chrome; passwords stay masked and private mailbox/Checkout links are not included in the captions. The business onboarding status is shown, but the full hosted onboarding process is not replayed in this video.

## Before showing it to someone

- Prepare fresh, future-dated payable openings and keep the existing database paired with its sandbox. Old appointments naturally disappear from discovery.
- Use separate owner/customer sessions, keep the API, frontend, SQL Server and sandbox webhook listener running, and check readiness. Follow the [presenter checklist](demo-checklist.md).
- Explain that this is a guided local demo with test money and a local mailbox. An external tester cannot simply open a public link or receive real verification email yet.
- Ask an unfamiliar participant to find/book an opening and explain the price and cancellation rule in their own words. Observe where they hesitate before expanding scope.

Actual screen-reader use, browser zoom/text-spacing/forced-colors checks and other browser engines remain unverified. The [earlier accessibility walkthrough](usability-walkthrough.md) and fresh browser suite cover specific keyboard and narrow-layout behavior, not a full audit. Easier business location entry is still a usability follow-up.

A real pilot still needs a separately agreed hosting budget and personal deployment, real email delivery, live payment/business readiness, and operator recovery tooling. Real delayed-refund failure and production webhook retry delivery remain unverified. These are pilot boundaries, not reasons to provision cloud resources for this local demonstration.

## Review confidence

**Is this feature tested well enough that we can be confident it works?** Yes, for the guided local demo journeys listed above: fresh SQL/API, component and browser regressions are backed by genuine sandbox payments/refund and local-mailbox account flows. Confidence is scoped to those observations and the stated limits. This documentation-only change records evidence and corrects stale setup claims; it changes no product behavior.
