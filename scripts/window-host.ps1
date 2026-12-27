# Exercise the upgrade from the released build under the same host and client conditions.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Requires disposable CI' }
$target = Join-Path $env:RUNNER_TEMP 'BV upgrade'
$old = "$PWD\work\baseline.exe"
Invoke-WebRequest 'https://github.com/jos3bv/BV-Remote-Desktop/releases/download/v0.1-alpha/BV-Host-0.1-alpha-Setup.exe' -OutFile $old
if ((Get-FileHash $old).Hash -ne '1e05a5502e523e48273c14498d9065413e24b6ecb243bc018494ab88051a919b') { throw 'Wrong baseline' }
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /reference:System.Windows.Forms.dll /out:work\WindowCheck.exe tests\pair\WindowCheck.cs
if ($LASTEXITCODE) { throw 'Window test compilation failed' }
$previous = "$PWD\work\previous.exe"
Invoke-WebRequest 'https://github.com/jos3bv/BV-Remote-Desktop/releases/download/v0.1.1-alpha/BV-Host-0.1.1-alpha-Setup.exe' -OutFile $previous
if ((Get-FileHash $previous).Hash -ne '1bedee68eb818db2662bd5027fc23eab7a404c44f541445323dffcbdd112685f') { throw 'Wrong previous release' }
foreach ($phase in 'baseline','previous','upgrade') {
    $setup = if ($phase -eq 'baseline') { $old } elseif ($phase -eq 'previous') { $previous } else { (Get-Item out/BV-Host-0.2.0-alpha-Setup.exe).FullName }
    $p = Start-Process $setup -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=`"$target`"" -Wait -PassThru
    if ($p.ExitCode) { throw "Installer failed $($p.ExitCode)" }
    if ($phase -eq 'previous') {
        $probe = Start-Process "$target\BVHost.exe" -ArgumentList '--check' -PassThru
        if (!$probe.WaitForExit(90000) -or $probe.ExitCode) { throw 'Previous release API check failed' }
        'Verified installation and local API of 0.1.1 before upgrade'
    } else {
        & .\work\WindowCheck.exe $target $phase
        if ($LASTEXITCODE) { throw "Window check failed in $phase" }
    }
    $identity = (Get-FileHash "$target\Sunshine\config\credentials\cacert.pem").Hash
    if ($phase -eq 'baseline') { $original = $identity }
    elseif ($original -ne $identity) { throw 'Upgrade changed the PC certificate' }
}
$uninstall = Start-Process "$target\unins000.exe" -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait -PassThru
if ($uninstall.ExitCode) { throw 'Upgrade uninstall failed' }
