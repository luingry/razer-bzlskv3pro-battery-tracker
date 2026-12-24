<#
    Testa e empacota o módulo do SwissTechKnife:
      artifacts/basilisk-battery-<versão>.zip   module.json e BasiliskBattery.Module.dll na raiz
    A versão vem de VERSION e deve ser a mesma de module.json. A DLL do SDK nunca vai no pacote: o host a fornece.
#>
param([ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'module/BasiliskBattery.Module'
$tests = Join-Path $root 'module/BasiliskBattery.Module.Tests'
$version = (Get-Content -LiteralPath (Join-Path $root 'VERSION') -Raw).Trim()
$manifestPath = Join-Path $project 'module.json'
$manifest = [IO.File]::ReadAllText($manifestPath) | ConvertFrom-Json
if ($manifest.version -ne $version) { throw "module.json tem a versão $($manifest.version); VERSION tem $version." }
if (-not ($manifest.releaseNotes | Where-Object { $_.version -eq $version })) { throw "module.json não tem releaseNotes da versão $version." }

# O vcvars do CI define Platform=x64, que mudaria a saída para bin/x64/.
dotnet build $tests -c $Configuration -p:Platform=AnyCPU -v q --nologo | Out-Host
if ($LASTEXITCODE) { throw 'Falha ao compilar o módulo.' }
& (Join-Path $tests "bin/$Configuration/net48/BasiliskBattery.Module.Tests.exe") | Out-Host
if ($LASTEXITCODE) { throw 'Falha nos testes do módulo.' }

$artifacts = Join-Path $root 'artifacts'
if (-not (Test-Path -LiteralPath $artifacts)) { New-Item -ItemType Directory $artifacts | Out-Null }
$zipPath = Join-Path $artifacts "$($manifest.id)-$version.zip"
if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath }
$zip = [IO.Compression.ZipFile]::Open($zipPath, 'Create')
try {
    foreach ($file in $manifestPath, (Join-Path $project "bin/$Configuration/net48/$($manifest.entryAssembly)")) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file, (Split-Path $file -Leaf), 'Optimal') | Out-Null
    }
} finally { $zip.Dispose() }

[pscustomobject]@{
    Id = $manifest.id
    Version = $version
    File = $zipPath
    Sha256 = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
    Size = (Get-Item -LiteralPath $zipPath).Length
}
