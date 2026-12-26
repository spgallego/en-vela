# Arranca En vela: compila en memoria los .cs de esta carpeta y saca la vela.
param(
    [switch]$Oculta,    # solo el icono, sin sacar la vela (asi arranca con Windows)
    [string]$Idioma     # opcional: "es" o "en", para no usar el de Windows
)

$ErrorActionPreference = 'Stop'
try {
    $fuentes = 'Textos', 'Tiempos', 'Tipo', 'Vigilia', 'Tapa', 'Pincel', 'Aspecto', 'Arte', 'Manos', 'Dibujo', 'Menu', 'Lienzo', 'Vela', 'Configuracion', 'Oidor', 'App' |
        ForEach-Object { "$PSScriptRoot\$_.cs" }
    Add-Type -Path $fuentes -ReferencedAssemblies System.Windows.Forms, System.Drawing, System.Core, Accessibility, Microsoft.CSharp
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
