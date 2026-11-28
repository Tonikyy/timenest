[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$destination = [IO.Path]::GetFullPath((Join-Path $repo '.local/package'))
# Only remove the fixed generated output inside this checkout.
$rootPrefix = [IO.Path]::GetFullPath($repo) + [IO.Path]::DirectorySeparatorChar
if (!$destination.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unexpected package directory.' }
if (Test-Path -LiteralPath $destination) { Remove-Item -LiteralPath $destination -Recurse -Force }
New-Item -ItemType Directory -Path $destination -Force | Out-Null
Push-Location $repo
try {
    npm --prefix web ci
    if ($LASTEXITCODE -ne 0) { throw 'npm ci failed.' }
    npm --prefix web run build
    if ($LASTEXITCODE -ne 0) { throw 'Angular build failed.' }
    dotnet publish api/TimeNest.Api -c Release -o $destination
    if ($LASTEXITCODE -ne 0) { throw 'API publish failed.' }
    $webRoot = Join-Path $destination 'wwwroot'
    New-Item -ItemType Directory -Path $webRoot -Force | Out-Null
    Copy-Item -Path (Join-Path $repo 'web/dist/web/browser/*') -Destination $webRoot -Recurse -Force
    if (!(Test-Path (Join-Path $webRoot 'index.html'))) { throw 'Angular index.html is missing.' }
    Write-Output "Demo package: $destination"
} finally { Pop-Location }
