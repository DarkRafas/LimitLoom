# Only run on a disposable GitHub-hosted Windows runner.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') { throw 'Use a fresh hosted runner' }
$dir = Join-Path $env:LOCALAPPDATA 'Programs\LimitLoom'
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Test-Path $dir) { throw 'Unexpected installation' }
$setup = Get-ChildItem candidate\*Setup.exe
if ($setup.Count -ne 1) { throw 'Expected one installer' }
if ($setup.VersionInfo.ProductName -ne 'LimitLoom') { throw 'Incorrect installer name' }
$version = ([xml](Get-Content Desktop/LimitLoom.csproj -Raw)).Project.PropertyGroup.Version
if ($setup.VersionInfo.ProductVersion -ne $version) { throw 'Incorrect installer version' }
$process = Start-Process -FilePath $setup.FullName -ArgumentList '/S' -PassThru -Wait
if ($process.ExitCode) { throw 'Install failed' }
foreach ($file in 'LimitLoom.exe','codex.exe','SBOM.cdx.json','PRIVACY.txt','Uninstall.exe') {
    if (!(Test-Path (Join-Path $dir $file))) { throw "Missing $file" }
}
foreach ($name in 'LimitLoom.exe','LimitLoom.dll','Usage.dll') {
    $metadata = (Get-Item (Join-Path $dir $name)).VersionInfo
    if ($metadata.ProductName -ne 'LimitLoom' -or $metadata.ProductVersion -ne $version) { throw "Incorrect metadata for $name" }
}
if ((Get-ItemProperty -Path $run -Name LimitLoom -ErrorAction SilentlyContinue).LimitLoom) { throw 'Unexpected login startup' }
$uninstall = Start-Process -FilePath (Join-Path $dir 'Uninstall.exe') -ArgumentList '/S' -PassThru -Wait
if ($uninstall.ExitCode -or (Test-Path (Join-Path $dir 'LimitLoom.exe'))) { throw 'Uninstall failed' }
