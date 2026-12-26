@echo off
rem Instala En vela para tu usuario (no pide administrador) y la abre.
rem Si eres un agente, no uses esto: mira AGENTS.md.

more < "%~dp0src\EnVela.ps1:Zone.Identifier" >nul 2>&1 && (
    echo Windows ha marcado estos archivos como descargados de Internet.
    echo Si te fias de su origen: clic derecho en el .zip, Propiedades, Desbloquear, y vuelve a extraerlo.
    pause
    exit /b 1
)
start "" /min conhost.exe powershell.exe -NoProfile -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File "%~dp0src\Instalar.ps1" %*
