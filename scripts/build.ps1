$ErrorActionPreference = 'Stop'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "找不到 csc.exe: $csc" }

$repoRoot = Split-Path $PSScriptRoot -Parent
$src = Join-Path $repoRoot 'src\GTA6Hub.cs'
$distDir = Join-Path $repoRoot 'dist'
New-Item -ItemType Directory -Force -Path $distDir | Out-Null
$out = Join-Path $distDir 'GTA6-Hub.exe'

$refDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$args = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    '/utf8output',
    ("/out:" + $out),
    ('/reference:' + (Join-Path $refDir 'System.dll')),
    ('/reference:' + (Join-Path $refDir 'System.Core.dll')),
    ('/reference:' + (Join-Path $refDir 'System.Windows.Forms.dll')),
    ('/reference:' + (Join-Path $refDir 'System.Drawing.dll')),
    ('/reference:' + (Join-Path $refDir 'System.Web.Extensions.dll')),
    ('/reference:' + (Join-Path $refDir 'System.IO.Compression.dll')),
    ('/reference:' + (Join-Path $refDir 'System.IO.Compression.FileSystem.dll')),
    ('/reference:' + (Join-Path $refDir 'System.Net.Http.dll')),
    $src
)

Write-Host "正在编译 $src -> $out ..."
& $csc @args
if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码: $LASTEXITCODE" }
Write-Host ("编译成功: {0} ({1} KB)" -f $out, [math]::Round((Get-Item $out).Length / 1KB, 1))
