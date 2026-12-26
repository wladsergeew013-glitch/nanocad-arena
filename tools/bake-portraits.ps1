# Rebuild only when advisors.png changes. PowerShell 7 on Windows.
# Each 105-unit square occupies 84 pixels on the Linux 1280x720 canvas.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$assets = Join-Path $PSScriptRoot '../Intercept/assets'
$source = Join-Path $assets 'advisors.png'
$atlas = [Drawing.Bitmap]::new($source)
$size = 84
$tile = [Drawing.Bitmap]::new($size,$size)
$g = [Drawing.Graphics]::FromImage($tile)
$buffer = [IO.MemoryStream]::new()
$writer = [IO.BinaryWriter]::new($buffer)
try {
    if ($atlas.Width -ne 2*$atlas.Height) { throw 'Expected two square portraits' }
    $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $writer.Write([Convert]::FromHexString((Get-FileHash -LiteralPath $source).Hash))
    $writer.Write([byte]$size)
    foreach ($side in 0,1) {
        $g.DrawImage($atlas, [Drawing.Rectangle]::new(0,0,$size,$size),
            ($side*$atlas.Height),0,$atlas.Height,$atlas.Height,[Drawing.GraphicsUnit]::Pixel)
        $runs = 0
        for ($y=0; $y -lt $size; $y++) {
            # Merge similar adjacent pixels only within a row. A bounded
            # spread in every channel preserves high-contrast eye and hair detail.
            for ($x=0; $x -lt $size; $x=$end) {
                $c = $tile.GetPixel($x,$y)
                $r=$r0=$r1=[int]$c.R
                $b=$b0=$b1=[int]$c.B
                $green=$g0=$g1=[int]$c.G
                for ($end=$x+1; $end -lt $size; $end++) {
                    $c=$tile.GetPixel($end,$y)
                    $r0=[Math]::Min($r0,[int]$c.R)
                    $r1=[Math]::Max($r1,[int]$c.R)
                    $g0=[Math]::Min($g0,[int]$c.G)
                    $g1=[Math]::Max($g1,[int]$c.G)
                    $b0=[Math]::Min($b0,[int]$c.B)
                    $b1=[Math]::Max($b1,[int]$c.B)
                    if ($r1-$r0 -gt 22 -or $g1-$g0 -gt 22 -or $b1-$b0 -gt 22) { break }
                    $r+=$c.R
                    $green+=$c.G
                    $b+=$c.B
                }
                $width=$end-$x
                $writer.Write([byte]$width)
                $writer.Write([byte]($r/$width))
                $writer.Write([byte]($green/$width))
                $writer.Write([byte]($b/$width))
                $runs++
            }
        }
        Write-Output "Portrait $side has $runs runs"
    }
    $writer.Flush()
    [IO.File]::WriteAllBytes((Join-Path $assets 'advisors.mesh'),$buffer.ToArray())
} finally {
    $writer.Dispose()
    $buffer.Dispose()
    $g.Dispose()
    $tile.Dispose()
    $atlas.Dispose()
}
