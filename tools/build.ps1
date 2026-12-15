# Dong goi Screen Time thanh 1 file: dist\ScreenTime-Setup.exe
#   .\tools\build.ps1            -> ve icon + bien dich
#   .\tools\build.ps1 -NoIcon    -> chi bien dich (dung icon co san trong assets\)
param([switch]$NoIcon)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$assets = Join-Path $root 'assets'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
if (-not $NoIcon) { python -I (Join-Path $root 'tools\make_icon.py') $assets }
$ico = Join-Path $assets 'icon.ico'
$out = Join-Path $dist 'ScreenTime-Setup.exe'
Remove-Item $out -ErrorAction SilentlyContinue
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$src = Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object FullName
& $csc /nologo /target:winexe /optimize+ /utf8output "/win32icon:$ico" "/resource:$ico,app.ico" "/out:$out" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:Microsoft.CSharp.dll $src
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $out)) { throw 'Bien dich that bai' }
"Da tao: $out ($([math]::Round((Get-Item $out).Length/1KB)) KB)"
