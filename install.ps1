# Compila o Arkon e instala no Revit 2027 do usuário atual.
# Uso (PowerShell, na pasta do repositório):  .\install.ps1
# Para remover:                               .\install.ps1 -Uninstall
param(
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'

$addinsDir  = Join-Path $env:APPDATA 'Autodesk\Revit\Addins\2027'
$targetDir  = Join-Path $addinsDir 'Arkon'
$manifest   = Join-Path $addinsDir 'Arkon.addin'

if (Get-Process -Name 'Revit' -ErrorAction SilentlyContinue) {
    Write-Error 'Feche o Revit antes de instalar ou remover o Arkon (a DLL fica bloqueada enquanto o Revit está aberto).'
}

if ($Uninstall) {
    if (Test-Path $manifest)  { Remove-Item $manifest -Force }
    if (Test-Path $targetDir) { Remove-Item $targetDir -Recurse -Force }
    Write-Host 'Arkon removido. Suas configurações em %APPDATA%\Arkon foram mantidas.'
    return
}

$project = Join-Path $PSScriptRoot 'src\Arkon\Arkon.csproj'
dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) { Write-Error 'A compilação falhou.' }

$output = Join-Path $PSScriptRoot 'src\Arkon\bin\Release'

New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
Copy-Item (Join-Path $output 'Arkon.dll') $targetDir -Force
if (Test-Path (Join-Path $output 'Arkon.pdb')) { Copy-Item (Join-Path $output 'Arkon.pdb') $targetDir -Force }
Copy-Item (Join-Path $output 'Arkon.addin') $manifest -Force

Write-Host "Arkon instalado em $targetDir"
Write-Host 'Abra o Revit 2027: o botão Arkon fica na aba Suplementos (Add-Ins).'
