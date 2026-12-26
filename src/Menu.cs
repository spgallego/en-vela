using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Forms = System.Windows.Forms;

namespace EnVela
{
    /// <summary>El menú del botón derecho: nativo en el comportamiento, con el aspecto de los de Windows 11.</summary>
    sealed class Menu : Forms.ContextMenuStrip
    {
        readonly float s;
        int ancho;

        public Menu(double escala)
        {
            s = (float)escala;
            ShowImageMargin = false;
            Font = Aspecto.Letra(13 * s);
            Padding = new Forms.Padding(Ent(4), Ent(5), Ent(4), Ent(5));
            Renderer = new Pintor(s);
        }

        int Ent(double u) { return (int)Math.Round(u * s); }

        /// <param name="marcada">Si lleva visto; null si no es de las que se marcan.</param>
        public void Opcion(string texto, Func<bool> marcada, Action que)
        {
            var i = new Forms.ToolStripMenuItem(texto) { AutoSize = false };
            i.Click += delegate { que(); };
            if (marcada != null) Opening += delegate { i.Checked = marcada(); };
            Items.Add(i);
            // Todas las filas miden lo mismo: si no, el resaltado queda desigual y las flechas se saltan las cortas
            ancho = Math.Max(ancho, Forms.TextRenderer.MeasureText(texto, Font).Width + Ent(50));
            foreach (Forms.ToolStripItem x in Items) if (x is Forms.ToolStripMenuItem) x.Size = new Size(ancho, Ent(34)); else x.Width = ancho;
            MinimumSize = new Size(ancho + Padding.Horizontal, 0);
        }

        public void Raya() { Items.Add(new Forms.ToolStripSeparator { AutoSize = false, Height = Ent(9) }); }

        protected override void OnOpening(System.ComponentModel.CancelEventArgs e) { BackColor = Aspecto.Fondo; base.OnOpening(e); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Aspecto.Esquinas(Handle); }

        sealed class Pintor : Forms.ToolStripRenderer
        {
            readonly float s;
            public Pintor(float escala) { s = escala; }

            protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e) { e.Graphics.Clear(Aspecto.Fondo); }

            protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                float w = e.Item.Width, h = e.Item.Height;
                if (e.Item.Selected)
                    using (var b = new SolidBrush(Aspecto.Encima))
                    using (GraphicsPath p = Aspecto.Redondeado(0.5f, 0.5f, w - 1, h - 1, 5 * s)) e.Graphics.FillPath(b, p);
                if (!((Forms.ToolStripMenuItem)e.Item).Checked) return;
                float x = w - 24 * s, y = h / 2;
                using (var t = new Pen(Aspecto.Acento, 1.7f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    e.Graphics.DrawLines(t, new[] { new PointF(x, y + 0.3f * s), new PointF(x + 3.7f * s, y + 3.8f * s), new PointF(x + 10.7f * s, y - 3.7f * s) });
            }

            protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
            {
                var r = new Rectangle((int)(12 * s), 0, e.Item.Width, e.Item.Height);
                Forms.TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, r, Aspecto.Tinta, Forms.TextFormatFlags.VerticalCenter | Forms.TextFormatFlags.Left | Forms.TextFormatFlags.NoPadding | Forms.TextFormatFlags.NoPrefix);
            }

            protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
            {
                using (var b = new SolidBrush(Aspecto.Raya))
                    e.Graphics.FillRectangle(b, 12 * s, e.Item.Height / 2, e.Item.Width - 24 * s, Math.Max(1, (int)s));
            }
        }
    }
}
