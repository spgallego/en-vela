# Saca de este Windows el fondo de pantalla y los iconos que salen en el video, a la carpeta windows (que no se sube: son de Microsoft).
#   powershell -NoProfile -ExecutionPolicy RemoteSigned -File windows.ps1
$ErrorActionPreference = 'Stop'
$d = Join-Path $PSScriptRoot 'windows'; [void](New-Item -ItemType Directory $d -Force)
Add-Type -ReferencedAssemblies System.Drawing @'
using System; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class Iconos {
    [StructLayout(LayoutKind.Sequential)] struct Tam { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Mapa { public int Tipo, W, H, Paso; public ushort Planos, Bits; public IntPtr Datos; }
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")] interface IFabrica { [PreserveSig] int GetImage(Tam t, int modo, out IntPtr mapa); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string ruta, IntPtr c, ref Guid id, out IFabrica f);
    [DllImport("gdi32.dll")] static extern int GetObject(IntPtr o, int n, out Mapa m);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    public static string Sacar(string ruta, string salida, int lado) {
        var id = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"); IFabrica f; SHCreateItemFromParsingName(ruta, IntPtr.Zero, ref id, out f);
        IntPtr h; int r = f.GetImage(new Tam { X = lado, Y = lado }, 4 | 1, out h); if (r != 0) return "error " + r.ToString("X");
        Mapa m; GetObject(h, Marshal.SizeOf(typeof(Mapa)), out m); var b = new Bitmap(m.W, m.H, PixelFormat.Format32bppPArgb);
        BitmapData q = b.LockBits(new Rectangle(0, 0, m.W, m.H), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); var px = new byte[m.Paso * m.H]; Marshal.Copy(m.Datos, px, 0, px.Length); Marshal.Copy(px, 0, q.Scan0, px.Length); b.UnlockBits(q);
        b.RotateFlip(RotateFlipType.RotateNoneFlipY); b.Save(salida, ImageFormat.Png); DeleteObject(h); return m.W + "x" + m.H;
    }
}
'@
$que = [ordered]@{
    explorador = 'shell:AppsFolder\Microsoft.Windows.Explorer'; edge = 'shell:AppsFolder\MSEdge'; terminal = 'shell:AppsFolder\Microsoft.WindowsTerminal_8wekyb3d8bbwe!App'
    tienda = 'shell:AppsFolder\Microsoft.WindowsStore_8wekyb3d8bbwe!App'; fotos = 'shell:AppsFolder\Microsoft.Windows.Photos_8wekyb3d8bbwe!App'; ajustes = 'shell:AppsFolder\windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel'
}
foreach ($k in $que.Keys) { try { "$k " + [Iconos]::Sacar($que[$k], "$d\$k.png", 256) } catch { "$k no esta: $($_.Exception.InnerException.Message)" } }
Copy-Item "$env:windir\Web\Wallpaper\Windows\img0.jpg" "$d\claro.jpg" -Force; Copy-Item "$env:windir\Web\Wallpaper\Windows\img19.jpg" "$d\oscuro.jpg" -Force
