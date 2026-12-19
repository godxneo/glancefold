param([string]$Compiler, [switch]$Test)
$ErrorActionPreference = "Stop"
Set-Location -LiteralPath $PSScriptRoot
if (!$Compiler) {
    $vs = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $vs) {
        $Compiler = & $vs -latest -products '*' -find 'MSBuild\Current\Bin\Roslyn\csc.exe' | Select-Object -First 1
    }
}
if (!$Compiler) { throw 'Use -Compiler with the path to Roslyn csc.exe (VS 2022, C# 10+).' }
$out = Join-Path (Split-Path -Parent $PSScriptRoot) 'GlanceFold'
[void][IO.Directory]::CreateDirectory($out)
$flags = @('/nologo','/optimize+','/deterministic+','/langversion:10','/warnaserror+','/codepage:65001','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
& $Compiler @flags /target:winexe /win32manifest:app.manifest "/out:$out\GlanceFold.exe" Program.cs Languages.cs Scanner.cs ShellThumb.cs MainForm.cs Tabs.cs GalleryGrid.cs
if ($LASTEXITCODE) { throw 'Build failed.' }
Copy-Item -LiteralPath 'GlanceFold.exe.config' -Destination $out
if ($Test) {
    $qa = Join-Path (Split-Path -Parent $PSScriptRoot) 'Checks'
    [void][IO.Directory]::CreateDirectory($qa)
    Copy-Item -LiteralPath "$out\GlanceFold.exe" -Destination $qa
    Copy-Item -LiteralPath 'GlanceFold.exe.config' -Destination "$qa\GalleryTests.exe.config"
    & $Compiler @flags /target:exe /win32manifest:app.manifest "/out:$qa\GalleryTests.exe" "/r:$qa\GlanceFold.exe" tests\GalleryTests.cs
    if ($LASTEXITCODE) { throw 'Test build failed.' }
    & "$qa\GalleryTests.exe"
    if ($LASTEXITCODE) { throw 'Tests failed.' }
}
