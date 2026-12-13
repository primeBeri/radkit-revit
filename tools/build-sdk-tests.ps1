$repoRoot = Split-Path -Parent $PSScriptRoot
$output = dotnet build (Join-Path $repoRoot 'src\RadKit.Revit.SDK.Tests\RadKit.Revit.SDK.Tests.csproj') 2>&1
$result = $output | Select-String -Pattern 'Build succeeded|FAILED|Warning\(s\)|Error\(s\)'
Write-Host "=== SDK.Tests Build Result ==="
$result
$errors = $output | Where-Object { $_ -match ' error ' -and $_ -notmatch 'MSB3277' }
if ($errors) {
    Write-Host "=== Errors ==="
    $errors | Select-Object -First 20
}
