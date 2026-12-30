using System.Collections.Generic;
using KatalogFiyatMotoru.Models;

namespace KatalogFiyatMotoru.Interfaces
{
 
    public interface IFiyatlandirilabilir
    {
        decimal NihaiBirimFiyatHesapla(int adet, Kullanici? uye, SezonTipi aktifSezon);
        string FiyatAciklamasiGetir(int adet, Kullanici? uye, SezonTipi aktifSezon);
    }

  
    public interface IKampanyaKurali
    {
        string KuralKodu { get; }
        string Aciklama { get; }
        bool UygulanabilirMi(Sepet sepet, out string bilgiMesaji);
        decimal IndirimHesapla(Sepet sepet);
    }

 
    public interface IDepo<T> where T : TemelVarlik
    {
        List<T> TumunuGetir();
        T? IdIleGetir(int id);
        int Ekle(T varlik);
        bool Guncelle(T varlik);
        bool Sil(int id);
    }
}
