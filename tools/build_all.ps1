# Build and deploy the three self-authored mods.
#
# Prerequisites:
#   PS_GAME_DIR : path to the game root (contains "Probably Stolen_Data\Managed")
#   game closed ; dotnet SDK 8 installed
#
# Note: my full iteration pipeline also has a "rebuild third-party mods" stage.
#       That stage depends on other people's sources and is intentionally not shipped
#       here, so this script covers the self-authored three only. See docs/rebuild.md.
#
# Comments are ASCII on purpose: Windows PowerShell 5.1 reads a BOM-less UTF-8 .ps1
# as GBK and fails to parse it.
$ErrorActionPreference = "Stop"
if (-not $env:PS_GAME_DIR) { throw "Set PS_GAME_DIR to the game root directory first" }
$GAME = $env:PS_GAME_DIR
$root = Split-Path -Parent $PSScriptRoot

Write-Host "== 1/3 build ==" -ForegroundColor Cyan
# The stub assembly must come first: ZhbTweaks references its output.
# Its assembly name matches the target mod exactly, so at runtime the real
# assembly is resolved by name and no reflection is needed.
dotnet build "$root\mods\zhb_tweaks\stub\UpperDistrictStubs.csproj" -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { throw "stub assembly build failed" }
dotnet build "$root\mods\zhb_tweaks\src\ZhbTweaks.csproj" -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { throw "zhb_tweaks build failed" }
dotnet build "$root\mods\better_doctor\src\BetterDoctor.csproj" -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { throw "better_doctor build failed" }
dotnet build "$root\mods\better_turbo\src\BetterTurbo.csproj" -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { throw "better_turbo build failed" }

Write-Host "== 2/3 deploy ==" -ForegroundColor Cyan
# Keep backups OUTSIDE the mod folder: the game's security scanner treats any extra
# executable content inside a mod directory as payload and refuses activation outright.
function Deploy($src, $dst) {
  if (-not (Test-Path $src)) { throw "artifact not found: $src" }
  New-Item -ItemType Directory -Force $dst | Out-Null
  Copy-Item $src $dst -Force
}
Deploy "$root\mods\zhb_tweaks\src\bin\Release\netstandard2.1\ZhbTweaks.dll"       "$GAME\Mods\local.zhb_tweaks"
Deploy "$root\mods\better_doctor\src\bin\Release\netstandard2.1\BetterDoctor.dll" "$GAME\Mods\local.better_doctor"
Deploy "$root\mods\better_turbo\src\bin\Release\netstandard2.1\BetterTurbo.dll"   "$GAME\Mods\local.better_turbo"

Write-Host "== 3/3 done ==" -ForegroundColor Green
Write-Host "Sync manifest.xml and Localization/ alongside the dlls."
Write-Host "First activation needs fingerprint approval on the mods page, then a scanner pass."
Write-Host "Re-scan without restarting:  mod-scan <modid>"
