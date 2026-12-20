param([switch]$Test,[switch]$StageOnly)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$net="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$csc=Join-Path $net 'csc.exe'
New-Item -ItemType Directory -Force build,dist | Out-Null
& $csc /nologo /out:build\Icon.exe /r:System.Drawing.dll tools\Icon.cs
if($LASTEXITCODE){throw 'Failed to build icon'}
& .\build\Icon.exe
if($LASTEXITCODE){throw 'Failed to render icon'}
$flags=@('/nologo','/platform:x64','/codepage:65001','/optimize+','/win32icon:build\LightDrawer.ico',
    "/lib:$net\WPF",'/r:PresentationCore.dll','/r:PresentationFramework.dll','/r:WindowsBase.dll',
    '/r:System.Xaml.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll','/r:Microsoft.CSharp.dll','src\*.cs')
& $csc /target:winexe /out:build\LightDrawer.exe @flags
if($LASTEXITCODE){throw 'Failed to compile LightDrawer'}
if($Test){
    & $csc /target:exe /out:build\Checks.exe /main:LightDrawer.Checks @flags tools\Checks.cs
    if($LASTEXITCODE){throw 'Failed to compile tests'}
    & .\build\Checks.exe
    if($LASTEXITCODE){throw 'Checks failed'}
}
if(!$StageOnly){Copy-Item -LiteralPath build\LightDrawer.exe -Destination dist\LightDrawer.exe -Force}
