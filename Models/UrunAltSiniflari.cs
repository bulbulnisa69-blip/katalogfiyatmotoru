using System;

namespace KatalogFiyatMotoru.Models
{
    
    public sealed class GiyimUrunu : TemelUrun
    {
        private string _beden = "M";
        private string _kumasTuru = "Pamuk";

        public GiyimUrunu(
            string urunKodu,
            string ad,
            decimal tabanFiyat,
            int stok,
            int kategoriId,
            string beden = "M",
            string kumasTuru = "Pamuk",
            bool sezonlukMu = true,
            Kategori? kategori = null)
            : base(urunKodu, ad, tabanFiyat, stok, kategoriId, kategori)
        {
            Beden = beden;
            KumasTuru = kumasTuru;
            SezonlukMu = sezonlukMu;
        }

        public string Beden
        {
            get => _beden;
            set => _beden = MetinDogrula(value, "Beden").ToUpperInvariant();
        }

        public string KumasTuru
        {
            get => _kumasTuru;
            set => _kumasTuru = MetinDogrula(value, "Kumaş Türü");
        }

        public bool SezonlukMu { get; set; }

        public override UrunTuru Tur => UrunTuru.Giyim;

        protected override decimal VarsayilanSezonIndirimOrani => 0.15m;

        public override decimal DinamikFiyatHesapla(int adet, Kullanici? uye, SezonTipi aktifSezon)
        {
            decimal fiyat = TabanFiyat;

           
            if (SezonlukMu && (aktifSezon == SezonTipi.KisIndirimi || aktifSezon == SezonTipi.YazIndirimi))
            {
                fiyat *= (1m - VarsayilanSezonIndirimOrani);
            }
            else if (aktifSezon == SezonTipi.EfsaneKasim)
            {
                fiyat *= 0.80m; 
            }

           
            if (adet >= 3)
            {
                fiyat *= 0.90m;
            }

            return FiyatiYuvarla(fiyat);
        }

        public override string TeknikDetayGetir() => $"Beden: {Beden} | Kumaş: {KumasTuru}";
    }

    public sealed class ElektronikUrun : TemelUrun
    {
        private string _marka = "Genel";
        private int _garantiAy = 24;

        public ElektronikUrun(
            string urunKodu,
            string ad,
            decimal tabanFiyat,
            int stok,
            int kategoriId,
            string marka = "Genel",
            int garantiAy = 24,
            Kategori? kategori = null)
            : base(urunKodu, ad, tabanFiyat, stok, kategoriId, kategori)
        {
            Marka = marka;
            GarantiAy = garantiAy;
        }

        public string Marka
        {
            get => _marka;
            set => _marka = MetinDogrula(value, "Marka");
        }

        public int GarantiAy
        {
            get => _garantiAy;
            set
            {
                if (value < 0 || value > 120)
                {
                    throw new ArgumentException("Garanti süresi 0 ile 120 ay arasında olmalıdır.");
                }
                _garantiAy = value;
            }
        }

        public override UrunTuru Tur => UrunTuru.Elektronik;

        protected override decimal VarsayilanSezonIndirimOrani => 0.08m;

        public override decimal DinamikFiyatHesapla(int adet, Kullanici? uye, SezonTipi aktifSezon)
        {
            decimal fiyat = TabanFiyat;

            if (aktifSezon == SezonTipi.EfsaneKasim)
            {
                fiyat *= 0.88m; 
            }
            else if (aktifSezon != SezonTipi.Standart)
            {
                fiyat *= (1m - VarsayilanSezonIndirimOrani);
            }

           
            if (adet >= 2)
            {
                fiyat *= 0.95m;
            }

            return FiyatiYuvarla(fiyat);
        }

        public override string TeknikDetayGetir() => $"Marka: {Marka} | Garanti: {GarantiAy} Ay";
    }

    
    public sealed class AksesuarUrunu : TemelUrun
    {
        private string _materyal = "Deri";
        private string _renk = "Siyah";

        public AksesuarUrunu(
            string urunKodu,
            string ad,
            decimal tabanFiyat,
            int stok,
            int kategoriId,
            string materyal = "Deri",
            string renk = "Siyah",
            Kategori? kategori = null)
            : base(urunKodu, ad, tabanFiyat, stok, kategoriId, kategori)
        {
            Materyal = materyal;
            Renk = renk;
        }

        public string Materyal
        {
            get => _materyal;
            set => _materyal = MetinDogrula(value, "Materyal");
        }

        public string Renk
        {
            get => _renk;
            set => _renk = MetinDogrula(value, "Renk");
        }

        public override UrunTuru Tur => UrunTuru.Aksesuar;

        protected override decimal VarsayilanSezonIndirimOrani => 0.10m;

        public override decimal DinamikFiyatHesapla(int adet, Kullanici? uye, SezonTipi aktifSezon)
        {
            decimal fiyat = TabanFiyat;

            if (aktifSezon != SezonTipi.Standart)
            {
                fiyat *= (1m - VarsayilanSezonIndirimOrani);
            }

            
            if (adet >= 2)
            {
                fiyat *= 0.85m;
            }

            return FiyatiYuvarla(fiyat);
        }

        public override string TeknikDetayGetir() => $"Materyal: {Materyal} | Renk: {Renk}";
    }

    public sealed class EvYasamUrunu : TemelUrun
    {
        private string _malzeme = "Seramik";

        public EvYasamUrunu(
            string urunKodu,
            string ad,
            decimal tabanFiyat,
            int stok,
            int kategoriId,
            string malzeme = "Seramik",
            Kategori? kategori = null)
            : base(urunKodu, ad, tabanFiyat, stok, kategoriId, kategori)
        {
            Malzeme = malzeme;
        }

        public string Malzeme
        {
            get => _malzeme;
            set => _malzeme = MetinDogrula(value, "Malzeme");
        }

        public override UrunTuru Tur => UrunTuru.EvYasam;

        public override decimal DinamikFiyatHesapla(int adet, Kullanici? uye, SezonTipi aktifSezon)
        {
            decimal fiyat = TabanFiyat;

            if (aktifSezon == SezonTipi.KisIndirimi || aktifSezon == SezonTipi.EfsaneKasim)
            {
                fiyat *= 0.88m;
            }
            else if (aktifSezon == SezonTipi.YazIndirimi)
            {
                fiyat *= 0.92m;
            }

            if (adet >= 4)
            {
                fiyat *= 0.90m;
            }

            return FiyatiYuvarla(fiyat);
        }

        public override string TeknikDetayGetir() => $"Malzeme: {Malzeme}";
    }
}
