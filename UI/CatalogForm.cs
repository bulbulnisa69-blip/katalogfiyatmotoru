using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using KatalogFiyatMotoru.Exceptions;
using KatalogFiyatMotoru.Models;
using KatalogFiyatMotoru.Services;

namespace KatalogFiyatMotoru.UI
{
    /// <summary>
    /// Ekran 2: Kategori Seçimi, Dinamik Fiyatlandırma, Kupon Uygulama, Ürün Yönetimi ve Sepet Ekranı.
    /// Örnek tasarım fotoğrafındaki koyu antrasit + altın sol menülü görünüm referans alınarak tasarlanmıştır.
    /// </summary>
    internal sealed class CatalogForm : Form
    {
        private readonly FiyatlandirmaMotoru _motor;
        private readonly Kullanici _aktifKullanici;
        private readonly Sepet _sepet;

        private List<Kategori> _kategoriler = new();
        private List<TemelUrun> _urunler = new();
        private List<IndirimKurali> _kuponlar = new();

        private Label _lblUyeRozet = null!;
        private Panel _icerikHost = null!;

        // Sol menü butonları
        private AltinButon _navKatalog = null!;
        private AltinButon _navUrunYonetim = null!;
        private AltinButon _navKuponlar = null!;
        private AltinButon _navSiparisler = null!;
        private AltinButon _navCikis = null!;

        // Görünüm panelleri
        private Panel _pnlKatalog = null!;
        private Panel _pnlUrunYonetim = null!;
        private Panel _pnlKuponlar = null!;
        private Panel _pnlSiparisler = null!;

        // Katalog & Sepet kontrolleri
        private ComboBox _cmbAnaKategori = null!;
        private ComboBox _cmbAltKategori = null!;
        private TextBox _txtArama = null!;
        private ComboBox _cmbSezon = null!;
        private ComboBox _cmbKupon = null!;
        private NumericUpDown _nudAdet = null!;
        private DataGridView _gridKatalog = null!;
        private DataGridView _gridSepet = null!;
        private Label _lblKuponDurum = null!;
        private Label _lblSepetListe = null!;
        private Label _lblSepetIndirim = null!;
        private Label _lblSepetKupon = null!;
        private Label _lblSepetToplam = null!;

        // Ürün Yönetimi (CRUD) kontrolleri
        private TextBox _txtYonetimKod = null!;
        private TextBox _txtYonetimAd = null!;
        private ComboBox _cmbYonetimKat = null!;
        private ComboBox _cmbYonetimTur = null!;
        private TextBox _txtYonetimFiyat = null!;
        private NumericUpDown _nudYonetimStok = null!;
        private TextBox _txtYonetimDetay1 = null!;
        private TextBox _txtYonetimDetay2 = null!;
        private Label _lblDetay1 = null!;
        private Label _lblDetay2 = null!;
        private DataGridView _gridYonetim = null!;
        private int? _seciliYonetimUrunId;

        // Kuponlar & Siparişler gridleri
        private DataGridView _gridKuponListe = null!;
        private DataGridView _gridSiparisGecmisi = null!;

        public bool OturumKapatildi { get; private set; }

        public CatalogForm(FiyatlandirmaMotoru motor, Kullanici aktifKullanici)
        {
            _motor = motor;
            _aktifKullanici = aktifKullanici;
            _sepet = new Sepet(aktifKullanici, SezonTipi.Standart);

            BilesenleriOlustur();
            VerileriYenile();
            AktifSekmeyiSec(_navKatalog, _pnlKatalog);
        }

        private void BilesenleriOlustur()
        {
            AltinTema.FormuTemala(this);
            Text = "AURELIA | Akıllı Katalog, Fiyatlandırma & Kampanya Motoru";
            Size = new Size(1260, 780);
            MinimumSize = new Size(1120, 680);
            StartPosition = FormStartPosition.CenterScreen;

            // 1. Üst Altın Başlık
            var header = new Panel { Dock = DockStyle.Top, Height = 86 };
            header.Paint += (_, e) => AltinTema.AltinBaslikCiz(
                e.Graphics,
                header.ClientRectangle,
                "AURELIA",
                "Dinamik Fiyatlandırma, Kategori Hiyerarşisi & Kampanya Motoru");

            _lblUyeRozet = new Label
            {
                Text = $"👤 {_aktifKullanici.AdSoyad} | {_aktifKullanici.UyelikTipi} (% {_aktifKullanici.UyeEkIndirimOraniGetir() * 100:0} Ek İndirim)",
                ForeColor = AltinTema.AltinParlak,
                BackColor = Color.Transparent,
                Font = AltinTema.EtiketFont(9f, true),
                AutoSize = false,
                Size = new Size(340, 26),
                Location = new Point(header.Width - 356, 52),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight
            };
            header.Controls.Add(_lblUyeRozet);
            Controls.Add(header);

            // 2. Sol Menü Paneli (Örnek fotoğraftaki sol navigasyon)
            var solMenu = new AltinPanel
            {
                Dock = DockStyle.Left,
                Width = 215,
                BackColor = Color.FromArgb(24, 26, 32),
                CerceveRengi = AltinTema.AltinKoyu
            };
            Controls.Add(solMenu);

            var lblMenuBaslik = new Label
            {
                Text = "ANA MENÜ",
                ForeColor = AltinTema.Altin,
                Font = AltinTema.EtiketFont(9f, true),
                Location = new Point(16, 16),
                AutoSize = true
            };
            solMenu.Controls.Add(lblMenuBaslik);

            _navKatalog = MenuButonu("🛒  Katalog & Sepet", 48, (_, _) => AktifSekmeyiSec(_navKatalog, _pnlKatalog));
            _navUrunYonetim = MenuButonu("📦  Ürün Yönetimi", 98, (_, _) => AktifSekmeyiSec(_navUrunYonetim, _pnlUrunYonetim));
            _navKuponlar = MenuButonu("🏷️  Kupon & Kurallar", 148, (_, _) => AktifSekmeyiSec(_navKuponlar, _pnlKuponlar));
            _navSiparisler = MenuButonu("🧾  Sipariş Geçmişi", 198, (_, _) =>
            {
                SiparisGecmisiniDoldur();
                AktifSekmeyiSec(_navSiparisler, _pnlSiparisler);
            });
            _navCikis = MenuButonu("🚪  Oturumu Kapat", 268, (_, _) =>
            {
                OturumKapatildi = true;
                Close();
            });

            solMenu.Controls.AddRange(new Control[]
            {
                _navKatalog, _navUrunYonetim, _navKuponlar, _navSiparisler, _navCikis
            });

            var lblDbBilgi = new Label
            {
                Text = "SQLite Veritabanı Bağlı\n✓ Kapsülleme & Soyutlama\n✓ Kalıtım & Polimorfizm\n✓ Arayüzler & Exception",
                ForeColor = AltinTema.YaziSoluk,
                Font = AltinTema.EtiketFont(8f),
                Location = new Point(14, solMenu.Height - 90),
                Size = new Size(188, 76),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            solMenu.Controls.Add(lblDbBilgi);

            // 3. Sağ İçerik Alanı
            _icerikHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16)
            };
            Controls.Add(_icerikHost);
            _icerikHost.BringToFront();

            KatalogSekmesiniOlustur();
            UrunYonetimSekmesiniOlustur();
            KuponSekmesiniOlustur();
            SiparisGecmisiSekmesiniOlustur();
        }

        private static AltinButon MenuButonu(string metin, int y, EventHandler tiklama)
        {
            var b = new AltinButon
            {
                Text = metin,
                Location = new Point(14, y),
                Size = new Size(186, 42),
                Font = AltinTema.EtiketFont(9.5f, true)
            };
            b.Click += tiklama;
            return b;
        }

        private void AktifSekmeyiSec(AltinButon aktifButon, Panel aktifPanel)
        {
            foreach (AltinButon btn in new[] { _navKatalog, _navUrunYonetim, _navKuponlar, _navSiparisler })
            {
                btn.VurguluMod = btn == aktifButon;
                btn.Invalidate();
            }

            foreach (Panel pnl in new[] { _pnlKatalog, _pnlUrunYonetim, _pnlKuponlar, _pnlSiparisler })
            {
                pnl.Visible = pnl == aktifPanel;
            }
        }

        // =========================================================================
        // SEKME 1: KATALOG, KATEGORİ FİLTRESİ, KUPON & SEPET EKRANI
        // =========================================================================
        private void KatalogSekmesiniOlustur()
        {
            _pnlKatalog = new Panel { Dock = DockStyle.Fill };
            _icerikHost.Controls.Add(_pnlKatalog);

            // Üst 2 sütunlu kontrol kartı (Flottenmeister tasarımından ilham alan düzen)
            var ustKart = new AltinPanel
            {
                Dock = DockStyle.Top,
                Height = 192
            };
            _pnlKatalog.Controls.Add(ustKart);

            // Sütun 1
            ustKart.Controls.Add(FormEtiket("Ana Kategori :", 18, 16));
            _cmbAnaKategori = new ComboBox { Location = new Point(136, 13), Width = 230 };
            AltinTema.ComboBoxTemala(_cmbAnaKategori);
            _cmbAnaKategori.SelectedIndexChanged += (_, _) =>
            {
                AltKategorileriDoldur();
                KatalogGridiniDoldur();
            };
            ustKart.Controls.Add(_cmbAnaKategori);

            ustKart.Controls.Add(FormEtiket("Alt Kategori :", 18, 52));
            _cmbAltKategori = new ComboBox { Location = new Point(136, 49), Width = 230 };
            AltinTema.ComboBoxTemala(_cmbAltKategori);
            _cmbAltKategori.SelectedIndexChanged += (_, _) => KatalogGridiniDoldur();
            ustKart.Controls.Add(_cmbAltKategori);

            ustKart.Controls.Add(FormEtiket("Ürün Ara :", 18, 88));
            _txtArama = new TextBox { Location = new Point(136, 85), Width = 230 };
            AltinTema.TextBoxTemala(_txtArama);
            _txtArama.TextChanged += (_, _) => KatalogGridiniDoldur();
            ustKart.Controls.Add(_txtArama);

            // Sütun 2
            ustKart.Controls.Add(FormEtiket("Aktif Sezon :", 406, 16));
            _cmbSezon = new ComboBox { Location = new Point(526, 13), Width = 225 };
            AltinTema.ComboBoxTemala(_cmbSezon);
            _cmbSezon.Items.AddRange(new object[]
            {
                "Standart Sezon",
                "Kış İndirimi (Giyim %15+)",
                "Yaz İndirimi (Giyim %15+)",
                "Efsane Kasım (Süper Kampanya)"
            });
            _cmbSezon.SelectedIndex = 0;
            _cmbSezon.SelectedIndexChanged += (_, _) =>
            {
                _motor.SezonuAyarla(_sepet, (SezonTipi)_cmbSezon.SelectedIndex);
                KatalogGridiniDoldur();
                SepetOzetiniYenile();
            };
            ustKart.Controls.Add(_cmbSezon);

            ustKart.Controls.Add(FormEtiket("İndirim Kuponu :", 406, 52));
            _cmbKupon = new ComboBox
            {
                Location = new Point(526, 49),
                Width = 225,
                DropDownStyle = ComboBoxStyle.DropDown,
                BackColor = AltinTema.GirdiArkaPlan,
                ForeColor = AltinTema.YaziAna,
                FlatStyle = FlatStyle.Flat,
                Font = AltinTema.EtiketFont(10f)
            };
            ustKart.Controls.Add(_cmbKupon);

            ustKart.Controls.Add(FormEtiket("Sipariş Adedi :", 406, 88));
            _nudAdet = new NumericUpDown
            {
                Location = new Point(526, 85),
                Width = 96,
                Minimum = 1,
                Maximum = 99,
                Value = 1
            };
            AltinTema.NumericTemala(_nudAdet);
            _nudAdet.ValueChanged += (_, _) => KatalogGridiniDoldur();
            ustKart.Controls.Add(_nudAdet);

            _lblKuponDurum = new Label
            {
                Text = "İpucu: Adet veya sezon değiştikçe dinamik fiyatlar anlık güncellenir.",
                ForeColor = AltinTema.YaziSoluk,
                Location = new Point(632, 87),
                Size = new Size(340, 24)
            };
            ustKart.Controls.Add(_lblKuponDurum);

            // Buton satırı (Örnek fotoğraftaki + Ekle | Sil | Güncelle | Temizle sırası)
            int btnY = 134;
            var btnSepeteEkle = new AltinButon { Text = "+ Sepete Ekle", Location = new Point(18, btnY), Size = new Size(155, 40) };
            btnSepeteEkle.Click += BtnSepeteEkle_Click;

            var btnKuponUygula = new AltinButon { Text = "✓ Kupon Uygula", Location = new Point(185, btnY), Size = new Size(160, 40) };
            btnKuponUygula.Click += BtnKuponUygula_Click;

            var btnKuponKaldir = new AltinButon { Text = "✕ Kupon Kaldır", Location = new Point(357, btnY), Size = new Size(150, 40) };
            btnKuponKaldir.Click += (_, _) =>
            {
                _sepet.KuponKaldir();
                _lblKuponDurum.ForeColor = AltinTema.YaziSoluk;
                _lblKuponDurum.Text = "Kupon kaldırıldı.";
                SepetOzetiniYenile();
            };

            var btnTemizle = new AltinButon { Text = "🧹 Temizle", Location = new Point(519, btnY), Size = new Size(135, 40) };
            btnTemizle.Click += (_, _) =>
            {
                _cmbAnaKategori.SelectedIndex = 0;
                _txtArama.Text = string.Empty;
                _nudAdet.Value = 1;
            };

            var btnSiparisOzet = new AltinButon
            {
                Text = "Siparişin Son Hali →",
                Location = new Point(670, btnY),
                Size = new Size(210, 40),
                VurguluMod = true
            };
            btnSiparisOzet.Click += BtnSiparisOzet_Click;

            ustKart.Controls.AddRange(new Control[] { btnSepeteEkle, btnKuponUygula, btnKuponKaldir, btnTemizle, btnSiparisOzet });

            // Alt kısımda Sepet ve Canlı Tutar Kartı
            var altSepetPanel = new AltinPanel
            {
                Dock = DockStyle.Bottom,
                Height = 165
            };
            _pnlKatalog.Controls.Add(altSepetPanel);

            var sepetOzetKart = new AltinPanel
            {
                Dock = DockStyle.Right,
                Width = 310,
                BackColor = Color.FromArgb(24, 25, 31),
                CerceveRengi = AltinTema.Altin
            };
            altSepetPanel.Controls.Add(sepetOzetKart);

            sepetOzetKart.Controls.Add(new Label
            {
                Text = "CANLI SEPET HESAPLAMA",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(9.5f, true),
                Location = new Point(12, 10),
                AutoSize = true
            });
            _lblSepetListe = OzetSatir(sepetOzetKart, "Liste Tutarı:", 36);
            _lblSepetIndirim = OzetSatir(sepetOzetKart, "Dinamik + Sezon:", 60, AltinTema.BasariYesil);
            _lblSepetKupon = OzetSatir(sepetOzetKart, "Kupon İndirimi:", 84, AltinTema.BasariYesil);
            _lblSepetToplam = OzetSatir(sepetOzetKart, "Genel Toplam (KDV Dahil):", 114, AltinTema.AltinParlak, true);

            var sepetSol = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 12, 0) };
            altSepetPanel.Controls.Add(sepetSol);
            sepetSol.BringToFront();

            var sepetBaslikRow = new Panel { Dock = DockStyle.Top, Height = 28 };
            sepetSol.Controls.Add(sepetBaslikRow);
            sepetBaslikRow.Controls.Add(new Label
            {
                Text = "Sepetteki Ürünler",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(9.5f, true),
                Location = new Point(0, 4),
                AutoSize = true
            });
            var btnSepettenSil = new Button
            {
                Text = "Seçili Kalemi Çıkar",
                Location = new Point(140, 1),
                Size = new Size(140, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = AltinTema.PanelAcik,
                ForeColor = AltinTema.HataKirmizi,
                Font = AltinTema.EtiketFont(8.5f),
                Cursor = Cursors.Hand
            };
            btnSepettenSil.FlatAppearance.BorderColor = AltinTema.AltinKoyu;
            btnSepettenSil.Click += (_, _) =>
            {
                if (_gridSepet.SelectedRows.Count == 0) return;
                int id = Convert.ToInt32(_gridSepet.SelectedRows[0].Cells["UrunId"].Value);
                _sepet.KalemSil(id);
                SepetOzetiniYenile();
            };
            sepetBaslikRow.Controls.Add(btnSepettenSil);

            _gridSepet = new DataGridView { Dock = DockStyle.Fill };
            AltinTema.GridTemala(_gridSepet);
            sepetSol.Controls.Add(_gridSepet);
            _gridSepet.BringToFront();

            // Ortada Katalog Ürün Listesi DataGridView
            var ortaPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 10) };
            _pnlKatalog.Controls.Add(ortaPanel);
            ortaPanel.BringToFront();

            ortaPanel.Controls.Add(new Label
            {
                Text = "☰  Ürün Kataloğu ve Dinamik Fiyat Listesi",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(10.5f, true),
                Dock = DockStyle.Top,
                Height = 28
            });

            _gridKatalog = new DataGridView { Dock = DockStyle.Fill };
            AltinTema.GridTemala(_gridKatalog);
            ortaPanel.Controls.Add(_gridKatalog);
            _gridKatalog.BringToFront();
        }

        // =========================================================================
        // SEKME 2: ÜRÜN YÖNETİMİ (SQLite CRUD - Flottenmeister form düzeni)
        // =========================================================================
        private void UrunYonetimSekmesiniOlustur()
        {
            _pnlUrunYonetim = new Panel { Dock = DockStyle.Fill, Visible = false };
            _icerikHost.Controls.Add(_pnlUrunYonetim);

            var formKart = new AltinPanel { Dock = DockStyle.Top, Height = 215 };
            _pnlUrunYonetim.Controls.Add(formKart);

            formKart.Controls.Add(FormEtiket("Ürün Kodu :", 18, 16));
            _txtYonetimKod = new TextBox { Location = new Point(136, 13), Width = 210 };
            AltinTema.TextBoxTemala(_txtYonetimKod);
            formKart.Controls.Add(_txtYonetimKod);

            formKart.Controls.Add(FormEtiket("Ürün Adı :", 18, 52));
            _txtYonetimAd = new TextBox { Location = new Point(136, 49), Width = 210 };
            AltinTema.TextBoxTemala(_txtYonetimAd);
            formKart.Controls.Add(_txtYonetimAd);

            formKart.Controls.Add(FormEtiket("Kategori :", 18, 88));
            _cmbYonetimKat = new ComboBox { Location = new Point(136, 85), Width = 210 };
            AltinTema.ComboBoxTemala(_cmbYonetimKat);
            formKart.Controls.Add(_cmbYonetimKat);

            formKart.Controls.Add(FormEtiket("Ürün Türü :", 18, 124));
            _cmbYonetimTur = new ComboBox { Location = new Point(136, 121), Width = 210 };
            AltinTema.ComboBoxTemala(_cmbYonetimTur);
            _cmbYonetimTur.Items.AddRange(new object[] { "Giyim", "Elektronik", "Aksesuar", "Ev & Yaşam" });
            _cmbYonetimTur.SelectedIndex = 0;
            _cmbYonetimTur.SelectedIndexChanged += (_, _) => DetayEtiketleriniGuncelle();
            formKart.Controls.Add(_cmbYonetimTur);

            // Sağ sütun
            formKart.Controls.Add(FormEtiket("Taban Fiyat (TL) :", 380, 16));
            _txtYonetimFiyat = new TextBox { Location = new Point(515, 13), Width = 210 };
            AltinTema.TextBoxTemala(_txtYonetimFiyat);
            formKart.Controls.Add(_txtYonetimFiyat);

            formKart.Controls.Add(FormEtiket("Stok Adedi :", 380, 52));
            _nudYonetimStok = new NumericUpDown { Location = new Point(515, 49), Width = 210, Minimum = 0, Maximum = 9999, Value = 10 };
            AltinTema.NumericTemala(_nudYonetimStok);
            formKart.Controls.Add(_nudYonetimStok);

            _lblDetay1 = FormEtiket("Beden :", 380, 88);
            formKart.Controls.Add(_lblDetay1);
            _txtYonetimDetay1 = new TextBox { Location = new Point(515, 85), Width = 210, Text = "M" };
            AltinTema.TextBoxTemala(_txtYonetimDetay1);
            formKart.Controls.Add(_txtYonetimDetay1);

            _lblDetay2 = FormEtiket("Kumaş Türü :", 380, 124);
            formKart.Controls.Add(_lblDetay2);
            _txtYonetimDetay2 = new TextBox { Location = new Point(515, 121), Width = 210, Text = "Pamuk" };
            AltinTema.TextBoxTemala(_txtYonetimDetay2);
            formKart.Controls.Add(_txtYonetimDetay2);

            int yBtn = 162;
            var btnEkle = new AltinButon { Text = "+ Ekle", Location = new Point(18, yBtn), Size = new Size(140, 38) };
            btnEkle.Click += BtnYonetimEkle_Click;

            var btnSil = new AltinButon { Text = "🗑 Sil", Location = new Point(172, yBtn), Size = new Size(140, 38) };
            btnSil.Click += BtnYonetimSil_Click;

            var btnGuncelle = new AltinButon { Text = "✎ Güncelle", Location = new Point(326, yBtn), Size = new Size(150, 38) };
            btnGuncelle.Click += BtnYonetimGuncelle_Click;

            var btnTemizle = new AltinButon { Text = "🧹 Temizle", Location = new Point(490, yBtn), Size = new Size(140, 38) };
            btnTemizle.Click += (_, _) => YonetimFormunuTemizle();

            formKart.Controls.AddRange(new Control[] { btnEkle, btnSil, btnGuncelle, btnTemizle });

            var gridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0) };
            _pnlUrunYonetim.Controls.Add(gridPanel);
            gridPanel.BringToFront();

            gridPanel.Controls.Add(new Label
            {
                Text = "☰  Veritabanındaki Ürünler (Düzenlemek için satıra tıklayın)",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(10.5f, true),
                Dock = DockStyle.Top,
                Height = 28
            });

            _gridYonetim = new DataGridView { Dock = DockStyle.Fill };
            AltinTema.GridTemala(_gridYonetim);
            _gridYonetim.SelectionChanged += GridYonetim_SelectionChanged;
            gridPanel.Controls.Add(_gridYonetim);
            _gridYonetim.BringToFront();
        }

        // =========================================================================
        // SEKME 3: KUPONLAR & NTP KURALLARI
        // =========================================================================
        private void KuponSekmesiniOlustur()
        {
            _pnlKuponlar = new Panel { Dock = DockStyle.Fill, Visible = false };
            _icerikHost.Controls.Add(_pnlKuponlar);

            var ustKuralBilgi = new AltinPanel { Dock = DockStyle.Top, Height = 132 };
            _pnlKuponlar.Controls.Add(ustKuralBilgi);
            ustKuralBilgi.Controls.Add(new Label
            {
                Text = "POLİMORFİK FİYATLANDIRMA & KAMPANYA MOTORU KURALLARI",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(10.5f, true),
                Location = new Point(16, 12),
                AutoSize = true
            });
            ustKuralBilgi.Controls.Add(new Label
            {
                Text = "• GiyimUrunu: Kış/Yaz sezonlarında %15, Efsane Kasım'da %20, 3+ adette ek %10 kombin indirimi.\n" +
                       "• ElektronikUrun: Efsane Kasım'da %12, diğer sezonlarda %8, 2+ adette %5 kurumsal toplu indirim.\n" +
                       "• AksesuarUrunu: Sezonda %10, 2+ adette %15 çoklu alım indirimi.   • EvYasamUrunu: Kış/Kasım'da %12, 4+ adette %10.\n" +
                       "• Üyelik Bonusu: VIP üyeler tüm dinamik fiyatlar üzerinden ek %8, Yöneticiler %10 indirim alır.",
                ForeColor = AltinTema.YaziAna,
                Location = new Point(16, 40),
                Size = new Size(920, 82)
            });

            var gridKuponPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0) };
            _pnlKuponlar.Controls.Add(gridKuponPanel);
            gridKuponPanel.BringToFront();

            gridKuponPanel.Controls.Add(new Label
            {
                Text = "☰  Veritabanındaki Aktif İndirim Kuponları (IKampanyaKurali)",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(10.5f, true),
                Dock = DockStyle.Top,
                Height = 28
            });

            _gridKuponListe = new DataGridView { Dock = DockStyle.Fill };
            AltinTema.GridTemala(_gridKuponListe);
            gridKuponPanel.Controls.Add(_gridKuponListe);
            _gridKuponListe.BringToFront();
        }

        // =========================================================================
        // SEKME 4: VERİTABANI SİPARİŞ GEÇMİŞİ
        // =========================================================================
        private void SiparisGecmisiSekmesiniOlustur()
        {
            _pnlSiparisler = new Panel { Dock = DockStyle.Fill, Visible = false };
            _icerikHost.Controls.Add(_pnlSiparisler);

            _pnlSiparisler.Controls.Add(new Label
            {
                Text = "☰  Tamamlanmış ve Veritabanına Kaydedilmiş Siparişler",
                ForeColor = AltinTema.AltinParlak,
                Font = AltinTema.EtiketFont(11f, true),
                Dock = DockStyle.Top,
                Height = 32
            });

            _gridSiparisGecmisi = new DataGridView { Dock = DockStyle.Fill };
            AltinTema.GridTemala(_gridSiparisGecmisi);
            _pnlSiparisler.Controls.Add(_gridSiparisGecmisi);
            _gridSiparisGecmisi.BringToFront();
        }

        // =========================================================================
        // VERİ YÜKLEME & HESAPLAMA MANTIĞI
        // =========================================================================
        private void VerileriYenile()
        {
            _kategoriler = _motor.KategorileriGetir();
            _urunler = _motor.UrunleriGetir();
            _kuponlar = _motor.KuponlariGetir();

            // Ana Kategoriler
            _cmbAnaKategori.Items.Clear();
            _cmbAnaKategori.Items.Add(new Kategori("Tümü", 0m) { Id = 0 });
            foreach (Kategori k in _kategoriler.Where(k => !k.AltKategoriMi))
            {
                _cmbAnaKategori.Items.Add(k);
            }
            _cmbAnaKategori.SelectedIndex = 0;

            // Kupon önerileri
            _cmbKupon.Items.Clear();
            foreach (IndirimKurali kupon in _kuponlar.Where(k => k.AktifMi))
            {
                _cmbKupon.Items.Add(kupon.KuralKodu);
            }
            if (_cmbKupon.Items.Count > 0) _cmbKupon.SelectedIndex = 0;

            // Ürün Yönetimi kategorileri
            _cmbYonetimKat.Items.Clear();
            foreach (Kategori k in _kategoriler)
            {
                _cmbYonetimKat.Items.Add(k);
            }
            if (_cmbYonetimKat.Items.Count > 0) _cmbYonetimKat.SelectedIndex = 0;

            KatalogGridiniDoldur();
            YonetimGridiniDoldur();
            KuponGridiniDoldur();
            SepetOzetiniYenile();
        }

        private void AltKategorileriDoldur()
        {
            _cmbAltKategori.Items.Clear();
            _cmbAltKategori.Items.Add(new Kategori("Tümü", 0m) { Id = 0 });

            if (_cmbAnaKategori.SelectedItem is Kategori ana && ana.Id > 0)
            {
                foreach (Kategori alt in _kategoriler.Where(k => k.UstKategoriId == ana.Id))
                {
                    _cmbAltKategori.Items.Add(alt);
                }
            }
            _cmbAltKategori.SelectedIndex = 0;
        }

        private void KatalogGridiniDoldur()
        {
            if (_gridKatalog.Columns.Count == 0)
            {
                _gridKatalog.Columns.Add("Id", "ID");
                _gridKatalog.Columns["Id"]!.Visible = false;
                _gridKatalog.Columns.Add("Kod", "Kod");
                _gridKatalog.Columns.Add("Ad", "Ürün Adı");
                _gridKatalog.Columns.Add("Kategori", "Kategori");
                _gridKatalog.Columns.Add("Detay", "Özellikler");
                _gridKatalog.Columns.Add("Stok", "Stok");
                _gridKatalog.Columns.Add("ListeFiyat", "Liste Fiyatı");
                _gridKatalog.Columns.Add("DinamikFiyat", "Dinamik Fiyat");
                _gridKatalog.Columns.Add("Kural", "Aktif Kural");
                _gridKatalog.Columns["Kod"]!.FillWeight = 62;
                _gridKatalog.Columns["Stok"]!.FillWeight = 42;
            }

            int anaId = (_cmbAnaKategori.SelectedItem as Kategori)?.Id ?? 0;
            int altId = (_cmbAltKategori.SelectedItem as Kategori)?.Id ?? 0;
            string ara = _txtArama.Text.Trim();
            int adet = (int)_nudAdet.Value;

            IEnumerable<TemelUrun> filtreli = _urunler;
            if (altId > 0)
            {
                filtreli = filtreli.Where(u => u.KategoriId == altId);
            }
            else if (anaId > 0)
            {
                filtreli = filtreli.Where(u => u.KategoriId == anaId || u.Kategori?.UstKategoriId == anaId);
            }

            if (!string.IsNullOrEmpty(ara))
            {
                filtreli = filtreli.Where(u =>
                    u.Ad.Contains(ara, StringComparison.OrdinalIgnoreCase) ||
                    u.UrunKodu.Contains(ara, StringComparison.OrdinalIgnoreCase));
            }

            _gridKatalog.Rows.Clear();
            foreach (TemelUrun u in filtreli)
            {
                decimal dinamik = u.NihaiBirimFiyatHesapla(adet, _aktifKullanici, _sepet.AktifSezon);
                string aciklama = u.FiyatAciklamasiGetir(adet, _aktifKullanici, _sepet.AktifSezon);
                _gridKatalog.Rows.Add(
                    u.Id,
                    u.UrunKodu,
                    u.Ad,
                    u.Kategori?.TamYolGetir() ?? "-",
                    u.TeknikDetayGetir(),
                    u.Stok,
                    $"{u.TabanFiyat:N2} TL",
                    $"{dinamik:N2} TL",
                    aciklama);
            }
        }

        private void SepetOzetiniYenile()
        {
            if (_gridSepet.Columns.Count == 0)
            {
                _gridSepet.Columns.Add("UrunId", "ID");
                _gridSepet.Columns["UrunId"]!.Visible = false;
                _gridSepet.Columns.Add("Ad", "Ürün");
                _gridSepet.Columns.Add("Adet", "Adet");
                _gridSepet.Columns.Add("Birim", "Dinamik Birim");
                _gridSepet.Columns.Add("Toplam", "Satır Toplam");
                _gridSepet.Columns["Adet"]!.FillWeight = 40;
            }

            _gridSepet.Rows.Clear();
            foreach (SepetKalemi k in _sepet.Kalemler)
            {
                _gridSepet.Rows.Add(
                    k.Urun.Id,
                    k.Urun.Ad,
                    k.Adet,
                    $"{k.DinamikBirimFiyat:N2} TL",
                    $"{k.SatirDinamikToplam:N2} TL");
            }

            _lblSepetListe.Text = $"{_sepet.ListeAraToplam:N2} TL";
            decimal dinamikVeSezon = _sepet.DinamikFiyatIndirimi + _sepet.SezonPromosyonIndirimi;
            _lblSepetIndirim.Text = $"-{dinamikVeSezon:N2} TL";
            _lblSepetKupon.Text = _sepet.UygulananKupon != null
                ? $"-{_sepet.KuponIndirimi:N2} TL ({_sepet.UygulananKupon.KuralKodu})"
                : "0,00 TL";
            _lblSepetToplam.Text = $"{_sepet.GenelToplam:N2} TL";
        }

        private void BtnSepeteEkle_Click(object? sender, EventArgs e)
        {
            if (_gridKatalog.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen katalogdan sepete eklenecek ürünü seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int urunId = Convert.ToInt32(_gridKatalog.SelectedRows[0].Cells["Id"].Value);
                TemelUrun? urun = _urunler.FirstOrDefault(u => u.Id == urunId);
                if (urun == null) return;

                _sepet.UrunEkle(urun, (int)_nudAdet.Value);
                SepetOzetiniYenile();
                _lblKuponDurum.ForeColor = AltinTema.BasariYesil;
                _lblKuponDurum.Text = $"✓ '{urun.Ad}' ({_nudAdet.Value} adet) sepete eklendi.";
            }
            catch (YetersizStokException ex)
            {
                MessageBox.Show(ex.Message, "Yetersiz Stok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sepete eklenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnKuponUygula_Click(object? sender, EventArgs e)
        {
            try
            {
                string mesaj = _motor.KuponKoduUygula(_sepet, _cmbKupon.Text);
                _lblKuponDurum.ForeColor = AltinTema.BasariYesil;
                _lblKuponDurum.Text = $"✓ {mesaj}";
                SepetOzetiniYenile();
            }
            catch (GecersizKuponException ex)
            {
                _lblKuponDurum.ForeColor = AltinTema.HataKirmizi;
                _lblKuponDurum.Text = $"✕ {ex.Message}";
                MessageBox.Show(ex.Message, "Kupon Uygulanamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kupon kontrolünde hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSiparisOzet_Click(object? sender, EventArgs e)
        {
            if (_sepet.Kalemler.Count == 0)
            {
                MessageBox.Show("Sipariş özetini görmek için önce sepete en az bir ürün ekleyin.", "Sepet Boş",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var ozetForm = new OrderSummaryForm(_motor, _sepet);
            if (ozetForm.ShowDialog(this) == DialogResult.OK)
            {
                VerileriYenile();
                _lblKuponDurum.ForeColor = AltinTema.BasariYesil;
                _lblKuponDurum.Text = $"✓ Sipariş tamamlandı ({ozetForm.OlusturulanSiparis?.SiparisNo}).";
            }
            else
            {
                SepetOzetiniYenile();
            }
        }

        // =========================================================================
        // ÜRÜN YÖNETİMİ CRUD İŞLEMLERİ
        // =========================================================================
        private void DetayEtiketleriniGuncelle()
        {
            switch (_cmbYonetimTur.SelectedIndex)
            {
                case 0: // Giyim
                    _lblDetay1.Text = "Beden :";
                    _lblDetay2.Text = "Kumaş Türü :";
                    _txtYonetimDetay2.Enabled = true;
                    break;
                case 1: // Elektronik
                    _lblDetay1.Text = "Marka :";
                    _lblDetay2.Text = "Garanti (Ay) :";
                    _txtYonetimDetay2.Enabled = true;
                    break;
                case 2: // Aksesuar
                    _lblDetay1.Text = "Materyal :";
                    _lblDetay2.Text = "Renk :";
                    _txtYonetimDetay2.Enabled = true;
                    break;
                default: // Ev & Yaşam
                    _lblDetay1.Text = "Malzeme :";
                    _lblDetay2.Text = "Ek Not :";
                    _txtYonetimDetay2.Enabled = false;
                    break;
            }
        }

        private void YonetimGridiniDoldur()
        {
            if (_gridYonetim.Columns.Count == 0)
            {
                _gridYonetim.Columns.Add("Id", "ID");
                _gridYonetim.Columns["Id"]!.Visible = false;
                _gridYonetim.Columns.Add("Kod", "Kod");
                _gridYonetim.Columns.Add("Ad", "Ürün Adı");
                _gridYonetim.Columns.Add("Tur", "Sınıf Türü");
                _gridYonetim.Columns.Add("Kategori", "Kategori");
                _gridYonetim.Columns.Add("Fiyat", "Taban Fiyat");
                _gridYonetim.Columns.Add("Stok", "Stok");
                _gridYonetim.Columns.Add("Detay", "Detay");
            }

            _gridYonetim.Rows.Clear();
            foreach (TemelUrun u in _urunler)
            {
                _gridYonetim.Rows.Add(
                    u.Id, u.UrunKodu, u.Ad, u.Tur.ToString(),
                    u.Kategori?.TamYolGetir() ?? "-",
                    $"{u.TabanFiyat:N2} TL", u.Stok, u.TeknikDetayGetir());
            }
        }

        private void GridYonetim_SelectionChanged(object? sender, EventArgs e)
        {
            if (_gridYonetim.SelectedRows.Count == 0) return;
            int id = Convert.ToInt32(_gridYonetim.SelectedRows[0].Cells["Id"].Value);
            TemelUrun? u = _urunler.FirstOrDefault(x => x.Id == id);
            if (u == null) return;

            _seciliYonetimUrunId = u.Id;
            _txtYonetimKod.Text = u.UrunKodu;
            _txtYonetimAd.Text = u.Ad;
            _txtYonetimFiyat.Text = u.TabanFiyat.ToString("0.##");
            _nudYonetimStok.Value = Math.Min(_nudYonetimStok.Maximum, Math.Max(0, u.Stok));
            _cmbYonetimTur.SelectedIndex = (int)u.Tur;

            for (int i = 0; i < _cmbYonetimKat.Items.Count; i++)
            {
                if (_cmbYonetimKat.Items[i] is Kategori k && k.Id == u.KategoriId)
                {
                    _cmbYonetimKat.SelectedIndex = i;
                    break;
                }
            }

            switch (u)
            {
                case GiyimUrunu g:
                    _txtYonetimDetay1.Text = g.Beden;
                    _txtYonetimDetay2.Text = g.KumasTuru;
                    break;
                case ElektronikUrun el:
                    _txtYonetimDetay1.Text = el.Marka;
                    _txtYonetimDetay2.Text = el.GarantiAy.ToString();
                    break;
                case AksesuarUrunu ak:
                    _txtYonetimDetay1.Text = ak.Materyal;
                    _txtYonetimDetay2.Text = ak.Renk;
                    break;
                case EvYasamUrunu ev:
                    _txtYonetimDetay1.Text = ev.Malzeme;
                    _txtYonetimDetay2.Text = "-";
                    break;
            }
        }

        private TemelUrun FormdanPolimorfikUrunUret()
        {
            if (!decimal.TryParse(_txtYonetimFiyat.Text.Replace(',', '.'),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal fiyat))
            {
                throw new GecersizFiyatException(0, "Lütfen geçerli bir sayısal fiyat değeri girin.");
            }

            Kategori kat = _cmbYonetimKat.SelectedItem as Kategori
                ?? throw new ArgumentException("Geçerli bir kategori seçilmelidir.");

            int stok = (int)_nudYonetimStok.Value;
            string kod = _txtYonetimKod.Text;
            string ad = _txtYonetimAd.Text;
            string d1 = _txtYonetimDetay1.Text;
            string d2 = _txtYonetimDetay2.Text;

            return _cmbYonetimTur.SelectedIndex switch
            {
                0 => new GiyimUrunu(kod, ad, fiyat, stok, kat.Id, d1, d2, true, kat),
                1 => new ElektronikUrun(kod, ad, fiyat, stok, kat.Id, d1, int.TryParse(d2, out int ay) ? ay : 24, kat),
                2 => new AksesuarUrunu(kod, ad, fiyat, stok, kat.Id, d1, d2, kat),
                _ => new EvYasamUrunu(kod, ad, fiyat, stok, kat.Id, d1, kat)
            };
        }

        private void BtnYonetimEkle_Click(object? sender, EventArgs e)
        {
            try
            {
                TemelUrun yeni = FormdanPolimorfikUrunUret();
                _motor.UrunEkle(yeni);
                VerileriYenile();
                YonetimFormunuTemizle();
                MessageBox.Show($"'{yeni.Ad}' veritabanına eklendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (KatalogUygulamaException ex)
            {
                MessageBox.Show(ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ürün eklenemedi: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnYonetimGuncelle_Click(object? sender, EventArgs e)
        {
            if (!_seciliYonetimUrunId.HasValue)
            {
                MessageBox.Show("Güncellemek için tablodan bir ürün seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                TemelUrun guncel = FormdanPolimorfikUrunUret();
                guncel.Id = _seciliYonetimUrunId.Value;
                _motor.UrunGuncelle(guncel);
                VerileriYenile();
                MessageBox.Show("Ürün kaydı güncellendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (KatalogUygulamaException ex)
            {
                MessageBox.Show(ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Güncelleme hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnYonetimSil_Click(object? sender, EventArgs e)
        {
            if (!_seciliYonetimUrunId.HasValue) return;
            if (MessageBox.Show("Seçili ürünü veritabanından silmek istiyor musunuz?", "Onay",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                _motor.UrunSil(_seciliYonetimUrunId.Value);
                YonetimFormunuTemizle();
                VerileriYenile();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ürün silinemedi (mevcut bir siparişte kullanılıyor olabilir): {ex.Message}",
                    "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void YonetimFormunuTemizle()
        {
            _seciliYonetimUrunId = null;
            _txtYonetimKod.Clear();
            _txtYonetimAd.Clear();
            _txtYonetimFiyat.Clear();
            _nudYonetimStok.Value = 10;
            _txtYonetimDetay1.Clear();
            _txtYonetimDetay2.Clear();
        }

        private void KuponGridiniDoldur()
        {
            if (_gridKuponListe.Columns.Count == 0)
            {
                _gridKuponListe.Columns.Add("Kod", "Kupon Kodu");
                _gridKuponListe.Columns.Add("Tip", "Kural Tipi");
                _gridKuponListe.Columns.Add("Aciklama", "Açıklama");
                _gridKuponListe.Columns.Add("MinTutar", "Min. Sepet");
                _gridKuponListe.Columns.Add("Kategori", "Kategori Kısıtı");
                _gridKuponListe.Columns.Add("SonTarih", "Son Tarih");
            }

            _gridKuponListe.Rows.Clear();
            foreach (IndirimKurali k in _kuponlar)
            {
                _gridKuponListe.Rows.Add(
                    k.KuralKodu,
                    k.KuralTipiAdi,
                    k.Aciklama,
                    $"{k.MinimumSepetTutari:N2} TL",
                    k.HedefKategoriAdi ?? "Tüm Kategoriler",
                    k.SonGecerlilikTarihi.ToString("dd.MM.yyyy"));
            }
        }

        private void SiparisGecmisiniDoldur()
        {
            if (_gridSiparisGecmisi.Columns.Count == 0)
            {
                _gridSiparisGecmisi.Columns.Add("No", "Sipariş No");
                _gridSiparisGecmisi.Columns.Add("Musteri", "Müşteri");
                _gridSiparisGecmisi.Columns.Add("Tarih", "Tarih");
                _gridSiparisGecmisi.Columns.Add("Kupon", "Kupon");
                _gridSiparisGecmisi.Columns.Add("Indirim", "Toplam İndirim");
                _gridSiparisGecmisi.Columns.Add("Kdv", "KDV");
                _gridSiparisGecmisi.Columns.Add("Genel", "Genel Toplam");
                _gridSiparisGecmisi.Columns.Add("Odeme", "Ödeme Yöntemi");
            }

            int? filtreKullanici = _aktifKullanici.UyelikTipi == UyelikTipi.Yonetici ? null : _aktifKullanici.Id;
            List<Siparis> siparisler = _motor.SiparisleriGetir(filtreKullanici);

            _gridSiparisGecmisi.Rows.Clear();
            foreach (Siparis s in siparisler)
            {
                _gridSiparisGecmisi.Rows.Add(
                    s.SiparisNo,
                    s.KullaniciAdSoyad,
                    s.OlusturmaTarihi.ToString("dd.MM.yyyy HH:mm"),
                    s.UygulananKuponKodu ?? "-",
                    $"{s.ToplamIndirim:N2} TL",
                    $"{s.KdvTutari:N2} TL",
                    $"{s.GenelToplam:N2} TL",
                    s.OdemeYontemi);
            }
        }

        private static Label FormEtiket(string yazi, int x, int y) => new()
        {
            Text = yazi,
            ForeColor = AltinTema.AltinParlak,
            Font = AltinTema.EtiketFont(9.5f, true),
            Location = new Point(x, y),
            AutoSize = true
        };

        private static Label OzetSatir(Control parent, string baslik, int y, Color? renk = null, bool kalin = false)
        {
            parent.Controls.Add(new Label
            {
                Text = baslik,
                ForeColor = AltinTema.YaziSoluk,
                Font = AltinTema.EtiketFont(9f, kalin),
                Location = new Point(12, y),
                Size = new Size(165, 22)
            });
            var val = new Label
            {
                Text = "0,00 TL",
                ForeColor = renk ?? AltinTema.YaziAna,
                Font = AltinTema.EtiketFont(kalin ? 10.5f : 9f, true),
                Location = new Point(176, y),
                Size = new Size(122, 22),
                TextAlign = ContentAlignment.MiddleRight
            };
            parent.Controls.Add(val);
            return val;
        }
    }
}
