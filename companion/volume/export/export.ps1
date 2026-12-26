# Re-render the optional glossy sprites on Windows using .NET Framework and Node.js 22+.
# Pass -Verify to compare a fresh export with the shipped sheets without replacing them.
param([switch]$Verify, [string]$Scratch = (Join-Path $PSScriptRoot 'obj'))
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$desktop = Join-Path $PSScriptRoot '..\..\..\desktop'
$src = (Get-ChildItem -Path "$desktop\*.cs" -Exclude 'Studio.cs').FullName
$folder = (New-Item -ItemType Directory -Path $Scratch -Force).FullName
$exe = Join-Path $folder 'Atlas.exe'
& $compiler /nologo /codepage:65001 /optimize+ /langversion:5 /target:exe /main:DittoDesktop.ArtExport `
    "/out:$exe" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll @src "$PSScriptRoot\Atlas.cs"
if ($LASTEXITCODE) { throw 'Atlas compilation failed' }
& $exe $folder
if ($LASTEXITCODE) { throw 'Atlas rendering failed' }
$options = @()
if ($Verify) { $options += '--verify' }
& node.exe "$PSScriptRoot\pack.cjs" $folder @options
if ($LASTEXITCODE) { throw 'Atlas packaging failed' }
