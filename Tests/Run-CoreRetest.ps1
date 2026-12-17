param(
    [string]$OutputFolder = (Join-Path $PSScriptRoot '../TestResults'),
    [string]$ProjectRoot = (Join-Path $PSScriptRoot '..'),
    [string]$CaseId = ''
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath $ProjectRoot).Path
$output = New-Item -ItemType Directory -Force -Path $OutputFolder
$runner = Join-Path $PSScriptRoot 'CoreRunner/CoreRunner.csproj'
$core = Join-Path $project 'Assets/Scripts/Core'
$configs = Join-Path $project 'Assets/StreamingAssets/Configs'
$results = Join-Path $output.FullName 'core-results.csv'
$consoleLog = Join-Path $output.FullName 'core-console.log'

$arguments = @('run', '--project', $runner, '-c', 'Release',
    "-p:ProductCoreRoot=$core", '--', $configs, $results)
if ($CaseId) { $arguments += $CaseId }

& dotnet @arguments 2>&1 | Tee-Object -FilePath $consoleLog
exit $LASTEXITCODE
