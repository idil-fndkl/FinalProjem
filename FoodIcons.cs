using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace FinalProjem;

// Ürünün sevimli çizimini seçer ve yükler (Assets/food klasöründeki PNG dosyaları).
// Her çizimin bir de gözleri kapalı "_blink" hali vardır (göz kırpma animasyonu için).
//
// Seçim sırası:
// 1) Ürün adında bilinen bir kelime varsa ona özel çizim ("kaşar" → kasar, "mayonez" → mayonez)
// 2) Yoksa kategorinin çizimlerinden biri; ad farklıysa çoğunlukla farklı çizim gelir
public static class FoodIcons
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    // (adın içinde geçmesi gereken kelimeler, çizim dosyası). Yukarıdan aşağı ilk eşleşen kullanılır.
    private static readonly (string[] Words, string File)[] Keywords =
    {
        (new[] { "ayran" }, "ayran"), (new[] { "kefir" }, "ayran"), (new[] { "krema" }, "krema"),
        (new[] { "süzme" }, "suzme"), (new[] { "yoğurt", "kg" }, "yogurtkova"),
        (new[] { "labne" }, "labne"), (new[] { "lor" }, "lor"), (new[] { "beyaz peynir" }, "beyaz"),
        (new[] { "kaşar" }, "kasar"),
        (new[] { "biber salça" }, "biber"), (new[] { "salça" }, "salca"),
        (new[] { "ketçap" }, "ketcap"), (new[] { "mayonez" }, "mayonez"),
        (new[] { "barbekü" }, "bbq"), (new[] { "hardal" }, "hardal"),
        (new[] { "kıyma" }, "kiyma"), (new[] { "köfte" }, "kiyma"), (new[] { "tavuk" }, "tavuk"),
        (new[] { "biftek" }, "biftek"), (new[] { "bonfile" }, "biftek"), (new[] { "antrikot" }, "biftek"),
        (new[] { "portakal" }, "portakal"), (new[] { "vişne" }, "visne"), (new[] { "elma" }, "elma"),
        (new[] { "sucuk" }, "sucuk"), (new[] { "salam" }, "salam"),
        (new[] { "hindi" }, "hindi"), (new[] { "füme" }, "hindi"), (new[] { "jambon" }, "hindi"),
        (new[] { "çorba" }, "corba"), (new[] { "makarna" }, "makarna"), (new[] { "pilav" }, "yemekkabi"),
        (new[] { "süt" }, "sut"), (new[] { "yoğurt" }, "yogurt"), (new[] { "peynir" }, "kasar")
    };

    // Ada özel çizim yoksa kategorinin çizimleri arasından seçilir
    private static readonly Dictionary<string, string[]> CategoryIcons = new()
    {
        { "Süt", new[] { "sut", "ayran", "krema" } },
        { "Yoğurt", new[] { "yogurt", "suzme", "yogurtkova" } },
        { "Peynir", new[] { "kasar", "beyaz", "lor", "labne" } },
        { "Salça", new[] { "salca", "biber" } },
        { "Sos", new[] { "ketcap", "mayonez", "bbq", "hardal" } },
        { "Et / Tavuk", new[] { "tavuk", "kiyma", "biftek" } },
        { "Meyve suyu", new[] { "portakal", "visne", "elma" } },
        { "Şarküteri", new[] { "sucuk", "salam", "hindi" } },
        { "Hazır yemek", new[] { "corba", "makarna", "yemekkabi" } },
        { "Diğer", new[] { "diger" } }
    };

    private static readonly Dictionary<string, Bitmap> Cache = new();

    // Normal çizim
    public static IImage Get(string name, string category) => Load(PickFile(name, category));

    // Gözleri kapalı çizim (göz kırpma için)
    public static IImage GetBlink(string name, string category) => Load(PickFile(name, category) + "_blink");

    // Formdaki önizleme gibi, sadece kategoriye göre çizim
    public static IImage ForCategory(string category) => Get("", category);

    private static string PickFile(string name, string category)
    {
        string lowerName = name.ToLower(Turkish);

        foreach (var (words, file) in Keywords)
        {
            bool allFound = true;
            foreach (string word in words)
            {
                if (!lowerName.Contains(word))
                    allFound = false;
            }
            if (allFound)
                return file;
        }

        if (!CategoryIcons.TryGetValue(category, out string[]? files))
            files = CategoryIcons["Diğer"];

        // Aynı ad hep aynı çizimi alsın diye addan sabit bir sayı üretip seçiyoruz
        int hash = 0;
        foreach (char ch in name)
            hash = (hash * 31 + ch) & 0x7FFFFFFF;
        return files[hash % files.Length];
    }

    private static Bitmap Load(string file)
    {
        if (!Cache.TryGetValue(file, out Bitmap? bitmap))
        {
            var uri = new Uri($"avares://FinalProjem/Assets/food/{file}.png");
            bitmap = new Bitmap(AssetLoader.Open(uri));
            Cache[file] = bitmap;   // bir kez yükle, sonra hep buradan ver
        }
        return bitmap;
    }
}
