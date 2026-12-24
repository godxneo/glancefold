[CmdletBinding()]
param([string]$Compiler, [switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    if (!$Compiler) {
        $vs = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
        if (Test-Path -LiteralPath $vs) {
            $Compiler = & $vs -latest -products '*' -find 'MSBuild\Current\Bin\Roslyn\csc.exe' | Select-Object -First 1
        }
    }
    if (!$Compiler) { throw 'Pass -Compiler with the path to VS 2022 Roslyn csc.exe.' }
    $out = Join-Path $PSScriptRoot 'build\GlanceFold'
    [void][IO.Directory]::CreateDirectory($out)
    $flags = @('/nologo','/optimize+','/deterministic+','/langversion:10','/warnaserror+','/codepage:65001',
        '/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/win32icon:GlanceFold.ico','/win32manifest:app.manifest')
    & $Compiler @flags /target:winexe "/out:$out\GlanceFold.exe" Program.cs Languages.cs Scanner.cs ShellThumb.cs MainForm.cs Tabs.cs GalleryGrid.cs HeaderControls.cs CardCaptions.cs Selection.cs Interaction.cs Preferences.cs FileActions.cs FileJobs.cs ImagePreview.cs StartupOption.cs CardIcon.cs Library.cs Details.cs Appearance.cs TypeFilter.cs Session.cs Tray.cs ShellMenu.cs
    if ($LASTEXITCODE) { throw 'Build failed.' }
    Copy-Item -LiteralPath 'GlanceFold.exe.config','README.txt','LICENSE.txt' -Destination $out
    if ($Test) {
        $qa = Join-Path $PSScriptRoot 'build\Checks'
        [void][IO.Directory]::CreateDirectory($qa)
        Copy-Item -LiteralPath "$out\GlanceFold.exe" -Destination $qa
        Copy-Item -LiteralPath 'GlanceFold.exe.config' -Destination "$qa\GalleryTests.exe.config"
        & $Compiler @flags /target:exe "/out:$qa\GalleryTests.exe" "/r:$qa\GlanceFold.exe" tests\GalleryTests.cs tests\NavigationTests.cs tests\Features.cs tests\CaptionTests.cs tests\ManagerTests.cs tests\FeedbackTests.cs tests\LibraryTests.cs tests\AppearanceTests.cs tests\SessionTests.cs
        if ($LASTEXITCODE) { throw 'Test build failed.' }
        & "$qa\GalleryTests.exe" --library
        if ($LASTEXITCODE) { throw 'Library tests failed.' }
        & "$qa\GalleryTests.exe" --manager
        if ($LASTEXITCODE) { throw 'File manager tests failed.' }
        & "$qa\GalleryTests.exe"
        if ($LASTEXITCODE) { throw 'Regression tests failed.' }
        & "$qa\GalleryTests.exe" --navigation
        if ($LASTEXITCODE) { throw 'Navigation tests failed.' }
        & "$qa\GalleryTests.exe" --features
        if ($LASTEXITCODE) { throw 'Feature tests failed.' }
    }
    Write-Output $out
}
finally { Pop-Location }
