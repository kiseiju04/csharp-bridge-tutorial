#requires -Version 7.0
param([string]$KitArchive)
$ErrorActionPreference = 'Stop'
if ($KitArchive) { $KitArchive = (Resolve-Path $KitArchive).Path }
Push-Location $PSScriptRoot
try {
    if (!$KitArchive) {
        $KitArchive = Join-Path $PSScriptRoot 'devkit.zip'
        Invoke-WebRequest 'https://github.com/kiseiju04/csharp-bridge/releases/download/v0.2.8/csharp-bridge-devkit-0.2.8.zip' -OutFile $KitArchive
    }
    if ((Get-FileHash $KitArchive).Hash -ne '339567831F5D8E1137495A3D8CFCC8FFD62469780BEEB15753DB15C858106DF8') {
        throw 'Unexpected devkit SHA-256'
    }
    Expand-Archive -LiteralPath $KitArchive -DestinationPath .kit -Force
    dotnet tool install CSharpBridge.Pack --version 0.2.8 --tool-path .tools --configfile NuGet.Config
    if ($LASTEXITCODE) { throw 'CLI installation failed' }
} finally { Pop-Location }
