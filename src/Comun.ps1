# Lo que comparten el instalador y el desinstalador.
$es = (Get-UICulture).TwoLetterISOLanguageName -in 'es', 'ca', 'gl', 'eu'
$destino = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\En vela'
$acceso = Join-Path ([Environment]::GetFolderPath('Programs')) 'En vela.lnk'
$conhost = Join-Path ([Environment]::SystemDirectory) 'conhost.exe'
$abrirCon = 'powershell.exe -NoProfile -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File "{0}"'

# Un agente recibe siempre una línea de JSON y un código de salida; una persona, un mensaje si algo falla.
function Acabar([hashtable]$r, [string]$aviso) {
    if ($Agente) {
        try { [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false } catch { }
        [Console]::Out.WriteLine(($r | ConvertTo-Json -Compress -Depth 4))
    }
    elseif ($aviso) {
        Add-Type -AssemblyName System.Windows.Forms
        [void][System.Windows.Forms.MessageBox]::Show($aviso, 'En vela', 'OK', $(if ($r.ok) { 'None' } else { 'Error' }))
    }
    exit $(if ($r.ok) { 0 } else { 1 })
}

function Fallar([string]$codigo, [string]$error_, [string]$solucion) {
    Acabar @{ ok = $false; codigo = $codigo; error = $error_; solucion = $solucion } "$error_`n`n$solucion"
}

# Algunas apps de agentes (la de escritorio de Claude, por ejemplo) guardan lo que sus procesos escriben en
# el registro en una copia privada: todo parecería ir bien y Windows no se enteraría. Para saberlo, se
# escribe una marca aquí y se lee a través de un servicio de Windows, que ve el registro de verdad.
function Test-Aislado {
    $clave = 'Software\EnVelaInstalador'; $marca = [guid]::NewGuid().ToString()
    try {
        [void](New-Item "HKCU:\$clave" -Force)
        Set-ItemProperty "HKCU:\$clave" Marca $marca
        $yo = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
        $r = Invoke-CimMethod -Namespace root\cimv2 -ClassName StdRegProv -MethodName GetStringValue -ErrorAction Stop -Arguments @{
            hDefKey = [uint32]2147483651; sSubKeyName = "$yo\$clave"; sValueName = 'Marca' }
        return $r.sValue -ne $marca
    }
    catch { return $false }   # si no se puede saber, se sigue
    finally { Remove-Item "HKCU:\$clave" -ErrorAction SilentlyContinue }
}

function Assert-Real([string]$que) {
    if (Test-Aislado) {
        Fallar 'aislado' "Este proceso no escribe en el Windows real, sino en una copia privada de la app que lo ejecuta. No se ha tocado nada." `
            "Repite el mismo comando en una terminal del usuario (en la app de Claude, la herramienta run_in_terminal) o pídele que $que."
    }
}

# Que se cierre ella: así deja la tapa como estaba.
function Close-EnVela {
    try { [void][Threading.EventWaitHandle]::OpenExisting('Local\EnVela.Salir').Set() } catch { return }
    foreach ($i in 1..50) { Start-Sleep -Milliseconds 100; try { [Threading.Mutex]::OpenExisting('Local\EnVela.Unica').Dispose() } catch { return } }
    throw 'En vela no se cierra.'
}
