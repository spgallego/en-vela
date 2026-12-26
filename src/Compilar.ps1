# Compila en memoria los .cs de la app. Si una vela hecha a medida (velas\mias) está mal escrita, la app sale igual sin ellas.
param([string[]]$Ademas, [string]$Prueba)    # Prueba: el .cs de una vela que aún no está en la carpeta
$partes = 'Textos', 'Tiempos', 'Tipo', 'Vigilia', 'Tapa', 'Pincel', 'Aspecto', 'Arte', 'Hoja', 'Estilo', 'Manos', 'Dibujo', 'Menu', 'Lienzo', 'Vela', 'Configuracion', 'Oidor', 'App'
$fuentes = @($partes + $Ademas | Where-Object { $_ } | ForEach-Object { "$PSScriptRoot\$_.cs" }) + @(Get-ChildItem "$PSScriptRoot\velas\*.cs" | ForEach-Object FullName)
$mias = @(Get-ChildItem "$PSScriptRoot\velas\mias\*.cs" -ErrorAction SilentlyContinue | Where-Object { -not $Prueba -or $_.Name -ne (Split-Path $Prueba -Leaf) } | ForEach-Object FullName)
if ($Prueba) { $mias += $Prueba }
$con = @{ ReferencedAssemblies = 'System.Windows.Forms', 'System.Drawing', 'System.Core', 'Accessibility', 'Microsoft.CSharp' }
$falloMias = $null
if ($mias) {
    try { Add-Type -Path ($fuentes + $mias) @con -IgnoreWarnings -ErrorAction Stop; return }
    catch { $falloMias = "$($_.Exception.Message)" }
}
Add-Type -Path $fuentes @con -ErrorAction Stop
if ($falloMias) { [EnVela.App]::FalloMias = $falloMias }
