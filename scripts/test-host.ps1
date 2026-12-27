# Only for clean disposable Windows runners. Never use a live user installation.
$ErrorActionPreference = 'Stop'
$target = Join-Path $env:RUNNER_TEMP 'BV test'
$installer = Get-Item out/BV-Host-0.1.1-alpha-Setup.exe
$p = Start-Process $installer.FullName -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=`"$target`"" -Wait -PassThru
if ($p.ExitCode) { throw "Setup failed $($p.ExitCode)" }
$exe = "$target\Sunshine\sunshine.exe"
if ((Get-FileHash $exe).Hash -ne (Get-FileHash work/stage/Sunshine/sunshine.exe).Hash) { throw 'Engine changed' }
$check = Start-Process "$target\BVHost.exe" -ArgumentList '--check' -PassThru
if (!$check.WaitForExit(120000)) { throw 'Engine check timed out' }
if ($check.ExitCode) {
    Get-Content "$target\check.log" -ErrorAction SilentlyContinue
    Get-Content "$target\Sunshine\config\sunshine.log" -Tail 40 -ErrorAction SilentlyContinue
    throw "Local API check failed $($check.ExitCode)"
}
"Verified authenticated local API, desktop profile and pending pairings."
$uninstall = Start-Process "$target\unins000.exe" -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait -PassThru
if ($uninstall.ExitCode -or (Test-Path $exe)) { throw 'Uninstall failed' }
