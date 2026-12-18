using System;
using System.Globalization;
using System.Linq;
using System.Text.Json.Serialization;   // JsonIgnore etiketi için JSON kütüphanesi
using Avalonia.Media;

namespace FinalProjem;

// Bir kayıt = açılmış bir ürün.
// Üstteki 6 özellik kullanıcının girdiği bilgilerdir ve JSON dosyasına bunlar yazılır.
// [JsonIgnore] olan özellikler ise bu bilgilerden HESAPLANIR, dosyaya yazılmaz.
public class Product
{
    public string Name { get; set; } = "";          // Ürün adı (zorunlu)
    public string Category { get; set; } = "";      // Süt, peynir, sos... (filtrede kullanılır)
    public DateTime OpenedDate { get; set; }        // Paketin açıldığı gün
    public int ShelfDays { get; set; }              // Açıldıktan sonra kaç gün dayanır
    public DateTime? PackageExpiry { get; set; }    // Paketteki tarih. "?" = boş bırakılabilir
    public bool Finished { get; set; }              // Ürün tüketilip bitti mi?
    public bool Discarded { get; set; }             // Ürün bozulduğu için atıldı mı?
    public decimal? Price { get; set; }             // Fiyat (₺), isteğe bağlı

    // Bitti ya da atıldı: artık dolapta değil
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public bool IsClosed => Finished || Discarded;

    // Açılış tarihine göre bitiş: açılış + dayanma süresi
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public DateTime OpenExpiry => OpenedDate.Date.AddDays(ShelfDays);

    // Paket tarihi, açılışa göre hesaplanan tarihten daha önce mi?
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public bool PackageDateIsEarlier =>
        PackageExpiry.HasValue && PackageExpiry.Value.Date < OpenExpiry;

    // PROJENİN ANA FİKRİ: asıl bitiş tarihi, iki tarihten hangisi önce gelirse odur.
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public DateTime RealExpiry
    {
        get
        {
            if (PackageDateIsEarlier)
                return PackageExpiry!.Value.Date;
            return OpenExpiry;
        }
    }

    // Bugünden asıl bitiş tarihine kaç gün var? (Eksi ise tarih geçmiştir.)
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public int DaysLeft => (RealExpiry - DateTime.Today).Days;

    // Tarihi geçmiş ve henüz bitmemiş ürün: atılmalı.
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public bool IsExpired => !IsClosed && DaysLeft < 0;

    // Bugün ya da yarın son günü olan ürün: acil.
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public bool IsUrgent => !IsClosed && DaysLeft >= 0 && DaysLeft <= 1;

    // Listede görünen kısa durum yazısı
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string StatusLabel
    {
        get
        {
            if (Discarded) return "ATILDI";
            if (Finished) return "BİTTİ";
            if (DaysLeft < 0) return "AT · süresi geçti";
            if (DaysLeft == 0) return "BUGÜN BİTİR";
            if (DaysLeft == 1) return "YARIN SON GÜN";
            return $"{DaysLeft} gün kaldı";
        }
    }

    // Listede adın altında görünen satır
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string StatusText
    {
        get
        {
            string source = PackageDateIsEarlier ? "paket tarihine göre" : $"açılış + {ShelfDays} gün";
            return $"Son gün {RealExpiry:dd.MM.yyyy} · {source}";
        }
    }

    // Listede sağdaki rozetin yazısı
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string BadgeText
    {
        get
        {
            if (Discarded) return "ATILDI";
            if (Finished) return "BİTTİ";
            if (DaysLeft < 0) return "AT";
            if (DaysLeft == 0) return "BUGÜN";
            if (DaysLeft == 1) return "YARIN";
            return $"{DaysLeft} gün";
        }
    }

    // Duruma göre renk: gri = bitti, kırmızı = at, turuncu = acil, yeşil = sorun yok
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string StatusColor
    {
        get
        {
            if (Discarded) return "#A8707C";
            if (Finished) return "#9A94A6";
            if (DaysLeft < 0) return "#D64550";
            if (DaysLeft <= 1) return "#E08A2E";
            return "#2FA57A";
        }
    }

