# Chay bai kiem tra tu dong (dung thu muc du lieu tam, khong dong toi du lieu that)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('screentime-test-' + [guid]::NewGuid().ToString('N'))
$exe = Join-Path $tmp 'Tests.exe'
New-Item -ItemType Directory -Force (Join-Path $tmp 'data') | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$src = @(Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object FullName) + (Join-Path $root 'tests\Tests.cs')
& $csc /nologo /target:exe /main:Tests "/out:$exe" "/resource:$(Join-Path $root 'assets\icon.ico'),app.ico" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:Microsoft.CSharp.dll $src
if ($LASTEXITCODE -ne 0) { throw 'Bien dich bai kiem tra that bai' }
$env:SCREENTIME_DATA = Join-Path $tmp 'data'
try { & $exe; $code = $LASTEXITCODE }
finally { Remove-Item Env:SCREENTIME_DATA; Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }
exit $code
