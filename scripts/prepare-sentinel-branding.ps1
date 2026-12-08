$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$brandSource = Join-Path $repoRoot "brand\sentinel-logo-mark.png.base64"
$assetsDirectory = Join-Path $repoRoot "src\Sentinel.UI\Assets"
$installerDirectory = Join-Path $repoRoot "installer"

New-Item -ItemType Directory -Force -Path $assetsDirectory, $installerDirectory | Out-Null
$encodedLogo = [IO.File]::ReadAllText($brandSource).Trim()
$logoBytes = [Convert]::FromBase64String($encodedLogo)
$logoPath = Join-Path $assetsDirectory "SentinelLogo.png"
[IO.File]::WriteAllBytes($logoPath, $logoBytes)

Add-Type -AssemblyName System.Drawing
$logoStream = [IO.MemoryStream]::new($logoBytes)
$logoImage = [System.Drawing.Image]::FromStream($logoStream)
try {
    $iconBitmap = [System.Drawing.Bitmap]::new(256, 256, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($iconBitmap)
    try {
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.Clear([System.Drawing.Color]::Transparent)
        $scale = [Math]::Min(232.0 / $logoImage.Width, 232.0 / $logoImage.Height)
        $width = [int][Math]::Round($logoImage.Width * $scale)
        $height = [int][Math]::Round($logoImage.Height * $scale)
        $left = [int][Math]::Round((256 - $width) / 2)
        $top = [int][Math]::Round((256 - $height) / 2)
        $graphics.DrawImage($logoImage, [System.Drawing.Rectangle]::new($left, $top, $width, $height))

        $pngStream = [IO.MemoryStream]::new()
        try {
            $iconBitmap.Save($pngStream, [System.Drawing.Imaging.ImageFormat]::Png)
            $iconPng = $pngStream.ToArray()
        }
        finally {
            $pngStream.Dispose()
        }
    }
    finally {
        $graphics.Dispose()
        $iconBitmap.Dispose()
    }

    # Windows Vista and newer support PNG-compressed 256px ICO entries.
    $ico = [byte[]]::new(22 + $iconPng.Length)
    $ico[2] = 1
    $ico[4] = 1
    $ico[10] = 1
    $ico[12] = 32
    [Array]::Copy([BitConverter]::GetBytes([int]$iconPng.Length), 0, $ico, 14, 4)
    [Array]::Copy([BitConverter]::GetBytes([int]22), 0, $ico, 18, 4)
    [Array]::Copy($iconPng, 0, $ico, 22, $iconPng.Length)
    [IO.File]::WriteAllBytes((Join-Path $assetsDirectory "Sentinel.ico"), $ico)

    $wizardBitmap = [System.Drawing.Bitmap]::new(164, 314, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $wizardGraphics = [System.Drawing.Graphics]::FromImage($wizardBitmap)
    try {
        $wizardGraphics.Clear([System.Drawing.Color]::White)
        $fit = [Math]::Min(140.0 / $logoImage.Width, 160.0 / $logoImage.Height)
        $drawWidth = [int][Math]::Round($logoImage.Width * $fit)
        $drawHeight = [int][Math]::Round($logoImage.Height * $fit)
        $x = [int][Math]::Round((164 - $drawWidth) / 2)
        $y = [int][Math]::Round((314 - $drawHeight) / 2)
        $wizardGraphics.DrawImage($logoImage, [System.Drawing.Rectangle]::new($x, $y, $drawWidth, $drawHeight))
        $wizardBitmap.Save((Join-Path $installerDirectory "SentinelWizardImage.bmp"), [System.Drawing.Imaging.ImageFormat]::Bmp)
    }
    finally {
        $wizardGraphics.Dispose()
        $wizardBitmap.Dispose()
    }

    $smallBitmap = [System.Drawing.Bitmap]::new(55, 55, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $smallGraphics = [System.Drawing.Graphics]::FromImage($smallBitmap)
    try {
        $smallGraphics.Clear([System.Drawing.Color]::White)
        $smallGraphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $fit = [Math]::Min(49.0 / $logoImage.Width, 49.0 / $logoImage.Height)
        $drawWidth = [int][Math]::Round($logoImage.Width * $fit)
        $drawHeight = [int][Math]::Round($logoImage.Height * $fit)
        $x = [int][Math]::Round((55 - $drawWidth) / 2)
        $y = [int][Math]::Round((55 - $drawHeight) / 2)
        $smallGraphics.DrawImage($logoImage, [System.Drawing.Rectangle]::new($x, $y, $drawWidth, $drawHeight))
        $smallBitmap.Save((Join-Path $installerDirectory "SentinelWizardSmallImage.bmp"), [System.Drawing.Imaging.ImageFormat]::Bmp)
    }
    finally {
        $smallGraphics.Dispose()
        $smallBitmap.Dispose()
    }
}
finally {
    $logoImage.Dispose()
    $logoStream.Dispose()
}
