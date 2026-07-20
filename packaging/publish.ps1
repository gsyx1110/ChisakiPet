[CmdletBinding()]
param(
    [ValidateNotNullOrEmpty()]
    [string]$DotnetPath = 'dotnet',

    [string]$InnoSetupPath,

    [ValidatePattern('^\d+\.\d+\.\d+(?:\.\d+)?$')]
    [string]$Version = '1.0.0',

    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$solutionPath = Join-Path $projectRoot 'ChisakiPet.sln'
$projectPath = Join-Path $projectRoot 'src\ChisakiPet.App\ChisakiPet.App.csproj'
$nugetConfigPath = Join-Path $projectRoot 'NuGet.config'
$artifactsPath = Join-Path $projectRoot 'artifacts'
$portablePath = Join-Path $artifactsPath 'portable'
$innoScriptPath = Join-Path $PSScriptRoot 'chisaki-pet.iss'
$defaultInnoSetupPath = Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'

function Resolve-Executable {
    param(
        [Parameter(Mandatory)]
        [string]$Path,
        [Parameter(Mandatory)]
        [string]$DisplayName
    )

    if (Test-Path -LiteralPath $Path -PathType Leaf) {
        return (Resolve-Path -LiteralPath $Path).Path
    }

    $command = Get-Command $Path -CommandType Application -ErrorAction SilentlyContinue
    if ($null -eq $command) {
        throw "$DisplayName was not found: $Path"
    }

    return $command.Source
}

function Invoke-ExternalCommand {
    param(
        [Parameter(Mandatory)]
        [string]$Executable,
        [Parameter(Mandatory)]
        [string[]]$Arguments
    )

    $displayArguments = $Arguments | ForEach-Object {
        if ($_ -match '\s') { '"{0}"' -f $_ } else { $_ }
    }
    Write-Host ('> {0} {1}' -f $Executable, ($displayArguments -join ' '))

    if ($DryRun) {
        return
    }

    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Command failed with exit code ${LASTEXITCODE}: $Executable"
    }
}

foreach ($requiredPath in @($solutionPath, $projectPath, $nugetConfigPath, $innoScriptPath)) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "Required file was not found: $requiredPath"
    }
}

$dotnet = Resolve-Executable -Path $DotnetPath -DisplayName '.NET SDK'
$requestedInnoPath = if ([string]::IsNullOrWhiteSpace($InnoSetupPath)) {
    $defaultInnoSetupPath
} else {
    $InnoSetupPath
}
$iscc = Resolve-Executable -Path $requestedInnoPath -DisplayName 'Inno Setup Compiler'

if ($DryRun) {
    Write-Host "Dry run: would clean $artifactsPath"
} else {
    if (Test-Path -LiteralPath $artifactsPath) {
        Remove-Item -LiteralPath $artifactsPath -Recurse -Force -ErrorAction Stop
        if (Test-Path -LiteralPath $artifactsPath) {
            throw "Artifacts directory could not be removed completely: $artifactsPath"
        }
    }
    New-Item -ItemType Directory -Path $portablePath -Force | Out-Null
}

Push-Location $projectRoot
try {
    Invoke-ExternalCommand $dotnet @('restore', $solutionPath, '--configfile', $nugetConfigPath, '--runtime', 'win-x64')
    Invoke-ExternalCommand $dotnet @('build', $solutionPath, '--configuration', 'Release', '--no-restore')
    Invoke-ExternalCommand $dotnet @('test', $solutionPath, '--configuration', 'Release', '--no-restore', '--no-build')
    Invoke-ExternalCommand $dotnet @(
        'publish', $projectPath,
        '--configuration', 'Release',
        '--runtime', 'win-x64',
        '--self-contained', 'true',
        '--no-restore',
        '--output', $portablePath,
        '-p:PublishSingleFile=true',
        '-p:IncludeNativeLibrariesForSelfExtract=true',
        '-p:DebugType=None',
        '-p:DebugSymbols=false'
    )
    Invoke-ExternalCommand $iscc @("/DAppVersion=$Version", $innoScriptPath)
}
finally {
    Pop-Location
}

if (-not $DryRun) {
    Write-Host "Release artifacts created in $artifactsPath"
}
