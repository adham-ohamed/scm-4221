$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

New-Item -ItemType Directory -Force .\logs | Out-Null
$stamp = Get-Date -Format "yyyyMMdd-HHmmss"

Start-Transcript -Path ".\logs\pipeline-$stamp.txt"

$inventoryProcess = $null
$orderProcess = $null

function Invoke-Checked {
    param([string]$Command, [string[]]$Arguments)

    & $Command @Arguments

    if ($LASTEXITCODE -ne 0) {
        throw "$Command failed with exit code $LASTEXITCODE"
    }
}

function Wait-Service {
    param(
        [string]$LogFile,
        [System.Diagnostics.Process]$Process
    )

    for ($i = 0; $i -lt 60; $i++) {
        if ($Process.HasExited) {
            throw "Service stopped. Check $LogFile"
        }

        if (Test-Path $LogFile) {
            $text = Get-Content $LogFile -Raw

            if ($text -match "Now listening on:") {
                return
            }
        }

        Start-Sleep -Seconds 1
    }

    throw "Service startup timed out."
}

try {
    $commit = git rev-parse HEAD
    if ($LASTEXITCODE -ne 0) {
        throw "Git commit required."
    }

    $tag = $commit.Substring(0, 12)

    $context = kubectl config current-context
    if ($LASTEXITCODE -ne 0 -or $context -ne "kind-scm-4221") {
        throw "Select the kind-scm-4221 cluster before deployment."
    }

    Write-Output "Testing commit $commit"

    $temp = Join-Path $env:TEMP "scm-4221-$stamp"
    New-Item -ItemType Directory -Path $temp | Out-Null

    $archive = Join-Path $temp "source.zip"
    $source = Join-Path $temp "source"

    Invoke-Checked "git" @(
        "archive", "--format=zip",
        "--output=$archive", $commit
    )

    Expand-Archive -Path $archive -DestinationPath $source

    Push-Location $source

    try {
        Invoke-Checked "dotnet" @("build")

        $inventoryLog = Join-Path $temp "inventory.log"
        $orderLog = Join-Path $temp "order.log"

        try {
            $inventoryProcess = Start-Process dotnet `
                -ArgumentList "bin/Debug/net11.0/InventoryService.dll" `
                -WorkingDirectory "$source\InventoryService" `
                -RedirectStandardOutput $inventoryLog `
                -RedirectStandardError "$temp\inventory-error.log" `
                -PassThru

            Wait-Service $inventoryLog $inventoryProcess

            $orderProcess = Start-Process dotnet `
                -ArgumentList "bin/Debug/net11.0/OrderService.dll --urls http://localhost:5101" `
                -WorkingDirectory "$source\OrderService" `
                -RedirectStandardOutput $orderLog `
                -RedirectStandardError "$temp\order-error.log" `
                -PassThru

            Wait-Service $orderLog $orderProcess

            Invoke-Checked "powershell" @(
                "-NoProfile", "-File", ".\test-business.ps1"
            )
        }
        finally {
            if ($orderProcess -and -not $orderProcess.HasExited) {
                Stop-Process -Id $orderProcess.Id
            }

            if ($inventoryProcess -and -not $inventoryProcess.HasExited) {
                Stop-Process -Id $inventoryProcess.Id
            }
        }

        Invoke-Checked "docker" @(
            "build", "-t", "order-4221:$tag",
            "-f", "OrderService/Dockerfile", "."
        )

        Invoke-Checked "docker" @(
            "build", "-t", "inventory-4221:$tag",
            "-f", "InventoryService/Dockerfile", "."
        )

        Invoke-Checked "kind" @(
            "load", "docker-image", "order-4221:$tag",
            "--name", "scm-4221"
        )

        Invoke-Checked "kind" @(
            "load", "docker-image", "inventory-4221:$tag",
            "--name", "scm-4221"
        )

        foreach ($service in @("inventory", "order")) {
            $manifest = ".\kubernetes\$service.yaml"

            $yaml = Get-Content $manifest -Raw
            $yaml = $yaml.Replace(
                "${service}-4221:v1",
                "${service}-4221:$tag"
            )

            Set-Content -Path $manifest -Value $yaml -Encoding UTF8

            Invoke-Checked "kubectl" @("apply", "-f", $manifest)

            Invoke-Checked "kubectl" @(
                "rollout", "status", "deployment/$service",
                "-n", "scm-4221", "--timeout=180s"
            )
        }

        Write-Output "Pipeline completed successfully."
    }
    finally {
        Pop-Location
    }
}
finally {
    Stop-Transcript
}