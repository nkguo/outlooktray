#requires -Version 7.0
using namespace System.Drawing
using namespace System.Drawing.Drawing2D

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$assets = Join-Path $PSScriptRoot '..\.github'
$logo = [Image]::FromFile((Resolve-Path "$assets\logo.png").Path)
$canvas = [Bitmap]::new(2560,1280)
$g = [Graphics]::FromImage($canvas)
$g.ScaleTransform(2,2)
$g.SmoothingMode = 'AntiAlias'
$g.InterpolationMode = 'HighQualityBicubic'
$g.PixelOffsetMode = 'HighQuality'
$g.TextRenderingHint = 'AntiAliasGridFit'

function Get-Ink($hex, $alpha = 255) {
    [Color]::FromArgb($alpha,[ColorTranslator]::FromHtml("#$hex"))
}

function Draw-Panel($x,$y,$w,$h,$r,$fill,$alpha = 255) {
    $path = [GraphicsPath]::new()
    $d = 2*$r
    $path.AddArc($x,$y,$d,$d,180,90)
    $path.AddArc(($x+$w-$d),$y,$d,$d,270,90)
    $path.AddArc(($x+$w-$d),($y+$h-$d),$d,$d,0,90)
    $path.AddArc($x,($y+$h-$d),$d,$d,90,90)
    $path.CloseFigure()
    $brush = [SolidBrush]::new((Get-Ink $fill $alpha))
    $g.FillPath($brush,$path)
    $brush.Dispose()
    $path.Dispose()
}

function Draw-Copy($value,$x,$y,$size,$family,$ink,$style = [FontStyle]::Regular) {
    $font = [Font]::new($family,$size,$style,[GraphicsUnit]::Pixel)
    $brush = [SolidBrush]::new((Get-Ink $ink))
    $g.DrawString($value,$font,$brush,[PointF]::new($x,$y),[StringFormat]::GenericTypographic)
    $brush.Dispose()
    $font.Dispose()
}

try {
    $sky = [LinearGradientBrush]::new([Rectangle]::new(0,0,1280,640),
        (Get-Ink 'FBFDFF'),(Get-Ink 'D9EDFF'),18.0)
    $g.FillRectangle($sky,0,0,1280,640)
    $sky.Dispose()

    # Concentric layers behind the original, unmodified icon.
    foreach ($r in 408,330,264,203) {
        Draw-Panel (986-$r) (291-$r) (2*$r) (2*$r) $r '62A9FF' 24
    }
    $ring = [Pen]::new((Get-Ink 'FFFFFF' 190),1.5)
    $g.DrawEllipse($ring,722,27,528,528)
    $ring.Dispose()
    foreach ($point in @(@(792,112),@(1222,409),@(876,531))) {
        Draw-Panel ($point[0]-6) ($point[1]-6) 12 12 6 'FFFFFF'
    }

    # Windows signature and headline.
    foreach ($x in 90,107) {
        foreach ($y in 159,176) { Draw-Panel $x $y 15 15 1 '2375D6' }
    }
    Draw-Copy 'Windows' 136 157 25 'Segoe UI Semibold' '2D5986'
    Draw-Copy 'OutlookTray' 84 211 96 'Segoe UI' '112C50' ([FontStyle]::Bold)
    Draw-Copy 'New Outlook Tray Tool' 89 355 40 'Segoe UI' '365575'
    Draw-Copy 'for Windows 11' 89 409 40 'Segoe UI' '365575'

    for ($i=32; $i -ge 1; $i--) {
        Draw-Panel (864-$i) (161-$i) (244+2*$i) (244+2*$i) (54+$i) '235DA9' 2
    }
    $g.DrawImage($logo,858,134,256,256)

    # Simplified system tray, with the application in the active slot.
    for ($i=22; $i -ge 1; $i--) {
        Draw-Panel (822-$i) (448-$i) (328+2*$i) (72+2*$i) (21+$i) '26527A' 2
    }
    Draw-Panel 820 434 332 76 22 'FFFFFF' 244
    Draw-Panel 897 443 58 58 13 'E4F1FF'
    $g.DrawImage($logo,909,455,34,34)
    Draw-Panel 973 454 2 36 1 'D3E1EF'
    $pen = [Pen]::new((Get-Ink '233E60'),3.3)
    $pen.StartCap = $pen.EndCap = 'Round'
    $pen.LineJoin = 'Round'
    $g.DrawLines($pen,[Point[]]@('851,476','862,465','873,476'))
    foreach ($r in 10,17,24) {
        $g.DrawArc($pen,(1016-$r),(483-$r),(2*$r),(2*$r),228,84)
    }
    Draw-Panel 1013 480 6 6 3 '233E60'
    $g.DrawPolygon($pen,[Point[]]@('1055,467','1061,467','1069,460','1069,484','1061,477','1055,477'))
    foreach ($r in 9,15) { $g.DrawArc($pen,(1069-$r),(472-$r),(2*$r),(2*$r),-41,82) }
    Draw-Panel 1101 463 32 18 4 '233E60'
    Draw-Panel 1104 466 26 12 2 'FFFFFF'
    Draw-Panel 1106 468 18 8 1 '233E60'
    Draw-Panel 1135 469 3 6 1 '233E60'
    $pen.Dispose()

    $output = [Bitmap]::new(1280,640)
    $downsample = [Graphics]::FromImage($output)
    $downsample.InterpolationMode = 'HighQualityBicubic'
    $downsample.PixelOffsetMode = 'HighQuality'
    $downsample.DrawImage($canvas,0,0,1280,640)
    $output.Save((Join-Path $assets 'social-preview-flat.png'),[Imaging.ImageFormat]::Png)
    $downsample.Dispose()
    $output.Dispose()
}
finally {
    $logo.Dispose()
    $g.Dispose()
    $canvas.Dispose()
}
