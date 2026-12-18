using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;   // JSON kütüphanesi

namespace FinalProjem;

// JSON dosyasına kaydetme ve dosyadan okuma işleri bu sınıfta.
// Böylece pencere kodu (MainWindow) dosya ayrıntılarıyla uğraşmaz.
public static class ProductStore
{
    // Dosya, uygulamanın çalıştığı klasörde durur (bin/Debug/net8.0/urunler.json).
    public static readonly string FilePath =
        Path.Combine(AppContext.BaseDirectory, "urunler.json");

    // "Son hareketler" listesi ayrı bir dosyada tutulur
    public static readonly string LogFilePath =
        Path.Combine(AppContext.BaseDirectory, "hareketler.json");

    private static readonly string BrokenFilePath =
        Path.Combine(AppContext.BaseDirectory, "urunler_bozuk.json");

    // WriteIndented: dosya okunaklı, satır satır yazılır.
    // UnsafeRelaxedJsonEscaping: Türkçe harfler dosyada olduğu gibi görünür.
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // Açılışta çağrılır. Listeyi döndürür; ayrıca ekranda gösterilecek mesajı
    // ve bu mesajın hata olup olmadığını "out" parametreleriyle verir.
    public static List<Product> Load(out string message, out bool isError)
    {
        // 1) Dosya yoksa: boş listeyle başla.
        if (!File.Exists(FilePath))   // Dosya yok mu? (ilk açılış)
        {
            message = "Henüz kayıt dosyası yok. Boş listeyle başlandı, ilk ürününü ekleyebilirsin.";
            isError = false;
            return new List<Product>();
        }

        try
        {
            string json = File.ReadAllText(FilePath);   // Dosyayı yazı olarak okur
            List<Product>? products = JsonSerializer.Deserialize<List<Product>>(json, Options);   // JSON yazısını ürün listesine çevirir (Deserialize)

            // Dosyada sadece "null" yazıyorsa bu da bozuk sayılır.
            if (products == null)
                throw new JsonException("Dosya boş bir değer içeriyor.");

            // Adı boş olan anlamsız kayıtları atla.
            products.RemoveAll(p => p == null || string.IsNullOrWhiteSpace(p.Name));   // Adı boş kayıtları siler

            message = $"{products.Count} ürün urunler.json dosyasından yüklendi.";   // Kaç ürün yüklendiğini mesaj yapar
            isError = false;
            return products;
        }
        catch (JsonException) //json dosyası bozuksa çökmüyor tam olarak bu kısma geliyor
        {
            // 2) Dosya bozuksa: anlaşılır hata göster, eski dosyayı yedekle, boş listeyle başla.
            try
            {
                File.Copy(FilePath, BrokenFilePath, true);   // Bozuk dosyanın yedeğini alır
            }
            catch (IOException)
            {
                // Yedek alınamazsa da uygulama açılmaya devam etsin.
            }

            message = "Kayıt dosyası bozuk olduğu için okunamadı. " +
                      "Eski dosya urunler_bozuk.json adıyla yedeklendi, boş listeyle başlandı.";  //JSON ile yedeklendi
            isError = true;
            return new List<Product>();
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)   // Dosya açılamazsa (izin/erişim hatası)
        {
            message = "Kayıt dosyası açılamadı: " + ex.Message;
            isError = true;
            return new List<Product>();
        }
    }

    // Ekleme, güncelleme ve silmeden sonra çağrılır. Başarılıysa true döner.
    public static bool Save(List<Product> products, out string error)   // Listeyi JSON dosyasına kaydeder
    {
        try
        {
            string json = JsonSerializer.Serialize(products, Options);   // Ürün listesini JSON yazısına çevirir (Serialize)
            File.WriteAllText(FilePath, json);   // JSON yazısını urunler.json dosyasına yazar
            error = "";
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)   // Dosyaya yazılamazsa buraya gelir
        {
            error = "Kayıt dosyaya yazılamadı: " + ex.Message;   // Hata mesajını hazırlar
            return false;
        }
    }

    // Hareket geçmişini okur. Dosya yoksa ya da bozuksa boş liste döner
    // (geçmiş, ürünler kadar önemli olmadığı için burada hata göstermiyoruz).
    public static List<Activity> LoadLog()
    {
        try
        {
            if (!File.Exists(LogFilePath))   // Hareket dosyası yoksa boş liste
                return new List<Activity>();
            string json = File.ReadAllText(LogFilePath);   // Hareket dosyasını okur
            return JsonSerializer.Deserialize<List<Activity>>(json, Options) ?? new List<Activity>();   // JSON'u hareket listesine çevirir
        }
        catch (Exception ex) when (ex is JsonException || ex is IOException || ex is UnauthorizedAccessException)
        {
            return new List<Activity>();
        }
    }

    public static void SaveLog(List<Activity> log)   // Son hareketleri JSON dosyasına kaydeder
    {
        try
        {
            File.WriteAllText(LogFilePath, JsonSerializer.Serialize(log, Options));   // Hareketleri JSON'a çevirip hareketler.json'a yazar
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            // Geçmiş yazılamazsa uygulama çalışmaya devam etsin.
        }
    }
}
