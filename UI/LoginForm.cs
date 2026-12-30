using System;
using System.Drawing;
using System.Windows.Forms;
using KatalogFiyatMotoru.Exceptions;
using KatalogFiyatMotoru.Models;
using KatalogFiyatMotoru.Services;

namespace KatalogFiyatMotoru.UI
{
    /// <summary>
    /// Ekran 1: Üye Giriş ve Yeni Üye Kayıt Ekranı.
    /// Kullanıcı adı & şifre doğrulaması ve KimlikDogrulamaException yakalama mekanizmasını içerir.
    /// </summary>
    internal sealed class LoginForm : Form
    {
        private readonly FiyatlandirmaMotoru _motor;

        private TextBox _txtKullaniciAdi = null!;
        private TextBox _txtSifre = null!;
        private TextBox _txtAdSoyad = null!;
        private ComboBox _cmbUyelikTipi = null!;
        private CheckBox _chkSifreGoster = null!;
        private Label _lblHata = null!;
        private Label _lblKayitBaslik = null!;
        private Panel _pnlKayitAlanlari = null!;
        private AltinButon _btnAnaIslem = null!;
        private AltinButon _btnModDegistir = null!;
        private bool _kayitModu;

        public Kullanici? GirisYapanKullanici { get; private set; }

        public LoginForm(FiyatlandirmaMotoru motor)
        {
            _motor = motor;
            BilesenleriOlustur();
        }

        private void BilesenleriOlustur()
        {
            AltinTema.FormuTemala(this);
            Text = "AURELIA | Üye Giriş Ekranı";
            Size = new Size(560, 620);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var header = new Panel { Dock = DockStyle.Top, Height = 92 };
            header.Paint += (_, e) => AltinTema.AltinBaslikCiz(
                e.Graphics,
                header.ClientRectangle,
                "AURELIA",
                "Katalog, Dinamik Fiyatlandırma & Kampanya Motoru");
            Controls.Add(header);

            var kart = new AltinPanel
            {
                Location = new Point(42, 114),
                Size = new Size(460, 442),
                CerceveRengi = AltinTema.Altin
            };
            Controls.Add(kart);

            _lblKayitBaslik = new Label
            {
                Text = "ÜYE GİRİŞİ",
                Font = AltinTema.BaslikFont(14f),
                ForeColor = AltinTema.AltinParlak,
                Location = new Point(24, 18),
                AutoSize = true
            };
            kart.Controls.Add(_lblKayitBaslik);

            var lblAlt = new Label
            {
                Text = "Kişiselleştirilmiş dinamik fiyat ve kupon motoruna erişin",
                ForeColor = AltinTema.YaziSoluk,
                Location = new Point(24, 48),
                AutoSize = true
            };
            kart.Controls.Add(lblAlt);

            int y = 84;
            kart.Controls.Add(Etiket("Kullanıcı Adı", 24, y));
            _txtKullaniciAdi = new TextBox { Location = new Point(24, y + 22), Width = 410 };
            AltinTema.TextBoxTemala(_txtKullaniciAdi);
            kart.Controls.Add(_txtKullaniciAdi);

            y += 62;
            kart.Controls.Add(Etiket("Şifre", 24, y));
            _txtSifre = new TextBox
            {
                Location = new Point(24, y + 22),
                Width = 410,
                UseSystemPasswordChar = true
            };
            AltinTema.TextBoxTemala(_txtSifre);
            kart.Controls.Add(_txtSifre);

            _chkSifreGoster = new CheckBox
            {
                Text = "Şifreyi Göster",
                ForeColor = AltinTema.YaziSoluk,
                Location = new Point(24, y + 52),
                AutoSize = true
            };
            _chkSifreGoster.CheckedChanged += (_, _) =>
                _txtSifre.UseSystemPasswordChar = !_chkSifreGoster.Checked;
            kart.Controls.Add(_chkSifreGoster);

            // Kayıt modunda açılan ek alanlar
            _pnlKayitAlanlari = new Panel
            {
                Location = new Point(24, y + 80),
                Size = new Size(412, 110),
                Visible = false
            };
            _pnlKayitAlanlari.Controls.Add(Etiket("Ad Soyad", 0, 0));
            _txtAdSoyad = new TextBox { Location = new Point(0, 20), Width = 240 };
            AltinTema.TextBoxTemala(_txtAdSoyad);
            _pnlKayitAlanlari.Controls.Add(_txtAdSoyad);

            _pnlKayitAlanlari.Controls.Add(Etiket("Üyelik Tipi", 252, 0));
            _cmbUyelikTipi = new ComboBox { Location = new Point(252, 20), Width = 158 };
            AltinTema.ComboBoxTemala(_cmbUyelikTipi);
            _cmbUyelikTipi.Items.AddRange(new object[] { "Standart", "VIP" });
            _cmbUyelikTipi.SelectedIndex = 0;
            _pnlKayitAlanlari.Controls.Add(_cmbUyelikTipi);
            kart.Controls.Add(_pnlKayitAlanlari);

            _lblHata = new Label
            {
                Text = string.Empty,
                ForeColor = AltinTema.HataKirmizi,
                Location = new Point(24, 294),
                Size = new Size(410, 36),
                Font = AltinTema.EtiketFont(9f, true)
            };
            kart.Controls.Add(_lblHata);

            _btnAnaIslem = new AltinButon
            {
                Text = "Giriş Yap →",
                Location = new Point(24, 336),
                Size = new Size(240, 42),
                VurguluMod = true
            };
            _btnAnaIslem.Click += BtnAnaIslem_Click;
            kart.Controls.Add(_btnAnaIslem);

            _btnModDegistir = new AltinButon
            {
                Text = "Yeni Üye Kaydı",
                Location = new Point(274, 336),
                Size = new Size(160, 42)
            };
            _btnModDegistir.Click += (_, _) => ModDegistir();
            kart.Controls.Add(_btnModDegistir);

            // Demo kullanıcı kısayol çubuğu (sınıf sunumu için kolaylık)
            var lblDemo = new Label
            {
                Text = "Hazır Demo Hesaplar (Tıkla & Doldur):",
                ForeColor = AltinTema.YaziSoluk,
                Font = AltinTema.EtiketFont(8.5f),
                Location = new Point(24, 388),
                AutoSize = true
            };
            kart.Controls.Add(lblDemo);

            var btnVipDemo = DemoKutu("nisa / 1234 (VIP)", 24, 408, () => DemoDoldur("nisa", "1234"));
            var btnStdDemo = DemoKutu("ahmet / 1234", 174, 408, () => DemoDoldur("ahmet", "1234"));
            var btnAdmDemo = DemoKutu("admin / admin123", 304, 408, () => DemoDoldur("admin", "admin123"));
            kart.Controls.AddRange(new Control[] { btnVipDemo, btnStdDemo, btnAdmDemo });

            AcceptButton = _btnAnaIslem;
        }

