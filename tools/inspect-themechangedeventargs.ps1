[xml]$doc = Get-Content "C:\Program Files\Autodesk\Revit 2026\RevitAPIUI.xml"
$members = $doc.doc.members.member | Where-Object { $_.name -like '*ThemeChangedEventArgs*' }
Write-Host "=== ThemeChangedEventArgs members ==="
$members | ForEach-Object {
    Write-Host "Name: $($_.name)"
    Write-Host "Summary: $($_.summary)"
    Write-Host "---"
}

# Also check the event signature
$event = $doc.doc.members.member | Where-Object { $_.name -eq 'E:Autodesk.Revit.UI.UIControlledApplication.ThemeChanged' }
Write-Host "=== ThemeChanged event doc ==="
$event | ForEach-Object {
    Write-Host "Name: $($_.name)"
    Write-Host "Summary: $($_.summary)"
}
