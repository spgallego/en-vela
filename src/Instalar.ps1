# Instala (o actualiza) En vela para el usuario actual: la copia a su carpeta de programas, la pone en el
# menú Inicio y la apunta en Configuración > Aplicaciones, desde donde se desinstala. No pide administrador.
param(
    [switch]$Agente,    # sin ventanas: responde con una línea de JSON y un código de salida
    [switch]$Inicio,    # que esté siempre junto al reloj, desde que se inicia sesión
    [switch]$Oculta     # deja solo el icono, sin sacar la vela al terminar
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Comun.ps1"

function Control { & "$destino\Control.ps1" @args | ConvertFrom-Json }

try {
    if ($ExecutionContext.SessionState.LanguageMode -ne 'FullLanguage') {
        Fallar 'restringido' 'Windows limita aquí lo que puede hacer PowerShell (Control inteligente de aplicaciones u otra directiva).' 'No desactives esa protección: díselo al usuario.'
    }
    if (Get-ChildItem $PSScriptRoot | Get-Item -Stream Zone.Identifier -ErrorAction SilentlyContinue) {
        Fallar 'bloqueado' 'Windows ha marcado estos archivos como descargados de Internet y no los dejará ejecutarse.' `
            'Si te fías de su origen: clic derecho en el .zip > Propiedades > Desbloquear, y vuelve a extraerlo.'
    }
    Assert-Real 'abra "Instalar En vela.cmd" con doble clic'

    # Si está encendida, se vuelve a encender al acabar, hasta la misma hora
    $antes = if (Test-Path "$destino\Control.ps1") { Control estado }
    Close-EnVela

    if ($PSScriptRoot -ne $destino) {
        [void](New-Item -ItemType Directory $destino -Force)
        Copy-Item "$PSScriptRoot\*" $destino -Recurse -Force
        Copy-Item "$PSScriptRoot\..\AGENTS.md" $destino -Force
        Remove-Item "$destino\arte\mano?.png", "$destino\arte\mechero.png" -ErrorAction SilentlyContinue    # de la versión 4
    }

    $l = (New-Object -ComObject WScript.Shell).CreateShortcut($acceso)
    $l.TargetPath = $conhost
    $l.Arguments = $abrirCon -f "$destino\EnVela.ps1"
    $l.WorkingDirectory = $destino
    $l.IconLocation = "$destino\envela.ico"
    $l.Description = $(if ($es) { 'Mantiene el PC despierto un rato' } else { 'Keeps this PC awake for a while' })
    $l.WindowStyle = 7
    $l.Save()

    # La misma identidad que declara la app: así Windows usa su nombre y su icono, y se puede anclar.
    Add-Type -Path "$destino\Identidad.cs"
    [EnVela.Identidad]::Poner($acceso, 'EnVela.App')

    $version = [regex]::Match((Get-Content "$destino\App.cs" -Raw), 'Version = "([\d.]+)"').Groups[1].Value
    $k = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\EnVela'
    [void](New-Item $k -Force)
    Set-ItemProperty $k DisplayName 'En vela'
    Set-ItemProperty $k DisplayVersion $version
    Set-ItemProperty $k DisplayIcon "$destino\envela.ico"
    Set-ItemProperty $k InstallLocation $destino
    Set-ItemProperty $k UninstallString ("`"$conhost`" " + ($abrirCon -f "$destino\Desinstalar.ps1"))
    Set-ItemProperty $k QuietUninstallString ("`"$conhost`" " + ($abrirCon -f "$destino\Desinstalar.ps1") + ' -Agente')
    Set-ItemProperty $k EstimatedSize ([int]((Get-ChildItem $destino -Recurse -File | Measure-Object Length -Sum).Sum / 1KB)) -Type DWord
    Set-ItemProperty $k NoModify 1 -Type DWord
    Set-ItemProperty $k NoRepair 1 -Type DWord

    # Abrirla y comprobar que contesta: hasta entonces no está instalada
    if ($Oculta) { Start-Process $conhost (($abrirCon -f "$destino\EnVela.ps1") + ' -Oculta') -WindowStyle Minimized } else { Invoke-Item $acceso }
    $ahora = $null
    foreach ($i in 1..15) { $ahora = Control estado; if ($ahora.version) { break }; Start-Sleep -Milliseconds 300 }
    if (-not $ahora.version) { Fallar 'no_arranca' 'Se ha instalado, pero no arranca.' "Ejecuta `"$destino\EnVela.ps1`" en una terminal para ver el error." }
    if ($Inicio) { $ahora = Control inicio si }
    if ($antes.sin_hora) { $ahora = Control encender siempre }
    elseif ($antes.encendida) {
        $min = [int][Math]::Round(([DateTime]$antes.hasta - (Get-Date)).TotalMinutes)
        if ($min -gt 0) { $ahora = Control encender "${min}m" "$($antes.aviso)" }
    }
    Acabar @{ ok = $true; version = $version; carpeta = $destino; estado = $ahora
        control = "powershell -NoProfile -ExecutionPolicy RemoteSigned -File `"$destino\Control.ps1`" estado" }
}
catch { Fallar 'error' $_.Exception.Message "$($_.InvocationInfo.ScriptName):$($_.InvocationInfo.ScriptLineNumber)" }
