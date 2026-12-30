param(
    [string]$OutputPath = (Join-Path $PSScriptRoot 'app.ico'),
    [string]$PreviewPath = ''
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-RoundedPath([single]$x, [single]$y, [single]$width, [single]$height, [single]$radius) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $diameter = 2 * $radius
    $path.AddArc($x, $y, $diameter, $diameter, 180, 90)
    $path.AddArc($x + $width - $diameter, $y, $diameter, $diameter, 270, 90)
    $path.AddArc($x + $width - $diameter, $y + $height - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($x, $y + $height - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconImage([int]$size) {
    $renderSize = $size * 4
    $source = New-Object System.Drawing.Bitmap($renderSize, $renderSize, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($source)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.ScaleTransform([single]($renderSize / 64.0), [single]($renderSize / 64.0))
    $shape = New-RoundedPath 1 1 62 62 16
    $gradient = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)), (New-Object System.Drawing.Point(64, 64)),
        [System.Drawing.Color]::FromArgb(100, 118, 231), [System.Drawing.Color]::FromArgb(57, 73, 166))
    $graphics.FillPath($gradient, $shape)
    $edgePath = New-RoundedPath 1.5 1.5 61 61 15.5
    $edge = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(46, 255, 255, 255), 1)
    $graphics.DrawPath($edge, $edgePath)
    $mark = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(245, 247, 255), 3.6)
    $mark.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $mark.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $mark.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $graphics.DrawArc($mark, 16, 17, 32, 32, 305, 290)
    $graphics.DrawLine($mark, 32, 13, 32, 27)
    $graphics.DrawLine($mark, 32, 34, 39, 38)
    $graphics.Dispose(); $shape.Dispose(); $gradient.Dispose()
    $edge.Dispose(); $edgePath.Dispose(); $mark.Dispose()
    $image = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $resample = [System.Drawing.Graphics]::FromImage($image)
    $resample.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $resample.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $resample.DrawImage($source, 0, 0, $size, $size)
    $resample.Dispose(); $source.Dispose()
    return $image
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$images = @()
foreach ($size in $sizes) {
    $image = New-IconImage $size
    $stream = New-Object System.IO.MemoryStream
    $image.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $images += ,$stream.ToArray()
    if ($size -eq 256 -and $PreviewPath) {
        [System.IO.File]::WriteAllBytes($PreviewPath, $stream.ToArray())
    }
    $stream.Dispose(); $image.Dispose()
}
$output = [System.IO.File]::Create($OutputPath)
$writer = New-Object System.IO.BinaryWriter($output)
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dimension = if ($sizes[$i] -eq 256) { 0 } else { $sizes[$i] }
    $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
    $writer.Write([byte]0); $writer.Write([byte]0)
    $writer.Write([uint16]1); $writer.Write([uint16]32)
    $writer.Write([uint32]$images[$i].Length); $writer.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write([byte[]]$image) }
$writer.Dispose(); $output.Dispose()
