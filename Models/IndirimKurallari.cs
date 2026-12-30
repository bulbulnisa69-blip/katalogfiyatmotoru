using System;
using System.Linq;
using KatalogFiyatMotoru.Exceptions;
using KatalogFiyatMotoru.Interfaces;

namespace KatalogFiyatMotoru.Models
{
    
    public abstract class IndirimKurali : TemelVarlik, IKampanyaKurali
    {
        private string _kuralKodu = string.Empty;
        private string _aciklama = string.Empty;
        private decimal _minimumSepetTutari;

        protected IndirimKurali(
            string kuralKodu,
            string aciklama,
            decimal minimumSepetTutari = 0m,
            int? hedefKategoriId = null,
            DateTime? sonGecerlilikTarihi = null,
            bool aktifMi = true)
        {
            KuralKodu = kuralKodu;
            Aciklama = aciklama;
            MinimumSepetTutari = minimumSepetTutari;
            HedefKategoriId = hedefKategoriId;
            SonGecerlilikTarihi = sonGecerlilikTarihi ?? DateTime.Today.AddYears(1);
            AktifMi = aktifMi;
        }

        public string KuralKodu
        {
            get => _kuralKodu;
            set => _kuralKodu = MetinDogrula(value, "Kupon / Kural Kodu").ToUpperInvariant();
        }

        public string Aciklama
        {
            get => _aciklama;
            set => _aciklama = MetinDogrula(value, "Kural Açıklaması");
        }

        public decimal MinimumSepetTutari
        {
            get => _minimumSepetTutari;
            set
            {
                if (value < 0m)
                {
                    throw new GecersizFiyatException(value, "Minimum sepet tutarı negatif olamaz.");
                }
                _minimumSepetTutari = decimal.Round(value, 2);
            }
        }

        public int? HedefKategoriId { get; set; }
        public string? HedefKategoriAdi { get; set; }
        public DateTime SonGecerlilikTarihi { get; set; }
        public bool AktifMi { get; set; }

        public abstract string KuralTipiAdi { get; }
        public abstract decimal IndirimHesapla(Sepet sepet);

        public virtual bool UygulanabilirMi(Sepet sepet, out string bilgiMesaji)
        {
            if (!AktifMi)
            {
                bilgiMesaji = $"'{KuralKodu}' kuponu şu anda pasif durumdadır.";
                return false;
            }

            if (DateTime.Today > SonGecerlilikTarihi.Date)
            {
                bilgiMesaji = $"'{KuralKodu}' kuponunun son kullanım tarihi ({SonGecerlilikTarihi:dd.MM.yyyy}) geçmiştir.";
                return false;
            }

            if (sepet.Kalemler.Count == 0)
            {
                bilgiMesaji = "Kupon uygulamak için sepetinizde en az bir ürün bulunmalıdır.";
                return false;
            }

            decimal uygunTutar = HedefKategoriTutariGetir(sepet);
            if (HedefKategoriId.HasValue && uygunTutar <= 0m)
            {
                bilgiMesaji = $"'{KuralKodu}' kuponu yalnızca '{HedefKategoriAdi ?? "belirli"}' kategorisindeki ürünlerde geçerlidir.";
                return false;
            }

            if (sepet.DinamikAraToplam < MinimumSepetTutari)
            {
                bilgiMesaji = $"'{KuralKodu}' için minimum sepet tutarı {MinimumSepetTutari:N2} TL olmalıdır.";
                return false;
            }

            bilgiMesaji = $"'{KuralKodu}' başarıyla uygulandı.";
            return true;
        }

       
        protected decimal HedefKategoriTutariGetir(Sepet sepet)
        {
            if (!HedefKategoriId.HasValue)
            {
                return sepet.DinamikAraToplam;
            }

            return sepet.Kalemler
                .Where(k => KategoriEslesiyorMu(k.Urun.Kategori, HedefKategoriId.Value))
                .Sum(k => k.SatirDinamikToplam);
        }

