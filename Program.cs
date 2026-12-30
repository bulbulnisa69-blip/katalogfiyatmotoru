using System;
using System.Windows.Forms;
using KatalogFiyatMotoru.Services;
using KatalogFiyatMotoru.UI;

namespace KatalogFiyatMotoru
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();

            try
            {
                var motor = new FiyatlandirmaMotoru();

                while (true)
                {
                    using var girisFormu = new LoginForm(motor);
                    if (girisFormu.ShowDialog() != DialogResult.OK || girisFormu.GirisYapanKullanici == null)
                    {
                        break;
                    }

                    using var katalogFormu = new CatalogForm(motor, girisFormu.GirisYapanKullanici);
                    Application.Run(katalogFormu);

                    if (!katalogFormu.OturumKapatildi)
                    {
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Uygulama başlatılırken kritik bir hata oluştu:\n{ex.Message}",
                    "Kritik Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
