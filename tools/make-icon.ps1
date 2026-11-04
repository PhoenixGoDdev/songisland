# Generates assets/icon.ico and assets/logo.png.
#   powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
New-Item -ItemType Directory -Force "$root\assets" | Out-Null

function New-RoundRect([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $gp = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Min($r * 2, [Math]::Min($w, $h))
    $gp.AddArc($x, $y, $d, $d, 180, 90); $gp.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $gp.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $gp.AddArc($x, $y + $h - $d, $d, $d, 90, 90); $gp.CloseFigure()
    return $gp
}

function New-Logo([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $g.Clear([System.Drawing.Color]::Transparent)
    $s = [single]$size; $pad = $s * 0.04
    # background tile: violet to pink
    $tile = New-RoundRect $pad $pad ($s - 2 * $pad) ($s - 2 * $pad) ($s * 0.24)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush ((New-Object System.Drawing.PointF 0, 0), (New-Object System.Drawing.PointF $s, $s), [System.Drawing.Color]::FromArgb(124, 58, 237), [System.Drawing.Color]::FromArgb(244, 114, 182))
    $g.FillPath($grad, $tile)
    # the black "island" pill
    $pw = $s * 0.68; $ph = $s * 0.30; $px = ($s - $pw) / 2; $py = $s * 0.34
    $pillPath = New-RoundRect $px $py $pw $ph ($ph / 2)
    $g.FillPath([System.Drawing.Brushes]::Black, $pillPath)
    # equalizer bars inside the pill
    $bw = $s * 0.04; $gap = $s * 0.032; $heights = @(0.35, 0.8, 0.55, 1.0)
    $total = 4 * $bw + 3 * $gap; $bx = $px + $pw - $total - $ph * 0.45; $baseY = $py + $ph * 0.74
    $maxH = $ph * 0.5
    for ($i = 0; $i -lt 4; $i++) {
        $h = $maxH * $heights[$i]
        $bar = New-RoundRect ($bx + $i * ($bw + $gap)) ($baseY - $h) $bw $h ($bw / 2)
        $g.FillPath([System.Drawing.Brushes]::White, $bar)
    }
    # cover dot on the left of the pill
    $d = $ph * 0.62
    $dx = [single]($px + $ph * 0.19); $dy = [single]($py + ($ph - $d) / 2)
    $p1 = New-Object System.Drawing.PointF $dx, $dy
    $p2 = New-Object System.Drawing.PointF ([single]($dx + $d)), ([single]($dy + $d))
    $dot = New-Object System.Drawing.Drawing2D.LinearGradientBrush $p1, $p2, ([System.Drawing.Color]::FromArgb(251, 191, 36)), ([System.Drawing.Color]::FromArgb(244, 114, 182))
    $g.FillEllipse($dot, $dx, $dy, [single]$d, [single]$d)
    $g.Dispose()
    return $bmp
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = foreach ($sz in $sizes) { $b = New-Logo $sz; $ms = New-Object System.IO.MemoryStream; $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); , $ms.ToArray() }
$ico = New-Object System.IO.MemoryStream; $bw = New-Object System.IO.BinaryWriter $ico
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]; $wb = if ($sz -ge 256) { 0 } else { $sz }
    $bw.Write([byte]$wb); $bw.Write([byte]$wb); $bw.Write([byte]0); $bw.Write([byte]0); $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$pngs[$i].Length); $bw.Write([uint32]$offset); $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
[IO.File]::WriteAllBytes("$root\assets\icon.ico", $ico.ToArray())
$big = New-Logo 512; $big.Save("$root\assets\logo.png", [System.Drawing.Imaging.ImageFormat]::Png); $big.Dispose()
"Wrote $root\assets\icon.ico and logo.png"
