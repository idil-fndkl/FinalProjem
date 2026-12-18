using Avalonia;
using System;

namespace FinalProjem;

class Program
{
    // Başlatma kodu. AppMain çağrılmadan önce Avalonia, üçüncü parti API'ler veya
    // SynchronizationContext'e bağlı herhangi bir kod kullanma: henüz başlatılmamış şeyler var
    // ve işler bozulabilir.

    [STAThread]
    public static void Main(string[] args)
    {
        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            // Beklenmeyen bir hata olursa ayrıntısı hata_kaydi.txt dosyasına yazılır
            System.IO.File.WriteAllText(
                System.IO.Path.Combine(AppContext.BaseDirectory, "hata_kaydi.txt"),
                DateTime.Now + "\n" + ex);
            throw;
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
