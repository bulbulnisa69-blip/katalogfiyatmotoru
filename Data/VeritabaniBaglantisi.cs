using System;
using System.IO;
using KatalogFiyatMotoru.Models;
using Microsoft.Data.Sqlite;

namespace KatalogFiyatMotoru.Data
{

    internal sealed class VeritabaniBaglantisi
    {
        private readonly string _baglantiCumlesi;

        public string VeritabaniYolu { get; }

        public VeritabaniBaglantisi(string? ozelDosyaYolu = null)
        {
            VeritabaniYolu = ozelDosyaYolu ?? Path.Combine(AppContext.BaseDirectory, "katalog_motoru.db");
            string? klasor = Path.GetDirectoryName(VeritabaniYolu);
            if (!string.IsNullOrEmpty(klasor) && !Directory.Exists(klasor))
            {
                Directory.CreateDirectory(klasor);
            }
            _baglantiCumlesi = $"Data Source={VeritabaniYolu};Foreign Keys=True;";
        }

        public SqliteConnection BaglantiAc()
        {
            var baglanti = new SqliteConnection(_baglantiCumlesi);
            baglanti.Open();
            using var pragma = baglanti.CreateCommand();
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            pragma.ExecuteNonQuery();
            return baglanti;
        }

        public void TablolariVeOrnekVerileriHazirla()
        {
            using SqliteConnection conn = BaglantiAc();

            string schemaSql = @"
                CREATE TABLE IF NOT EXISTS Kullanicilar (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    KullaniciAdi TEXT NOT NULL UNIQUE,
                    SifreHash TEXT NOT NULL,
                    AdSoyad TEXT NOT NULL,
                    UyelikTipi INTEGER NOT NULL,
                    OlusturmaTarihi TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Kategoriler (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Ad TEXT NOT NULL,
                    KdvOrani REAL NOT NULL,
                    UstKategoriId INTEGER NULL,
                    OlusturmaTarihi TEXT NOT NULL,
                    FOREIGN KEY (UstKategoriId) REFERENCES Kategoriler(Id) ON DELETE SET NULL
                );

                CREATE TABLE IF NOT EXISTS Urunler (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UrunKodu TEXT NOT NULL UNIQUE,
                    Ad TEXT NOT NULL,
                    TabanFiyat REAL NOT NULL,
                    Stok INTEGER NOT NULL,
                    KategoriId INTEGER NOT NULL,
                    UrunTuru INTEGER NOT NULL,
                    Beden TEXT NULL,
                    KumasTuru TEXT NULL,
                    SezonlukMu INTEGER NOT NULL DEFAULT 1,
                    Marka TEXT NULL,
                    GarantiAy INTEGER NULL,
                    Materyal TEXT NULL,
                    Renk TEXT NULL,
                    Malzeme TEXT NULL,
                    OlusturmaTarihi TEXT NOT NULL,
                    FOREIGN KEY (KategoriId) REFERENCES Kategoriler(Id)
                );

                CREATE TABLE IF NOT EXISTS Kuponlar (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    KuralKodu TEXT NOT NULL UNIQUE,
                    KuralTipi TEXT NOT NULL,
                    Aciklama TEXT NOT NULL,
                    Deger REAL NOT NULL,
                    MinimumSepetTutari REAL NOT NULL DEFAULT 0,
                    HedefKategoriId INTEGER NULL,
                    SonGecerlilikTarihi TEXT NOT NULL,
                    AktifMi INTEGER NOT NULL DEFAULT 1,
                    OlusturmaTarihi TEXT NOT NULL,
                    FOREIGN KEY (HedefKategoriId) REFERENCES Kategoriler(Id) ON DELETE SET NULL
                );

                CREATE TABLE IF NOT EXISTS Siparisler (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SiparisNo TEXT NOT NULL UNIQUE,
                    KullaniciId INTEGER NOT NULL,
                    KullaniciAdSoyad TEXT NOT NULL,
                    Sezon INTEGER NOT NULL,
                    UygulananKuponKodu TEXT NULL,
                    OdemeYontemi TEXT NOT NULL,
                    TeslimatNotu TEXT NULL,
                    ListeToplami REAL NOT NULL,
                    ToplamIndirim REAL NOT NULL,
                    KdvTutari REAL NOT NULL,
                    GenelToplam REAL NOT NULL,
                    OlusturmaTarihi TEXT NOT NULL,
                    FOREIGN KEY (KullaniciId) REFERENCES Kullanicilar(Id)
                );

                CREATE TABLE IF NOT EXISTS SiparisDetaylari (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SiparisId INTEGER NOT NULL,
                    UrunId INTEGER NOT NULL,
                    UrunAdi TEXT NOT NULL,
                    Adet INTEGER NOT NULL,
                    BirimListeFiyat REAL NOT NULL,
                    DinamikBirimFiyat REAL NOT NULL,
                    SatirToplam REAL NOT NULL,
                    FOREIGN KEY (SiparisId) REFERENCES Siparisler(Id) ON DELETE CASCADE
                );";

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = schemaSql;
                cmd.ExecuteNonQuery();
            }

            OrnekVerileriEkle(conn);
        }

        private static void OrnekVerileriEkle(SqliteConnection conn)
        {
            using var kontrolCmd = conn.CreateCommand();
            kontrolCmd.CommandText = "SELECT COUNT(*) FROM Kullanicilar;";
            long kullaniciSayisi = (long)(kontrolCmd.ExecuteScalar() ?? 0L);
            if (kullaniciSayisi > 0) return;

            using SqliteTransaction tx = conn.BeginTransaction();
            string simdi = DateTime.Now.ToString("o");

            KullaniciEkle(conn, tx, "nisa", "1234", "Nisa Demir (VIP)", UyelikTipi.VIP, simdi);
            KullaniciEkle(conn, tx, "ahmet", "1234", "Ahmet Yılmaz", UyelikTipi.Standart, simdi);
            KullaniciEkle(conn, tx, "admin", "admin123", "Sistem Yöneticisi", UyelikTipi.Yonetici, simdi);

           
            int giyimId = KategoriEkle(conn, tx, "Giyim", 0.10m, null, simdi);
            int ustGiyimId = KategoriEkle(conn, tx, "Üst Giyim", 0.10m, giyimId, simdi);
            int disGiyimId = KategoriEkle(conn, tx, "Dış Giyim", 0.10m, giyimId, simdi);

            int elektronikId = KategoriEkle(conn, tx, "Elektronik", 0.20m, null, simdi);
            int bilgisayarId = KategoriEkle(conn, tx, "Bilgisayar & Tablet", 0.20m, elektronikId, simdi);
            int sesId = KategoriEkle(conn, tx, "Telefon & Ses", 0.20m, elektronikId, simdi);

            int aksesuarId = KategoriEkle(conn, tx, "Aksesuar", 0.20m, null, simdi);
            int saatId = KategoriEkle(conn, tx, "Saat & Takı", 0.20m, aksesuarId, simdi);
            int cantaId = KategoriEkle(conn, tx, "Çanta", 0.10m, aksesuarId, simdi);

            int evId = KategoriEkle(conn, tx, "Ev & Yaşam", 0.20m, null, simdi);
            int dekorId = KategoriEkle(conn, tx, "Dekorasyon", 0.20m, evId, simdi);

          
            GiyimEkle(conn, tx, "GYM-101", "Kaşmir Yün Trençkot", 4250m, 14, disGiyimId, "M", "Kaşmir Yün", true, simdi);
            GiyimEkle(conn, tx, "GYM-102", "İtalyan Kesim Keten Gömlek", 1150m, 30, ustGiyimId, "L", "Doğal Keten", true, simdi);
            GiyimEkle(conn, tx, "GYM-103", "Oversize Süet Ceket", 3490m, 9, disGiyimId, "S", "Hakiki Süet", true, simdi);
            GiyimEkle(conn, tx, "GYM-104", "Merinos Boğazlı Kazak", 1450m, 22, ustGiyimId, "M", "Merinos Yün", true, simdi);

            ElektronikEkle(conn, tx, "ELK-201", "ProBook Ultra 15 Dizüstü", 34500m, 7, bilgisayarId, "AureliaTech", 24, simdi);
            ElektronikEkle(conn, tx, "ELK-202", "ANC Studio Kablosuz Kulaklık", 4890m, 18, sesId, "SoundCore", 24, simdi);
            ElektronikEkle(conn, tx, "ELK-203", "Akıllı Tablet Pro 11", 18900m, 11, bilgisayarId, "NovaTab", 36, simdi);

            AksesuarEkle(conn, tx, "AKS-301", "Kronograf Altın Kaplama Saat", 6200m, 8, saatId, "Paslanmaz Çelik", "Altın / Siyah", simdi);
            AksesuarEkle(conn, tx, "AKS-302", "El İşçiliği Deri Sırt Çantası", 2750m, 15, cantaId, "Hakiki Deri", "Koyu Kahve", simdi);
            AksesuarEkle(conn, tx, "AKS-303", "Minimalist Polarize Güneş Gözlüğü", 1650m, 25, aksesuarId, "Titanyum", "Antrasit", simdi);

            EvYasamEkle(conn, tx, "EVY-401", "Traverten & Pirinç Masa Lambası", 2350m, 12, dekorId, "Doğal Traverten", simdi);
            EvYasamEkle(conn, tx, "EVY-402", "El Yapımı Mat Seramik Vazo Seti", 980m, 20, dekorId, "Mat Seramik", simdi);

            KuponEkle(conn, tx, "GIYIM20", "Yuzde", "Giyim ve tüm alt kategorilerinde %20 kupon indirimi", 20m, 500m, giyimId, simdi);
            KuponEkle(conn, tx, "KUPON10", "Yuzde", "Tüm sepette geçerli %10 indirim kuponu", 10m, 0m, null, simdi);
            KuponEkle(conn, tx, "HOSGELDIN150", "Sabit", "750 TL ve üzeri alışverişlerde 150 TL indirim", 150m, 750m, null, simdi);
            KuponEkle(conn, tx, "VIP250", "Sabit", "2000 TL ve üzeri alışverişlerde 250 TL özel indirim", 250m, 2000m, null, simdi);
            KuponEkle(conn, tx, "ELEKTRONIK15", "Yuzde", "Elektronik ürünlerinde %15 teknoloji indirimi", 15m, 1000m, elektronikId, simdi);

            tx.Commit();
        }

        private static void KullaniciEkle(SqliteConnection conn, SqliteTransaction tx, string kadi, string sifre, string adSoyad, UyelikTipi tip, string simdi)
        {
            var uye = new Kullanici(kadi, adSoyad, tip);
            uye.SifreBelirle(sifre);

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO Kullanicilar (KullaniciAdi, SifreHash, AdSoyad, UyelikTipi, OlusturmaTarihi) VALUES (@k, @s, @a, @t, @o);";
            cmd.Parameters.AddWithValue("@k", uye.KullaniciAdi);
            cmd.Parameters.AddWithValue("@s", uye.SifreHash);
            cmd.Parameters.AddWithValue("@a", uye.AdSoyad);
            cmd.Parameters.AddWithValue("@t", (int)uye.UyelikTipi);
            cmd.Parameters.AddWithValue("@o", simdi);
            cmd.ExecuteNonQuery();
        }

        private static int KategoriEkle(SqliteConnection conn, SqliteTransaction tx, string ad, decimal kdv, int? ustId, string simdi)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO Kategoriler (Ad, KdvOrani, UstKategoriId, OlusturmaTarihi) VALUES (@a, @k, @u, @o); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@a", ad);
            cmd.Parameters.AddWithValue("@k", (double)kdv);
            cmd.Parameters.AddWithValue("@u", (object?)ustId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@o", simdi);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        private static void GiyimEkle(SqliteConnection conn, SqliteTransaction tx, string kod, string ad, decimal fiyat, int stok, int katId, string beden, string kumas, bool sezonluk, string simdi)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO Urunler (UrunKodu, Ad, TabanFiyat, Stok, KategoriId, UrunTuru, Beden, KumasTuru, SezonlukMu, OlusturmaTarihi)
                                VALUES (@kod, @ad, @fiyat, @stok, @kat, @tur, @beden, @kumas, @sez, @o);";
            cmd.Parameters.AddWithValue("@kod", kod);
            cmd.Parameters.AddWithValue("@ad", ad);
            cmd.Parameters.AddWithValue("@fiyat", (double)fiyat);
            cmd.Parameters.AddWithValue("@stok", stok);
            cmd.Parameters.AddWithValue("@kat", katId);
            cmd.Parameters.AddWithValue("@tur", (int)UrunTuru.Giyim);
            cmd.Parameters.AddWithValue("@beden", beden);
            cmd.Parameters.AddWithValue("@kumas", kumas);
            cmd.Parameters.AddWithValue("@sez", sezonluk ? 1 : 0);
            cmd.Parameters.AddWithValue("@o", simdi);
            cmd.ExecuteNonQuery();
        }

