using System;
using System.Collections.Generic;
using System.Linq;
using KatalogFiyatMotoru.Exceptions;
using KatalogFiyatMotoru.Interfaces;

namespace KatalogFiyatMotoru.Models
{
    public sealed class SepetKalemi
    {
        private int _adet;
        private readonly Sepet _bagliSepet;

        internal SepetKalemi(Sepet bagliSepet, TemelUrun urun, int adet)
        {
            _bagliSepet = bagliSepet;
            Urun = urun ?? throw new ArgumentNullException(nameof(urun));
            Adet = adet;
        }

        public TemelUrun Urun { get; }

        public int Adet
        {
            get => _adet;
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentException("Ürün adedi en az 1 olmalıdır.");
                }
                if (value > Urun.Stok)
                {
                    throw new YetersizStokException(Urun.Stok, value, $"'{Urun.Ad}' için en fazla {Urun.Stok} adet ekleyebilirsiniz.");
                }
                _adet = value;
            }
        }

        public decimal BirimListeFiyati => Urun.TabanFiyat;

        public decimal DinamikBirimFiyat =>
            Urun.NihaiBirimFiyatHesapla(Adet, _bagliSepet.AktifKullanici, _bagliSepet.AktifSezon);

        public decimal SatirListeToplam => decimal.Round(BirimListeFiyati * Adet, 2);

        public decimal SatirDinamikToplam => decimal.Round(DinamikBirimFiyat * Adet, 2);

        public decimal SatirDinamikIndirimi => Math.Max(0m, SatirListeToplam - SatirDinamikToplam);

        public decimal SatirKdvTutari => decimal.Round(SatirDinamikToplam * Urun.KdvOraniGetir, 2);

        public string FiyatNotu => Urun.FiyatAciklamasiGetir(Adet, _bagliSepet.AktifKullanici, _bagliSepet.AktifSezon);
    }

    
    public sealed class Sepet : TemelVarlik
    {
        private readonly List<SepetKalemi> _kalemler = new();

        public Sepet(Kullanici? aktifKullanici = null, SezonTipi aktifSezon = SezonTipi.Standart)
        {
            AktifKullanici = aktifKullanici;
            AktifSezon = aktifSezon;
        }

        public Kullanici? AktifKullanici { get; set; }
        public SezonTipi AktifSezon { get; set; }
        public IndirimKurali? UygulananKupon { get; private set; }
        public SezonKampanyaKurali? AktifSezonPromosyonu { get; set; }

        public IReadOnlyList<SepetKalemi> Kalemler => _kalemler.AsReadOnly();

        public void UrunEkle(TemelUrun urun, int adet)
        {
            if (adet <= 0)
            {
                throw new ArgumentException("Eklenecek adet en az 1 olmalıdır.");
            }

            SepetKalemi? mevcut = _kalemler.FirstOrDefault(k => k.Urun.Id == urun.Id);
            if (mevcut != null)
            {
                mevcut.Adet += adet;
            }
            else
            {
                _kalemler.Add(new SepetKalemi(this, urun, adet));
            }
        }

        public void KalemSil(int urunId)
        {
            _kalemler.RemoveAll(k => k.Urun.Id == urunId);
            KuponGecerliliginiYenile();
        }

        public void AdetGuncelle(int urunId, int yeniAdet)
        {
            SepetKalemi? kalem = _kalemler.FirstOrDefault(k => k.Urun.Id == urunId);
            if (kalem == null) return;
            kalem.Adet = yeniAdet;
            KuponGecerliliginiYenile();
        }

        public void Temizle()
        {
            _kalemler.Clear();
            UygulananKupon = null;
        }

        public string KuponUygula(IndirimKurali kupon)
        {
            if (!kupon.UygulanabilirMi(this, out string mesaj))
            {
                throw new GecersizKuponException(kupon.KuralKodu, mesaj);
            }
            UygulananKupon = kupon;
            return mesaj;
        }

        public void KuponKaldir()
        {
            UygulananKupon = null;
        }

        private void KuponGecerliliginiYenile()
        {
            if (UygulananKupon != null && !UygulananKupon.UygulanabilirMi(this, out _))
            {
                UygulananKupon = null;
            }
        }

        public decimal ListeAraToplam => decimal.Round(_kalemler.Sum(k => k.SatirListeToplam), 2);
        public decimal DinamikAraToplam => decimal.Round(_kalemler.Sum(k => k.SatirDinamikToplam), 2);
        public decimal DinamikFiyatIndirimi => Math.Max(0m, ListeAraToplam - DinamikAraToplam);

        public decimal SezonPromosyonIndirimi =>
            AktifSezonPromosyonu != null ? AktifSezonPromosyonu.IndirimHesapla(this) : 0m;

        public decimal KuponIndirimi =>
            UygulananKupon != null ? UygulananKupon.IndirimHesapla(this) : 0m;

        public decimal VergiOncesiNetTutar =>
            Math.Max(0m, DinamikAraToplam - SezonPromosyonIndirimi - KuponIndirimi);

        public decimal KdvTutari
        {
            get
            {
                if (DinamikAraToplam <= 0m) return 0m;
                decimal indirimOrani = VergiOncesiNetTutar / DinamikAraToplam;
                decimal hamKdv = _kalemler.Sum(k => k.SatirKdvTutari);
                return decimal.Round(hamKdv * indirimOrani, 2);
            }
        }

        public decimal GenelToplam => decimal.Round(VergiOncesiNetTutar + KdvTutari, 2);

        public override string OzetBilgiGetir()
        {
            return $"Sepet ({_kalemler.Count} kalem) - Genel Toplam: {GenelToplam:N2} TL";
        }
    }

    
    public sealed class Siparis : TemelVarlik
    {
        public string SiparisNo { get; set; } = string.Empty;
        public int KullaniciId { get; set; }
        public string KullaniciAdSoyad { get; set; } = string.Empty;
        public SezonTipi Sezon { get; set; }
        public string? UygulananKuponKodu { get; set; }
        public string OdemeYontemi { get; set; } = "Kredi Kartı";
        public string TeslimatNotu { get; set; } = string.Empty;
        public decimal ListeToplami { get; set; }
        public decimal ToplamIndirim { get; set; }
        public decimal KdvTutari { get; set; }
        public decimal GenelToplam { get; set; }
        public List<SiparisDetay> Detaylar { get; } = new();

        public override string OzetBilgiGetir()
        {
            return $"{SiparisNo} | {KullaniciAdSoyad} | {GenelToplam:N2} TL ({OlusturmaTarihi:dd.MM.yyyy HH:mm})";
        }
    }

    public sealed class SiparisDetay
    {
        public int Id { get; internal set; }
        public int SiparisId { get; internal set; }
        public int UrunId { get; set; }
        public string UrunAdi { get; set; } = string.Empty;
        public int Adet { get; set; }
        public decimal BirimListeFiyat { get; set; }
        public decimal DinamikBirimFiyat { get; set; }
        public decimal SatirToplam { get; set; }
    }
}
