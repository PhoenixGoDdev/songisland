# Builds a single-file SongIsland.exe into artifacts\publish.
#   powershell -ExecutionPolicy Bypass -File scripts\build.ps1 [-Version 1.0.0]
param([string]$Version = '1.0.0')
$root = Split-Path $PSScriptRoot -Parent
Get-Process SongIsland -ErrorAction SilentlyContinue | Stop-Process -Force
dotnet publish "$root\src\SongIsland" -c Release -r win-x64 --self-contained false `
    -p:PublishSingleFile=true -p:Version=$Version -o "$root\artifacts\publish"
if ($LASTEXITCODE -ne 0) { throw "publish failed" }
Get-ChildItem "$root\artifacts\publish\SongIsland.exe" | Select-Object Name, @{n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } }
