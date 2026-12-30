using System;
using System.Collections.Generic;
using System.Linq;
using KatalogFiyatMotoru.Exceptions;
using KatalogFiyatMotoru.Interfaces;
using KatalogFiyatMotoru.Models;
using Microsoft.Data.Sqlite;

namespace KatalogFiyatMotoru.Data
{
    internal sealed class KullaniciDeposu : IDepo<Kullanici>
    {
        private readonly VeritabaniBaglantisi _db;

        public KullaniciDeposu(VeritabaniBaglantisi db) => _db = db;

        public List<Kullanici> TumunuGetir()
        {
            var liste = new List<Kullanici>();
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, KullaniciAdi, SifreHash, AdSoyad, UyelikTipi, OlusturmaTarihi FROM Kullanicilar ORDER BY Id;";
            using SqliteDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                liste.Add(SatirdanOku(r));
            }
            return liste;
        }

        public Kullanici? IdIleGetir(int id)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, KullaniciAdi, SifreHash, AdSoyad, UyelikTipi, OlusturmaTarihi FROM Kullanicilar WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", id);
            using SqliteDataReader r = cmd.ExecuteReader();
            return r.Read() ? SatirdanOku(r) : null;
        }

        public Kullanici? KullaniciAdiIleGetir(string kullaniciAdi)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, KullaniciAdi, SifreHash, AdSoyad, UyelikTipi, OlusturmaTarihi FROM Kullanicilar WHERE KullaniciAdi = @k;";
            cmd.Parameters.AddWithValue("@k", kullaniciAdi.Trim().ToLowerInvariant());
            using SqliteDataReader r = cmd.ExecuteReader();
            return r.Read() ? SatirdanOku(r) : null;
        }

        public int Ekle(Kullanici varlik)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO Kullanicilar (KullaniciAdi, SifreHash, AdSoyad, UyelikTipi, OlusturmaTarihi)
                                VALUES (@k, @s, @a, @t, @o);
                                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@k", varlik.KullaniciAdi);
            cmd.Parameters.AddWithValue("@s", varlik.SifreHash);
            cmd.Parameters.AddWithValue("@a", varlik.AdSoyad);
            cmd.Parameters.AddWithValue("@t", (int)varlik.UyelikTipi);
            cmd.Parameters.AddWithValue("@o", varlik.OlusturmaTarihi.ToString("o"));
            int yeniId = Convert.ToInt32(cmd.ExecuteScalar());
            varlik.Id = yeniId;
            return yeniId;
        }

        public bool Guncelle(Kullanici varlik)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Kullanicilar SET AdSoyad = @a, UyelikTipi = @t WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@a", varlik.AdSoyad);
            cmd.Parameters.AddWithValue("@t", (int)varlik.UyelikTipi);
            cmd.Parameters.AddWithValue("@id", varlik.Id);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Sil(int id)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Kullanicilar WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }

        private static Kullanici SatirdanOku(SqliteDataReader r)
        {
            var k = new Kullanici(
                r.GetString(1),
                r.GetString(3),
                (UyelikTipi)r.GetInt32(4),
                r.GetString(2))
            {
                Id = r.GetInt32(0),
                OlusturmaTarihi = DateTime.Parse(r.GetString(5))
            };
            return k;
        }
    }

    internal sealed class KategoriDeposu : IDepo<Kategori>
    {
        private readonly VeritabaniBaglantisi _db;

        public KategoriDeposu(VeritabaniBaglantisi db) => _db = db;

        public List<Kategori> TumunuGetir()
        {
            var liste = new List<Kategori>();
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Ad, KdvOrani, UstKategoriId, OlusturmaTarihi FROM Kategoriler ORDER BY Id;";
            using SqliteDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                var kat = new Kategori(
                    r.GetString(1),
                    Convert.ToDecimal(r.GetDouble(2)),
                    r.IsDBNull(3) ? null : r.GetInt32(3))
                {
                    Id = r.GetInt32(0),
                    OlusturmaTarihi = DateTime.Parse(r.GetString(4))
                };
                liste.Add(kat);
            }

            // Üst kategori referanslarını bağla (Hiyerarşi ağacı)
            var harita = liste.ToDictionary(x => x.Id);
            foreach (Kategori k in liste)
            {
                if (k.UstKategoriId.HasValue && harita.TryGetValue(k.UstKategoriId.Value, out Kategori? ust))
                {
                    k.UstKategori = ust;
                }
            }

            return liste;
        }

        public Kategori? IdIleGetir(int id) => TumunuGetir().FirstOrDefault(k => k.Id == id);

        public int Ekle(Kategori varlik)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO Kategoriler (Ad, KdvOrani, UstKategoriId, OlusturmaTarihi)
                                VALUES (@a, @k, @u, @o); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@a", varlik.Ad);
            cmd.Parameters.AddWithValue("@k", (double)varlik.KdvOrani);
            cmd.Parameters.AddWithValue("@u", (object?)varlik.UstKategoriId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@o", varlik.OlusturmaTarihi.ToString("o"));
            int yeniId = Convert.ToInt32(cmd.ExecuteScalar());
            varlik.Id = yeniId;
            return yeniId;
        }

        public bool Guncelle(Kategori varlik)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Kategoriler SET Ad = @a, KdvOrani = @k, UstKategoriId = @u WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@a", varlik.Ad);
            cmd.Parameters.AddWithValue("@k", (double)varlik.KdvOrani);
            cmd.Parameters.AddWithValue("@u", (object?)varlik.UstKategoriId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@id", varlik.Id);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Sil(int id)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Kategoriler WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
    }

    internal sealed class UrunDeposu : IDepo<TemelUrun>
    {
        private readonly VeritabaniBaglantisi _db;
        private readonly KategoriDeposu _kategoriDeposu;

        public UrunDeposu(VeritabaniBaglantisi db)
        {
            _db = db;
            _kategoriDeposu = new KategoriDeposu(db);
        }

        public List<TemelUrun> TumunuGetir()
        {
            Dictionary<int, Kategori> kategoriler = _kategoriDeposu.TumunuGetir().ToDictionary(k => k.Id);
            var urunler = new List<TemelUrun>();

            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"SELECT Id, UrunKodu, Ad, TabanFiyat, Stok, KategoriId, UrunTuru,
                                       Beden, KumasTuru, SezonlukMu, Marka, GarantiAy, Materyal, Renk, Malzeme, OlusturmaTarihi
                                FROM Urunler ORDER BY Id;";
            using SqliteDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                urunler.Add(SatirdanPolimorfikUrunOlustur(r, kategoriler));
            }
            return urunler;
        }

        public TemelUrun? IdIleGetir(int id)
        {
            return TumunuGetir().FirstOrDefault(u => u.Id == id);
        }

        public int Ekle(TemelUrun varlik)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO Urunler
                (UrunKodu, Ad, TabanFiyat, Stok, KategoriId, UrunTuru, Beden, KumasTuru, SezonlukMu, Marka, GarantiAy, Materyal, Renk, Malzeme, OlusturmaTarihi)
                VALUES (@kod, @ad, @fiyat, @stok, @kat, @tur, @beden, @kumas, @sez, @marka, @garanti, @mat, @renk, @malz, @o);
                SELECT last_insert_rowid();";
            ParametreleriDoldur(cmd, varlik);
            int id = Convert.ToInt32(cmd.ExecuteScalar());
            varlik.Id = id;
            return id;
        }

        public bool Guncelle(TemelUrun varlik)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"UPDATE Urunler SET
                UrunKodu = @kod, Ad = @ad, TabanFiyat = @fiyat, Stok = @stok, KategoriId = @kat, UrunTuru = @tur,
                Beden = @beden, KumasTuru = @kumas, SezonlukMu = @sez, Marka = @marka, GarantiAy = @garanti,
                Materyal = @mat, Renk = @renk, Malzeme = @malz
                WHERE Id = @id;";
            ParametreleriDoldur(cmd, varlik);
            cmd.Parameters.AddWithValue("@id", varlik.Id);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Sil(int id)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Urunler WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }

        private static void ParametreleriDoldur(SqliteCommand cmd, TemelUrun varlik)
        {
            cmd.Parameters.AddWithValue("@kod", varlik.UrunKodu);
            cmd.Parameters.AddWithValue("@ad", varlik.Ad);
            cmd.Parameters.AddWithValue("@fiyat", (double)varlik.TabanFiyat);
            cmd.Parameters.AddWithValue("@stok", varlik.Stok);
            cmd.Parameters.AddWithValue("@kat", varlik.KategoriId);
            cmd.Parameters.AddWithValue("@tur", (int)varlik.Tur);
            cmd.Parameters.AddWithValue("@o", varlik.OlusturmaTarihi.ToString("o"));

            var giyim = varlik as GiyimUrunu;
            var elk = varlik as ElektronikUrun;
            var aks = varlik as AksesuarUrunu;
            var ev = varlik as EvYasamUrunu;

            cmd.Parameters.AddWithValue("@beden", (object?)giyim?.Beden ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@kumas", (object?)giyim?.KumasTuru ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@sez", giyim != null && giyim.SezonlukMu ? 1 : 0);
            cmd.Parameters.AddWithValue("@marka", (object?)elk?.Marka ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@garanti", elk != null ? elk.GarantiAy : DBNull.Value);
            cmd.Parameters.AddWithValue("@mat", (object?)aks?.Materyal ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@renk", (object?)aks?.Renk ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@malz", (object?)ev?.Malzeme ?? DBNull.Value);
        }

        private static TemelUrun SatirdanPolimorfikUrunOlustur(SqliteDataReader r, Dictionary<int, Kategori> kategoriler)
        {
            int id = r.GetInt32(0);
            string kod = r.GetString(1);
            string ad = r.GetString(2);
            decimal fiyat = Convert.ToDecimal(r.GetDouble(3));
            int stok = r.GetInt32(4);
            int katId = r.GetInt32(5);
            UrunTuru tur = (UrunTuru)r.GetInt32(6);
            kategoriler.TryGetValue(katId, out Kategori? kat);

            TemelUrun urun = tur switch
            {
                UrunTuru.Giyim => new GiyimUrunu(
                    kod, ad, fiyat, stok, katId,
                    r.IsDBNull(7) ? "M" : r.GetString(7),
                    r.IsDBNull(8) ? "Pamuk" : r.GetString(8),
                    r.GetInt32(9) == 1,
                    kat),
                UrunTuru.Elektronik => new ElektronikUrun(
                    kod, ad, fiyat, stok, katId,
                    r.IsDBNull(10) ? "Genel" : r.GetString(10),
                    r.IsDBNull(11) ? 24 : r.GetInt32(11),
                    kat),
                UrunTuru.Aksesuar => new AksesuarUrunu(
                    kod, ad, fiyat, stok, katId,
                    r.IsDBNull(12) ? "Deri" : r.GetString(12),
                    r.IsDBNull(13) ? "Siyah" : r.GetString(13),
                    kat),
                _ => new EvYasamUrunu(
                    kod, ad, fiyat, stok, katId,
                    r.IsDBNull(14) ? "Seramik" : r.GetString(14),
                    kat)
            };

            urun.Id = id;
            urun.OlusturmaTarihi = DateTime.Parse(r.GetString(15));
            return urun;
        }
    }

    internal sealed class KuponDeposu : IDepo<IndirimKurali>
    {
        private readonly VeritabaniBaglantisi _db;
        private readonly KategoriDeposu _kategoriDeposu;

        public KuponDeposu(VeritabaniBaglantisi db)
        {
            _db = db;
            _kategoriDeposu = new KategoriDeposu(db);
        }

        public List<IndirimKurali> TumunuGetir()
        {
            Dictionary<int, Kategori> kategoriler = _kategoriDeposu.TumunuGetir().ToDictionary(k => k.Id);
            var liste = new List<IndirimKurali>();

            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"SELECT Id, KuralKodu, KuralTipi, Aciklama, Deger, MinimumSepetTutari, HedefKategoriId, SonGecerlilikTarihi, AktifMi, OlusturmaTarihi
                                FROM Kuponlar ORDER BY Id;";
            using SqliteDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                int id = r.GetInt32(0);
                string kod = r.GetString(1);
                string tip = r.GetString(2);
                string aciklama = r.GetString(3);
                decimal deger = Convert.ToDecimal(r.GetDouble(4));
                decimal minTutar = Convert.ToDecimal(r.GetDouble(5));
                int? katId = r.IsDBNull(6) ? null : r.GetInt32(6);
                DateTime sonTarih = DateTime.Parse(r.GetString(7));
                bool aktif = r.GetInt32(8) == 1;

                IndirimKurali kural = tip == "Yuzde"
                    ? new YuzdeKupon(kod, aciklama, deger, minTutar, katId, sonTarih, aktif)
                    : new SabitTutarKupon(kod, aciklama, deger, minTutar, katId, sonTarih, aktif);

                kural.Id = id;
                kural.OlusturmaTarihi = DateTime.Parse(r.GetString(9));
                if (katId.HasValue && kategoriler.TryGetValue(katId.Value, out Kategori? kat))
                {
                    kural.HedefKategoriAdi = kat.Ad;
                }
                liste.Add(kural);
            }
            return liste;
        }

        public IndirimKurali? IdIleGetir(int id) => TumunuGetir().FirstOrDefault(k => k.Id == id);

        public IndirimKurali? KodIleGetir(string kod)
        {
            string temizKod = kod.Trim().ToUpperInvariant();
            return TumunuGetir().FirstOrDefault(k => k.KuralKodu == temizKod);
        }

        public int Ekle(IndirimKurali varlik)
        {
            decimal deger = varlik switch
            {
                YuzdeKupon y => y.IndirimYuzdesi,
                SabitTutarKupon s => s.IndirimTutari,
                _ => throw new ArgumentException("Yalnızca Yüzde veya Sabit kupon kaydedilebilir.")
            };

            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO Kuponlar (KuralKodu, KuralTipi, Aciklama, Deger, MinimumSepetTutari, HedefKategoriId, SonGecerlilikTarihi, AktifMi, OlusturmaTarihi)
                                VALUES (@kod, @tip, @aciklama, @deger, @min, @kat, @son, @aktif, @o);
                                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@kod", varlik.KuralKodu);
            cmd.Parameters.AddWithValue("@tip", varlik is YuzdeKupon ? "Yuzde" : "Sabit");
            cmd.Parameters.AddWithValue("@aciklama", varlik.Aciklama);
            cmd.Parameters.AddWithValue("@deger", (double)deger);
            cmd.Parameters.AddWithValue("@min", (double)varlik.MinimumSepetTutari);
            cmd.Parameters.AddWithValue("@kat", (object?)varlik.HedefKategoriId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@son", varlik.SonGecerlilikTarihi.ToString("o"));
            cmd.Parameters.AddWithValue("@aktif", varlik.AktifMi ? 1 : 0);
            cmd.Parameters.AddWithValue("@o", varlik.OlusturmaTarihi.ToString("o"));
            int yeniId = Convert.ToInt32(cmd.ExecuteScalar());
            varlik.Id = yeniId;
            return yeniId;
        }

        public bool Guncelle(IndirimKurali varlik)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Kuponlar SET Aciklama = @aciklama, MinimumSepetTutari = @min, AktifMi = @aktif WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@aciklama", varlik.Aciklama);
            cmd.Parameters.AddWithValue("@min", (double)varlik.MinimumSepetTutari);
            cmd.Parameters.AddWithValue("@aktif", varlik.AktifMi ? 1 : 0);
            cmd.Parameters.AddWithValue("@id", varlik.Id);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Sil(int id)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Kuponlar WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
    }

    internal sealed class SiparisDeposu
    {
        private readonly VeritabaniBaglantisi _db;

        public SiparisDeposu(VeritabaniBaglantisi db) => _db = db;

        public Siparis SiparisiKaydetVeStokDus(Siparis siparis)
        {
            using SqliteConnection conn = _db.BaglantiAc();
            using SqliteTransaction tx = conn.BeginTransaction();

            try
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = @"INSERT INTO Siparisler
                        (SiparisNo, KullaniciId, KullaniciAdSoyad, Sezon, UygulananKuponKodu, OdemeYontemi, TeslimatNotu,
                         ListeToplami, ToplamIndirim, KdvTutari, GenelToplam, OlusturmaTarihi)
                        VALUES (@no, @uid, @uad, @sezon, @kupon, @odeme, @not, @liste, @ind, @kdv, @genel, @o);
                        SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@no", siparis.SiparisNo);
                    cmd.Parameters.AddWithValue("@uid", siparis.KullaniciId);
                    cmd.Parameters.AddWithValue("@uad", siparis.KullaniciAdSoyad);
                    cmd.Parameters.AddWithValue("@sezon", (int)siparis.Sezon);
                    cmd.Parameters.AddWithValue("@kupon", (object?)siparis.UygulananKuponKodu ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@odeme", siparis.OdemeYontemi);
                    cmd.Parameters.AddWithValue("@not", siparis.TeslimatNotu);
                    cmd.Parameters.AddWithValue("@liste", (double)siparis.ListeToplami);
                    cmd.Parameters.AddWithValue("@ind", (double)siparis.ToplamIndirim);
                    cmd.Parameters.AddWithValue("@kdv", (double)siparis.KdvTutari);
                    cmd.Parameters.AddWithValue("@genel", (double)siparis.GenelToplam);
                    cmd.Parameters.AddWithValue("@o", siparis.OlusturmaTarihi.ToString("o"));
                    siparis.Id = Convert.ToInt32(cmd.ExecuteScalar());
                }

                foreach (SiparisDetay d in siparis.Detaylar)
                {
                    // Atomik stok kontrolü ve düşümü
                    using (var stokKontrol = conn.CreateCommand())
                    {
                        stokKontrol.Transaction = tx;
                        stokKontrol.CommandText = "SELECT Stok FROM Urunler WHERE Id = @uid;";
                        stokKontrol.Parameters.AddWithValue("@uid", d.UrunId);
                        int mevcutStok = Convert.ToInt32(stokKontrol.ExecuteScalar() ?? 0);
                        if (mevcutStok < d.Adet)
                        {
                            throw new YetersizStokException(mevcutStok, d.Adet, $"'{d.UrunAdi}' için yeterli stok kalmadı (Mevcut: {mevcutStok}).");
                        }
                    }

                    using (var stokDus = conn.CreateCommand())
                    {
                        stokDus.Transaction = tx;
                        stokDus.CommandText = "UPDATE Urunler SET Stok = Stok - @adet WHERE Id = @uid;";
                        stokDus.Parameters.AddWithValue("@adet", d.Adet);
                        stokDus.Parameters.AddWithValue("@uid", d.UrunId);
                        stokDus.ExecuteNonQuery();
                    }

                    using (var detayCmd = conn.CreateCommand())
                    {
                        detayCmd.Transaction = tx;
                        detayCmd.CommandText = @"INSERT INTO SiparisDetaylari
                            (SiparisId, UrunId, UrunAdi, Adet, BirimListeFiyat, DinamikBirimFiyat, SatirToplam)
                            VALUES (@sid, @uid, @uad, @adet, @liste, @dinamik, @toplam);
                            SELECT last_insert_rowid();";
                        detayCmd.Parameters.AddWithValue("@sid", siparis.Id);
                        detayCmd.Parameters.AddWithValue("@uid", d.UrunId);
                        detayCmd.Parameters.AddWithValue("@uad", d.UrunAdi);
                        detayCmd.Parameters.AddWithValue("@adet", d.Adet);
                        detayCmd.Parameters.AddWithValue("@liste", (double)d.BirimListeFiyat);
                        detayCmd.Parameters.AddWithValue("@dinamik", (double)d.DinamikBirimFiyat);
                        detayCmd.Parameters.AddWithValue("@toplam", (double)d.SatirToplam);
                        d.SiparisId = siparis.Id;
                        d.Id = Convert.ToInt32(detayCmd.ExecuteScalar());
                    }
                }

                tx.Commit();
                return siparis;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public List<Siparis> KullaniciSiparisleriniGetir(int? kullaniciId = null)
        {
            var siparisler = new List<Siparis>();
            using SqliteConnection conn = _db.BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = kullaniciId.HasValue
                ? @"SELECT Id, SiparisNo, KullaniciId, KullaniciAdSoyad, Sezon, UygulananKuponKodu, OdemeYontemi, TeslimatNotu,
                           ListeToplami, ToplamIndirim, KdvTutari, GenelToplam, OlusturmaTarihi
                    FROM Siparisler WHERE KullaniciId = @uid ORDER BY Id DESC;"
                : @"SELECT Id, SiparisNo, KullaniciId, KullaniciAdSoyad, Sezon, UygulananKuponKodu, OdemeYontemi, TeslimatNotu,
                           ListeToplami, ToplamIndirim, KdvTutari, GenelToplam, OlusturmaTarihi
                    FROM Siparisler ORDER BY Id DESC;";

            if (kullaniciId.HasValue)
            {
                cmd.Parameters.AddWithValue("@uid", kullaniciId.Value);
            }

            using SqliteDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                siparisler.Add(new Siparis
                {
                    Id = r.GetInt32(0),
                    SiparisNo = r.GetString(1),
                    KullaniciId = r.GetInt32(2),
                    KullaniciAdSoyad = r.GetString(3),
                    Sezon = (SezonTipi)r.GetInt32(4),
                    UygulananKuponKodu = r.IsDBNull(5) ? null : r.GetString(5),
                    OdemeYontemi = r.GetString(6),
                    TeslimatNotu = r.IsDBNull(7) ? string.Empty : r.GetString(7),
                    ListeToplami = Convert.ToDecimal(r.GetDouble(8)),
                    ToplamIndirim = Convert.ToDecimal(r.GetDouble(9)),
                    KdvTutari = Convert.ToDecimal(r.GetDouble(10)),
                    GenelToplam = Convert.ToDecimal(r.GetDouble(11)),
                    OlusturmaTarihi = DateTime.Parse(r.GetString(12))
                });
            }
            return siparisler;
        }
    }
}
