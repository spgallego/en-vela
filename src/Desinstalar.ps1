# Quita En vela: la cierra, borra su acceso directo, sus ajustes y su carpeta.
param([switch]$Agente)   # sin ventanas: responde con una línea de JSON y un código de salida
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Comun.ps1"
try {
    Assert-Real 'la desinstale desde Configuración > Aplicaciones'
    Close-EnVela
    Remove-Item $acceso -ErrorAction SilentlyContinue
    Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' EnVela -ErrorAction SilentlyContinue
    # Si la app fijó su icono junto al reloj, que deje de estar fijado
    if ((Get-ItemProperty 'HKCU:\Software\EnVela' -ErrorAction SilentlyContinue).Fijado) {
        Get-ChildItem 'HKCU:\Control Panel\NotifyIconSettings' -ErrorAction SilentlyContinue |
            Where-Object { $_.GetValue('ExecutablePath') -like '*\WindowsPowerShell\v1.0\powershell.exe' } |
            ForEach-Object { Remove-ItemProperty $_.PSPath IsPromoted -ErrorAction SilentlyContinue }
    }
    Remove-Item 'HKCU:\Software\EnVela' -Recurse -ErrorAction SilentlyContinue
    Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\EnVela' -Recurse -ErrorAction SilentlyContinue
    Set-Location $env:TEMP
    if (Test-Path "$destino\EnVela.ps1") { Remove-Item $destino -Recurse -Force }
    Acabar @{ ok = $true; desinstalada = $true } $(if ($es) { 'En vela se ha desinstalado.' } else { 'En vela has been uninstalled.' })
}
catch { Fallar 'error' $_.Exception.Message "$($_.InvocationInfo.ScriptName):$($_.InvocationInfo.ScriptLineNumber)" }
