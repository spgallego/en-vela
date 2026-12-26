# Habla con En vela desde fuera: consulta cómo está, la enciende o la apaga. Responde con una línea de JSON.
#
#   Control.ps1 estado
#   Control.ps1 encender 3h          (también 45m, 1h30, 2d; de 1 minuto a 7 días)
#   Control.ps1 apagar
#   Control.ps1 inicio si|no         (que esté junto al reloj desde que se inicia sesión)
#   Control.ps1 tapa si|no           (aguantar con la tapa cerrada, si está enchufado)
#   Control.ps1 pantalla si|no       (que tampoco se apague la pantalla)
param([string]$Orden = 'estado', [string]$Valor)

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

if ($Orden -notin 'estado', 'encender', 'apagar', 'inicio', 'tapa', 'pantalla') { Fallar "orden desconocida: $Orden" }
if ($Orden -in 'inicio', 'tapa', 'pantalla' -and $Valor -notin 'si', 'no') { Fallar "$Orden necesita si o no" }
if ($Orden -eq 'encender') {
    # Días, horas y minutos; los minutos pueden ir sin letra solo detrás de las horas (1h30)
    $vale = $Valor -match '^\s*(?:(\d{1,4})\s*d[^\W\d]*)?\s*(?:(\d{1,4})\s*h[^\W\d]*)?\s*(?:(\d{1,5})\s*(m[^\W\d]*)?)?\s*$'
    if (-not $vale -or $Matches.Count -eq 1 -or ($Matches[3] -and -not $Matches[4] -and -not $Matches[2])) { Fallar 'duración: 45m, 3h, 1h30, 2d...' }
    $Valor = [string]([int]$Matches[1] * 1440 + [int]$Matches[2] * 60 + [int]$Matches[3])
}

$r = Preguntar "$Orden $Valor".Trim() 1000
if (-not $r) {
    if ($Orden -in 'estado', 'apagar') { '{"ok":true,"abierta":false,"encendida":false}'; exit 0 }
    # No está abierta: se abre como lo haría una persona, desde el menú Inicio, y se repite la orden
    $acceso = Join-Path ([Environment]::GetFolderPath('Programs')) 'En vela.lnk'
    if (-not (Test-Path $acceso)) { Fallar 'En vela no está instalada' }
    Start-Process explorer.exe "`"$acceso`""
    foreach ($i in 1..15) { $r = Preguntar "$Orden $Valor".Trim() 1000; if ($r) { break } }
    if (-not $r) { Fallar 'En vela no responde' }
}
$r
exit $(if ($r -match '^\{"ok":true') { 0 } else { 1 })
