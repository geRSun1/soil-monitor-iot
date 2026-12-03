$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

if (-not $env:JWT_SECRET) {
    $bytes = New-Object byte[] 32
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    $env:JWT_SECRET = [Convert]::ToBase64String($bytes)
}

if (-not $env:SPRING_DATASOURCE_PASSWORD) {
    $password = Read-Host 'PostgreSQL password for postgres' -AsSecureString
    $env:SPRING_DATASOURCE_PASSWORD = [Net.NetworkCredential]::new('', $password).Password
}

& .\mvnw.cmd spring-boot:run
exit $LASTEXITCODE
