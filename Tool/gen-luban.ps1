param(
    [ValidateSet("client")]
    [string]$Target = "client",

    [string]$CodeTarget = "cs-simple-json",

    [string]$DataTarget = "json",

    [switch]$Build
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$lubanProject = Join-Path $repoRoot "Tool/Luban/src/Luban/Luban.csproj"
$lubanDll = Join-Path $repoRoot "Tool/Luban/src/Luban/bin/Release/net8.0/Luban.dll"
$conf = Join-Path $repoRoot "Config/Luban/luban.conf"
$configRoot = Join-Path $repoRoot "Config/Luban"
$codeOut = Join-Path $configRoot "Generated/Code"
$dataOut = Join-Path $configRoot "Generated/Data"

if ($Build -or -not (Test-Path $lubanDll)) {
    dotnet build $lubanProject -c Release
}

Push-Location $configRoot
try {
    dotnet $lubanDll `
        --conf $conf `
        --target $Target `
        --codeTarget $CodeTarget `
        --dataTarget $DataTarget `
        --validationFailAsError `
        -x "outputCodeDir=$codeOut" `
        -x "outputDataDir=$dataOut"
}
finally {
    Pop-Location
}
