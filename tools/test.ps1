# Runs the automated tests (uses a temp data folder, never touches real data)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('screentime-test-' + [guid]::NewGuid().ToString('N'))
$exe = Join-Path $tmp 'Tests.exe'
New-Item -ItemType Directory -Force (Join-Path $tmp 'data') | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$src = @(Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object FullName) + (Join-Path $root 'tests\Tests.cs')
& $csc /nologo /target:exe /main:Tests "/out:$exe" "/resource:$(Join-Path $root 'assets\icon.ico'),app.ico" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:Microsoft.CSharp.dll $src
if ($LASTEXITCODE -ne 0) { throw 'Building the tests failed' }
$env:SCREENTIME_DATA = Join-Path $tmp 'data'
$env:SCREENTIME_SRC = Join-Path $root 'src'
try { & $exe; $code = $LASTEXITCODE }
finally { Remove-Item Env:SCREENTIME_DATA, Env:SCREENTIME_SRC; Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }
exit $code