        private static bool KategoriEslesiyorMu(Kategori? kategori, int arananKategoriId)
        {
            Kategori? mevcut = kategori;
            while (mevcut != null)
            {
                if (mevcut.Id == arananKategoriId)
                {
                    return true;
                }
                mevcut = mevcut.UstKategori;
            }
            return false;
        }

        public override string OzetBilgiGetir()
        {
            return $"{KuralKodu} ({KuralTipiAdi}) - {Aciklama}";
        }
    }

    public sealed class YuzdeKupon : IndirimKurali
    {
        private decimal _indirimYuzdesi;

        public YuzdeKupon(
            string kuralKodu,
            string aciklama,
            decimal indirimYuzdesi,
            decimal minimumSepetTutari = 0m,
            int? hedefKategoriId = null,
            DateTime? sonGecerlilikTarihi = null,
            bool aktifMi = true)
            : base(kuralKodu, aciklama, minimumSepetTutari, hedefKategoriId, sonGecerlilikTarihi, aktifMi)
        {
            IndirimYuzdesi = indirimYuzdesi;
        }

        public decimal IndirimYuzdesi
        {
            get => _indirimYuzdesi;
            set
            {
                if (value <= 0m || value > 80m)
                {
                    throw new GecersizFiyatException(value, "Yüzde indirim oranı %1 ile %80 arasında olmalıdır.");
                }
                _indirimYuzdesi = value;
            }
        }

        public override string KuralTipiAdi => "Yüzde";

        public override decimal IndirimHesapla(Sepet sepet)
        {
            if (!UygulanabilirMi(sepet, out _)) return 0m;
            decimal taban = HedefKategoriTutariGetir(sepet);
            return decimal.Round(taban * (IndirimYuzdesi / 100m), 2);
        }
    }

    
    public sealed class SabitTutarKupon : IndirimKurali
    {
        private decimal _indirimTutari;

        public SabitTutarKupon(
            string kuralKodu,
            string aciklama,
            decimal indirimTutari,
            decimal minimumSepetTutari = 0m,
            int? hedefKategoriId = null,
            DateTime? sonGecerlilikTarihi = null,
            bool aktifMi = true)
            : base(kuralKodu, aciklama, minimumSepetTutari, hedefKategoriId, sonGecerlilikTarihi, aktifMi)
        {
            IndirimTutari = indirimTutari;
        }

        public decimal IndirimTutari
        {
            get => _indirimTutari;
            set
            {
                if (value <= 0m)
                {
                    throw new GecersizFiyatException(value, "Kupon indirim tutarı 0'dan büyük olmalıdır.");
                }
                _indirimTutari = decimal.Round(value, 2);
            }
        }

        public override string KuralTipiAdi => "Sabit";

        public override decimal IndirimHesapla(Sepet sepet)
        {
            if (!UygulanabilirMi(sepet, out _)) return 0m;
            decimal taban = HedefKategoriTutariGetir(sepet);
            return Math.Min(taban, IndirimTutari);
        }
    }

    
    public sealed class SezonKampanyaKurali : IndirimKurali
    {
        public SezonTipi HedefSezon { get; }
        public decimal EkIndirimOrani { get; }

        public SezonKampanyaKurali(SezonTipi hedefSezon, decimal ekIndirimOrani, string aciklama)
            : base($"SEZON_{hedefSezon.ToString().ToUpperInvariant()}", aciklama)
        {
            HedefSezon = hedefSezon;
            EkIndirimOrani = ekIndirimOrani;
        }

        public override string KuralTipiAdi => "Sezon";

        public override bool UygulanabilirMi(Sepet sepet, out string bilgiMesaji)
        {
            if (sepet.AktifSezon != HedefSezon || sepet.Kalemler.Count == 0)
            {
                bilgiMesaji = "Sezon promosyonu aktif değil.";
                return false;
            }
            bilgiMesaji = Aciklama;
            return true;
        }

        public override decimal IndirimHesapla(Sepet sepet)
        {
            if (!UygulanabilirMi(sepet, out _)) return 0m;
            return decimal.Round(sepet.DinamikAraToplam * EkIndirimOrani, 2);
        }
    }
}
