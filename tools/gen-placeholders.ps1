Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase

function New-SolidPng {
    param([int]$Width, [int]$Height, [byte]$R, [byte]$G, [byte]$B, [string]$OutPath)
    $bmp = New-Object System.Windows.Media.Imaging.WriteableBitmap($Width, $Height, 96, 96, [System.Windows.Media.PixelFormats]::Bgra32, $null)
    $pixels = New-Object byte[] ($Width * $Height * 4)
    for ($i = 0; $i -lt $Width * $Height; $i++) {
        $pixels[$i*4]   = $B      # Blue
        $pixels[$i*4+1] = $G      # Green
        $pixels[$i*4+2] = $R      # Red
        $pixels[$i*4+3] = 200     # Alpha — semi-transparent placeholder
    }
    $bmp.WritePixels([System.Windows.Int32Rect]::new(0, 0, $Width, $Height), $pixels, $Width * 4, 0)
    $encoder = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $stream = [System.IO.File]::OpenWrite($OutPath)
    $encoder.Save($stream)
    $stream.Close()
    Write-Host "Created $OutPath"
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$resourcesDir = Join-Path $repoRoot 'src\RadKit.Revit.Core\Resources'

# Dark variant: white foreground (R=255, G=255, B=255)
New-SolidPng 16 16 255 255 255 "$resourcesDir\placeholder_16_D.png"
# Light variant: near-black (R=28, G=28, B=28)
New-SolidPng 16 16 28  28  28  "$resourcesDir\placeholder_16_L.png"
# Dark 32px
New-SolidPng 32 32 255 255 255 "$resourcesDir\placeholder_32_D.png"
# Light 32px
New-SolidPng 32 32 28  28  28  "$resourcesDir\placeholder_32_L.png"

Write-Host "All placeholder PNGs created."
