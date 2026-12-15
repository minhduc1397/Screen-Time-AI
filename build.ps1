# Dong goi Screen Time thanh 1 file: dist\ScreenTime-Setup.exe
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
python -I (Join-Path $root 'make_icon.py') $root
$ico = Join-Path $root 'icon.ico'
$out = Join-Path $dist 'ScreenTime-Setup.exe'
Remove-Item $out -ErrorAction SilentlyContinue
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$src = Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object FullName
& $csc /nologo /target:winexe /optimize+ /utf8output "/win32icon:$ico" "/resource:$ico,app.ico" "/out:$out" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:Microsoft.CSharp.dll $src
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $out)) { throw 'Bien dich that bai' }
"Da tao: $out ($([math]::Round((Get-Item $out).Length/1KB)) KB)"
