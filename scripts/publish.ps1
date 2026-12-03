param(
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"

# السكربت شغال من فولدر scripts، فبنطلع لفولدر المشروع (اللي فيه VehicleInspection.csproj).
$root = $PSScriptRoot
if (-not (Test-Path (Join-Path $root "VehicleInspection.csproj"))) {
    $root = Split-Path $PSScriptRoot -Parent
}
$out = Join-Path $root "publish"

Write-Host "Publishing self-contained build to: $out" -ForegroundColor Cyan
dotnet publish $root -c Release -r $Runtime --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $out

# Copy the current database so the data travels with the published app.
$db = Join-Path $root "inspection.db"
if (Test-Path $db) {
    Copy-Item $db (Join-Path $out "inspection.db") -Force
    Write-Host "Copied inspection.db into the publish folder." -ForegroundColor Green
}

# نسخة التشغيل اليومية (اللي أيقونة الديسكتوب بتفتحها) بتعيش في فولدر المشروع، فبنحدّثها مع كل بناء.
$runExe = Join-Path $root "VehicleInspection.exe"
try {
    Copy-Item (Join-Path $out "VehicleInspection.exe") $runExe -Force -ErrorAction Stop
    Copy-Item (Join-Path $out "VehicleInspection.staticwebassets.endpoints.json") (Join-Path $root "VehicleInspection.staticwebassets.endpoints.json") -Force
    Write-Host "Updated the run copy in the project folder." -ForegroundColor Green
} catch {
    Write-Warning "Could not update the run copy in the project folder (probably the app is open). Close it and run the script again."
}

# Keep the instructions with the portable build.
$readme = Join-Path $root "README.txt"
if (Test-Path $readme) {
    Copy-Item $readme (Join-Path $out "README.txt") -Force
}

Write-Host ""
Write-Host "Done. Copy the whole publish folder to the other PC and run VehicleInspection.exe" -ForegroundColor Green
Write-Host "No .NET installation is needed on the target PC." -ForegroundColor Green
