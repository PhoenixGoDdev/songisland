# Builds the setup program into artifacts\installer. Needs the .NET 10 SDK and Inno Setup 6.
#   powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1 [-Version 1.0.0]
param([string]$Version = '1.0.0')
$root = Split-Path $PSScriptRoot -Parent

$iscc = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup 6 not found. Get it from https://jrsoftware.org/isdl.php" }

# self-contained: the installed app does not need .NET on the PC
$app = "$root\artifacts\app"
if (Test-Path $app) { Remove-Item $app -Recurse -Force }
dotnet publish "$root\src\SongIsland" -c Release -r win-x64 --self-contained true `
    -p:Version=$Version -p:DebugType=none -o $app
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

& $iscc /Qp "/DAppVersion=$Version" "$root\installer\SongIsland.iss"
if ($LASTEXITCODE -ne 0) { throw "installer build failed" }

Get-ChildItem "$root\artifacts\installer\SongIsland-Setup-$Version.exe" | Select-Object Name, @{n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } }
