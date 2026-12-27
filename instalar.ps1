# Baja En vela y la instala para tu usuario, sin administrador:
#
#   irm https://raw.githubusercontent.com/spgallego/en-vela/main/instalar.ps1 | iex
#
# Descarga este repositorio a una carpeta temporal, ejecuta src\Instalar.ps1 y borra lo descargado. Repetirlo la actualiza.
# Sin tildes a proposito: este archivo se lee de Internet, y no lleva BOM.
& {
    $ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
    $es = (Get-UICulture).TwoLetterISOLanguageName -in 'es', 'ca', 'gl', 'eu'
    if ($PSVersionTable.PSVersion.Major -gt 5 -and -not $IsWindows) {
        Write-Host $(if ($es) { 'Esto es para Windows. En Mac: ' } else { 'This is for Windows. On a Mac: ' }) 'https://github.com/spgallego/en-vela/blob/main/mac/AGENTS.md'
        return
    }
    $t = Join-Path ([IO.Path]::GetTempPath()) "en-vela-$([guid]::NewGuid().ToString('N'))"
    $antes = [Console]::OutputEncoding
    try {
        [void](New-Item -ItemType Directory $t)
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest 'https://github.com/spgallego/en-vela/archive/refs/heads/main.zip' -OutFile "$t\en-vela.zip" -UseBasicParsing
        Expand-Archive "$t\en-vela.zip" $t
        [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false      # la respuesta viene en UTF-8
        $r = powershell -NoProfile -ExecutionPolicy RemoteSigned -File "$t\en-vela-main\src\Instalar.ps1" -Agente -Inicio | Select-Object -Last 1 | ConvertFrom-Json
        if ($r.ok) { Write-Host "En vela $($r.version)." $(if ($es) { 'Lista: es la vela que hay junto al reloj.' } else { 'Ready: it is the candle next to your clock.' }) -ForegroundColor Yellow }
        else { Write-Host "$($r.error)`n$($r.solucion)" -ForegroundColor Red }
    }
    catch { Write-Host $_.Exception.Message -ForegroundColor Red }
    finally {
        [Console]::OutputEncoding = $antes
        Remove-Item $t -Recurse -Force -ErrorAction SilentlyContinue
    }
}
