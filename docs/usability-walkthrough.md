# Local usability and accessibility walkthrough

## Recorded run — 2026-11-28

This was an agent-operated walkthrough of the local demo in Chromium on Windows, using real Angular/API/SQL responses and fictional accounts. It was not an unfamiliar participant study or a WCAG conformance certification. No cloud resources, real email delivery or new Stripe Checkout/payment were used.

Baseline: `6bd94c487545329b389772b4d6762bb8dc0f27ad`. Account recovery fixes: [#53](https://github.com/Tonikyy/timenest/pull/53); navigation: [#54](https://github.com/Tonikyy/timenest/pull/54); discovery: [#55](https://github.com/Tonikyy/timenest/pull/55); cancellation focus: [#56](https://github.com/Tonikyy/timenest/pull/56). Final implementation revision: `34f904a75e659f537405b5e2413b8e09a88ec3c6`. The PRs are stacked in that order; this record does not imply they are merged.

## Journeys and results

| Journey | Observed result |
| --- | --- |
| Register → unverified login → resend → local mailbox confirmation → login | Passed through the real UI. Unverified login was rejected; the confirmation link worked and its token left the address bar. |
| Forgot password → genuine local mailbox reset → login | Passed. The old password failed, the new password worked, an existing session was revoked, and reusing the reset link produced a visible error with a recovery route. |
| Empty account form and long email | Initially failed: errors were not associated with fields, focus stayed on submit, and a long email overflowed at 320 pixels. Fixed; desktop/320-pixel browser regressions passed. |
| Page changes and repeated navigation | Initially failed: all pages retained the homepage title and navigation left focus on the body. Fixed; keyboard skip, Enter, subsequent Tab order, browser Back, titles and query-only focus preservation passed in both viewport cases. |
| Publish → edit → discover → remove an unbooked opening | Existing complete UI journey passed again at 1280 and 390 pixels against a disposable SQL Server. Owner business/profile/opening/payment-status screens were also inspected in the persistent local demo. |
| Discovery and appointment details | Card text contrast and the service filter group's semantics were corrected. At 1280/390/320 pixels there was no horizontal overflow. Enter opened the native dialog, Escape closed it and returned focus to its opening button; Tab reached its controls without focusing background page controls. |
| Cancellation confirmation | Initially failed: removing its trigger left focus on the body. After the fix, keyboard open → keep → reopen worked at 1280 and 320 pixels. Confirming one new unpaid hold released it and focused the displayed cancelled status. No Checkout was started. |
| Cancellation failure/retry | Angular regression preserved the pending booking and confirmation after a simulated 503, focused the error, then focused the updated status after a successful retry. This was not a simulated successful response in the manual walkthrough. |
| Existing paid/cancelled booking and notification inbox | Real fictional refund history and inbox were read at 1280 and 320 pixels. Cancellation, refund and demo notices remained distinct and readable. Historical transactions were not modified. |

The original SVG logo, font families and brand palette remain in use. Narrow screenshots of the account, discovery card, inbox and cancelled booking were inspected locally. They are not committed; no passwords, cookies, bearer links, raw mailbox files or network traces belong in review artifacts.

## Automated evidence and its limits

- Production Angular builds and formatting passed. All 79 Angular tests passed after the final focus change. The first default-parallel local Vitest run timed out starting its workers before executing any tests; rerunning with one worker passed. This was a local runner setting, not a committed change to test configuration.
- All six Chromium browser cases (publishing, account recovery, navigation; two widths each) passed together after the account/navigation changes. Expanding the suite exposed a test-host port collision; explicit ephemeral loopback binding fixed it. Browser tests use real Identity tokens and disposable SQL, block external browser traffic, and do not use Development secrets. See [commands and coverage](browser-tests.md).
- Local axe-core **4.14.1**, using `wcag2a`, `wcag2aa`, `wcag21aa` and `wcag22aa` tags, reported zero violations on the inspected states. Account forms, owner management, customer bookings/refund detail and inbox were checked at 1280 and 320 pixels; discovery additionally at 390. Reset/confirmation scans without a token covered the missing-link state; successful token flows were exercised separately above.
- Discovery retained automated `color-contrast` results needing manual review because of its hero gradient and select background images. Actual CSS colors give at least **5.47:1** for body text against the darkest hero endpoint, **7.20:1** for purple text there, and **12.63:1** for select text on white. Corrected card labels measure **10.83:1** or better across all four category backgrounds. The former named generic filter container now exposes a group, clearing its ARIA uncertainty.
- A zero-violation scan only covers the rules and rendered states examined. It does not prove every WCAG criterion or dynamic state. A 320 CSS-pixel viewport checks narrow reflow; actual 400% browser zoom, text-spacing overrides, forced colors, screen-reader announcements and Firefox/WebKit were not tested.

The changed behaviors have sufficient evidence for this controlled local demo: real email-token journeys, focused regressions, actual keyboard actions and inspected narrow layouts. Independent assistive-technology and participant checks remain before claiming broader usability/accessibility readiness. The relevant criteria include [error identification](https://www.w3.org/WAI/WCAG22/Understanding/error-identification.html), [focus order](https://www.w3.org/WAI/WCAG22/Understanding/focus-order.html) and [reflow](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html).

## Repeat before a demonstration

1. Follow [local setup](local-development.md) and run the [browser suite](browser-tests.md). Use fictional customer/owner accounts and private mailbox access; do not clear the existing database to prepare a run.
2. Register a fresh customer. Try login before verification, resend the link, verify from the local mailbox, then sign in. Request a reset, use its real mailbox link, check old-password and reused-link rejection, and verify a previously open authenticated session is revoked on reload.
3. At desktop and 320 CSS pixels, submit an empty account form and correct it using the keyboard. Check the error announcement/description, first-invalid-field focus, visible focus and long-email wrapping. Check page titles, the content skip link and browser Back.
4. Find an opening, open/close its details with Enter/Escape, and inspect the price, time zone, demo notice and cancellation policy. If testing a hold, use a new unpaid reservation, keep it once, then explicitly abandon it and verify release. Paid cancellation/refund rehearsal remains in the [demo checklist](demo-checklist.md).
5. Inspect business management, customer booking/refund details and the inbox at narrow and desktop widths. Record each route/state, revision, browser, pass/fail and any untested scenario. For axe scans, keep the pinned tool local and retain rule IDs/selectors only; do not save field values, tokens or full DOM/network captures.

## Next human checks

Ask someone unfamiliar with TimeNest to find a suitable opening, explain the cancellation policy before payment, verify their fictional account, recover their password, and find the booking/refund message without coaching. Record where they hesitate and whether task completion required help. Provide the local mailbox as part of this controlled demo; it is not a pilot email experience.

Separately test these journeys with a screen reader and keyboard, actual zoom/text-spacing settings, forced colors and additional browser engines. Easier owner location entry remains a known usability follow-up: the demo currently requires coordinates. Real email and operator recovery tooling remain pilot work, as described in the [MVP](mvp.md).