        private static Label Etiket(string metin, int x, int y) => new()
        {
            Text = metin,
            ForeColor = AltinTema.AltinParlak,
            Font = AltinTema.EtiketFont(9f, true),
            Location = new Point(x, y),
            AutoSize = true
        };

        private static Button DemoKutu(string yazi, int x, int y, Action tiklama)
        {
            var b = new Button
            {
                Text = yazi,
                Location = new Point(x, y),
                Size = new Size(yazi.Length > 14 ? 142 : 122, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = AltinTema.PanelAcik,
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(8f),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = AltinTema.AltinKoyu;
            b.Click += (_, _) => tiklama();
            return b;
        }

        private void DemoDoldur(string kadi, string sifre)
        {
            if (_kayitModu) ModDegistir();
            _txtKullaniciAdi.Text = kadi;
            _txtSifre.Text = sifre;
            _lblHata.Text = string.Empty;
        }

        private void ModDegistir()
        {
            _kayitModu = !_kayitModu;
            _pnlKayitAlanlari.Visible = _kayitModu;
            _lblKayitBaslik.Text = _kayitModu ? "YENİ ÜYE KAYDI" : "ÜYE GİRİŞİ";
            _btnAnaIslem.Text = _kayitModu ? "Kaydı Tamamla ve Gir →" : "Giriş Yap →";
            _btnModDegistir.Text = _kayitModu ? "Giriş Ekranına Dön" : "Yeni Üye Kaydı";
            _lblHata.Text = string.Empty;
        }

        private void BtnAnaIslem_Click(object? sender, EventArgs e)
        {
            _lblHata.Text = string.Empty;
            try
            {
                if (_kayitModu)
                {
                    UyelikTipi tip = _cmbUyelikTipi.SelectedIndex == 1 ? UyelikTipi.VIP : UyelikTipi.Standart;
                    GirisYapanKullanici = _motor.KayitOl(_txtKullaniciAdi.Text, _txtSifre.Text, _txtAdSoyad.Text, tip);
                }
                else
                {
                    GirisYapanKullanici = _motor.GirisYap(_txtKullaniciAdi.Text, _txtSifre.Text);
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (KimlikDogrulamaException ex)
            {
                _lblHata.Text = $"⚠ {ex.Message}";
            }
            catch (ArgumentException ex)
            {
                _lblHata.Text = $"⚠ {ex.Message}";
            }
            catch (Exception ex)
            {
                _lblHata.Text = $"Beklenmeyen sistem hatası: {ex.Message}";
            }
        }
    }
}
