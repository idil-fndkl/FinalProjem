# Açık Paket Sayacı

Açılmış ürünlerin (süt, peynir, sos...) **açıldıktan sonra** ne kadar ömrü kaldığını takip eden masaüstü uygulaması.
Avalonia (.NET 8) ile yazıldı.  Görsel Programlama I final projesi.

## Problem
Süt kutusunun üstünde 20 gün sonrası yazabilir, ama kutu açıldıktan sonra süt yaklaşık 3 gün içinde tüketilmelidir.
Uygulama iki tarihi karşılaştırır ve **hangisi önce gelirse onu asıl son gün** olarak kabul eder:

- Açılış tarihi + açıldıktan sonra dayanma süresi
- Paketin üstündeki son kullanma tarihi (isteğe bağlı)

## Çalıştırma
Gerekenler: .NET 8 SDK

```
cd FinalProjem
dotnet run
```

Kayıtlar `urunler.json`, işlem geçmişi `hareketler.json` dosyasına yazılır. İkisi de uygulamanın çalıştığı klasördedir:
`FinalProjem/bin/Debug/net8.0/`

Kısayollar: **Ctrl+N** yeni ürün · **Ctrl+F** arama · **Esc** açık pencereyi kapatır

## Ekranlar
- **Pano:** karşılama bandı (canlı özet cümlesi ve buzdolabı illüstrasyonu), 4 özet kutusu (açık, acil, atılmalı, bitirildi), uyarı bandı, **önümüzdeki 7 gün** şeridi, "Dikkat gerektirenler" listesi, **son hareketler**, **tazelik skoru ve bütçe** (halka grafik, kurtarılan/israf edilen ₺), "Bugün ne pişirsem?" önerisi, kategorilere göre çubuk grafik
- **Dolabım:** bitmemiş ürünler bir buzdolabının raflarına dizilir (üst raf: süt ürünleri, kapak: soslar, orta raf: içecekler, çekmece: et). Her ürün kendi çizimiyle bir karttır; tıklayınca ayrıntısı açılır
- **Ürünler:** arama, kategori filtresi, sayılı filtre çipleri, sıralama, avatarlı liste ve sağda ayrıntı paneli (fiyat etiketi, bilgi kutuları, raf ömrü zaman çizelgesi, "Neden bu tarih?" açıklaması, **saklama ipucu**)
- **Form penceresi:** "Yeni ürün" ve "Düzenle" aynı formu açar
- **Silme onayı:** ekranın üstüne açılan onay penceresi

## İstenilenler
| Şart | Uygulamadaki karşılığı |
|---|---|
| Ekle, listele, ayrıntı göster | "Yeni ürün" → form → Ekle. Eklenen ürün listede seçilir ve ayrıntısı sağda açılır |
| Güncelle ve sil | Ayrıntıda "Düzenle" → Güncelle; "Bitti olarak işaretle", "Atıldı olarak işaretle", "Tekrar aç"; "Sil" |
| Boş/geçersiz giriş kontrolü | Boş ad, kategori seçilmemesi, sayı olmayan ya da 1–365 dışındaki gün (`int.TryParse`), hatalı tarih (`DateTime.TryParseExact`), gelecekteki açılış tarihi, sayı olmayan ya da 0–100.000 dışındaki fiyat (`decimal.TryParse`, "42,50" ve "42.50" ikisi de kabul). Hata formda kırmızı kutuda yazar, hatalı kutuya odaklanır, liste değişmez |
| Ada göre arama ve filtre | Ada göre arama, kategori filtresi, durum çipleri (Tümü / Açık / Acil / Atılmalı / Kapanan), "Filtreleri temizle" |
| JSON'a kaydet, açılışta yükle | Her ekleme/güncelleme/silmeden sonra kaydedilir. Dosya yoksa boş liste. Dosya bozuksa anlaşılır hata ve `urunler_bozuk.json` yedeği |
| Açık mesajlar ve silme onayı | Sağ altta bildirim + sol menüde "Son işlem" kutusu; silmeden önce "İptal / Evet, sil" onayı (Esc = iptal) |

## Dosyalar
| Dosya | Görevi |
|---|---|
| `Product.cs` | Bir kaydın alanları (ad, kategori, tarihler, süre, fiyat, bitti/atıldı) ve hesaplamalar (asıl son gün, kalan gün, renk, yüzde, baş harfler, saklama ipucu) |
| `Activity.cs` | "Son hareketler" listesindeki bir işlem kaydı |
| `DayInfo.cs` | "Önümüzdeki 7 gün" şeridindeki bir günün kartı |
| `FoodIcons.cs` | Kategoriye göre sevimli yiyecek çizimini yükler (bir kez yükler, sonra önbellekten verir) |
| `Categories.cs` | 10 kategori, tahmini dayanma süreleri, yemek önerileri, saklama ipuçları, `CategoryCount` yardımcı sınıfı |
| `ProductStore.cs` | Ürünleri ve işlem geçmişini JSON'a kaydetme / JSON'dan okuma |
| `MainWindow.axaml` | Ekran tasarımı (menü, sayfalar, form ve onay pencereleri) |
| `MainWindow.axaml.cs` | Olaylar, doğrulama, arama/filtre/sıralama, pano hesapları, düzen |
| `Assets/` | Uygulama ikonu (`app.ico`, `app.png`), pano illüstrasyonu (`hero.png`) ve `food/` klasöründe 10 kategori için sevimli yiyecek çizimleri. Hepsi bu proje için çizildi |

Not: Dayanma süreleri genel tahminlerdir. Ürünün kendi etiketindeki öneri her zaman önceliklidir.

## Görsel ayrıntılar
- Her ürün için ayrı çizim (`Assets/food`), seçilince zıplama, sallanma ve göz kırpma animasyonu.
- Liste ve kart öğelerinde giriş geçişi, sayfa geçişleri.
- Menüde saydam buzdolabı arka plan çizimi (`Assets/sidebar_bg.png`).
- Beklenmedik kapanmada `hata_kaydi.txt` oluşturulur.
