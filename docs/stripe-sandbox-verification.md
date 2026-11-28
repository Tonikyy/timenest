# Stripe sandbox failure verification

Run date: 2026-11-28. Application revision: `3eef000` (PRs #50 and #51, on top of `3baec19`). Personal local Development API, Angular, existing SQL Server database, Stripe CLI 1.55.15 and fictional accounts only. No live payments, cloud resources or internet email were used. New test appointments preserved all existing history.

## Recorded results

| Scenario | Result | Observed evidence |
| --- | --- | --- |
| Missing webhook signature | Fixed and passed | An unsigned JSON POST initially returned HTTP 500 from Stripe SDK signature parsing. PR #51 rejects absent/blank signatures before the SDK; the running API now returns 400. Five SQL integration cases cover absent, empty, whitespace and malformed headers, with no provider calls. |
| Real webhook forwarding | Passed | The helper stored the signing secret locally without printing it. Real platform Checkout completion/expiry and refund-created/updated events reached the API and received HTTP 200. External, wrong-path and query-bearing forwarding destinations were rejected. |
| Hosted card decline | Passed | Stripe's generic-decline card displayed a decline. TimeNest remained Pending with no confirmation; SQL retained an active booking and Held slot, and Stripe reported open/unpaid. |
| Failed 3DS authentication | Passed | The hosted test challenge's Fail action displayed an authentication error. The booking remained Pending with no confirmation. |
| Successful 3DS retry without browser return | Passed | Retried the same Checkout and selected Complete. Browser routing aborted the local booking return; the browser showed ERR_FAILED. Read-only API inspection showed Confirmed at 18:03:02 UTC. The real completed event was received at 18:03:01 UTC and acknowledged with 200 at 18:03:02 UTC. |
| Business cancellation and refund without browser refresh | Passed | The owner cancelled the new 3DS booking through the API. It first showed Cancelled with a queued EUR 45 refund, then Succeeded. Both real refund events received 200. SQL retained the Paid payment and Cancelled booking/slot separately. |
| Unpaid abandonment after decline | Passed | The customer's abandon request expired the real unpaid Checkout. Stripe reported expired/unpaid; SQL retained the cancellation and Expired payment, made the booking inactive and released the slot to Available. The real expired event received 200. |
| Natural Checkout expiry | Passed | A separate untouched session had provider expiry 18:13:29 UTC, 35 minutes after reservation. Before the deadline both Stripe and SQL showed open/unpaid and Pending/Held. The real expired event arrived and received 200 at 18:13:29 UTC. Subsequent reads showed Stripe expired/unpaid, an inactive Expired booking, an Expired payment and an Available slot. No expire/abandon request or clock manipulation was used for this session. |
| Hosted onboarding early return and fresh link | Passed to resume | A new fictional owner reached hosted onboarding, returned early, and remained incomplete. A fresh link reopened onboarding. Stripe contained exactly one account matching that business's metadata; charges/payouts were disabled and transfers inactive. |
| Booking with incomplete onboarding | Passed | A customer reservation for that new business returned HTTP 409 `paymentsUnavailable`. |
| Completed resumed onboarding and later capability revocation | Awaiting manual CAPTCHA | Stripe presented a CAPTCHA after selecting its test phone data. A visible browser was handed to the user. No CAPTCHA bypass or claim of successful revocation testing. |

The polling workers remained enabled throughout. This run proves real signed event delivery and recovery without a browser return; it does not isolate webhook processing from the worker as the sole cause of every transition. Cancellation triggered the refund worker. API setup and state inspection complemented the hosted browser checks; this was not a full customer/owner UI walkthrough.

## Repeat the checks

1. Follow [local setup](local-development.md) using the same database and sandbox. Run `./scripts/listen-stripe-sandbox.ps1`, restart the API after it saves the signing secret, and leave the listener open. Use only fictional verified owner/customer accounts and new payable slots more than two hours ahead. Keep URLs, cookies, keys and mailbox links out of committed evidence.
2. Start a separate EUR 45 Checkout for timed expiry first. Record its provider deadline privately, leave it untouched for the full 35 minutes and check that an open/uncertain session never releases its hold. After actual provider expiry, verify the booking/payment history remains and the slot becomes available. Do not replace this check with a locally advanced clock or an explicit expire request.
3. In another Checkout, use generic-decline card `4000 0000 0000 0002`. Confirm the hosted error and Pending/Held state. Abandon through TimeNest; require provider-confirmed expired/unpaid before observing release.
4. Use 3DS card `4000 0000 0000 3220` in a third Checkout, with a future expiry and arbitrary test CVC. Select Fail and verify no confirmation, then retry the same session and select Complete. Prevent the local return from loading, without altering Stripe's payment requests or responses. Check confirmation through a read-only endpoint and the listener's 200 response.
5. Cancel that paid booking as its business owner. Observe Queued then Succeeded for the full refund, and successful real refund event delivery. Do not delete or replace its paid record to represent the refund.
6. For onboarding, use a separate fictional business. Return early, request a fresh link and confirm the original account is reused. Complete any CAPTCHA personally. Use Stripe's provided test data; verify ready before attempting a documented capability-blocking scenario. Initial incomplete onboarding is not evidence of revocation after readiness.

The test cards and challenge controls are documented in [Stripe payment testing](https://docs.stripe.com/testing). See [Connect testing](https://docs.stripe.com/connect/testing?accounts-namespace=v2) and [verification state testing](https://docs.stripe.com/connect/testing-verification?accounts-namespace=v2) for account test data and capability-blocking tokens. Sandbox behavior can permit actions despite inactive capabilities, so inspect TimeNest's own server-side refusal as well. [CLI listener documentation](https://docs.stripe.com/cli/listen) describes local event forwarding.

## Confidence and limits

The full SQL Server integration suite passed locally: **135 tests**, including the five new malformed-signature cases. PRs #50 and #51 also passed API tests, Angular build/tests, browser smoke and package smoke in CI. Existing SQL tests cover duplicate/out-of-order events, lost creation responses, provider mismatches, uncertain holds, ownership and refund recovery; those use simulated provider transport.

The observed hosted decline, failed/successful 3DS, safe abandonment, natural expiry and real event delivery provide useful local-demo confidence beyond those simulations. They do not establish live-money readiness, bank settlement, real delayed refund failure, production webhook retries, accessibility or an unfamiliar user's complete journey. Keep outstanding checks explicit in the [demo checklist](demo-checklist.md).