        private static void ElektronikEkle(SqliteConnection conn, SqliteTransaction tx, string kod, string ad, decimal fiyat, int stok, int katId, string marka, int garantiAy, string simdi)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO Urunler (UrunKodu, Ad, TabanFiyat, Stok, KategoriId, UrunTuru, Marka, GarantiAy, OlusturmaTarihi)
                                VALUES (@kod, @ad, @fiyat, @stok, @kat, @tur, @marka, @garanti, @o);";
            cmd.Parameters.AddWithValue("@kod", kod);
            cmd.Parameters.AddWithValue("@ad", ad);
            cmd.Parameters.AddWithValue("@fiyat", (double)fiyat);
            cmd.Parameters.AddWithValue("@stok", stok);
            cmd.Parameters.AddWithValue("@kat", katId);
            cmd.Parameters.AddWithValue("@tur", (int)UrunTuru.Elektronik);
            cmd.Parameters.AddWithValue("@marka", marka);
            cmd.Parameters.AddWithValue("@garanti", garantiAy);
            cmd.Parameters.AddWithValue("@o", simdi);
            cmd.ExecuteNonQuery();
        }

        private static void AksesuarEkle(SqliteConnection conn, SqliteTransaction tx, string kod, string ad, decimal fiyat, int stok, int katId, string materyal, string renk, string simdi)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO Urunler (UrunKodu, Ad, TabanFiyat, Stok, KategoriId, UrunTuru, Materyal, Renk, OlusturmaTarihi)
                                VALUES (@kod, @ad, @fiyat, @stok, @kat, @tur, @mat, @renk, @o);";
            cmd.Parameters.AddWithValue("@kod", kod);
            cmd.Parameters.AddWithValue("@ad", ad);
            cmd.Parameters.AddWithValue("@fiyat", (double)fiyat);
            cmd.Parameters.AddWithValue("@stok", stok);
            cmd.Parameters.AddWithValue("@kat", katId);
            cmd.Parameters.AddWithValue("@tur", (int)UrunTuru.Aksesuar);
            cmd.Parameters.AddWithValue("@mat", materyal);
            cmd.Parameters.AddWithValue("@renk", renk);
            cmd.Parameters.AddWithValue("@o", simdi);
            cmd.ExecuteNonQuery();
        }

        private static void EvYasamEkle(SqliteConnection conn, SqliteTransaction tx, string kod, string ad, decimal fiyat, int stok, int katId, string malzeme, string simdi)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO Urunler (UrunKodu, Ad, TabanFiyat, Stok, KategoriId, UrunTuru, Malzeme, OlusturmaTarihi)
                                VALUES (@kod, @ad, @fiyat, @stok, @kat, @tur, @malz, @o);";
            cmd.Parameters.AddWithValue("@kod", kod);
            cmd.Parameters.AddWithValue("@ad", ad);
            cmd.Parameters.AddWithValue("@fiyat", (double)fiyat);
            cmd.Parameters.AddWithValue("@stok", stok);
            cmd.Parameters.AddWithValue("@kat", katId);
            cmd.Parameters.AddWithValue("@tur", (int)UrunTuru.EvYasam);
            cmd.Parameters.AddWithValue("@malz", malzeme);
            cmd.Parameters.AddWithValue("@o", simdi);
            cmd.ExecuteNonQuery();
        }

        private static void KuponEkle(SqliteConnection conn, SqliteTransaction tx, string kod, string tip, string aciklama, decimal deger, decimal minTutar, int? katId, string simdi)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO Kuponlar (KuralKodu, KuralTipi, Aciklama, Deger, MinimumSepetTutari, HedefKategoriId, SonGecerlilikTarihi, AktifMi, OlusturmaTarihi)
                                VALUES (@kod, @tip, @aciklama, @deger, @min, @kat, @son, 1, @o);";
            cmd.Parameters.AddWithValue("@kod", kod);
            cmd.Parameters.AddWithValue("@tip", tip);
            cmd.Parameters.AddWithValue("@aciklama", aciklama);
            cmd.Parameters.AddWithValue("@deger", (double)deger);
            cmd.Parameters.AddWithValue("@min", (double)minTutar);
            cmd.Parameters.AddWithValue("@kat", (object?)katId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@son", DateTime.Today.AddYears(1).ToString("o"));
            cmd.Parameters.AddWithValue("@o", simdi);
            cmd.ExecuteNonQuery();
        }
    }
}
