# Arranca En vela: compila en memoria los .cs de esta carpeta y saca la vela.
param(
    [switch]$Oculta,    # solo el icono, sin sacar la vela (asi arranca con Windows)
    [int]$Tras,         # espera a que termine ese proceso: asi se reinicia
    [string]$Idioma     # opcional: "es" o "en", para no usar el de Windows
)

$ErrorActionPreference = 'Stop'
try {
    if ($Tras) { Wait-Process -Id $Tras -Timeout 10 -ErrorAction SilentlyContinue }
    . "$PSScriptRoot\Compilar.ps1"
    if ($Idioma) {
        [EnVela.Textos]::Es = [EnVela.Textos]::EsEspanol($Idioma)
        [Threading.Thread]::CurrentThread.CurrentCulture = $(if ($Idioma -eq 'en') { 'en-US' } else { $Idioma })
    }
    [EnVela.App]::Iniciar($PSScriptRoot, $Oculta.IsPresent)
}
catch {
    Add-Type -AssemblyName System.Windows.Forms
    [void][System.Windows.Forms.MessageBox]::Show($_.Exception.Message, 'En vela', 'OK', 'Error')
}
