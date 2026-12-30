using System;
using System.Drawing;
using System.Windows.Forms;
using KatalogFiyatMotoru.Exceptions;
using KatalogFiyatMotoru.Models;
using KatalogFiyatMotoru.Services;

namespace KatalogFiyatMotoru.UI
{
    /// <summary>
    /// Ekran 3: Siparişin Son Hali, Detaylı Fiyat Dökümü & Veritabanı Kayıt Ekranı.
    /// </summary>
    internal sealed class OrderSummaryForm : Form
    {
        private readonly FiyatlandirmaMotoru _motor;
        private readonly Sepet _sepet;

        private DataGridView _gridKalemler = null!;
        private ComboBox _cmbOdeme = null!;
        private TextBox _txtTeslimatNotu = null!;
        private Label _lblUyeBilgi = null!;
        private Label _lblSezonBilgi = null!;
        private Label _lblKuponBilgi = null!;
        private Label _lblListeToplam = null!;
        private Label _lblDinamikIndirim = null!;
        private Label _lblSezonIndirim = null!;
        private Label _lblKuponIndirim = null!;
        private Label _lblKdv = null!;
        private Label _lblGenelToplam = null!;

        public Siparis? OlusturulanSiparis { get; private set; }

        public OrderSummaryForm(FiyatlandirmaMotoru motor, Sepet sepet)
        {
            _motor = motor;
            _sepet = sepet;
            BilesenleriOlustur();
            VerileriYukle();
        }

        private void BilesenleriOlustur()
        {
            AltinTema.FormuTemala(this);
            Text = "AURELIA | Siparişin Son Hali ve Onay";
            Size = new Size(1060, 680);
            MinimumSize = new Size(960, 620);
            StartPosition = FormStartPosition.CenterParent;

            var header = new Panel { Dock = DockStyle.Top, Height = 86 };
            header.Paint += (_, e) => AltinTema.AltinBaslikCiz(
                e.Graphics,
                header.ClientRectangle,
                "SİPARİŞ ÖZETİ",
                "Dinamik Fiyatlandırma, Kupon & Vergi Dökümü — Son Onay");
            Controls.Add(header);

            var anaPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18)
            };
            Controls.Add(anaPanel);
            anaPanel.BringToFront();

            // Sağ tarafta Fatura / Fiyat Dökümü Kartı
            var sagKart = new AltinPanel
            {
                Dock = DockStyle.Right,
                Width = 340,
                CerceveRengi = AltinTema.Altin
            };
            anaPanel.Controls.Add(sagKart);

            var lblFaturaBaslik = new Label
            {
                Text = "FİYAT & İNDİRİM DÖKÜMÜ",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(11f, true),
                Location = new Point(16, 16),
                AutoSize = true
            };
            sagKart.Controls.Add(lblFaturaBaslik);

            _lblUyeBilgi = SatirBilgi(sagKart, "Müşteri:", 54, out _);
            _lblSezonBilgi = SatirBilgi(sagKart, "Aktif Sezon:", 80, out _);
            _lblKuponBilgi = SatirBilgi(sagKart, "Kupon:", 106, out _);

            var ayrac1 = new Panel { BackColor = AltinTema.AltinKoyu, Location = new Point(16, 138), Size = new Size(306, 1) };
            sagKart.Controls.Add(ayrac1);

            _lblListeToplam = SatirBilgi(sagKart, "Liste Ara Toplam:", 152, out _);
            _lblDinamikIndirim = SatirBilgi(sagKart, "Dinamik / Üye İnd.:", 180, out _, AltinTema.BasariYesil);
            _lblSezonIndirim = SatirBilgi(sagKart, "Sezon Promosyonu:", 208, out _, AltinTema.BasariYesil);
            _lblKuponIndirim = SatirBilgi(sagKart, "Kupon İndirimi:", 236, out _, AltinTema.BasariYesil);
            _lblKdv = SatirBilgi(sagKart, "KDV Tutarı:", 264, out _);

            var ayrac2 = new Panel { BackColor = AltinTema.Altin, Location = new Point(16, 298), Size = new Size(306, 2) };
            sagKart.Controls.Add(ayrac2);

