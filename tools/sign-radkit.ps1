# Authenticode-signs RAD·kit assemblies (MV-07, TASK-046).
#
# Invoked by the SignRadKitAssembly target in RadKit.Revit.Core.csproj when a certificate is
# configured, and reusable standalone (release packaging signs the whole bundle payload with it).
# Two certificate sources, first match wins:
#   -Thumbprint   : a cert in CurrentUser\My or LocalMachine\My (preferred — no secret on disk)
#   -PfxPath      : a PFX file; its password is read from the RADKIT_SIGN_PFX_PASSWORD
#                   environment variable (never passed on a command line)
# -TimestampUrl defaults to DigiCert; pass '' to skip timestamping (offline/test signing).
# -AllowUntrusted accepts a signature chained to an untrusted root (self-signed test certs) —
# without it, anything but Status=Valid is a hard failure.
param(
    [Parameter(Mandatory)] [string[]]$Path,
    [string]$Thumbprint,
    [string]$PfxPath,
    [string]$TimestampUrl = 'http://timestamp.digicert.com',
    [switch]$NoTimestamp,
    [switch]$AllowUntrusted
)

if ($NoTimestamp) { $TimestampUrl = '' }

$ErrorActionPreference = 'Stop'

if (-not $Thumbprint -and -not $PfxPath) {
    throw 'sign-radkit: no certificate configured. Pass -Thumbprint or -PfxPath.'
}

$cert = $null
if ($Thumbprint) {
    $cert = @(Get-ChildItem Cert:\CurrentUser\My, Cert:\LocalMachine\My -ErrorAction SilentlyContinue |
        Where-Object { $_.Thumbprint -eq $Thumbprint })[0]
    if (-not $cert) { throw "sign-radkit: no certificate with thumbprint $Thumbprint in CurrentUser\My or LocalMachine\My." }
} else {
    if (-not (Test-Path $PfxPath)) { throw "sign-radkit: PFX not found: $PfxPath" }
    $pfxPassword = $env:RADKIT_SIGN_PFX_PASSWORD
    if ($pfxPassword) {
        $cert = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new(
            (Resolve-Path $PfxPath).Path, $pfxPassword,
            [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet)
    } else {
        $cert = Get-PfxCertificate -FilePath $PfxPath
    }
}

$failed = $false
foreach ($file in $Path) {
    if (-not (Test-Path $file)) { throw "sign-radkit: file not found: $file" }
    $args = @{ FilePath = $file; Certificate = $cert; HashAlgorithm = 'SHA256' }
    if ($TimestampUrl) { $args.TimestampServer = $TimestampUrl }
    $sig = Set-AuthenticodeSignature @args
    $ok = ($sig.Status -eq 'Valid') -or
          ($AllowUntrusted -and $sig.SignerCertificate -and $sig.Status -in 'UnknownError', 'NotTrusted')
    if ($ok) {
        Write-Host "sign-radkit: signed $file ($($sig.Status))"
    } else {
        Write-Error "sign-radkit: signing FAILED for $file — $($sig.Status): $($sig.StatusMessage)" -ErrorAction Continue
        $failed = $true
    }
}
if ($failed) { exit 1 }
