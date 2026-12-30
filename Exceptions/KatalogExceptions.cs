using System;

namespace KatalogFiyatMotoru.Exceptions
{
  
    public abstract class KatalogUygulamaException : Exception
    {
        public string HataKodu { get; }

        protected KatalogUygulamaException(string hataKodu, string mesaj, Exception? icHata = null)
            : base(mesaj, icHata)
        {
            HataKodu = hataKodu;
        }
    }

    
    public sealed class KimlikDogrulamaException : KatalogUygulamaException
    {
        public KimlikDogrulamaException(string mesaj)
            : base("AUTH_ERR", mesaj)
        {
        }
    }

    
    public sealed class GecersizFiyatException : KatalogUygulamaException
    {
        public decimal HataliDeger { get; }

        public GecersizFiyatException(decimal hataliDeger, string mesaj)
            : base("PRICE_ERR", mesaj)
        {
            HataliDeger = hataliDeger;
        }
    }

   
    public sealed class YetersizStokException : KatalogUygulamaException
    {
        public int MevcutStok { get; }
        public int IstenenAdet { get; }

        public YetersizStokException(int mevcutStok, int istenenAdet, string mesaj)
            : base("STOCK_ERR", mesaj)
        {
            MevcutStok = mevcutStok;
            IstenenAdet = istenenAdet;
        }
    }

   
    public sealed class GecersizKuponException : KatalogUygulamaException
    {
        public string KuponKodu { get; }

        public GecersizKuponException(string kuponKodu, string mesaj)
            : base("COUPON_ERR", mesaj)
        {
            KuponKodu = kuponKodu;
        }
    }
}
