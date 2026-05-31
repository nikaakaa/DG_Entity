param(
    [string]$Python = "",

    [switch]$SkipBehaviorTables,

    [switch]$SkipLuban
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$behaviorTableWriter = Join-Path $repoRoot "Tool/BehaviorStaticConfig/write_behavior_static_config_tables.py"
$gameplayEffectTableWriter = Join-Path $repoRoot "Tool/GameplayEffectStaticConfig/write_gameplay_effect_static_config_tables.py"
$catalogGenerator = Join-Path $repoRoot "Tool/GameplayEffectStaticConfig/generate_gameplay_effect_static_catalog.py"
$lubanScript = Join-Path $repoRoot "Tool/gen-luban.ps1"

if ([string]::IsNullOrWhiteSpace($Python)) {
    $Python = if (-not [string]::IsNullOrWhiteSpace($env:PYTHON)) { $env:PYTHON } else { "python" }
}

if (-not $SkipBehaviorTables) {
    & $Python $behaviorTableWriter
    if ($LASTEXITCODE -ne 0) {
        throw "Behavior static table writer failed with exit code $LASTEXITCODE"
    }
}

& $Python $gameplayEffectTableWriter
if ($LASTEXITCODE -ne 0) {
    throw "Gameplay Effect static table writer failed with exit code $LASTEXITCODE"
}

if (-not $SkipLuban) {
    powershell -ExecutionPolicy Bypass -File $lubanScript
    if ($LASTEXITCODE -ne 0) {
        throw "Luban generation failed with exit code $LASTEXITCODE"
    }
}

& $Python $catalogGenerator
if ($LASTEXITCODE -ne 0) {
    throw "Gameplay Effect catalog generator failed with exit code $LASTEXITCODE"
}
