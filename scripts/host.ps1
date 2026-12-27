# Run from a clean checkout on Windows x64 with Inno Setup 6 and .NET Framework 4.8.
$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$stage = "$root\work\stage"
New-Item -ItemType Directory -Path $stage, "$root\out" -Force | Out-Null
$upstream = 'https://github.com/SunshineStream/Sunshine/releases/download/v2026.914.233613/Sunshine-Windows-AMD64-lite.zip'
Invoke-WebRequest $upstream -OutFile work/motor.zip
if ((Get-FileHash work/motor.zip).Hash -ne '233008e46f4c0e501a586cbfd6c4fd4a4c0d414a0b5fc7f13c070eb92ec3824b') {
    throw 'Sunshine checksum mismatch'
}
Expand-Archive work/motor.zip -DestinationPath $stage
$cfg = "$stage\Sunshine\config"
New-Item -ItemType Directory -Path $cfg | Out-Null
Copy-Item host/sunshine.conf, host/bv-apps.json $cfg
Copy-Item LICENSE, NOTICE.md, host/Sunshine-NOTICE $stage

Add-Type -AssemblyName System.Drawing
$bitmap = [System.Drawing.Bitmap]::new(64,64)
$canvas = [System.Drawing.Graphics]::FromImage($bitmap)
$canvas.Clear([System.Drawing.ColorTranslator]::FromHtml('#192532'))
$pen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#69E2C0'), 5)
$canvas.DrawRectangle($pen, 10, 13, 44, 30)
$canvas.DrawLine($pen, 32, 43, 32, 51)
$canvas.DrawLine($pen, 21, 51, 43, 51)
$icon = [System.Drawing.Icon]::FromHandle($bitmap.GetHicon())
$file = [IO.File]::Create("$root\work\display.ico")
$icon.Save($file)
$file.Close()
$icon.Dispose()
$pen.Dispose()
$canvas.Dispose()
$bitmap.Dispose()

& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:work\display.ico /reference:System.Web.Extensions.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /out:work\stage\BVHost.exe /reference:System.Xml.Linq.dll host\Host.cs host\Engine.cs host\RemoteAccess.cs
if ($LASTEXITCODE) { throw 'Compilation failed' }
$compiler = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
if (!(Test-Path $compiler)) { $compiler = (Get-Command ISCC.exe).Source }
& $compiler /Qp host\setup.iss
if ($LASTEXITCODE) { throw 'Packaging failed' }
Get-FileHash out/*.exe
