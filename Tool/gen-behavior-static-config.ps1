param(
    [string]$Python = "",

    [switch]$SkipLuban
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$tableWriter = Join-Path $repoRoot "Tool/BehaviorStaticConfig/write_behavior_static_config_tables.py"
$catalogGenerator = Join-Path $repoRoot "Tool/BehaviorStaticConfig/generate_behavior_static_catalog.py"
$lubanScript = Join-Path $repoRoot "Tool/gen-luban.ps1"

if ([string]::IsNullOrWhiteSpace($Python)) {
    $Python = if (-not [string]::IsNullOrWhiteSpace($env:PYTHON)) { $env:PYTHON } else { "python" }
}

& $Python $tableWriter

if (-not $SkipLuban) {
    powershell -ExecutionPolicy Bypass -File $lubanScript
}

& $Python $catalogGenerator
