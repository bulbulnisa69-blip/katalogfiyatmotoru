using System;
using System.Security.Cryptography;
using System.Text;
using KatalogFiyatMotoru.Exceptions;

namespace KatalogFiyatMotoru.Models
{
    
    public sealed class Kullanici : TemelVarlik
    {
        private string _kullaniciAdi = string.Empty;
        private string _sifreHash = string.Empty;
        private string _adSoyad = string.Empty;
        private UyelikTipi _uyelikTipi;

        public Kullanici(string kullaniciAdi, string adSoyad, UyelikTipi uyelikTipi, string? sifreHash = null)
        {
            KullaniciAdi = kullaniciAdi;
            AdSoyad = adSoyad;
            _uyelikTipi = uyelikTipi;
            if (!string.IsNullOrWhiteSpace(sifreHash))
            {
                _sifreHash = sifreHash;
            }
        }

        public string KullaniciAdi
        {
            get => _kullaniciAdi;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || value.Trim().Length < 3)
                {
                    throw new KimlikDogrulamaException("Kullanıcı adı en az 3 karakter olmalıdır.");
                }
                _kullaniciAdi = value.Trim().ToLowerInvariant();
            }
        }

        public string AdSoyad
        {
            get => _adSoyad;
            set => _adSoyad = MetinDogrula(value, "Ad Soyad");
        }

        public UyelikTipi UyelikTipi
        {
            get => _uyelikTipi;
            set => _uyelikTipi = value;
        }

        internal string SifreHash => _sifreHash;

        public void SifreBelirle(string duzSifre)
        {
            if (string.IsNullOrWhiteSpace(duzSifre) || duzSifre.Length < 4)
            {
                throw new KimlikDogrulamaException("Şifre en az 4 karakter uzunluğunda olmalıdır.");
            }
            _sifreHash = SifreHashle(duzSifre);
        }

        public bool SifreDogrula(string girilenSifre)
        {
            if (string.IsNullOrEmpty(girilenSifre)) return false;
            return string.Equals(_sifreHash, SifreHashle(girilenSifre), StringComparison.Ordinal);
        }

        public decimal UyeEkIndirimOraniGetir()
        {
            return _uyelikTipi switch
            {
                UyelikTipi.VIP => 0.08m,
                UyelikTipi.Yonetici => 0.10m,
                _ => 0.00m
            };
        }

        public override string OzetBilgiGetir()
        {
            return $"{AdSoyad} (@{KullaniciAdi}) - {UyelikTipi}";
        }

        private static string SifreHashle(string sifre)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes("AureliaSalt_" + sifre));
            return Convert.ToHexString(bytes);
        }
    }
}
