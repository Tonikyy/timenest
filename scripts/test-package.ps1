[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$package = Join-Path $repo '.local/package'
if (!(Test-Path (Join-Path $package 'wwwroot/index.html'))) { throw 'Run scripts/package-demo.ps1 first.' }
$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
$listener.Start()
$port = $listener.LocalEndpoint.Port
$listener.Stop()
$origin = "http://127.0.0.1:$port"
$settings = @{
    ASPNETCORE_ENVIRONMENT = 'Production'
    DOTNET_ENVIRONMENT = 'Production'
    ConnectionStrings__TimeNest = 'Server=127.0.0.1,1;Database=Unavailable;User ID=test;Password=not-a-real-secret;Encrypt=True;TrustServerCertificate=True;Connect Timeout=1'
    Stripe__SecretKey = ''
    Stripe__WebhookSecret = ''
    Logging__LogLevel__Default = 'Warning'
}
$previous = @{}
$process = $null
try {
    foreach ($key in $settings.Keys) {
        $previous[$key] = [Environment]::GetEnvironmentVariable($key)
        [Environment]::SetEnvironmentVariable($key, $settings[$key])
    }
    $start = @{
        FilePath = 'dotnet'; ArgumentList = @('TimeNest.Api.dll', '--urls', $origin)
        WorkingDirectory = $package; PassThru = $true
        RedirectStandardOutput = (Join-Path $repo '.local/package-smoke.stdout.log')
        RedirectStandardError = (Join-Path $repo '.local/package-smoke.stderr.log')
    }
    if ($IsWindows) { $start.WindowStyle = 'Hidden' }
    $process = Start-Process @start
    $ready = $false
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        if ($process.HasExited) { throw 'Packaged API exited before becoming live.' }
        try {
            $response = Invoke-WebRequest "$origin/health/live" -TimeoutSec 2 -SkipHttpErrorCheck
            if ($response.StatusCode -eq 200) { $ready = $true; break }
        } catch { }
        Start-Sleep -Milliseconds 500
    }
    if (!$ready) { throw 'Packaged API did not become live.' }
    foreach ($path in @('/', '/notifications', '/bookings/example', '/account/confirm?code=example')) {
        $response = Invoke-WebRequest ($origin + $path) -SkipHttpErrorCheck
        if ($response.StatusCode -ne 200 -or $response.Content -notmatch '<app-root') { throw "SPA route failed: $path" }
        if ($response.Headers['Cache-Control'] -notcontains 'no-store') { throw "Shell must not be cached: $path" }
    }
    $html = (Invoke-WebRequest $origin).Content
    $script = [regex]::Match($html, 'src="(main-[^"]+\.js)"').Groups[1].Value
    if (!$script -or (Invoke-WebRequest "$origin/$script").StatusCode -ne 200) { throw 'Angular bundle is missing.' }
    foreach ($path in @('/api/unknown', '/health/unknown', '/missing.js', '/appsettings.json')) {
        $response = Invoke-WebRequest ($origin + $path) -SkipHttpErrorCheck
        if ($response.StatusCode -ne 404 -or $response.Content -match '<app-root') { throw "Unexpected fallback: $path" }
    }
    $response = Invoke-WebRequest "$origin/api/notifications" -SkipHttpErrorCheck
    if ($response.StatusCode -ne 401) { throw 'Private API must require login.' }
    $response = Invoke-WebRequest "$origin/health/ready" -SkipHttpErrorCheck -TimeoutSec 10
    if ($response.StatusCode -ne 503) { throw 'Readiness must fail honestly without the database.' }
    Write-Output 'Package smoke passed: SPA, assets, protected API, 404 boundaries and database-unavailable readiness.'
} finally {
    if ($null -ne $process -and !$process.HasExited) { Stop-Process -Id $process.Id }
    foreach ($key in $previous.Keys) { [Environment]::SetEnvironmentVariable($key, $previous[$key]) }
}
