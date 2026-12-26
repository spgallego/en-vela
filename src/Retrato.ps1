# Hace una foto de una vela a varias alturas, encendida y apagada, sobre claro y sobre oscuro, para ver cómo queda sin abrir la app.
#
#   Retrato.ps1 C:\ruta\Cactus.cs foto.png     (una que se está haciendo)
#   Retrato.ps1 Grabado foto.png               (una de las que hay; sin nombre, todas)
param([string]$Vela, [string]$Salida = 'retrato.png', [double]$Escala = 1.25)
$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false } catch { }
$ruta = { param($p) $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($p) }
$prueba = $null
if ($Vela -like '*.cs') {
    $prueba = & $ruta $Vela
    if (-not (Test-Path $prueba)) { "No existe $prueba"; exit 1 }
    if ((Get-Content $prueba -Raw -Encoding UTF8) -notmatch 'class\s+(\w+)\s*:\s*(EnVela\.)?Estilo') { 'Falta una clase que herede de Estilo'; exit 1 }
    $Vela = $Matches[1]
}
. "$PSScriptRoot\Compilar.ps1" -Ademas Retrato -Prueba $prueba
if ([EnVela.App]::FalloMias) { "No compila: $([EnVela.App]::FalloMias)"; exit 1 }
[EnVela.Lamina]::Carpeta = "$PSScriptRoot\arte"
$Salida = & $ruta $Salida
try { [EnVela.Retrato]::Hacer($Vela, $Salida, $Escala) } catch { "Falla al dibujarse: $($_.Exception.InnerException)"; exit 1 }
$Salida
