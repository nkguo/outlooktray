#requires -Version 7.0
using namespace System.Drawing
using namespace System.Drawing.Imaging

param([string]$Source = "$PSScriptRoot\..\.github\social-preview.jpg")

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$inputImage = [Bitmap]::new((Resolve-Path -LiteralPath $Source).Path)
$canvas = [Bitmap]::new(1280,640)
$g = [Graphics]::FromImage($canvas)
$font = [Font]::new('Segoe UI',40,[FontStyle]::Regular,[GraphicsUnit]::Pixel)
$ink = [SolidBrush]::new([ColorTranslator]::FromHtml('#365575'))
$subtitle = [Bitmap]::new(1000,252)
$text = [Graphics]::FromImage($subtitle)
$encoder = [EncoderParameters]::new(1)
try {
    if ($inputImage.Width -ne 2*$inputImage.Height) { throw 'Expected a 2:1 banner.' }
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.DrawImage($inputImage,0,0,1280,640)

    # Interpolate only the two subtitle bands, clear of the title and the glass wave.
    foreach ($band in @(@(296,359,695),@(359,422,540))) {
        $top,$bottom,$right = $band
        for ($x=76; $x -le $right; $x++) {
            $a = $canvas.GetPixel($x,$top)
            $b = $canvas.GetPixel($x,$bottom)
            for ($y=$top+1; $y -lt $bottom; $y++) {
                $t = ($y-$top)/($bottom-$top)
                $canvas.SetPixel($x,$y,[Color]::FromArgb(
                    [int]($a.R+($b.R-$a.R)*$t),
                    [int]($a.G+($b.G-$a.G)*$t),
                    [int]($a.B+($b.B-$a.B)*$t)))
            }
        }
    }

    # Match the flat preview's 2x text rendering without resampling the artwork.
    $text.ScaleTransform(2,2)
    $text.PixelOffsetMode = 'HighQuality'
    $text.TextRenderingHint = 'AntiAliasGridFit'
    $format = [StringFormat]::GenericTypographic
    $text.DrawString('New Outlook Tray Tool',$font,$ink,[PointF]::new(6,2),$format)
    $text.DrawString('for Windows 11',$font,$ink,[PointF]::new(6,56),$format)
    $g.PixelOffsetMode = 'HighQuality'
    $g.DrawImage($subtitle,76,296,500,126)
    $codec = [ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq image/jpeg
    $encoder.Param[0] = [EncoderParameter]::new([Encoder]::Quality,[long]96)
    # Release the source before replacing the default preview.
    $inputImage.Dispose()
    $target = Join-Path $PSScriptRoot '..\.github\social-preview.jpg'
    $temp = "$target.$([guid]::NewGuid()).tmp"
    try {
        $canvas.Save($temp,$codec,$encoder)
        [IO.File]::Move($temp,$target,$true)
    }
    finally {
        [IO.File]::Delete($temp)
    }
}
finally {
    $text.Dispose()
    $subtitle.Dispose()
    $encoder.Dispose()
    $font.Dispose()
    $ink.Dispose()
    $g.Dispose()
    $canvas.Dispose()
    $inputImage.Dispose()
}
