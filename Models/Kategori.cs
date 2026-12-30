using System;
using KatalogFiyatMotoru.Exceptions;

namespace KatalogFiyatMotoru.Models
{
    
    public sealed class Kategori : TemelVarlik
    {
        private string _ad = string.Empty;
        private decimal _kdvOrani;

        public Kategori(string ad, decimal kdvOrani = 0.20m, int? ustKategoriId = null, Kategori? ustKategori = null)
        {
            Ad = ad;
            KdvOrani = kdvOrani;
            UstKategoriId = ustKategoriId;
            UstKategori = ustKategori;
        }

        public string Ad
        {
            get => _ad;
            set => _ad = MetinDogrula(value, "Kategori Adı");
        }

        public decimal KdvOrani
        {
            get => _kdvOrani;
            set
            {
                if (value < 0m || value > 0.60m)
                {
                    throw new GecersizFiyatException(value, "KDV oranı %0 ile %60 arasında olmalıdır.");
                }
                _kdvOrani = value;
            }
        }

        public int? UstKategoriId { get; set; }
        public Kategori? UstKategori { get; set; }

        public bool AltKategoriMi => UstKategoriId.HasValue;

        public string TamYolGetir()
        {
            return UstKategori != null ? $"{UstKategori.TamYolGetir()} > {Ad}" : Ad;
        }

        public override string OzetBilgiGetir()
        {
            return $"{TamYolGetir()} (KDV: %{KdvOrani * 100:0})";
        }

        public override string ToString() => TamYolGetir();
    }
}
