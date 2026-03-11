# Path to Consul executable
$consulPath = "D:\ProgramFiles\HashiCorp\consul.exe"

# Environment variable
$environment = $env:APP_ENVIRONMENT -or "dev"

# Start Consul agent in development mode
Start-Process -FilePath $consulPath -ArgumentList "agent -dev" -PassThru

$environment = $env:APP_ENVIRONMENT
if (-not $environment) {
    $environment = "dev"
}


# Sleep to give Consul time to start up
Start-Sleep -Seconds 5

# Base URL for Consul
$consulUrl = "http://localhost:8500/v1/kv"

# Function to put a key-value pair in Consul
function Put-ConsulKV {
    param (
        [string]$Key,
        [string]$Value
    )
    $url = "$consulUrl/$environment/$Key"
    Invoke-RestMethod -Method Put -Uri $url -Body $Value
}

# Populate Consul with required key-value pairs
Put-ConsulKV -Key "keycloak/endpoint" -Value "https://keycloak.example.com"
Put-ConsulKV -Key "keycloak/client_id" -Value "your-client-id"
Put-ConsulKV -Key "keycloak/client_secret" -Value "your-client-secret"
Put-ConsulKV -Key "vault/endpoint" -Value "https://vault.example.com"
Put-ConsulKV -Key "vault/secret_path" -Value "secret/data/your-secret-path"

Write-Output "Consul is set up with the required key-value pairs."
Write-Output "You may navigate to:http://localhost:8500/ui"