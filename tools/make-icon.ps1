# Draws the app icon (headset glyph on a dark rounded square) and writes res\app.ico.
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$sizes = 16, 24, 32, 48, 256
$pngs = @()
foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.ScaleTransform($s / 24.0, $s / 24.0)
    $bg = New-Object System.Drawing.Drawing2D.GraphicsPath
    $bg.AddArc(0, 0, 10, 10, 180, 90); $bg.AddArc(14, 0, 10, 10, 270, 90)
    $bg.AddArc(14, 14, 10, 10, 0, 90); $bg.AddArc(0, 14, 10, 10, 90, 90); $bg.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0x20, 0x22, 0x25))), $bg)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(0xf2, 0xf3, 0xf5)), 2.0
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'; $pen.LineJoin = 'Round'
    $band = New-Object System.Drawing.Drawing2D.GraphicsPath
    $band.AddLine(6.0, 14.0, 6.0, 12.5); $band.AddArc(6.0, 6.0, 12.0, 12.0, 180, 180); $band.AddLine(18.0, 12.5, 18.0, 14.0)
    $g.DrawPath($pen, $band)
    $fill = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0xf2, 0xf3, 0xf5))
    $g.FillRectangle($fill, 4.8, 13.5, 3.4, 5.2)
    $g.FillRectangle($fill, 15.8, 13.5, 3.4, 5.2)
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , $ms.ToArray()
    $g.Dispose(); $bmp.Dispose()
}
New-Item -ItemType Directory -Force (Join-Path $root 'res') | Out-Null
$out = [System.IO.File]::Create((Join-Path $root 'res\app.ico'))
$w = New-Object System.IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()