    // Rozetin açık tonlu arka plan rengi (aynı rengin soluk hali)
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string StatusSoftColor
    {
        get
        {
            if (Discarded) return "#F5E8EB";
            if (Finished) return "#EFEDF3";
            if (DaysLeft < 0) return "#FBE3E5";
            if (DaysLeft <= 1) return "#FDEBD7";
            return "#DFF3EA";
        }
    }

    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public IBrush StatusSoftBrush => new SolidColorBrush(Color.Parse(StatusSoftColor));

    // Arayüzde renk kullanabilmek için yazıyı (#DC2626) fırçaya (Brush) çeviriyoruz.
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public IBrush StatusBrush => new SolidColorBrush(Color.Parse(StatusColor));

    // İlerleme çubuğu için kalan ömür yüzdesi (100 = yeni açıldı, 0 = süre doldu)
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public double LifePercent
    {
        get
        {
            if (IsClosed) return 0;
            int totalDays = (RealExpiry - OpenedDate.Date).Days;
            if (totalDays <= 0) return 0;
            double percent = DaysLeft * 100.0 / totalDays;
            return Math.Clamp(percent, 0, 100);
        }
    }

    private static readonly string[] Units = { "g", "gr", "kg", "ml", "cl", "l", "lt", "adet", "paket" };

    // Listede ve ayrıntıda görünen yuvarlak avatarın baş harfleri ("Beyaz peynir" → "BP").
    // Sadece harfle başlayan kelimeler sayılır: "Süt (yarım yağlı)" → "SY", "Ayran 1 L" → "AL".
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string Initials
    {
        get
        {
            var tr = new CultureInfo("tr-TR");
            string result = "";
            foreach (string word in Name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string clean = word.TrimStart('(', '"', '\'').TrimEnd(')');
                if (Units.Contains(clean.ToLower(tr)))
                    continue; // "500 g", "1 L" gibi birimler baş harf sayılmaz
                if (clean.Length > 0 && char.IsLetter(clean[0]))
                    result += clean[0];
                if (result.Length == 2)
                    break;
            }
            return result == "" ? "?" : result.ToUpper(tr);
        }
    }

    // Listede adın altındaki kısa satır: "Peynir · son gün 15.12"
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string ListSubText => $"{Category} · son gün {RealExpiry:dd.MM}";

    // Kategorinin sevimli çizimi (listede, rafta ve ayrıntıda görünür)
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public IImage Icon => FoodIcons.Get(Name, Category);

    // Aynı çizimin gözleri kapalı hali (tıklayınca göz kırpma)
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public IImage BlinkIcon => FoodIcons.GetBlink(Name, Category);

    // "Dolabım" sayfasındaki kavanoz kartları için kısa tarih: "Son gün 15.12"
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string ExpiryShort => $"Son gün {RealExpiry:dd.MM}";

    // Fiyat yazı olarak: "₺42,50" ya da "girilmedi"
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string PriceText => Price.HasValue
        ? "₺" + Price.Value.ToString("N2", new CultureInfo("tr-TR"))
        : "girilmedi";

    // Kategoriye göre saklama ipucu
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string StorageTip => Categories.StorageTips.TryGetValue(Category, out string? tip)
        ? tip
        : "Ürün etiketindeki \"açıldıktan sonra\" talimatına göz at.";

    // Kalan ömür yüzdesi yazı olarak: "%40"
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string LifePercentText => $"%{LifePercent:0}";

    // Açılıştan bugüne geçen gün (zaman çizelgesi için)
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public int DaysPassed => (DateTime.Today - OpenedDate.Date).Days;

    // Seçilen ürünün ayrıntı metni
    public string DetailText()
    {
        string package = PackageExpiry.HasValue
            ? PackageExpiry.Value.ToString("dd.MM.yyyy")
            : "girilmedi";

        string reason = PackageDateIsEarlier
            ? "paket tarihi daha erken geldiği için"
            : $"açılış + {ShelfDays} gün olduğu için";

        return $"{Name} ({Category})\n" +
               $"Açılış: {OpenedDate:dd.MM.yyyy} · Açıldıktan sonra {ShelfDays} gün dayanır\n" +
               $"Paketteki tarih: {package}\n" +
               $"Asıl son gün: {RealExpiry:dd.MM.yyyy} ({reason})\n" +
               $"Durum: {StatusLabel}";
    }

    // Liste şablonu çalışmazsa bile ürün adı görünsün diye
    public override string ToString()
    {
        return Name;
    }
}
