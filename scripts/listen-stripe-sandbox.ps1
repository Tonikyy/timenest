[CmdletBinding()]
param(
    [string]$StripeExecutable = 'stripe',
    [uri]$ForwardTo = 'http://localhost:5080/api/payments/stripe/webhook'
)
$ErrorActionPreference = 'Stop'
if (!$ForwardTo.IsAbsoluteUri -or !$ForwardTo.IsLoopback -or
    $ForwardTo.Scheme -notin @('http', 'https') -or $ForwardTo.UserInfo -or
    $ForwardTo.Query -or $ForwardTo.Fragment -or $ForwardTo.AbsolutePath -ne '/api/payments/stripe/webhook') {
    throw 'Forward only to a loopback TimeNest webhook endpoint.'
}
$cli = Get-Command $StripeExecutable -CommandType Application -ErrorAction Stop
$project = Join-Path (Split-Path $PSScriptRoot -Parent) 'api/TimeNest.Api'
$events = 'checkout.session.completed,checkout.session.expired,checkout.session.async_payment_succeeded,checkout.session.async_payment_failed,refund.created,refund.updated,refund.failed'
$previousKey = $env:STRIPE_API_KEY
$previousUpdate = $env:STRIPE_NO_AUTO_UPDATE
try {
    $json = & dotnet user-secrets list --project $project --json
    if ($LASTEXITCODE -ne 0) { throw 'Could not read TimeNest Development user-secrets.' }
    try { $settings = ($json | Where-Object { $_ -notmatch '^\s*//' }) -join "`n" | ConvertFrom-Json }
    catch { throw 'Could not parse TimeNest Development user-secrets.' }
    $env:STRIPE_API_KEY = $settings.'Stripe:SecretKey'
    if (!$env:STRIPE_API_KEY -or !$env:STRIPE_API_KEY.StartsWith('sk_test_')) {
        throw 'Configure a TimeNest sandbox secret key in Development user-secrets first.'
    }
    $env:STRIPE_NO_AUTO_UPDATE = '1'
    $output = & $cli.Source listen --events $events --print-secret 2>&1
    if ($LASTEXITCODE -ne 0) { throw 'Stripe could not create a sandbox listener. Check sandbox access and connectivity.' }
    $secret = @($output | ForEach-Object { $_.ToString().Trim() } | Where-Object { $_ -match '^whsec_[A-Za-z0-9]+$' })
    if ($secret.Count -ne 1) { throw 'Stripe did not return exactly one signing secret.' }
    @{ 'Stripe:WebhookSecret' = $secret[0] } | ConvertTo-Json -Compress | & dotnet user-secrets set --project $project | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not save the local webhook signing secret.' }
    Write-Output 'Sandbox signing secret saved locally. Restart the API to load it; leave this listener running.'
    Write-Output 'Forwarding platform Checkout/refund events to the local API. Stop with Ctrl+C.'
    & $cli.Source listen --events $events --events-from '@self' --forward-to $ForwardTo.AbsoluteUri 2>&1 |
        ForEach-Object { $_.ToString() -replace '(whsec_|sk_test_|sk_live_)[A-Za-z0-9]+', '[redacted]' }
    if ($LASTEXITCODE -ne 0) { throw 'Stripe listener stopped with an error.' }
}
finally {
    $env:STRIPE_API_KEY = $previousKey
    $env:STRIPE_NO_AUTO_UPDATE = $previousUpdate
    Remove-Variable json, settings, output, secret -ErrorAction SilentlyContinue
}
