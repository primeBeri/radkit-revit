$asm = [System.Reflection.Assembly]::LoadFrom('C:\Program Files\Autodesk\Revit 2026\RevitAPIUI.dll')
$type = $asm.GetType('Autodesk.Revit.UI.UIThemeManager')
if ($type) {
    Write-Host "=== UIThemeManager members ==="
    $type.GetMembers([System.Reflection.BindingFlags]::Static -bor [System.Reflection.BindingFlags]::Public) | Select-Object Name, MemberType
} else {
    Write-Host "UIThemeManager type not found"
    Write-Host "=== Types with 'Theme' in name ==="
    $asm.GetTypes() | Where-Object { $_.Name -like '*Theme*' } | Select-Object FullName
}
