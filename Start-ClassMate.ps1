param([string]$ConnectionString)

$ErrorActionPreference = 'Stop'
$runtimeRoot = Join-Path $PSScriptRoot 'artifacts/classmate-local'
$connectionFile = Join-Path $runtimeRoot 'connection.txt'
$stateFile = Join-Path $runtimeRoot 'processes.json'
$apiUrl = 'https://localhost:7126'
$mvcUrl = 'https://localhost:7267'

if (!$ConnectionString -and (Test-Path -LiteralPath $connectionFile)) {
    $ConnectionString = (Get-Content -LiteralPath $connectionFile -Raw).Trim()
}
if (!$ConnectionString) {
    throw 'Supply the current SQLite connection string with -ConnectionString on the first run. Use an absolute Data Source path.'
}
$sqlite = New-Object System.Data.Common.DbConnectionStringBuilder
$sqlite.set_ConnectionString($ConnectionString)
$database = [string]$sqlite['Data Source']
if (!$database -or $database -notmatch '^(?:[a-zA-Z]:[\\/]|\\\\)' -or
    !(Test-Path -LiteralPath $database -PathType Leaf)) {
    throw 'Data Source must be the absolute path to an existing SQLite file.'
}

New-Item -ItemType Directory -Path $runtimeRoot -Force | Out-Null
$launchLock = [IO.File]::Open((Join-Path $runtimeRoot 'restart.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
$started = @()
$previousEnvironment = @{}
try {
    $previous = if (Test-Path -LiteralPath $stateFile) {
        Get-Content -LiteralPath $stateFile -Raw | ConvertFrom-Json
    }
    $managedProcesses = foreach ($entry in $previous) {
        $process = Get-Process -Id $entry.Id -ErrorAction SilentlyContinue
        if ($process -and $process.ProcessName -eq 'dotnet' -and
            $process.StartTime.ToUniversalTime().Ticks.ToString() -eq $entry.StartTicks) {
            $process
        }
    }
    $managedIds = @($managedProcesses | ForEach-Object Id)
    $listeners = netstat -ano -p tcp | Select-String ':(7126|7267)\s+.*LISTENING\s+(\d+)\s*$'
    foreach ($listener in $listeners) {
        $listenerId = [int]$listener.Matches[0].Groups[2].Value
        if ($listenerId -notin $managedIds) {
            $owner = Get-Process -Id $listenerId -ErrorAction SilentlyContinue
            throw "Port occupied by $($owner.ProcessName) (PID $listenerId). Identify its checkout and stop its watcher or debugger session before retrying. Listener: $($listener.Line.Trim())"
        }
    }

    $release = Join-Path $runtimeRoot ([guid]::NewGuid().ToString('N'))
    $apps = @(
        @{ Name = 'API'; Project = 'ClassMate-API/ClassMate-API.csproj'; Url = $apiUrl; Check = '/api/institutions/registration-options' },
        @{ Name = 'MVC'; Project = 'ClassMate/ClassMate-MVC.csproj'; Url = $mvcUrl; Check = '/Registration' }
    )
    foreach ($app in $apps) {
        $app.Output = Join-Path $release $app.Name
        dotnet publish (Join-Path $PSScriptRoot $app.Project) --configuration Debug --output $app.Output -p:UseAppHost=false
        if ($LASTEXITCODE -ne 0) { throw "$($app.Name) publish failed." }
    }

    foreach ($process in $managedProcesses) {
        Stop-Process -InputObject $process
        if (!$process.WaitForExit(5000)) { throw "PID $($process.Id) did not stop." }
    }

    foreach ($name in 'ASPNETCORE_ENVIRONMENT', 'DOTNET_ENVIRONMENT', 'ASPNETCORE_URLS', 'ConnectionStrings__DefaultConnection', 'ApiSettings__BaseUrl') {
        $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
    }
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:DOTNET_ENVIRONMENT = 'Development'
    $env:ConnectionStrings__DefaultConnection = $ConnectionString
    $env:ApiSettings__BaseUrl = "$apiUrl/"
    foreach ($app in $apps) {
        $env:ASPNETCORE_URLS = $app.Url
        $assembly = [IO.Path]::GetFileNameWithoutExtension($app.Project) + '.dll'
        $stdout = Join-Path $app.Output 'stdout.log'
        $stderr = Join-Path $app.Output 'stderr.log'
        $process = Start-Process dotnet -ArgumentList $assembly -WorkingDirectory $app.Output -WindowStyle Hidden `
            -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru
        $started += $process
        for ($attempt = 0; $attempt -lt 15; $attempt++) {
            try {
                if ($process.HasExited) { throw "$($app.Name) exited." }
                $response = Invoke-WebRequest ($app.Url + $app.Check) -UseBasicParsing -TimeoutSec 3
                if ($response.StatusCode -eq 200) { break }
            }
            catch {
                if ($attempt -eq 14 -or $process.HasExited) { throw "$($app.Name) failed to start. See $stdout and $stderr. $($_.Exception.Message)" }
                Start-Sleep -Seconds 1
            }
        }
        Write-Host "$($app.Name) $($app.Url) (PID $($process.Id))"
    }

    $started | ForEach-Object {
        @{ Id = $_.Id; StartTicks = $_.StartTime.ToUniversalTime().Ticks.ToString() }
    } | ConvertTo-Json | Set-Content -LiteralPath $stateFile
    Set-Content -LiteralPath $connectionFile -Value $ConnectionString
}
catch {
    foreach ($process in $started) {
        if (!$process.HasExited) { Stop-Process -InputObject $process }
    }
    throw
}
finally {
    foreach ($name in $previousEnvironment.Keys) {
        [Environment]::SetEnvironmentVariable($name, $previousEnvironment[$name], 'Process')
    }
    $launchLock.Dispose()
}
