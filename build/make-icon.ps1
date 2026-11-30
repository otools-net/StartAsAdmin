<#
.SYNOPSIS
  Regenerates src\App\Assets\StartAsAdmin.ico (16-256 px) and StartAsAdmin.png (32 px) from the
  geometry in src\App\Assets\StartAsAdmin.svg. Keep both files in sync when the design changes.
  Frames of 24 px and below, and the PNG (shown at 16 DIP in the title bar), use a bolder small-size
  variant of the glyph.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$assets = Join-Path $PSScriptRoot '..\src\App\Assets'
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256

# Power-symbol ring whose stem is an upward arrow ("starts with Windows" + "elevated").
# All values are in the 256-unit space of StartAsAdmin.svg. Ring: centre (128, cy), radius r,
# stroke width w, gap half-angle g in degrees either side of 12 o'clock.
# Frames of 24 px and below use a bolder variant: strokes snap to 2 px at 16 px and the ring opens
# wider, so the arrowhead does not blur into the ring ends.
$fullGeometry  = @{ cy = 150; r = 60; w = 22; g = 55; stemTop = 84;  tip = 34; base = 80; half = 28 }
$smallGeometry = @{ cy = 158; r = 56; w = 32; g = 64; stemTop = 104; tip = 30; base = 98; half = 30 }

function New-IconBitmap([int]$size, $p) {
    $bitmap = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.ScaleTransform($size / 256.0, $size / 256.0)

        # Tile: rounded square 16..240, radius 48, green diagonal gradient.
        $tile = New-Object System.Drawing.Drawing2D.GraphicsPath
        $d = 96
        $tile.AddArc(16, 16, $d, $d, 180, 90)
        $tile.AddArc(240 - $d, 16, $d, $d, 270, 90)
        $tile.AddArc(240 - $d, 240 - $d, $d, $d, 0, 90)
        $tile.AddArc(16, 240 - $d, $d, $d, 90, 90)
        $tile.CloseFigure()
        $tileBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush `
            (New-Object System.Drawing.PointF 16, 16), (New-Object System.Drawing.PointF 240, 240), `
            ([System.Drawing.ColorTranslator]::FromHtml('#10B981')), ([System.Drawing.ColorTranslator]::FromHtml('#047857'))
        $g.FillPath($tileBrush, $tile)

        # Ring (GDI+ angles start at 3 o'clock and run clockwise; 270 is 12 o'clock) and stem.
        $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), $p.w
        $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawArc($pen, 128 - $p.r, $p.cy - $p.r, 2 * $p.r, 2 * $p.r, 270 + $p.g, 360 - 2 * $p.g)
        $g.DrawLine($pen, 128, $p.cy - 4, 128, $p.stemTop)

        # Arrowhead, with lightly rounded corners.
        $head = New-Object System.Drawing.Drawing2D.GraphicsPath
        $head.AddPolygon([System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF 128, $p.tip),
            (New-Object System.Drawing.PointF (128 + $p.half), $p.base),
            (New-Object System.Drawing.PointF (128 - $p.half), $p.base)))
        $g.FillPath([System.Drawing.Brushes]::White, $head)
        $joinPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 6
        $joinPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
        $g.DrawPath($joinPen, $head)
    }
    finally {
        $g.Dispose()
    }
    return $bitmap
}

function Get-PngBytes([int]$size, $geometry) {
    if (-not $geometry) { $geometry = if ($size -le 24) { $smallGeometry } else { $fullGeometry } }
    $bitmap = New-IconBitmap $size $geometry
    $stream = New-Object System.IO.MemoryStream
    try {
        $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        return , $stream.ToArray()
    }
    finally {
        $bitmap.Dispose()
        $stream.Dispose()
    }
}

# ICO container with PNG-compressed frames (supported since Windows Vista).
$frames = foreach ($size in $sizes) { , (Get-PngBytes $size) }
$ico = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter $ico
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dimension = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $writer.Write([byte]$dimension)
    $writer.Write([byte]$dimension)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([uint32]$frames[$i].Length)
    $writer.Write([uint32]$offset)
    $offset += $frames[$i].Length
}
foreach ($frame in $frames) { $writer.Write($frame) }
$writer.Flush()

[System.IO.File]::WriteAllBytes((Join-Path $assets 'StartAsAdmin.ico'), $ico.ToArray())
[System.IO.File]::WriteAllBytes((Join-Path $assets 'StartAsAdmin.png'), (Get-PngBytes 32 $smallGeometry))
$writer.Dispose()
Write-Host "Wrote StartAsAdmin.ico ($($sizes -join ', ') px) and StartAsAdmin.png to $assets"
