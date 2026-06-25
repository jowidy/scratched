$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$release = Join-Path $root "release"
$publish = Join-Path $release "publish"
$zip = Join-Path $release "Scratched-win-x64.zip"
$sha = "$zip.sha256.txt"

Remove-Item -LiteralPath $publish -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $release -Force | Out-Null

dotnet publish (Join-Path $root "src\Scratched.App\Scratched.App.csproj") `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -o $publish

Remove-Item -LiteralPath $zip -Force -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $publish "*") -DestinationPath $zip

$hash = Get-FileHash -Algorithm SHA256 -LiteralPath $zip
"$($hash.Hash)  $(Split-Path -Leaf $zip)" | Set-Content -LiteralPath $sha

Write-Host "Wrote $zip"
Write-Host "Wrote $sha"

