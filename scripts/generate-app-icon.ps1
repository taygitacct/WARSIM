$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

function New-PointArray([float[][]]$coordinates) {
    $points = [System.Drawing.PointF[]]::new($coordinates.Length)
    for ($index = 0; $index -lt $coordinates.Length; $index++) {
        $points[$index] = [System.Drawing.PointF]::new($coordinates[$index][0], $coordinates[$index][1])
    }
    return ,$points
}

function New-StarPoints([float]$centerX, [float]$centerY, [int]$pointCount, [float]$outerRadius, [float]$innerRadius) {
    $coordinates = [System.Collections.Generic.List[System.Drawing.PointF]]::new()
    for ($index = 0; $index -lt $pointCount * 2; $index++) {
        $radius = if ($index % 2 -eq 0) { $outerRadius } else { $innerRadius }
        $angle = -[Math]::PI / 2 + [Math]::PI * $index / $pointCount
        $coordinates.Add([System.Drawing.PointF]::new(
            $centerX + [Math]::Cos($angle) * $radius,
            $centerY + [Math]::Sin($angle) * $radius))
    }
    return ,$coordinates.ToArray()
}

function New-RenderedIcon([int]$size) {
    $bitmap = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.ScaleTransform($size / 256.0, $size / 256.0)

    $backgroundPath = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $backgroundPath.AddArc(8, 8, 48, 48, 180, 90)
    $backgroundPath.AddArc(200, 8, 48, 48, 270, 90)
    $backgroundPath.AddArc(200, 200, 48, 48, 0, 90)
    $backgroundPath.AddArc(8, 200, 48, 48, 90, 90)
    $backgroundPath.CloseFigure()
    $backgroundBrush = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        [System.Drawing.Rectangle]::new(0, 0, 256, 256),
        [System.Drawing.Color]::FromArgb(255, 11, 25, 38),
        [System.Drawing.Color]::FromArgb(255, 24, 49, 59),
        [System.Drawing.Drawing2D.LinearGradientMode]::ForwardDiagonal)
    $graphics.FillPath($backgroundBrush, $backgroundPath)

    $shieldPoints = New-PointArray @(
        [float[]]@(128, 18), [float[]]@(220, 57), [float[]]@(211, 157),
        [float[]]@(128, 239), [float[]]@(45, 157), [float[]]@(36, 57))
    $innerShieldPoints = New-PointArray @(
        [float[]]@(128, 32), [float[]]@(205, 65), [float[]]@(198, 151),
        [float[]]@(128, 219), [float[]]@(58, 151), [float[]]@(51, 65))
    $goldBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 220, 169, 79))
    $shieldBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 8, 19, 30))
    $graphics.FillPolygon($goldBrush, $shieldPoints)
    $graphics.FillPolygon($shieldBrush, $innerShieldPoints)

    $center = [System.Drawing.RectangleF]::new(54, 45, 148, 148)
    $ringBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 216, 164, 73))
    $diskBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 13, 30, 43))
    $graphics.FillEllipse($ringBrush, $center)
    $graphics.FillEllipse($diskBrush, [System.Drawing.RectangleF]::new(61, 52, 134, 134))

    $insigniaClip = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $insigniaClip.AddEllipse(69, 60, 118, 118)
    $graphics.SetClip($insigniaClip, [System.Drawing.Drawing2D.CombineMode]::Intersect)
    $graphics.FillRectangle(
        [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 36, 104, 132)),
        69, 60, 59, 118)
    $graphics.FillRectangle(
        [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 135, 47, 53)),
        128, 60, 59, 118)
    $fieldLinePen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(95, 235, 220, 180), 2)
    $graphics.DrawLine($fieldLinePen, 83, 163, 121, 76)
    $graphics.DrawLine($fieldLinePen, 173, 163, 135, 76)
    $graphics.ResetClip()

    $innerRingPen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(255, 239, 204, 129), 3)
    $graphics.DrawEllipse($innerRingPen, [System.Drawing.RectangleF]::new(69, 60, 118, 118))
    $compassPoints = New-StarPoints 128 119 8 54 19
    $compassBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 240, 197, 106))
    $graphics.FillPolygon($compassBrush, $compassPoints)
    $starCenterBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 249, 235, 200))
    $graphics.FillEllipse($starCenterBrush, [System.Drawing.RectangleF]::new(119, 110, 18, 18))

    $lowerPoints = New-PointArray @(
        [float[]]@(91, 178), [float[]]@(128, 208), [float[]]@(165, 178),
        [float[]]@(151, 178), [float[]]@(128, 197), [float[]]@(105, 178))
    $graphics.FillPolygon($goldBrush, $lowerPoints)

    $graphics.Dispose()
    $bitmap
}

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$assetDirectory = Join-Path $repositoryRoot "src\WarSimBettor.Game\Assets"
$iconPath = Join-Path $assetDirectory "WarSimBettor.ico"
New-Item -ItemType Directory -Path $assetDirectory -Force | Out-Null

$sizes = @(256, 128, 64, 48, 32, 16)
$frames = [System.Collections.Generic.List[byte[]]]::new()
foreach ($size in $sizes) {
    $bitmap = New-RenderedIcon $size
    $frameStream = [System.IO.MemoryStream]::new()
    $bitmap.Save($frameStream, [System.Drawing.Imaging.ImageFormat]::Png)
    $frames.Add($frameStream.ToArray())
    $frameStream.Dispose()
    $bitmap.Dispose()
}

$iconStream = [System.IO.MemoryStream]::new()
$writer = [System.IO.BinaryWriter]::new($iconStream)
$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]$frames.Count)
$imageOffset = 6 + 16 * $frames.Count
for ($index = 0; $index -lt $frames.Count; $index++) {
    $size = $sizes[$index]
    $dimension = if ($size -eq 256) { 0 } else { $size }
    $writer.Write([byte]$dimension)
    $writer.Write([byte]$dimension)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]32)
    $writer.Write([UInt32]$frames[$index].Length)
    $writer.Write([UInt32]$imageOffset)
    $imageOffset += $frames[$index].Length
}
foreach ($frame in $frames) {
    $writer.Write($frame)
}
[System.IO.File]::WriteAllBytes($iconPath, $iconStream.ToArray())
$writer.Dispose()
$iconStream.Dispose()

$windowBitmap = New-RenderedIcon 256
$windowIconPath = Join-Path $assetDirectory "WarSimBettorIcon.bmp"
$windowBitmap.Save($windowIconPath, [System.Drawing.Imaging.ImageFormat]::Bmp)
$windowBitmap.Dispose()

Write-Output "Generated executable and window icons: $iconPath"