            var lblGenelBaslik = new Label
            {
                Text = "ÖDENECEK TOPLAM",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(10f, true),
                Location = new Point(16, 312),
                AutoSize = true
            };
            sagKart.Controls.Add(lblGenelBaslik);

            _lblGenelToplam = new Label
            {
                Text = "0,00 TL",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.BaslikFont(19f),
                Location = new Point(16, 336),
                Size = new Size(306, 38),
                TextAlign = ContentAlignment.MiddleRight
            };
            sagKart.Controls.Add(_lblGenelToplam);

            sagKart.Controls.Add(new Label
            {
                Text = "Ödeme Yöntemi",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(9f, true),
                Location = new Point(16, 388),
                AutoSize = true
            });
            _cmbOdeme = new ComboBox { Location = new Point(16, 410), Width = 306 };
            AltinTema.ComboBoxTemala(_cmbOdeme);
            _cmbOdeme.Items.AddRange(new object[] { "Kredi Kartı (Tek Çekim)", "Kredi Kartı (3 Taksit)", "Havale / EFT", "Kurumsal Fatura" });
            _cmbOdeme.SelectedIndex = 0;
            sagKart.Controls.Add(_cmbOdeme);

            sagKart.Controls.Add(new Label
            {
                Text = "Sipariş / Teslimat Notu",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(9f, true),
                Location = new Point(16, 448),
                AutoSize = true
            });
            _txtTeslimatNotu = new TextBox
            {
                Location = new Point(16, 470),
                Size = new Size(306, 28)
            };
            AltinTema.TextBoxTemala(_txtTeslimatNotu);
            sagKart.Controls.Add(_txtTeslimatNotu);

            var btnOnayla = new AltinButon
            {
                Text = "✓ Siparişi Onayla ve Kaydet",
                Location = new Point(16, 512),
                Size = new Size(306, 42),
                VurguluMod = true
            };
            btnOnayla.Click += BtnOnayla_Click;
            sagKart.Controls.Add(btnOnayla);

