using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace EnVela
{
    /// <summary>
    /// Por dónde se le habla a la app desde fuera (Control.ps1, el instalador, un agente): una orden de
    /// una línea y una respuesta en JSON. Solo la oye el usuario que la tiene abierta.
    /// </summary>
    static class Oidor
    {
        public static void Abrir(Func<string, string> responder)
        {
            string nombre = "EnVela." + System.Diagnostics.Process.GetCurrentProcess().SessionId;
            var permisos = new PipeSecurity();
            permisos.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
            permisos.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
            // Bloqueado a la espera: sin nadie que le hable no gasta nada
            new Thread(delegate()
            {
                while (true)
                    try { Atender(nombre, permisos, responder); }
                    catch (IOException) { Thread.Sleep(1000); }
                    catch (ObjectDisposedException) { }
            }, 256 * 1024) { IsBackground = true }.Start();
        }

        static void Atender(string nombre, PipeSecurity permisos, Func<string, string> responder)
        {
            using (var p = new NamedPipeServerStream(nombre, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 1024, 1024, permisos))
            {
                p.WaitForConnection();
                var b = new byte[800];
                int n = 0;
                while (n < b.Length && Array.IndexOf(b, (byte)10, 0, n) < 0)
                {
                    IAsyncResult r = p.BeginRead(b, n, b.Length - n, null, null);
                    if (!r.AsyncWaitHandle.WaitOne(2000)) return;   // se ha conectado y no dice nada
                    int leido = p.EndRead(r);
                    if (leido == 0) break;
                    n += leido;
                }
                byte[] v = Encoding.UTF8.GetBytes(responder(Encoding.UTF8.GetString(b, 0, n).Trim()) + "\n");
                p.Write(v, 0, v.Length);
                p.WaitForPipeDrain();
            }
        }
    }
}
