using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KatalogFiyatMotoru.UI
{
 
    internal static class AltinTema
    {
        public static readonly Color ArkaPlan = Color.FromArgb(20, 21, 25);
        public static readonly Color PanelKoyu = Color.FromArgb(28, 30, 36);
        public static readonly Color PanelAcik = Color.FromArgb(37, 40, 48);
        public static readonly Color GirdiArkaPlan = Color.FromArgb(46, 49, 58);
        public static readonly Color Altin = Color.FromArgb(212, 175, 55);
        public static readonly Color AltinParlak = Color.FromArgb(243, 211, 122);
        public static readonly Color AltinKoyu = Color.FromArgb(138, 110, 44);
        public static readonly Color YaziAna = Color.FromArgb(242, 240, 232);
        public static readonly Color YaziSoluk = Color.FromArgb(175, 175, 182);
        public static readonly Color HataKirmizi = Color.FromArgb(224, 92, 92);
        public static readonly Color BasariYesil = Color.FromArgb(95, 196, 132);

        public static Font BaslikFont(float boyut = 20f) => new("Segoe UI", boyut, FontStyle.Bold);
        public static Font AltBaslikFont(float boyut = 10.5f) => new("Segoe UI", boyut, FontStyle.Italic);
        public static Font EtiketFont(float boyut = 9.5f, bool kalin = false) =>
            new("Segoe UI", boyut, kalin ? FontStyle.Bold : FontStyle.Regular);

        public static void FormuTemala(Form form)
        {
            form.BackColor = ArkaPlan;
            form.ForeColor = YaziAna;
            form.Font = EtiketFont(9.5f);
        }

        public static void TextBoxTemala(TextBox tb)
        {
            tb.BackColor = GirdiArkaPlan;
            tb.ForeColor = YaziAna;
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Font = EtiketFont(10f);
        }

        public static void ComboBoxTemala(ComboBox cb)
        {
            cb.BackColor = GirdiArkaPlan;
            cb.ForeColor = YaziAna;
            cb.FlatStyle = FlatStyle.Flat;
            cb.Font = EtiketFont(10f);
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
        }

        public static void NumericTemala(NumericUpDown nud)
        {
            nud.BackColor = GirdiArkaPlan;
            nud.ForeColor = YaziAna;
            nud.BorderStyle = BorderStyle.FixedSingle;
            nud.Font = EtiketFont(10f);
        }

        public static void GridTemala(DataGridView grid)
        {
            grid.BackgroundColor = PanelKoyu;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.EnableHeadersVisualStyles = false;
            grid.GridColor = Color.FromArgb(62, 56, 40);
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.RowTemplate.Height = 32;

            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(35, 36, 42),
                ForeColor = AltinParlak,
                Font = EtiketFont(9.5f, true),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(6, 4, 6, 4)
            };
            grid.ColumnHeadersHeight = 36;

            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = PanelAcik,
                ForeColor = YaziAna,
                Font = EtiketFont(9.5f),
                SelectionBackColor = AltinParlak,
                SelectionForeColor = ArkaPlan,
                Padding = new Padding(6, 2, 6, 2)
            };

            grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(31, 33, 40),
                ForeColor = YaziAna,
                Font = EtiketFont(9.5f),
                SelectionBackColor = AltinParlak,
                SelectionForeColor = ArkaPlan,
                Padding = new Padding(6, 2, 6, 2)
            };
        }

        public static void AltinBaslikCiz(Graphics g, Rectangle alan, string anaBaslik, string altBaslik)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var bgBrush = new LinearGradientBrush(
                alan,
                Color.FromArgb(24, 25, 30),
                Color.FromArgb(36, 33, 27),
                LinearGradientMode.Horizontal);
            g.FillRectangle(bgBrush, alan);

            
            using var altinKalem1 = new Pen(Color.FromArgb(140, Altin), 2f);
            using var altinKalem2 = new Pen(Color.FromArgb(65, AltinParlak), 5f);
            g.DrawBezier(altinKalem2,
                new Point(0, alan.Height - 12),
                new Point(alan.Width / 3, alan.Height - 36),
                new Point(2 * alan.Width / 3, 18),
                new Point(alan.Width, 6));
            g.DrawLine(altinKalem1, 16, alan.Height - 2, alan.Width - 16, alan.Height - 2);

          
            int merkezX = alan.Width / 2;
            using var amblemKalem = new Pen(AltinParlak, 2.2f);
            g.DrawArc(amblemKalem, merkezX - 78, 8, 156, 32, 195, 150);

            using var baslikFirca = new SolidBrush(AltinParlak);
            using var altFirca = new SolidBrush(YaziSoluk);
            using var sf = new StringFormat { Alignment = StringAlignment.Center };

            using var fBaslik = new Font("Georgia", 20f, FontStyle.Bold);
            using var fAlt = new Font("Segoe UI", 9.5f, FontStyle.Italic);

            g.DrawString(anaBaslik, fBaslik, baslikFirca, merkezX, 18, sf);
            g.DrawString(altBaslik, fAlt, altFirca, merkezX, 52, sf);
        }

        public static GraphicsPath YuvarlakYolOlustur(Rectangle rect, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

 
    internal sealed class AltinButon : Button
    {
        private bool _uzerinde;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool VurguluMod { get; set; }

        public AltinButon()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = AltinTema.PanelAcik;
            ForeColor = AltinTema.YaziAna;
            Font = AltinTema.EtiketFont(9.5f, true);
            Cursor = Cursors.Hand;
            Height = 38;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _uzerinde = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _uzerinde = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? AltinTema.ArkaPlan);

            Rectangle rect = new(1, 1, Width - 3, Height - 3);
            using GraphicsPath path = AltinTema.YuvarlakYolOlustur(rect, 9);

            Color dolguTop = VurguluMod
                ? (_uzerinde ? AltinTema.AltinParlak : AltinTema.Altin)
                : (_uzerinde ? Color.FromArgb(62, 56, 42) : Color.FromArgb(44, 47, 56));
            Color dolguBottom = VurguluMod
                ? Color.FromArgb(165, 130, 42)
                : Color.FromArgb(29, 31, 38);

            using (var brush = new LinearGradientBrush(rect, dolguTop, dolguBottom, LinearGradientMode.Vertical))
            {
                g.FillPath(brush, path);
            }

            Color cerceve = (VurguluMod || _uzerinde) ? AltinTema.AltinParlak : AltinTema.AltinKoyu;
            using (var pen = new Pen(cerceve, _uzerinde || VurguluMod ? 1.7f : 1.2f))
            {
                g.DrawPath(pen, path);
            }

            Color yaziRengi = VurguluMod ? AltinTema.ArkaPlan : AltinTema.YaziAna;
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                rect,
                Enabled ? yaziRengi : AltinTema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    
    internal sealed class AltinPanel : Panel
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color CerceveRengi { get; set; } = AltinTema.AltinKoyu;

        public AltinPanel()
        {
            BackColor = AltinTema.PanelKoyu;
            Padding = new Padding(12);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new(0, 0, Width - 1, Height - 1);
            using var pen = new Pen(CerceveRengi, 1.2f);
            e.Graphics.DrawRectangle(pen, rect);
        }
    }
}
