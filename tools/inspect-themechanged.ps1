[xml]$doc = Get-Content "C:\Program Files\Autodesk\Revit 2026\RevitAPIUI.xml"
$members = $doc.doc.members.member | Where-Object { $_.name -like '*ThemeChanged*' -or $_.name -like '*ThemeChange*' }
Write-Host "=== ThemeChanged members ==="
$members | ForEach-Object { Write-Host $_.name }

Write-Host ""
Write-Host "=== UIControlledApplication ThemeChanged? ==="
$uca = $doc.doc.members.member | Where-Object { $_.name -like '*UIControlledApplication*Theme*' }
$uca | ForEach-Object { Write-Host $_.name }

Write-Host ""
Write-Host "=== All events in UIControlledApplication ==="
$events = $doc.doc.members.member | Where-Object { $_.name -like 'E:Autodesk.Revit.UI.UIControlledApplication*' }
$events | ForEach-Object { Write-Host $_.name }
