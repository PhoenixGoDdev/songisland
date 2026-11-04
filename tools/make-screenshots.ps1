# Regenerates the pictures in docs\img. It runs the built app in demo mode with a pretend song, over a clean
# colourful backdrop, so no real desktop content ends up in the pictures. Build first (dotnet build -c Release).
#   powershell -ExecutionPolicy Bypass -File tools\make-screenshots.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$img = "$root\docs\img"
New-Item -ItemType Directory -Force $img, "$img\raw" | Out-Null
$exe = "$root\src\SongIsland\bin\Release\net10.0-windows10.0.19041.0\SongIsland.exe"
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Name WinS -Namespace TS -MemberDefinition @'
[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern System.IntPtr FindWindow(string c, string t);
[StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
[DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(System.IntPtr h, int a, out RECT r, int size);
[DllImport("user32.dll")] public static extern bool SetWindowPos(System.IntPtr h, System.IntPtr after, int x, int y, int cx, int cy, uint f);
'@
$env:SONGISLAND_IGNOREFULLSCREEN = '1'      # a full-screen video is playing on the main monitor; do not let that hide the island

# the real SongIsland (if running) would fight for the shortcut; stop it and start it again at the end
$wasRunning = [bool](Get-Process SongIsland -ErrorAction SilentlyContinue)
Get-Process SongIsland -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 600

# the island lives on the monitor from settings.ini; use the same one
$name = ''
$ini = "$env:APPDATA\SongIsland\settings.ini"
if (Test-Path $ini) { $l = Get-Content $ini | Where-Object { $_ -like 'Monitor=*' } | Select-Object -First 1; if ($l) { $name = $l.Substring(8).Trim() } }
$scr = [System.Windows.Forms.Screen]::AllScreens | Where-Object { $_.DeviceName -eq $name } | Select-Object -First 1
if (-not $scr) { $scr = [System.Windows.Forms.Screen]::PrimaryScreen }
$wa = $scr.WorkingArea

function Pump([double]$sec) { $sw = [Diagnostics.Stopwatch]::StartNew(); while ($sw.Elapsed.TotalSeconds -lt $sec) { [System.Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 30 } }

# ---- a clean, colourful backdrop so no real desktop content is ever in the pictures
$BW = 560; $BH = 300
$form = New-Object System.Windows.Forms.Form
$form.FormBorderStyle = 'None'; $form.StartPosition = 'Manual'; $form.ShowInTaskbar = $false
$form.Size = New-Object System.Drawing.Size $BW, $BH
$form.Location = New-Object System.Drawing.Point ([int]($wa.Left + ($wa.Width - $BW) / 2)), $wa.Top
$form.Add_Paint({
    param($s, $e)
    $g = $e.Graphics; $g.SmoothingMode = 'AntiAlias'
    $rect = New-Object System.Drawing.Rectangle 0, 0, $BW, $BH
    $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(24, 24, 58)), ([System.Drawing.Color]::FromArgb(236, 120, 98)), 28.0
    $cb = New-Object System.Drawing.Drawing2D.ColorBlend 3
    $cb.Colors = [System.Drawing.Color[]]@([System.Drawing.Color]::FromArgb(22, 22, 52), [System.Drawing.Color]::FromArgb(112, 52, 128), [System.Drawing.Color]::FromArgb(244, 138, 100))
    $cb.Positions = [single[]]@(0.0, 0.55, 1.0)
    $br.InterpolationColors = $cb
    $g.FillRectangle($br, $rect)
    $glow = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(40, 255, 255, 255))
    $g.FillEllipse($glow, 40, 120, 220, 220); $g.FillEllipse($glow, 330, 40, 260, 260)
})
$form.Show()
Pump 1

function Shoot([string[]]$islandArgs, [int]$w, [int]$h, [string]$out) {
    $p = Start-Process $exe -ArgumentList $islandArgs -PassThru
    Pump 3.2
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen([int]($wa.Left + ($wa.Width - $w) / 2), $wa.Top, 0, 0, (New-Object System.Drawing.Size $w, $h))
    $g.Dispose(); $bmp.Save($out); $bmp.Dispose()
    Stop-Process -Id $p.Id -Force; Start-Sleep -Milliseconds 500
}

$names = 'Notch', 'Tab', 'Floating pill', 'Floating card'
foreach ($d in 0..3) {
    Shoot @('--demo', '--state', 'card', '--design', "$d") 500 140 "$img\raw\card-$d.png"
}
Shoot @('--demo', '--state', 'compact', '--design', '0') 500 60 "$img\raw\compact-0.png"
Shoot @('--demo', '--state', 'peek', '--design', '0') 500 80 "$img\raw\peek-0.png"
$form.Close()

# ---- labelled tiles -> montages
$font = New-Object System.Drawing.Font 'Segoe UI Semibold', 15, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
$sub = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(200, 255, 255, 255))
function Tile($path, [string]$label) {
    $src = [System.Drawing.Bitmap]::FromFile($path)
    $tile = New-Object System.Drawing.Bitmap $src.Width, ($src.Height + 38)
    $g = [System.Drawing.Graphics]::FromImage($tile); $g.TextRenderingHint = 'ClearTypeGridFit'
    $g.Clear([System.Drawing.Color]::FromArgb(23, 23, 27))
    $g.DrawImage($src, 0, 0)
    $sf = New-Object System.Drawing.StringFormat; $sf.Alignment = 'Center'
    $g.DrawString($label, $font, $sub, (New-Object System.Drawing.RectangleF 0, ($src.Height + 9), $src.Width, 26), $sf)
    $g.Dispose(); $src.Dispose()
    return $tile
}
$tiles = foreach ($d in 0..3) { Tile "$img\raw\card-$d.png" $names[$d] }
$tw = $tiles[0].Width; $th = $tiles[0].Height; $gap = 18
$m = New-Object System.Drawing.Bitmap ($tw * 2 + $gap * 3), ($th * 2 + $gap * 3)
$g = [System.Drawing.Graphics]::FromImage($m); $g.Clear([System.Drawing.Color]::FromArgb(14, 14, 17))
for ($i = 0; $i -lt 4; $i++) { $g.DrawImage($tiles[$i], $gap + ($i % 2) * ($tw + $gap), $gap + [math]::Floor($i / 2) * ($th + $gap)) }
$g.Dispose(); $m.Save("$img\designs.png"); $m.Dispose(); $tiles | ForEach-Object { $_.Dispose() }

$st = @((Tile "$img\raw\compact-0.png" 'Resting'), (Tile "$img\raw\peek-0.png" 'A new song starts'), (Tile "$img\raw\card-0.png" 'Hover for controls'))
$sw2 = $st[0].Width; $sh = ($st | Measure-Object Height -Sum).Sum + $gap * 4
$m = New-Object System.Drawing.Bitmap ($sw2 + $gap * 2), $sh
$g = [System.Drawing.Graphics]::FromImage($m); $g.Clear([System.Drawing.Color]::FromArgb(14, 14, 17))
$y = $gap; foreach ($t in $st) { $g.DrawImage($t, $gap, $y); $y += $t.Height + $gap }
$g.Dispose(); $m.Save("$img\states.png"); $m.Dispose(); $st | ForEach-Object { $_.Dispose() }

# ---- settings window: top of the page, and the bottom
function SettingsShot([bool]$end, [string]$out) {
    if ($end) { $env:SONGISLAND_SCROLLEND = '1' } else { $env:SONGISLAND_SCROLLEND = $null }
    $p = Start-Process $exe -ArgumentList '--demo', '--settings' -PassThru
    Start-Sleep 4
    $h = [TS.WinS]::FindWindow([NullString]::Value, 'SongIsland settings')
    [void][TS.WinS]::SetWindowPos($h, [IntPtr](-1), $wa.Left + 120, $wa.Top + 150, 560, 740, 0x0010)
    Start-Sleep -Milliseconds 900
    $r = New-Object TS.WinS+RECT; [void][TS.WinS]::DwmGetWindowAttribute($h, 9, [ref]$r, 16)     # the visible frame, without the invisible resize border
    $w = $r.R - $r.L; $ht = $r.B - $r.T
    $bmp = New-Object System.Drawing.Bitmap $w, $ht
    $g = [System.Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen($r.L, $r.T, 0, 0, (New-Object System.Drawing.Size $w, $ht)); $g.Dispose()
    $bmp.Save($out); $bmp.Dispose()
    Stop-Process -Id $p.Id -Force; Start-Sleep -Milliseconds 500
}
SettingsShot $false "$img\raw\settings-a.png"
SettingsShot $true "$img\raw\settings-b.png"
$env:SONGISLAND_SCROLLEND = $null
$a = [System.Drawing.Bitmap]::FromFile("$img\raw\settings-a.png"); $b = [System.Drawing.Bitmap]::FromFile("$img\raw\settings-b.png")
$m = New-Object System.Drawing.Bitmap ($a.Width + $b.Width + $gap * 3), ($a.Height + $gap * 2)
$g = [System.Drawing.Graphics]::FromImage($m)
$bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Rectangle 0, 0, $m.Width, $m.Height), ([System.Drawing.Color]::FromArgb(24, 24, 58)), ([System.Drawing.Color]::FromArgb(112, 52, 128)), 30.0
$g.FillRectangle($bg, 0, 0, $m.Width, $m.Height)
$g.DrawImage($a, $gap, $gap); $g.DrawImage($b, $a.Width + $gap * 2, $gap)
$g.Dispose(); $m.Save("$img\settings.png"); $m.Dispose(); $a.Dispose(); $b.Dispose()

Copy-Item "$img\raw\card-0.png" "$img\island.png" -Force      # the banner uses this one
Remove-Item "$img\raw" -Recurse -Force
$env:SONGISLAND_IGNOREFULLSCREEN = $null
if ($wasRunning) { Start-Process "$root\artifacts\publish\SongIsland.exe" -ArgumentList '--background' }
Get-ChildItem $img | Select-Object Name, Length | Format-Table -AutoSize | Out-String