            // Sol taraf: Sepet Kalemleri DataGridView + Alt Butonlar
            var solPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 16, 0)
            };
            anaPanel.Controls.Add(solPanel);
            solPanel.BringToFront();

            var ustBilgi = new Label
            {
                Text = "Sepetinizdeki Ürünler ve Dinamik Fiyat Kalemleri",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(11f, true),
                Dock = DockStyle.Top,
                Height = 30
            };
            solPanel.Controls.Add(ustBilgi);

            _gridKalemler = new DataGridView { Dock = DockStyle.Fill };
            AltinTema.GridTemala(_gridKalemler);
            solPanel.Controls.Add(_gridKalemler);
            _gridKalemler.BringToFront();

            var altCubuk = new Panel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(0, 10, 0, 0) };
            solPanel.Controls.Add(altCubuk);

            var btnGeri = new AltinButon
            {
                Text = "← Kataloğa Geri Dön",
                Location = new Point(0, 10),
                Size = new Size(185, 38)
            };
            btnGeri.Click += (_, _) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            altCubuk.Controls.Add(btnGeri);

            var btnKalemSil = new AltinButon
            {
                Text = "Seçili Ürünü Çıkar",
                Location = new Point(196, 10),
                Size = new Size(175, 38)
            };
            btnKalemSil.Click += BtnKalemSil_Click;
            altCubuk.Controls.Add(btnKalemSil);
        }

        private static Label SatirBilgi(Control parent, string baslik, int y, out Label baslikLabel, Color? degerRenk = null)
        {
            baslikLabel = new Label
            {
                Text = baslik,
                ForeColor = AltinTema.YaziSoluk,
                Location = new Point(16, y),
                Size = new Size(145, 22)
            };
            parent.Controls.Add(baslikLabel);

            var val = new Label
            {
                Text = "-",
                ForeColor = degerRenk ?? AltinTema.YaziAna,
                Font = AltinTema.EtiketFont(9.5f, true),
                Location = new Point(162, y),
                Size = new Size(160, 22),
                TextAlign = ContentAlignment.MiddleRight
            };
            parent.Controls.Add(val);
            return val;
        }

        private void VerileriYukle()
        {
            _gridKalemler.Columns.Clear();
            _gridKalemler.Columns.Add("UrunId", "ID");
            _gridKalemler.Columns["UrunId"]!.Visible = false;
            _gridKalemler.Columns.Add("Kod", "Kod");
            _gridKalemler.Columns.Add("Ad", "Ürün Adı");
            _gridKalemler.Columns.Add("Kategori", "Kategori");
            _gridKalemler.Columns.Add("Adet", "Adet");
            _gridKalemler.Columns.Add("ListeFiyat", "Liste Fiyatı");
            _gridKalemler.Columns.Add("DinamikFiyat", "Dinamik Birim");
            _gridKalemler.Columns.Add("SatirToplam", "Satır Toplamı");
            _gridKalemler.Columns.Add("Not", "Uygulanan Kural");

            _gridKalemler.Columns["Kod"]!.FillWeight = 60;
            _gridKalemler.Columns["Adet"]!.FillWeight = 45;

            _gridKalemler.Rows.Clear();
            foreach (SepetKalemi k in _sepet.Kalemler)
            {
                _gridKalemler.Rows.Add(
                    k.Urun.Id,
                    k.Urun.UrunKodu,
                    k.Urun.Ad,
                    k.Urun.Kategori?.TamYolGetir() ?? "-",
                    k.Adet,
                    $"{k.BirimListeFiyati:N2} TL",
                    $"{k.DinamikBirimFiyat:N2} TL",
                    $"{k.SatirDinamikToplam:N2} TL",
                    k.FiyatNotu);
            }

            _lblUyeBilgi.Text = _sepet.AktifKullanici?.OzetBilgiGetir() ?? "Misafir";
            _lblSezonBilgi.Text = SezonMetni(_sepet.AktifSezon);
            _lblKuponBilgi.Text = _sepet.UygulananKupon != null
                ? _sepet.UygulananKupon.KuralKodu
                : "Yok";

            _lblListeToplam.Text = $"{_sepet.ListeAraToplam:N2} TL";
            _lblDinamikIndirim.Text = $"-{_sepet.DinamikFiyatIndirimi:N2} TL";
            _lblSezonIndirim.Text = $"-{_sepet.SezonPromosyonIndirimi:N2} TL";
            _lblKuponIndirim.Text = $"-{_sepet.KuponIndirimi:N2} TL";
            _lblKdv.Text = $"{_sepet.KdvTutari:N2} TL";
            _lblGenelToplam.Text = $"{_sepet.GenelToplam:N2} TL";
        }

        private void BtnKalemSil_Click(object? sender, EventArgs e)
        {
            if (_gridKalemler.SelectedRows.Count == 0) return;
            int urunId = Convert.ToInt32(_gridKalemler.SelectedRows[0].Cells["UrunId"].Value);
            _sepet.KalemSil(urunId);
            VerileriYukle();

            if (_sepet.Kalemler.Count == 0)
            {
                MessageBox.Show("Sepetinizde ürün kalmadı. Katalog ekranına dönülüyor.", "Bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        private void BtnOnayla_Click(object? sender, EventArgs e)
        {
            try
            {
                string odeme = _cmbOdeme.SelectedItem?.ToString() ?? "Kredi Kartı";
                Siparis sonuc = _motor.SiparisiOnayla(_sepet, odeme, _txtTeslimatNotu.Text);
                OlusturulanSiparis = sonuc;

                MessageBox.Show(
                    $"Siparişiniz başarıyla veritabanına kaydedildi!\n\n" +
                    $"Sipariş No: {sonuc.SiparisNo}\n" +
                    $"Toplam İndirim: {sonuc.ToplamIndirim:N2} TL\n" +
                    $"Ödenen Tutar: {sonuc.GenelToplam:N2} TL",
                    "Sipariş Tamamlandı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (YetersizStokException ex)
            {
                MessageBox.Show($"Stok Hatası: {ex.Message}", "Yetersiz Stok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (KatalogUygulamaException ex)
            {
                MessageBox.Show($"İş Kuralı Hatası ({ex.HataKodu}): {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sipariş kaydedilirken beklenmeyen bir hata oluştu:\n{ex.Message}", "Sistem Hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string SezonMetni(SezonTipi s) => s switch
        {
            SezonTipi.KisIndirimi => "Kış İndirimi",
            SezonTipi.YazIndirimi => "Yaz İndirimi",
            SezonTipi.EfsaneKasim => "Efsane Kasım",
            _ => "Standart"
        };
    }
}
