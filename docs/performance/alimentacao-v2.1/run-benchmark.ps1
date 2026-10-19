param(
    [Parameter(Mandatory)][ValidateSet('20','21')][string]$Version,
    [ValidateSet('init','grow','measure','plans','functional','stats')][string]$Mode = 'measure',
    [string]$BaselineSource,
    [string]$Output = (Join-Path $PSScriptRoot 'results'),
    [string[]]$Scenarios
)

$ErrorActionPreference = 'Stop'
$sourceRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$project = Join-Path $PSScriptRoot 'harness/Benchmark.csproj'
if ($Version -eq '20') {
    if (-not $BaselineSource -or -not (Test-Path -LiteralPath (Join-Path $BaselineSource 'MoveMind.DAO/MoveMind.DAO.csproj'))) {
        throw 'Informe -BaselineSource com o codigo do commit 6880026 extraido em uma pasta separada.'
    }
    $sourceRoot = [IO.Path]::GetFullPath($BaselineSource)
}
$localDb = Join-Path $env:ProgramFiles 'Microsoft SQL Server/170/Tools/Binn/SqlLocalDB.exe'
if (-not (Test-Path -LiteralPath $localDb)) { throw 'SQL Server LocalDB 17 nao encontrado. Ajuste o caminho da ferramenta para sua instalacao.' }
$instances = & $localDb info
if ($instances -notcontains 'MoveMindBench21') {
    & $localDb create MoveMindBench21
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao criar a instancia isolada.' }
}
& $localDb start MoveMindBench21
if ($LASTEXITCODE -ne 0) { throw 'Falha ao iniciar a instancia isolada.' }

$backendRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$dataset = Join-Path $backendRoot 'MoveMind.API/Data/TBCA/alimentos_tbca.jsonl.gz'
if (-not (Test-Path -LiteralPath $dataset)) { throw 'Dataset TBCA local ausente.' }
$dbName = if ($Version -eq '20') { 'movemind_bench_v2' } else { 'movemind_bench_v21' }
$runtimeArtifacts = Join-Path ([IO.Path]::GetTempPath()) ('movemind-v21-repro-' + $Version)
$envNames = 'BENCH_CONNECTION','BENCH_DATASET','BENCH_OUTPUT','BENCH_SCENARIOS'
$saved = @{}
foreach ($envName in $envNames) { $saved[$envName] = [Environment]::GetEnvironmentVariable($envName, 'Process') }
try {
    $env:BENCH_CONNECTION = "Server=(localdb)\MoveMindBench21;Database=$dbName;Trusted_Connection=True;TrustServerCertificate=True"
    $env:BENCH_DATASET = $dataset
    $env:BENCH_OUTPUT = [IO.Path]::GetFullPath($Output)
    $env:BENCH_SCENARIOS = $Scenarios -join ','
    # O harness recusa qualquer outro servidor/banco. Nao usa o appsettings local.
    & dotnet run --project $project -c Release --artifacts-path $runtimeArtifacts "-p:BenchmarkVersion=$Version" "-p:MoveMindSourceRoot=$sourceRoot" -- $Mode
    if ($LASTEXITCODE -ne 0) { throw "Benchmark interrompido: exit $LASTEXITCODE." }
}
finally {
    foreach ($envName in $envNames) { [Environment]::SetEnvironmentVariable($envName, $saved[$envName], 'Process') }
}
