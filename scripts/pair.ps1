# Disposable CI runner only, against the staging directory, never an installed user profile.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Requires disposable CI' }
$target = "$PWD\work\stage\Sunshine"
$source = 'work/moonlight/app/src/main/java/com/limelight/nvstream/http'
git clone --quiet --depth 1 --branch v12.2 https://github.com/moonlight-stream/moonlight-android.git work/moonlight
if ((git -C work/moonlight rev-parse HEAD) -ne 'b48494cb96bff23d8886c4775cc4f39a1075495d') { throw 'Unexpected client' }
$repository = 'https://repo.maven.apache.org/maven2'
Invoke-WebRequest "$repository/org/bouncycastle/bcprov-jdk18on/1.85.2/bcprov-jdk18on-1.85.2.jar" -OutFile work/bc.jar
Invoke-WebRequest "$repository/xmlpull/xmlpull/1.1.3.1/xmlpull-1.1.3.1.jar" -OutFile work/xml.jar
if ((Get-FileHash work/bc.jar).Hash -ne '986b0fb92ec10e0c66b43e036ce0077e6150cfaecd1db9fb92b56672e157afe5') { throw 'Unexpected BC' }
if ((Get-FileHash work/xml.jar).Hash -ne '34e08ee62116071cbb69c0ed70d15a7a5b208d62798c59f2120bb8929324cb63') { throw 'Unexpected XML' }
keytool -genkeypair -keyalg RSA -keysize 2048 -dname 'CN=BVTest' -validity 1 -storetype PKCS12 -keystore work/client.p12 -alias test -storepass temporary
if ($LASTEXITCODE) { throw 'Could not create disposable certificate' }
javac -encoding UTF-8 -d work/classes -cp 'work/bc.jar;work/xml.jar' "$source/PairingManager.java" "$source/LimelightCryptoProvider.java" tests/pair/NvHTTP.java tests/pair/LimeLog.java
if ($LASTEXITCODE) { throw 'JVM adapter compilation failed' }
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /reference:System.Web.Extensions.dll /out:work\PairCheck.exe /reference:System.Xml.Linq.dll host\RemoteAccess.cs host\Engine.cs tests\pair\PairCheck.cs
if ($LASTEXITCODE) { throw 'Test compilation failed' }
& .\work\PairCheck.exe $target
if ($LASTEXITCODE) { throw "Pairing check failed at stage $LASTEXITCODE" }
