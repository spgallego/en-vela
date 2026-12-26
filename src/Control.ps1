# Habla con En vela desde fuera: consulta cómo está, la enciende, la apaga o la cambia. Responde con una línea de JSON.
#
#   Control.ps1 estado
#   Control.ps1 encender 3h                (también 45m, 1h30, 2d; de 1 minuto a 7 días)
#   Control.ps1 encender 25m La pizza      (al consumirse, avisa con ese texto)
#   Control.ps1 encender siempre           (hasta que se apague a mano o se apague el PC)
#   Control.ps1 apagar
#   Control.ps1 velas                      (los nombres de las que hay)
#   Control.ps1 vela Grabado               (cambia de vela)
#   Control.ps1 anadir C:\ruta\Cactus.cs   (añade una hecha a medida y la elige; ver AGENTS.md)
#   Control.ps1 quitar Cactus              (quita una hecha a medida)
#   Control.ps1 llama si|no                (que la llama se mueva)
#   Control.ps1 inicio si|no               (que esté junto al reloj desde que se inicia sesión)
#   Control.ps1 tapa si|no|siempre         (aguantar con la tapa cerrada si está enchufado, nunca, o también con batería)
#   Control.ps1 pantalla si|no             (que tampoco se apague la pantalla)
param([string]$Orden = 'estado', [string]$Valor, [Parameter(ValueFromRemainingArguments = $true)][string[]]$Resto)

try { [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false } catch { }

function Preguntar([string]$linea, [int]$ms) {
    $c = New-Object IO.Pipes.NamedPipeClientStream '.', "EnVela.$((Get-Process -Id $PID).SessionId)", 'InOut'
    try {
        $c.Connect($ms)
        $b = [Text.Encoding]::UTF8.GetBytes("$linea`n")
        $c.Write($b, 0, $b.Length)
        (New-Object IO.StreamReader $c, ([Text.Encoding]::UTF8)).ReadLine()
    }
    catch { $null }
    finally { $c.Dispose() }
}

function Fallar([string]$t) { (@{ ok = $false; error = $t } | ConvertTo-Json -Compress); exit 1 }

# La app vuelve a compilarse al abrirse: así entran y salen las velas a medida. Sigue encendida hasta la misma hora.
function Reiniciar {
    $antes = Preguntar 'reiniciar' 1000 | ConvertFrom-Json
    $limite = (Get-Date).AddSeconds(20)
    do { Start-Sleep -Milliseconds 200; $r = Preguntar 'estado' 500; $e = if ($r) { $r | ConvertFrom-Json } } until (($e -and $e.proceso -ne $antes.proceso) -or (Get-Date) -gt $limite)
    if (-not $e -or $e.proceso -eq $antes.proceso) { Fallar 'En vela no ha vuelto a abrirse' }
    if ($antes.sin_hora) { $r = Preguntar 'encender siempre' 1000 }
    elseif ($antes.encendida) {
        $min = [int][Math]::Round(([DateTime]$antes.hasta - (Get-Date)).TotalMinutes)
        if ($min -gt 0) { $r = Preguntar "encender $min $($antes.aviso)".Trim() 1000 }
    }
    $r
}

if ($Orden -notin 'estado', 'encender', 'apagar', 'velas', 'vela', 'anadir', 'quitar', 'llama', 'inicio', 'tapa', 'pantalla') { Fallar "orden desconocida: $Orden" }
if ($Orden -eq 'tapa' -and $Valor -notin 'si', 'no', 'siempre') { Fallar 'tapa necesita si, no o siempre' }
if ($Orden -in 'llama', 'inicio', 'pantalla' -and $Valor -notin 'si', 'no') { Fallar "$Orden necesita si o no" }
if ($Orden -in 'vela', 'anadir', 'quitar' -and -not $Valor) { Fallar "$Orden necesita un nombre" }
if ($Orden -eq 'encender' -and $Valor -ne 'siempre') {
    # Días, horas y minutos; los minutos pueden ir sin letra solo detrás de las horas (1h30). Lo que sigue es el aviso.
    while ($Resto -and $Resto[0] -match '^\d+\s*(d|h|m)') { $Valor += ' ' + $Resto[0]; $Resto = @($Resto | Select-Object -Skip 1) }
    $vale = $Valor -match '^\s*(?:(\d{1,4})\s*d[^\W\d]*)?\s*(?:(\d{1,4})\s*h[^\W\d]*)?\s*(?:(\d{1,5})\s*(m[^\W\d]*)?)?\s*$'
    if (-not $vale -or $Matches.Count -eq 1 -or ($Matches[3] -and -not $Matches[4] -and -not $Matches[2])) { Fallar 'duración: 45m, 3h, 1h30, 2d... o siempre' }
    $Valor = [string]([int]$Matches[1] * 1440 + [int]$Matches[2] * 60 + [int]$Matches[3])
}
$nombre = $null
if ($Orden -eq 'anadir') {
    $Valor = "$Valor $Resto".Trim(); $Resto = $null
    $Valor = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Valor)
    if ($Valor -notlike '*.cs' -or -not (Test-Path -LiteralPath $Valor)) { Fallar "no existe $Valor, o no es un .cs" }
    # Antes de meterla, que compile y se dibuje
    $foto = Join-Path ([IO.Path]::GetTempPath()) 'en-vela-retrato.png'
    $r = powershell -NoProfile -ExecutionPolicy RemoteSigned -File "$PSScriptRoot\Retrato.ps1" $Valor $foto
    if ($LASTEXITCODE -ne 0) { Fallar "$r" }
    $nombre = [regex]::Match((Get-Content -LiteralPath $Valor -Raw -Encoding UTF8), '\bEs\s*=\s*"([^"]+)"').Groups[1].Value
}

$linea = "$Orden $Valor $Resto".Trim()
$r = Preguntar $linea 1000
if (-not $r) {
    if ($Orden -in 'estado', 'apagar') { '{"ok":true,"abierta":false,"encendida":false}'; exit 0 }
    # No está abierta: se abre como lo haría una persona, desde el menú Inicio, y se repite la orden
    $acceso = Join-Path ([Environment]::GetFolderPath('Programs')) 'En vela.lnk'
    if (-not (Test-Path $acceso)) { Fallar 'En vela no está instalada' }
    Start-Process explorer.exe "`"$acceso`""
    foreach ($i in 1..15) { $r = Preguntar $linea 1000; if ($r) { break } }
    if (-not $r) { Fallar 'En vela no responde' }
}
if ($Orden -in 'anadir', 'quitar' -and $r -match '^\{"ok":true') {
    $r = Reiniciar
    if ($nombre) { $r = Preguntar "vela $nombre" 1000 }
}
$r
exit $(if ($r -match '^\{"ok":true') { 0 } else { 1 })
