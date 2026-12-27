# Exercise the upgrade from the released build under the same host and client conditions.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Requires disposable CI' }
$target = Join-Path $env:RUNNER_TEMP 'BV upgrade'
$old = "$PWD\work\baseline.exe"
Invoke-WebRequest 'https://github.com/jos3bv/BV-Remote-Desktop/releases/download/v0.1-alpha/BV-Host-0.1-alpha-Setup.exe' -OutFile $old
if ((Get-FileHash $old).Hash -ne '1e05a5502e523e48273c14498d9065413e24b6ecb243bc018494ab88051a919b') { throw 'Wrong baseline' }
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /reference:System.Windows.Forms.dll /out:work\WindowCheck.exe tests\pair\WindowCheck.cs
if ($LASTEXITCODE) { throw 'Window test compilation failed' }
foreach ($phase in 'baseline','upgrade') {
    $setup = if ($phase -eq 'baseline') { $old } else { (Get-Item out/BV-Host-0.1.1-alpha-Setup.exe).FullName }
    $p = Start-Process $setup -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=`"$target`"" -Wait -PassThru
    if ($p.ExitCode) { throw "Installer failed $($p.ExitCode)" }
    & .\work\WindowCheck.exe $target $phase
    if ($LASTEXITCODE) { throw "Window check failed in $phase" }
    $identity = (Get-FileHash "$target\Sunshine\config\credentials\cacert.pem").Hash
    if ($phase -eq 'baseline') { $original = $identity }
    elseif ($original -ne $identity) { throw 'Upgrade changed the PC certificate' }
}
$uninstall = Start-Process "$target\unins000.exe" -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait -PassThru
if ($uninstall.ExitCode) { throw 'Upgrade uninstall failed' }
