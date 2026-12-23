param(
    [string]$KeystorePath = "keystore\nuraherbex-upload.keystore",
    [string]$KeyAlias = "nuraherbex",
    [string]$StorePassword = $env:ANDROID_KEYSTORE_PASSWORD,
    [string]$KeyPassword = $env:ANDROID_KEY_PASSWORD,
    [switch]$CreateKeystore
)

Set-Location $PSScriptRoot
$tfm = "net10.0-android36.0"
$fullKeystore = Join-Path $PSScriptRoot $KeystorePath

if ($CreateKeystore -and -not (Test-Path $fullKeystore)) {
    $keytool = Get-ChildItem "C:\Program Files\Android\openjdk" -Filter "keytool.exe" -Recurse -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty FullName
    if (-not $keytool) {
        Write-Error "keytool.exe was not found under C:\Program Files\Android\openjdk."
        exit 1
    }
    New-Item -ItemType Directory -Force -Path (Split-Path $fullKeystore -Parent) | Out-Null
    Write-Host "Creating upload keystore at $fullKeystore ..." -ForegroundColor Cyan
    & $keytool -genkeypair -v -keystore $fullKeystore -alias $KeyAlias -keyalg RSA -keysize 2048 -validity 10000
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}

if (-not (Test-Path $fullKeystore)) {
    Write-Host "Keystore not found: $fullKeystore" -ForegroundColor Yellow
    Write-Host "Run once with -CreateKeystore to generate your Play Store upload keystore (keep a safe backup!):" -ForegroundColor Yellow
    Write-Host "  .\publish-android-aab.ps1 -CreateKeystore" -ForegroundColor White
    exit 1
}

if (-not $StorePassword) {
    $sec = Read-Host "Enter Keystore password" -AsSecureString
    $StorePassword = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec))
}
if (-not $KeyPassword) { $KeyPassword = $StorePassword }

dotnet restore src/Nuraherbex.UI -v q; if ($LASTEXITCODE) { exit $LASTEXITCODE }
dotnet restore src/Nuraherbex.Maui -p:TargetFrameworks=$tfm -v q; if ($LASTEXITCODE) { exit $LASTEXITCODE }

dotnet publish src/Nuraherbex.Maui `
    -f $tfm `
    -c Release `
    -p:AndroidPackageFormat=aab `
    -p:AndroidKeyStore=true `
    -p:AndroidSigningKeyStore="$fullKeystore" `
    -p:AndroidSigningKeyAlias="$KeyAlias" `
    -p:AndroidSigningStorePass="$StorePassword" `
    -p:AndroidSigningKeyPass="$KeyPassword"

if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "Signed Play Store .aab output:" -ForegroundColor Green
    Get-ChildItem "src\Nuraherbex.Maui\bin\Release\$tfm\publish" -Filter "*.aab" -ErrorAction SilentlyContinue | Select-Object FullName,Length
}
exit $LASTEXITCODE
