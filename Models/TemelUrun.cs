using System;
using KatalogFiyatMotoru.Exceptions;
using KatalogFiyatMotoru.Interfaces;

namespace KatalogFiyatMotoru.Models
{
    public abstract class TemelUrun : TemelVarlik, IFiyatlandirilabilir
    {
        private string _ad = string.Empty;
        private string _urunKodu = string.Empty;
        private decimal _tabanFiyat;
        private int _stok;
        private int _kategoriId;

        protected TemelUrun(string urunKodu, string ad, decimal tabanFiyat, int stok, int kategoriId, Kategori? kategori = null)
        {
            UrunKodu = urunKodu;
            Ad = ad;
            TabanFiyat = tabanFiyat;
            Stok = stok;
            KategoriId = kategoriId;
            Kategori = kategori;
        }

        public string UrunKodu
        {
            get => _urunKodu;
            set => _urunKodu = MetinDogrula(value, "Ürün Kodu").ToUpperInvariant();
        }

        public string Ad
        {
            get => _ad;
            set => _ad = MetinDogrula(value, "Ürün Adı");
        }

        public decimal TabanFiyat
        {
            get => _tabanFiyat;
            set
            {
                if (value <= 0m)
                {
                    throw new GecersizFiyatException(value, "Ürün taban fiyatı 0'dan büyük olmalıdır.");
                }
                _tabanFiyat = decimal.Round(value, 2);
            }
        }

        public int Stok
        {
            get => _stok;
            set
            {
                if (value < 0)
                {
                    throw new YetersizStokException(_stok, value, "Stok miktarı negatif olamaz.");
                }
                _stok = value;
            }
        }

        public int KategoriId
        {
            get => _kategoriId;
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentException("Geçerli bir kategori seçilmelidir.");
                }
                _kategoriId = value;
            }
        }

        public Kategori? Kategori { get; set; }

        public abstract UrunTuru Tur { get; }

        
        protected virtual decimal VarsayilanSezonIndirimOrani => 0.05m;

        protected internal decimal KdvOraniGetir => Kategori?.KdvOrani ?? 0.20m;

        
        public abstract decimal DinamikFiyatHesapla(int adet, Kullanici? uye, SezonTipi aktifSezon);

        public abstract string TeknikDetayGetir();

        public virtual decimal NihaiBirimFiyatHesapla(int adet, Kullanici? uye, SezonTipi aktifSezon)
        {
            decimal dinamik = DinamikFiyatHesapla(adet, uye, aktifSezon);
            decimal uyeIndirimi = uye?.UyeEkIndirimOraniGetir() ?? 0m;
            decimal sonuc = dinamik * (1m - uyeIndirimi);
            return decimal.Round(Math.Max(1m, sonuc), 2);
        }

        public virtual string FiyatAciklamasiGetir(int adet, Kullanici? uye, SezonTipi aktifSezon)
        {
            decimal nihai = NihaiBirimFiyatHesapla(adet, uye, aktifSezon);
            decimal fark = TabanFiyat - nihai;
            if (fark <= 0.01m)
            {
                return "Standart liste fiyatı";
            }

            decimal oran = (fark / TabanFiyat) * 100m;
            return $"Dinamik kural (-%{oran:0.#})";
        }

        public void StokDus(int adet)
        {
            if (adet <= 0)
            {
                throw new ArgumentException("Düşülecek adet 0'dan büyük olmalıdır.");
            }
            if (adet > _stok)
            {
                throw new YetersizStokException(_stok, adet, $"'{Ad}' ürünü için yeterli stok yok (Mevcut: {_stok}, İstenen: {adet}).");
            }
            _stok -= adet;
        }

     
        protected static decimal FiyatiYuvarla(decimal tutar) => decimal.Round(Math.Max(1m, tutar), 2);

        public override string OzetBilgiGetir()
        {
            return $"[{UrunKodu}] {Ad} | {Kategori?.TamYolGetir() ?? "Kategori Yok"} | {TabanFiyat:N2} TL | Stok: {Stok}";
        }
    }
}
