# Generates assets/banner.png (the README header). Run after tools\make-icon.ps1 and tools\make-screenshots.ps1.
#   powershell -ExecutionPolicy Bypass -File tools\make-banner.ps1
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$CanvasW = 1280; $CanvasH = 420
$bmp = New-Object System.Drawing.Bitmap $CanvasW, $CanvasH
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.TextRenderingHint = 'ClearTypeGridFit'

# background: deep navy into violet, with two soft glows
$rect = New-Object System.Drawing.Rectangle 0, 0, $CanvasW, $CanvasH
$bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(17, 17, 40)), ([System.Drawing.Color]::FromArgb(96, 44, 118)), 22.0
$g.FillRectangle($bg, $rect)
foreach ($c in @(@(240, 70, 620, 80), @(1120, 400, 720, 90))) {
    $pg = New-Object System.Drawing.Drawing2D.GraphicsPath; $pg.AddEllipse($c[0] - $c[2] / 2, $c[1] - $c[2] / 2, $c[2], $c[2])
    $pb = New-Object System.Drawing.Drawing2D.PathGradientBrush $pg
    $pb.CenterColor = [System.Drawing.Color]::FromArgb($c[3], 244, 114, 182); $pb.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 244, 114, 182))
    $g.FillPath($pb, $pg)
}

# logo
$logo = [System.Drawing.Image]::FromFile("$root\assets\logo.png")
$g.DrawImage($logo, 64, 100, 140, 140); $logo.Dispose()

# wordmark and tagline
$fTitle = New-Object System.Drawing.Font 'Segoe UI Semibold', 78, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
$fTag = New-Object System.Drawing.Font 'Segoe UI', 27, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
$g.DrawString('SongIsland', $fTitle, [System.Drawing.Brushes]::White, 222, 82)
$g.DrawString('Music controls at the top of your screen.', $fTag, (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(205, 205, 235))), 230, 196)

# pills
$fPill = New-Object System.Drawing.Font 'Segoe UI Semibold', 20, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
$x = 230
foreach ($t in @('Spotify and Apple Music', 'Hover for controls', '4 designs')) {
    $sz = $g.MeasureString($t, $fPill); $pw = [int]$sz.Width + 34; $ph = 42; $y = 262
    $gp = New-Object System.Drawing.Drawing2D.GraphicsPath
    $gp.AddArc($x, $y, $ph, $ph, 90, 180); $gp.AddArc($x + $pw - $ph, $y, $ph, $ph, 270, 180); $gp.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(46, 255, 255, 255))), $gp)
    $g.DrawPath((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(70, 255, 255, 255)), 1), $gp)
    $g.DrawString($t, $fPill, [System.Drawing.Brushes]::White, $x + 17, $y + 8)
    $x += $pw + 14
}

# right side: the real island, as a rounded card with a soft shadow
$p = "$root\docs\img\island.png"
if (Test-Path $p) {
    $t = [System.Drawing.Image]::FromFile($p)
    $cw = 340; $ch = [int]($t.Height * $cw / $t.Width); $cx = $CanvasW - $cw - 44; $cy = ($CanvasH - $ch) / 2 + 4
    for ($i = 14; $i -ge 1; $i--) {
        $sg = New-Object System.Drawing.Drawing2D.GraphicsPath
        $r = 26 + $i; $sx = $cx - $i; $sy = $cy - $i + 12; $sw = $cw + 2 * $i; $sh = $ch + 2 * $i
        $sg.AddArc($sx, $sy, $r, $r, 180, 90); $sg.AddArc($sx + $sw - $r, $sy, $r, $r, 270, 90); $sg.AddArc($sx + $sw - $r, $sy + $sh - $r, $r, $r, 0, 90); $sg.AddArc($sx, $sy + $sh - $r, $r, $r, 90, 90); $sg.CloseFigure()
        $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(7, 0, 0, 0))), $sg)
    }
    $clip = New-Object System.Drawing.Drawing2D.GraphicsPath
    $r = 26
    $clip.AddArc($cx, $cy, $r, $r, 180, 90); $clip.AddArc($cx + $cw - $r, $cy, $r, $r, 270, 90); $clip.AddArc($cx + $cw - $r, $cy + $ch - $r, $r, $r, 0, 90); $clip.AddArc($cx, $cy + $ch - $r, $r, $r, 90, 90); $clip.CloseFigure()
    $g.SetClip($clip); $g.DrawImage($t, $cx, $cy, $cw, $ch); $g.ResetClip()
    $g.DrawPath((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(90, 255, 255, 255)), 2), $clip)
    $t.Dispose()
}

$g.Dispose()
$bmp.Save("$root\assets\banner.png", [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
"Wrote $root\assets\banner.png"
