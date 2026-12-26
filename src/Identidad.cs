using System;
using System.Runtime.InteropServices;

namespace EnVela
{
    /// <summary>Escribe en un acceso directo la identidad de la app (AppUserModelID). WScript.Shell no sabe hacerlo.</summary>
    public static class Identidad
    {
        public static void Poner(string lnk, string id)
        {
            var interfaz = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
            var clave = new Clave { Formato = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Numero = 5 };
            IAlmacen a;
            SHGetPropertyStoreFromParsingName(lnk, IntPtr.Zero, 2, ref interfaz, out a);
            var v = new Valor { Tipo = 31, Texto = Marshal.StringToCoTaskMemUni(id) };
            try { a.SetValue(ref clave, ref v); a.Commit(); }
            finally { Marshal.FreeCoTaskMem(v.Texto); Marshal.ReleaseComObject(a); }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct Clave { public Guid Formato; public uint Numero; }

        [StructLayout(LayoutKind.Sequential)]
        struct Valor { public ushort Tipo, R1, R2, R3; public IntPtr Texto, Relleno; }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
        interface IAlmacen
        {
            void GetCount(out uint n);
            void GetAt(uint i, out Clave c);
            void GetValue(ref Clave c, out Valor v);
            void SetValue(ref Clave c, ref Valor v);
            void Commit();
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHGetPropertyStoreFromParsingName(string ruta, IntPtr contexto, int modo, ref Guid interfaz, out IAlmacen a);
    }
}
