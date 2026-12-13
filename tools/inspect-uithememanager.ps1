# Try to use ILSpy-style reflection via dnlib or just parse the XML doc if available
# Check if there's a RevitAPIUI.xml doc file
$docFile = "C:\Program Files\Autodesk\Revit 2026\RevitAPIUI.xml"
if (Test-Path $docFile) {
    Write-Host "Found XML doc at $docFile"
    [xml]$doc = Get-Content $docFile
    $members = $doc.doc.members.member | Where-Object { $_.name -like '*UIThemeManager*' }
    $members | ForEach-Object { Write-Host $_.name }
} else {
    Write-Host "No RevitAPIUI.xml found"
}

# Try using dotnet-ilspy or ildasm approach — write a temp C# source that just compiles to check
Write-Host "Checking if ThemeChanged exists via a compile test..."
