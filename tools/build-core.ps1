$repoRoot = Split-Path -Parent $PSScriptRoot
$output = dotnet build (Join-Path $repoRoot 'src\RadKit.Revit.Core\RadKit.Revit.Core.csproj') 2>&1
$errors = $output | Where-Object { $_ -match ' error ' -and $_ -notmatch 'MSB3277' }
$result = $output | Select-String -Pattern 'Build succeeded|FAILED|Warning\(s\)|Error\(s\)'
Write-Host "=== Build Result ==="
$result
if ($errors) {
    Write-Host "=== Errors ==="
    $errors | Select-Object -First 20
}
