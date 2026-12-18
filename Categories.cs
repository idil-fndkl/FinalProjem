using System.Collections.Generic;
using System.Linq;

namespace FinalProjem;

// Kategoriler ve açıldıktan sonraki TAHMİNİ dayanma süreleri (gün).
// Kullanıcı kategori seçince süre kutusu bu değerle otomatik dolar,
// ama kullanıcı isterse elle değiştirebilir.
public static class Categories
{
    public static readonly Dictionary<string, int> DefaultShelfDays = new()
    {
        { "Süt", 10 },
        { "Yoğurt", 5 },
        { "Peynir", 7 },
        { "Salça", 7 },
        { "Sos", 30 },
        { "Et / Tavuk", 2 },
        { "Meyve suyu", 5 },
        { "Şarküteri", 4 },
        { "Hazır yemek", 3 },
        { "Diğer", 7 }
    };

    // "Bugün ne pişirsem?" kartı için kategoriye göre basit yemek önerileri
    public static readonly Dictionary<string, string> Suggestions = new()
    {
        { "Süt", "sütlaç, muhallebi ya da pankek" },
        { "Yoğurt", "cacık, yoğurtlu makarna ya da ayran" },
        { "Peynir", "menemen, peynirli omlet ya da tost" },
        { "Salça", "mercimek çorbası ya da kuru fasulye" },
        { "Sos", "soslu makarna ya da tavuk sote" },
        { "Et / Tavuk", "tavuk sote, köfte ya da fırında et" },
        { "Meyve suyu", "smoothie ya da meyveli soğuk içecek" },
        { "Şarküteri", "sucuklu yumurta ya da kaşarlı tost" },
        { "Hazır yemek", "akşam yemeğinde ısıtıp tüketmek" },
        { "Diğer", "dolaptakilerle karışık bir tava yemeği" }
    };

    // Ayrıntı panelindeki "Saklama ipucu" kartı için genel öneriler
    public static readonly Dictionary<string, string> StorageTips = new()
    {
        { "Süt", "Kapak rafı yerine buzdolabının iç kısmında sakla; orası daha soğuktur. Kapağını sıkıca kapat." },
        { "Yoğurt", "Her seferinde temiz kaşık kullan, kenarları silip kapağını kapat." },
        { "Peynir", "Kendi salamurasında ya da hava almayan bir kapta sakla, kurumasını önle." },
        { "Salça", "Yüzeyine ince bir kat zeytinyağı dökersen daha uzun dayanır. Temiz kaşık kullan." },
        { "Sos", "Ağzını silip kapağını sıkıca kapat. Mayonezli soslar daha hassastır." },
        { "Et / Tavuk", "En alt rafta, sızdırmaz bir kapta sakla ki diğer ürünlere damlamasın." },
        { "Meyve suyu", "Açıldıktan sonra buzdolabında tut; şişeden değil bardağa dökerek iç." },
        { "Şarküteri", "Ambalajını hava almayacak şekilde kapat ya da streç filme sar." },
        { "Hazır yemek", "Oda sıcaklığında 2 saatten fazla bekletme, bir kez ısıttığını tekrar ısıtma." },
        { "Diğer", "Ürün etiketindeki \"açıldıktan sonra\" talimatına göz at." }
    };

    // ComboBox'larda gösterilecek kategori adları
    public static List<string> Names => DefaultShelfDays.Keys.ToList();
}

// Pano sayfasındaki "Kategorilere göre" çubukları için küçük yardımcı sınıf
public class CategoryCount
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
    public double Percent { get; set; }   // En kalabalık kategoriye göre yüzde (çubuğun uzunluğu)
    public string CountText => $"{Count} ürün";
}
