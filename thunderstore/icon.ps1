Add-Type -AssemblyName System.Drawing
$bitmap = [Drawing.Bitmap]::new(1024, 1024)
$g = [Drawing.Graphics]::FromImage($bitmap)
$g.ScaleTransform(4, 4)
$g.SmoothingMode = 'AntiAlias'
$g.TextRenderingHint = 'AntiAliasGridFit'

function Ink($hex) { [Drawing.ColorTranslator]::FromHtml($hex) }
function BrushOf($c) { [Drawing.SolidBrush]::new((Ink $c)) }
function Stroke($c, $w) { [Drawing.Pen]::new((Ink $c), $w) }
function Segment($x, $y, $u, $v, $c, $w) { $g.DrawLine((Stroke $c $w), [single]$x, [single]$y, [single]$u, [single]$v) }
function PolygonOf($c, $coords) {
    $points = for ($i = 0; $i -lt $coords.Count; $i += 2) { [Drawing.PointF]::new($coords[$i], $coords[$i + 1]) }
    $g.FillPolygon((BrushOf $c), [Drawing.PointF[]]$points)
}
function TypeAt($s, $x, $y, $px, $c) {
    $f = [Drawing.Font]::new('Consolas', $px, [Drawing.FontStyle]::Bold, [Drawing.GraphicsUnit]::Pixel)
    $g.DrawString($s, $f, (BrushOf $c), [single]$x, [single]$y)
    $f.Dispose()
}

$dark = '#0D141B'
$white = '#F7F3DF'
$accent = '#38BDF8'
$accentDark = '#0284C7'
$ring = '#1E3A4C'
$slug = 'ANTICHEAT'
$id = '05'

# Background & 16px tactical grid
$g.Clear((Ink $dark))
for ($i = 8; $i -lt 255; $i += 16) {
    Segment $i 0 $i 255 '#19232C' 0.7
    Segment 0 $i 255 $i '#19232C' 0.7
}

# Top bar & header
PolygonOf $accent @(0,0, 256,0, 256,9, 0,9)
TypeAt 'ALAN / TEAM' 11 13 17 $white
TypeAt "V81.$id" 178 14 16 $accent

# Four corner viewfinder brackets
foreach ($i in 0, 1, 2, 3) {
    $x = if ($i % 2) { 237 } else { 19 }
    $y = if ($i -ge 2) { 194 } else { 46 }
    $a = if ($x -eq 19) { 20 } else { -20 }
    $b = if ($y -eq 46) { 20 } else { -20 }
    Segment $x $y ($x + $a) $y $accent 4
    Segment $x $y $x ($y + $b) $accent 4
}

# Subtle radar ring & side lock-on ticks
$g.DrawEllipse((Stroke $ring 2), 54, 52, 148, 136)
Segment 23 120 53 120 $accent 4
Segment 203 120 233 120 $accent 4

# Faceted tactical shield (dark cutout + left/right facets + crisp white rim + bold checkmark)
PolygonOf $dark @(128,46, 192,68, 187,130, 166,166, 128,192, 90,166, 69,130, 64,68)
PolygonOf $accent @(128,54, 72,74, 77,128, 96,160, 128,183)
PolygonOf $accentDark @(128,54, 184,74, 179,128, 160,160, 128,183)

[Drawing.PointF[]]$rimPts = @(
    [Drawing.PointF]::new(128, 54),
    [Drawing.PointF]::new(184, 74),
    [Drawing.PointF]::new(179, 128),
    [Drawing.PointF]::new(160, 160),
    [Drawing.PointF]::new(128, 183),
    [Drawing.PointF]::new(96, 160),
    [Drawing.PointF]::new(77, 128),
    [Drawing.PointF]::new(72, 74)
)
$rimPen = Stroke $white 4
$rimPen.LineJoin = [Drawing.Drawing2D.LineJoin]::Miter
$g.DrawPolygon($rimPen, $rimPts)
$rimPen.Dispose()

# Bold verification checkmark inside shield
$checkPen = Stroke $white 13
$checkPen.StartCap = [Drawing.Drawing2D.LineCap]::Round
$checkPen.EndCap = [Drawing.Drawing2D.LineCap]::Round
$checkPen.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
$g.DrawLines($checkPen, [Drawing.PointF[]]@(
    [Drawing.PointF]::new(98, 121),
    [Drawing.PointF]::new(120, 143),
    [Drawing.PointF]::new(160, 99)
))
$checkPen.Dispose()

# Bottom bar, title & three diagonal slashes
PolygonOf $accent @(0,208, 256,208, 256,256, 0,256)
TypeAt $slug 10 210 35 $dark
for ($i = 0; $i -lt 3; $i++) {
    $x = 211 + 14 * $i
    Segment $x 246 ($x + 10) 218 $dark 7
}

$outDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$small = [Drawing.Bitmap]::new(256, 256)
$paint = [Drawing.Graphics]::FromImage($small)
$paint.InterpolationMode = 'HighQualityBicubic'
$paint.DrawImage($bitmap, 0, 0, 256, 256)
$iconPath = Join-Path $outDir 'icon.png'
$small.Save($iconPath, [Drawing.Imaging.ImageFormat]::Png)

$paint.Dispose()
$g.Dispose()
$small.Dispose()
$bitmap.Dispose()
Write-Host "Generated $iconPath"
