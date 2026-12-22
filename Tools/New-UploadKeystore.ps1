$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$directory = Join-Path $root 'Keystore'
$keystore = Join-Path $directory 'rdcorporation-upload.keystore'

if (Test-Path $keystore) { throw "Keystore already exists: $keystore. Refusing to overwrite it." }

$keytool = Get-ChildItem 'C:\Program Files\Unity\Hub\Editor\*\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe' -ErrorAction SilentlyContinue |
	Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
if (-not $keytool) { $keytool = (Get-Command keytool -ErrorAction Stop).Source }

New-Item -ItemType Directory -Force -Path $directory | Out-Null
Write-Host 'keytool asks for a password, then your name. Write the password down.'
& $keytool -genkeypair -v -keystore $keystore -storetype PKCS12 -alias 'rdcorporation-upload' -keyalg RSA -keysize 4096 -validity 10000
if ($LASTEXITCODE -ne 0) { throw "keytool failed with exit code $LASTEXITCODE" }

Write-Host "Created $keystore. Back it up outside the repository."
Write-Host 'Next in Unity: RD Corporation > Android > Set signing password, then Build release AAB.'
