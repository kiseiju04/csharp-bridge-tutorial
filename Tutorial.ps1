#requires -Version 7.0
param(
    [ValidateSet('build','check','test','client','server','doctor','bindings')]$Action='build',
    [ValidateSet('forge','neoforge','both')]$Loader='both',
    [switch]$Compat, [switch]$Offline, [switch]$AcceptEula
)
$ErrorActionPreference='Stop'
function Invoke-Bridge {
    & ./.tools/csbridge-pack @args
    if ($LASTEXITCODE) { throw "Bridge failed: $args" }
}
Push-Location $PSScriptRoot
try {
    $project='src/Tutorial/BridgeTutorial.csproj'
    $suite='tests/GameTests/GameTests.csproj'
    $extra='artifacts/Compat.jar'
    $profile=if ($Compat) {'companion'} else {'base'}
    $options=@('--loader',$Loader,'--profile',$profile,'--kit','.kit')
    if ($Offline) { $options+='--offline' }
    if ($Action -eq 'doctor') { Invoke-Bridge doctor --kit .kit; return }
    if ($Loader -eq 'both' -and $Action -in 'client','server','bindings') { throw 'Select forge or neoforge' }
    New-Item -ItemType Directory -Force artifacts | Out-Null
    if ($Action -eq 'bindings') {
        Invoke-Bridge bindings "artifacts/$Loader.cs" --project $project --package net.minecraft.resources @options
        return
    }
    Invoke-Bridge build src/Compat/Compat.csproj --output $extra
    if ($Action -eq 'build') {
        Invoke-Bridge build $project --output artifacts/BridgeTutorial.jar
        Invoke-Bridge build $suite --output artifacts/GameTests.jar
        return
    }
    if ($Compat) { $options+=@('--mod',$extra) }
    if ($Action -eq 'check') {
        Invoke-Bridge check src/Tutorial/mod.json @options
        return
    }
    if ($AcceptEula) { $options+='--accept-eula' }
    if ($Action -eq 'test') {
        Invoke-Bridge test $project --tests $suite --report "artifacts/reports/$profile" --timeout 600 @options
    } else {
        Invoke-Bridge run $project --side $Action @options
    }
} finally { Pop-Location }
