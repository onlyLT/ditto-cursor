param([switch]$Regenerate, [switch]$Test, [string]$Output)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not $Output) { $Output = Join-Path $PSScriptRoot '..\..\DittoCursor.exe' }
$Output = [IO.Path]::GetFullPath($Output)
Push-Location -LiteralPath $PSScriptRoot
try {
    if ($Regenerate) {
        & node.exe export.cjs
        if ($LASTEXITCODE -ne 0) { throw 'Sprite export failed' }
        & node.exe export-sound.cjs
        if ($LASTEXITCODE -ne 0) { throw 'Audio export failed' }
    }
    $common = @('/nologo','/codepage:65001','/optimize+','/platform:anycpu','/warn:4','/warnaserror+',
        '/langversion:5','/win32manifest:app.manifest','/win32icon:assets\paper.ico',
        '/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll',
        '/resource:assets\previews.png,previews.png','/resource:assets\toys.png,toys.png',
        '/resource:assets\paper.ico,ditto.ico')
    foreach ($number in 0..9) {
        $common += "/resource:assets\form-$number.png,form-$number.png"
    }
    foreach ($sound in (Get-ChildItem -LiteralPath 'assets\sounds' -Filter '*.wav' | Sort-Object Name)) {
        $common += '/resource:assets\sounds\' + $sound.Name + ',' + $sound.Name
    }
    $sources = @('App.cs','Drawing.cs','Motion.cs','Native.cs','Panel.cs','CursorMode.cs','Checks.cs')
    $sources += @('Dynamics.cs','Rig.cs','Volume.cs','Paper.cs','PaperItems.cs','Accents.cs','ModelsA.cs','ModelsB.cs','ModelsC.cs')
    if ($Test) {
        New-Item -ItemType Directory -Path 'obj' -Force | Out-Null
        & $compiler @common /target:exe /define:TEST /out:obj\checks.exe @sources Studio.cs
        if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
        & '.\obj\checks.exe' --self-test
        if ($LASTEXITCODE -ne 0) { throw 'Desktop tests failed' }
    }
    & $compiler @common /target:winexe "/out:$Output" @sources
    if ($LASTEXITCODE -ne 0) { throw 'Desktop compilation failed' }
    Get-Item -LiteralPath $Output | Select-Object FullName, Length, LastWriteTime
}
finally { Pop-Location }
