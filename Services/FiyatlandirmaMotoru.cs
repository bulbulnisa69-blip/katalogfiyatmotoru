using System;
using System.Collections.Generic;
using KatalogFiyatMotoru.Data;
using KatalogFiyatMotoru.Exceptions;
using KatalogFiyatMotoru.Models;

namespace KatalogFiyatMotoru.Services
{
  
    public sealed class FiyatlandirmaMotoru
    {
        private readonly VeritabaniBaglantisi _db;
        private readonly KullaniciDeposu _kullaniciDeposu;
        private readonly KategoriDeposu _kategoriDeposu;
        private readonly UrunDeposu _urunDeposu;
        private readonly KuponDeposu _kuponDeposu;
        private readonly SiparisDeposu _siparisDeposu;

        public FiyatlandirmaMotoru(string? ozelDbYolu = null)
        {
            _db = new VeritabaniBaglantisi(ozelDbYolu);
            _db.TablolariVeOrnekVerileriHazirla();

            _kullaniciDeposu = new KullaniciDeposu(_db);
            _kategoriDeposu = new KategoriDeposu(_db);
            _urunDeposu = new UrunDeposu(_db);
            _kuponDeposu = new KuponDeposu(_db);
            _siparisDeposu = new SiparisDeposu(_db);
        }

        public string VeritabaniDosyaYolu => _db.VeritabaniYolu;

        public Kullanici GirisYap(string kullaniciAdi, string sifre)
        {
            if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(sifre))
            {
                throw new KimlikDogrulamaException("Kullanıcı adı ve şifre alanları boş bırakılamaz.");
            }

            Kullanici? uye = _kullaniciDeposu.KullaniciAdiIleGetir(kullaniciAdi);
            if (uye == null || !uye.SifreDogrula(sifre))
            {
                throw new KimlikDogrulamaException("Kullanıcı adı veya şifre hatalı.");
            }
            return uye;
        }

        public Kullanici KayitOl(string kullaniciAdi, string sifre, string adSoyad, UyelikTipi uyelikTipi = UyelikTipi.Standart)
        {
            if (_kullaniciDeposu.KullaniciAdiIleGetir(kullaniciAdi) != null)
            {
                throw new KimlikDogrulamaException($"'{kullaniciAdi}' kullanıcı adı zaten kayıtlı.");
            }

            var yeniUye = new Kullanici(kullaniciAdi, adSoyad, uyelikTipi);
            yeniUye.SifreBelirle(sifre);
            _kullaniciDeposu.Ekle(yeniUye);
            return yeniUye;
        }

        public List<Kategori> KategorileriGetir() => _kategoriDeposu.TumunuGetir();
        public List<TemelUrun> UrunleriGetir() => _urunDeposu.TumunuGetir();
        public List<IndirimKurali> KuponlariGetir() => _kuponDeposu.TumunuGetir();
        public List<Siparis> SiparisleriGetir(int? kullaniciId = null) => _siparisDeposu.KullaniciSiparisleriniGetir(kullaniciId);

        public void UrunEkle(TemelUrun urun) => _urunDeposu.Ekle(urun);
        public void UrunGuncelle(TemelUrun urun) => _urunDeposu.Guncelle(urun);
        public void UrunSil(int urunId) => _urunDeposu.Sil(urunId);

        public void KuponEkle(IndirimKurali kural) => _kuponDeposu.Ekle(kural);

        public void SezonuAyarla(Sepet sepet, SezonTipi sezon)
        {
            sepet.AktifSezon = sezon;
            sepet.AktifSezonPromosyonu = sezon switch
            {
                SezonTipi.KisIndirimi => new SezonKampanyaKurali(SezonTipi.KisIndirimi, 0.05m, "Kış Sezonu ek %5 sepet indirimi"),
                SezonTipi.YazIndirimi => new SezonKampanyaKurali(SezonTipi.YazIndirimi, 0.05m, "Yaz Sezonu ek %5 sepet indirimi"),
                SezonTipi.EfsaneKasim => new SezonKampanyaKurali(SezonTipi.EfsaneKasim, 0.08m, "Efsane Kasım ek %8 süper sepet indirimi"),
                _ => null
            };
        }

        public string KuponKoduUygula(Sepet sepet, string kuponKodu)
        {
            if (string.IsNullOrWhiteSpace(kuponKodu))
            {
                throw new GecersizKuponException("", "Lütfen geçerli bir kupon kodu giriniz.");
            }

            IndirimKurali? kural = _kuponDeposu.KodIleGetir(kuponKodu);
            if (kural == null)
            {
                throw new GecersizKuponException(kuponKodu, $"'{kuponKodu.ToUpperInvariant()}' kodlu kupon sistemde bulunamadı.");
            }

            return sepet.KuponUygula(kural);
        }

        public Siparis SiparisiOnayla(Sepet sepet, string odemeYontemi, string teslimatNotu)
        {
            if (sepet.AktifKullanici == null)
            {
                throw new KimlikDogrulamaException("Sipariş oluşturmak için aktif bir üye oturumu gereklidir.");
            }
            if (sepet.Kalemler.Count == 0)
            {
                throw new InvalidOperationException("Boş sepet ile sipariş oluşturulamaz.");
            }

            var siparis = new Siparis
            {
                SiparisNo = $"AUR-{DateTime.Now:yyyyMMdd-HHmmss}",
                KullaniciId = sepet.AktifKullanici.Id,
                KullaniciAdSoyad = sepet.AktifKullanici.AdSoyad,
                Sezon = sepet.AktifSezon,
                UygulananKuponKodu = sepet.UygulananKupon?.KuralKodu,
                OdemeYontemi = string.IsNullOrWhiteSpace(odemeYontemi) ? "Kredi Kartı" : odemeYontemi,
                TeslimatNotu = teslimatNotu.Trim(),
                ListeToplami = sepet.ListeAraToplam,
                ToplamIndirim = sepet.DinamikFiyatIndirimi + sepet.SezonPromosyonIndirimi + sepet.KuponIndirimi,
                KdvTutari = sepet.KdvTutari,
                GenelToplam = sepet.GenelToplam,
                OlusturmaTarihi = DateTime.Now
            };

            foreach (SepetKalemi kalem in sepet.Kalemler)
            {
                siparis.Detaylar.Add(new SiparisDetay
                {
                    UrunId = kalem.Urun.Id,
                    UrunAdi = kalem.Urun.Ad,
                    Adet = kalem.Adet,
                    BirimListeFiyat = kalem.BirimListeFiyati,
                    DinamikBirimFiyat = kalem.DinamikBirimFiyat,
                    SatirToplam = kalem.SatirDinamikToplam
                });
            }

            Siparis kaydedilen = _siparisDeposu.SiparisiKaydetVeStokDus(siparis);
            sepet.Temizle();
            return kaydedilen;
        }
    }
}
