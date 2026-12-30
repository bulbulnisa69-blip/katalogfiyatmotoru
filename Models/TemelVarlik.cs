using System;

namespace KatalogFiyatMotoru.Models
{
    
    public abstract class TemelVarlik
    {
        private int _id;
        private DateTime _olusturmaTarihi;

        protected TemelVarlik()
        {
            _olusturmaTarihi = DateTime.Now;
        }

        public int Id
        {
            get => _id;
            internal set => _id = value >= 0 ? value : 0;
        }

        public DateTime OlusturmaTarihi
        {
            get => _olusturmaTarihi;
            protected internal set => _olusturmaTarihi = value;
        }

        public abstract string OzetBilgiGetir();

        
        protected static string MetinDogrula(string? deger, string alanAdi)
        {
            if (string.IsNullOrWhiteSpace(deger))
            {
                throw new ArgumentException($"{alanAdi} alanı boş bırakılamaz.");
            }
            return deger.Trim();
        }
    }
}
