$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$instanceName = 'MSSQLLocalDB'
$maximumAttempts = 3
$connectionTimeoutSeconds = 10
$queryTimeoutSeconds = 5
$retryDelaySeconds = 2

$localDbCommand = Get-Command -Name SqlLocalDB -CommandType Application -ErrorAction Stop |
    Select-Object -First 1
$sqlCommand = Get-Command -Name sqlcmd -CommandType Application -ErrorAction Stop |
    Select-Object -First 1

$instances = @(& $localDbCommand.Source info)
if ($LASTEXITCODE -ne 0) {
    throw 'Could not list LocalDB instances.'
}

if ($instances -notcontains $instanceName) {
    & $localDbCommand.Source create $instanceName
    if ($LASTEXITCODE -ne 0) {
        throw "Could not create LocalDB instance $instanceName."
    }
}

& $localDbCommand.Source start $instanceName
if ($LASTEXITCODE -ne 0) {
    throw "Could not start LocalDB instance $instanceName."
}

for ($attempt = 1; $attempt -le $maximumAttempts; $attempt++) {
    $queryOutput = @(& $sqlCommand.Source -S "(localdb)\$instanceName" -d master -E -C -b `
        -l $connectionTimeoutSeconds -t $queryTimeoutSeconds -Q 'SET NOCOUNT ON; SELECT 1;' 2>&1)
    if ($LASTEXITCODE -eq 0) {
        Write-Host "LocalDB instance $instanceName is ready for tests."
        return
    }

    Write-Host "LocalDB readiness check $attempt of $maximumAttempts failed."
    if ($attempt -lt $maximumAttempts) {
        Start-Sleep -Seconds $retryDelaySeconds
    }
}

$lastFailure = $queryOutput -join [Environment]::NewLine
throw "LocalDB instance $instanceName was not ready after $maximumAttempts checks. $lastFailure"
