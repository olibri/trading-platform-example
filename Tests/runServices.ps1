
param
(
    [string]$environment = "dev"
)

$consulPath = "$PSScriptRoot\bin\consul.exe"
$mongoPath = "$PSScriptRoot\bin\mongod.exe"
$mongoDataPath = "$PSScriptRoot\bin\MongoData"
$consulUrl = "http://localhost:8500/v1/kv"



# Start mongo in development mode
if (-not (Test-Path -Path $mongoDataPath -PathType Container)) {
    New-Item -Path $mongoDataPath -ItemType Directory | Out-Null
    Write-Host "Directory created: $mongoDataPath"
}
else {
    Write-Host "Data directory already exists: $mongoDataPath"
}

Write-Output "Starting mongo server"
Start-Process -FilePath $mongoPath -ArgumentList "--dbpath ""$mongoDataPath""" -PassThru

# Start Consul agent in development mode
Write-Output "Starting consul server"
Start-Process -FilePath $consulPath -ArgumentList "agent -dev" -PassThru


# Sleep to give services time to start up
Start-Sleep -Seconds 5


# Function to put a key-value pair in Consul
function Put-ConsulKV {
    param (
        [string]$Key,
        [string]$Value
    )
	Write-Host "Put $Value to $environment/$Key"
    $url = "$consulUrl/$environment/$Key"
    Invoke-RestMethod -Method Put -Uri $url -Body $Value
}

# Populate Consul with required key-value pairs
Put-ConsulKV -Key "mongo/endpoint" -Value "mongodb://localhost:27017"
Put-ConsulKV -Key "marketdata/kafka/endpoint" -Value "dbx0.islb.one:9092"
Put-ConsulKV -Key "marketdata/player/scenario" -Value "pricegrowsup"
Put-ConsulKV -Key "marketdata/source" -Value "player"

Put-ConsulKV -Key "exchange/binance/ApiKey" -Value "p0RR0suoEs6NbJ8wwzdNAdMQIJTLQCpCPTFLNPl4hVTmXn5TPJiCS0nzCBHPr0cv"
Put-ConsulKV -Key "exchange/binance/SecretKey" -Value "tspgVeySAy9iZ7euaEDDN340iDiuHqkpJUbwF7MOgUEPq6bALSDSMj5RJUGwHERx"
Put-ConsulKV -Key "exchange/source" -Value "binance"

Write-Output "Consul is set up with the required key-value pairs."
Write-Output "You may navigate to:http://localhost:8500/ui"