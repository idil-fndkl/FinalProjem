using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls; //buton kısmı tüm konrollerdir textbox(kullanıcının yazdığı kutu)
using Avalonia.Input; //klavyenin kısa yolları
using Avalonia.Interactivity; //Tıklama olayları
using Avalonia.Media; // Renk ve Çizim kütüphanesi
using Avalonia.Threading; // Zamanlayıcı

namespace FinalProjem;

public partial class MainWindow : Window //Uygulamanın ana penceresi. 
{
    // Bütün ürünlerim ekleneceği boş liste (filtreden bağımsız). JSON dosyasına kaydedilir.
    private List<Product> allProducts = new();

    // "Son hareketler" listesi (hareketler.json)
    private List<Activity> activityLog = new();

    // "Sil"e basıldığında silinmeyi bekleyen ürün (onay gelene kadar)
    private Product? productToDelete;

    // Düzenenlenen ürünün tutuluduğu yer 
    private Product? editingProduct;

    // Seçili filtre çipi: all, open, urgent, expired, finished
    private string activeFilter = "all"; //uygulama açılınca bütün ürünler gösteriliyor filitrelenmeden önce

    // Panodan/raftan ürün açılırken ikinci tıklamayı engeller
    private bool isOpening;

    // Bildirimi (toast) birkaç saniye sonra gizleyen sayaç
    private readonly DispatcherTimer toastTimer = new() { Interval = TimeSpan.FromSeconds(5) };

    private const string AllCategoriesText = "Tüm kategoriler";

    // Mesaj renkleri
    private const string SuccessColor = "#4ADE80";   // Başarı mesajı rengi (yeşil)
    private const string ErrorColor = "#F87171";   // Hata mesajı rengi (kırmızı)
    private const string InfoColor = "#CBD5E1";   // Bilgi mesajı rengi (gri)

    // Tarihler Türkiye biçiminde okunur: 12.12.2026 ya da 1.2.2026
    private static readonly CultureInfo Turkish = new("tr-TR");
    private static readonly string[] DateFormats = { "d.M.yyyy", "dd.MM.yyyy" };

    public MainWindow() //Kurucu Metot
    {
        InitializeComponent();

        // Kategori kutularını doldur 
        CategoryBox.ItemsSource = Categories.Names;  // kategoriboxla kategori isimlerini burda yüklüyoruz
        var filterItems = new List<string> { AllCategoriesText };
        filterItems.AddRange(Categories.Names);
        FilterCategoryBox.ItemsSource = filterItems;
        FilterCategoryBox.SelectedIndex = 0;

        GreetingText.Text = "Hoş geldin · " + DateTime.Today.ToString("dddd, d MMMM yyyy", Turkish);

        //arayüzdeki butonlara tıklandığında hangi metodun çalışacağını bağladığımız kısım
        // Olayları metotlara bağla (metot adı parantezsiz yazılır)
        // Menü
        NavDashboardButton.Click += OnNavDashboard;
        NavProductsButton.Click += OnNavProducts;
        NavFridgeButton.Click += OnNavFridge;
        HeroFridgeButton.Click += OnNavFridge;
        HeroNewButton.Click += OnNew;
        NavNewButton.Click += OnNew;
        NewButton.Click += OnNew;

        // Form penceresi
        SaveButton.Click += OnSave;   //  Ekle butonu butona basınca OnSave çalışır. 
        CancelEditorButton.Click += OnCancelEditor; //iptal butonu değişiklik yapılmadan kapatılır.
        CloseEditorButton.Click += OnCancelEditor; //düzenleme kısmını kapatan 
        CategoryBox.SelectionChanged += OnCategoryChanged; //Kategori seçimi değişince çalışan kısım.

        // Liste ve ayrıntı
        ProductList.SelectionChanged += OnSelect;
        // Panodaki liste ve buzdolabı rafları: tıklanan ürünün ayrıntısını açar
        AttentionList.SelectionChanged += OnQuickOpenSelect;
        ShelfDairy.SelectionChanged += OnQuickOpenSelect;
        ShelfDoor.SelectionChanged += OnQuickOpenSelect;
        ShelfDrinks.SelectionChanged += OnQuickOpenSelect;
        ShelfMeat.SelectionChanged += OnQuickOpenSelect;
        EditButton.Click += OnEdit;
        FinishButton.Click += OnToggleFinished;
        DiscardButton.Click += OnDiscard;
        DeleteButton.Click += OnDeleteRequest;   // Sil butonu, önce onay ister
        ConfirmYesButton.Click += OnDeleteConfirm;   // Evet, sil butonu
        ConfirmNoButton.Click += OnDeleteCancel;

        // Arama ve filtre: yazınca, kategori/sıralama değişince, çiplere ya da "Filtreleri temizle"ye basınca liste yeniden filtrelenir.
        SearchBox.TextChanged += OnFilterChanged;   // Aramaya yazınca
        FilterCategoryBox.SelectionChanged += OnFilterChanged;   // Kategori değişince
        SortBox.SelectionChanged += OnFilterChanged;   // Sıralama değişince
        ChipAll.Click += OnChipClick;   // Tümü çipi
        ChipOpen.Click += OnChipClick;   // Açık çipi
        ChipUrgent.Click += OnChipClick;   // Acil çipi
        ChipExpired.Click += OnChipClick;   // Atılmalı çipi
        ChipFinished.Click += OnChipClick;   // Kapanan çipi
        ClearFilterButton.Click += OnClearFilter;   // Filtreleri temizle butonu

        // Pencere
        KeyDown += OnWindowKeyDown;          
        SizeChanged += OnWindowSizeChanged;  // Genişliğe göre düzen
        toastTimer.Tick += OnToastTimerTick;

        // Açılışta kayıtları JSON dosyasından oku
        // Açılışta ürün ve hareket kayıtlarını JSON'dan yükler
        // hata varsa kırmızı, yoksa bilgi rengiyle mesaj gösterir.

        allProducts = ProductStore.Load(out string message, out bool isError);   // SORU 2: OKUMA - ürünler JSON dosyasından okunur
        activityLog = ProductStore.LoadLog();   // Son hareketler JSON'dan okunur
        ShowMessage(message, isError ? ErrorColor : InfoColor);

        ApplyLayout(Width);
        ShowPage("dashboard");
        RefreshList(null);
        ShowDetail(null);
    }

    // ───────────── SAYFALAR (PANO / DOLABIM / ÜRÜNLER) ─────────────

    private void OnNavDashboard(object? sender, RoutedEventArgs e) => ShowPage("dashboard");

    private void OnNavProducts(object? sender, RoutedEventArgs e) => ShowPage("products");

    private void OnNavFridge(object? sender, RoutedEventArgs e) => ShowPage("fridge");

    // Sadece istenen sayfayı görünür yapar ve menüde o butonu boyar
    private void ShowPage(string page)
    {
        DashboardPage.IsVisible = page == "dashboard";
        FridgePage.IsVisible = page == "fridge";
        ProductsPage.IsVisible = page == "products";

        if (page == "dashboard") PageTitle.Text = "Pano";
        else if (page == "fridge") PageTitle.Text = "Dolabım";
        else PageTitle.Text = "Ürünler";

        // Açılan sayfa aşağıdan kayarak belirsin
        if (page == "dashboard") Replay(DashboardPage, "pageEnter");
        else if (page == "fridge") Replay(FridgePage, "pageEnter");
        else Replay(ProductsPage, "pageEnter");

        NavDashboardButton.Classes.Set("active", page == "dashboard");
        NavFridgeButton.Classes.Set("active", page == "fridge");
        NavProductsButton.Classes.Set("active", page == "products");
    }

    // ───────────── FORM PENCERESİ: EKLEME VE GÜNCELLEME ─────────────

    private void OnNew(object? sender, RoutedEventArgs e)   // Yeni ürün: boş formu açar
    {
        editingProduct = null; // yeni ürün
        EditorTitle.Text = "Yeni ürün";
        SaveButton.Content = "Ekle";
        ClearForm();
        OpenEditor();
    }

    private void OnEdit(object? sender, RoutedEventArgs e)   // Düzenle: formu seçili ürünle doldurur
    {
        if (ProductList.SelectedItem is not Product selected)
        {
            ShowMessage("Düzenlemek için önce listeden bir ürün seç.", ErrorColor);
            return;
        }

        editingProduct = selected; // bu ürün düzenlenecek
        EditorTitle.Text = "Ürünü düzenle";
        SaveButton.Content = "Güncelle";
        FillForm(selected);
        OpenEditor();
    }

    private void OpenEditor()
    {
        EditorMessageBar.IsVisible = false;
        EditorPanel.IsVisible = true;
        NameBox.Focus();
    }

    private void CloseEditor()
    {
        EditorPanel.IsVisible = false;
        editingProduct = null;
    }

    private void OnCancelEditor(object? sender, RoutedEventArgs e)
    {
        CloseEditor();
    }

    // "Ekle" / "Güncelle" butonu
    private void OnSave(object? sender, RoutedEventArgs e)   // SORU 1: Ekle/Güncelle'ye basınca çalışır
    {
        Product? values = ReadForm();   // Formu okur ve kontrol eder
        if (values == null)
            return; // Hatalı giriş: mesaj formda gösterildi, liste değişmez.

        Product target;
        string message;

        if (editingProduct == null)   // Düzenlenen ürün yoksa: yeni ürün ekleme
        {
            // EKLEME
            allProducts.Add(values);   //KAYIT LİSTEYE BURADA EKLENİR
            target = values;
            message = $"\"{values.Name}\" eklendi.";
            AddActivity(message, "add");
        }
        else   // Düzenlenen ürün varsa: güncelleme
        {
            // GÜNCELLEME: seçili ürünün alanlarını yeni değerlerle değiştir
            editingProduct.Name = values.Name;
            editingProduct.Category = values.Category;
            editingProduct.OpenedDate = values.OpenedDate;
            editingProduct.ShelfDays = values.ShelfDays;
            editingProduct.PackageExpiry = values.PackageExpiry;
            editingProduct.Finished = values.Finished;
            if (values.Finished)
                editingProduct.Discarded = false; // bitti işaretlendiyse "atıldı" olamaz
            editingProduct.Price = values.Price;
            target = editingProduct;
            message = $"\"{target.Name}\" güncellendi.";
            AddActivity(message, "update");
        }

        if (!SaveAll())   // Değişikliği JSON dosyasına kaydeder
            return;

        CloseEditor();
        ShowPage("products");

        // Ürün filtre yüzünden görünmeyecekse filtreleri temizle ki ayrıntısı açılabilsin
        if (!IsVisibleWithFilters(target))
            ResetFilters();

        RefreshList(target); // listeyi yenile ve bu ürünü seç
        ShowMessage(message, SuccessColor);
    }

    // ───────────── BİTTİ / TEKRAR AÇ ─────────────

    private void OnToggleFinished(object? sender, RoutedEventArgs e)
    {
        if (ProductList.SelectedItem is not Product selected)
            return;

        string message;
        if (selected.IsClosed)
        {
            // Bitmiş ya da atılmış ürünü tekrar dolaba al
            selected.Finished = false;
            selected.Discarded = false;
            message = $"\"{selected.Name}\" tekrar açık ürünlere alındı.";
            AddActivity(message, "reopen");
        }
        else
        {
            selected.Finished = true;
            message = $"\"{selected.Name}\" bitti olarak işaretlendi.";
            AddActivity(message, "finish");
        }

        if (!SaveAll())
            return;

        if (!IsVisibleWithFilters(selected))
            ResetFilters();

        RefreshList(selected);
        ShowMessage(message, SuccessColor);
    }

    // Ürün bozulduğu için atıldı: tazelik skorunu ve israf hesabını etkiler
    private void OnDiscard(object? sender, RoutedEventArgs e)
    {
        if (ProductList.SelectedItem is not Product selected || selected.IsClosed)
            return;

        selected.Discarded = true;
        selected.Finished = false;
        if (!SaveAll())
            return;

        string message = $"\"{selected.Name}\" atıldı olarak işaretlendi.";
        AddActivity(message, "discard");

        if (!IsVisibleWithFilters(selected))
            ResetFilters();

        RefreshList(selected);
        ShowMessage(message, ErrorColor);
    }

    // ───────────── SİLME (ONAYLI) ─────────────

    private void OnDeleteRequest(object? sender, RoutedEventArgs e) //Sil butonuna basınca bu metot çalışıyor, ama ürünü hemen silmiyor
    {                                                                //Burası sadece soru kısmıdır.
        if (ProductList.SelectedItem is not Product selected)   // Seçili ürün yoksa silme yapılmaz
            return;

        productToDelete = selected;   // SORU 3: Seçilen ürünün KENDİSİ saklanır (sıra no değil)
        ConfirmText.Text = $"\"{selected.Name}\" kalıcı olarak silinsin mi? Bu işlem geri alınamaz.";
        ConfirmPanel.IsVisible = true;
        ConfirmNoButton.Focus(); // Yanlışlıkla Enter'a basılırsa "İptal" çalışsın
    }

    private void OnDeleteConfirm(object? sender, RoutedEventArgs e) //onaylaya basıldıktan sonra asıl burdan silinmektedir.
    {
        if (productToDelete == null)
            return;

        string name = productToDelete.Name;
        allProducts.Remove(productToDelete);   // SORU 3: Tam o ürün nesnesi silinir, filtre açık olsa da doğru kayıt
        HideConfirm();

        if (!SaveAll())   // Silmeyi JSON dosyasına kaydeder
            return;

        AddActivity($"\"{name}\" silindi.", "delete");
        RefreshList(null);
        ShowMessage($"\"{name}\" silindi.", SuccessColor); //Bildirimi
    }

    private void OnDeleteCancel(object? sender, RoutedEventArgs e)
    {
        HideConfirm();
        ShowMessage("Silme iptal edildi.", InfoColor);
    }

    private void HideConfirm()
    {
        productToDelete = null;
        ConfirmPanel.IsVisible = false;
    }

    // ───────────── SEÇİM VE AYRINTI ─────────────

    private void OnSelect(object? sender, SelectionChangedEventArgs e)
    {
        HideConfirm(); // Başka ürün seçilirse bekleyen silme iptal olur
        ShowDetail(ProductList.SelectedItem as Product);
    }

    // Panodaki "Dikkat gerektirenler" listesinde ya da buzdolabı raflarında bir ürüne
    // tıklanınca o ürünü "Ürünler" sayfasında açar.
    private void OnQuickOpenSelect(object? sender, SelectionChangedEventArgs e)
    {
        if (isOpening || sender is not ListBox list || list.SelectedItem is not Product product)
            return;

        // Karakter önce kendi kartında kıpırdasın (seçilince animasyon başlar),
        // 0,75 saniye sonra "Ürünler" sayfasında açılsın.
        isOpening = true;
        DispatcherTimer.RunOnce(() =>
        {
            // ÖNEMLİ: Önce seçimi bırakıyoruz. Bırakmazsak liste yenilenince aynı ürün
            // yine seçili kalır, bu olay tekrar çalışır ve sonsuz döngü olur (program çöker).
            list.SelectedItem = null;
            OpenProductDetail(product);
            isOpening = false;
        }, TimeSpan.FromMilliseconds(750));
    }

    private void OpenProductDetail(Product product)
    {
        ShowPage("products");
        if (!IsVisibleWithFilters(product))
            ResetFilters();
        RefreshList(product); // listeyi yenile, ürünü seç, ayrıntısını aç
    }

    private void ShowDetail(Product? p)
    {
        if (p == null)
        {
            EmptyDetail.IsVisible = true;
            DetailContent.IsVisible = false;
            return;
        }

        EmptyDetail.IsVisible = false;
        DetailContent.IsVisible = true;

        // Başlık kartı
        DetailIcon.Source = p.Icon;
        DetailBlinkIcon.Source = p.BlinkIcon;
        Replay(DetailIconHost, "wiggle");      // ayrıntıdaki karakter de kıpırdasın
        Replay(DetailContent, "pageEnter");    // ayrıntı kayarak gelsin
        DetailAvatar.Background = p.StatusSoftBrush;
        DetailName.Text = p.Name;
        DetailCategory.Text = p.Category;
        DetailStatusText.Text = p.StatusLabel;
        DetailStatusText.Foreground = p.StatusBrush;
        DetailStatusPill.Background = p.StatusSoftBrush;
        DetailPricePill.IsVisible = p.Price.HasValue;
        DetailPriceText.Text = p.PriceText;
        StorageTipText.Text = p.StorageTip;

        // Bilgi kutuları
        DetailDaysText.Text = p.BadgeText;
        DetailDaysText.Foreground = p.StatusBrush;
        DetailExpiryText.Text = p.RealExpiry.ToString("dd.MM.yyyy");
        DetailOpenedText.Text = p.OpenedDate.ToString("dd.MM.yyyy");
        DetailLifeText.Text = p.LifePercentText;

        // Zaman çizelgesi: geçen gün / toplam gün oranında dolu çubuk
        int totalDays = Math.Max(1, (p.RealExpiry - p.OpenedDate.Date).Days);
        int passedDays = Math.Clamp(p.DaysPassed, 0, totalDays);
        TimelineGrid.ColumnDefinitions = new ColumnDefinitions($"{passedDays}*,{totalDays - passedDays}*");
        TimelineFill.Background = p.StatusBrush;
        TimelineStartText.Text = $"Açıldı · {p.OpenedDate:dd.MM}";
        TimelineEndText.Text = $"Son gün · {p.RealExpiry:dd.MM}";
        if (p.Discarded)
            TimelineTodayText.Text = "Ürün atıldı";
        else if (p.Finished)
            TimelineTodayText.Text = "Ürün bitti";
        else if (p.DaysLeft < 0)
            TimelineTodayText.Text = $"Süre {-p.DaysLeft} gün önce doldu";
        else if (p.DaysPassed == 0)
            TimelineTodayText.Text = $"Bugün açıldı · toplam {totalDays} gün";
        else
            TimelineTodayText.Text = $"Açılalı {p.DaysPassed} gün oldu · toplam {totalDays} gün";

        // Neden bu tarih?
        ReasonOpenText.Text = $"Açılışa göre: {p.OpenedDate:dd.MM.yyyy} + {p.ShelfDays} gün = {p.OpenExpiry:dd.MM.yyyy}";
        ReasonPackageText.Text = p.PackageExpiry.HasValue
            ? $"Paketteki tarih: {p.PackageExpiry.Value:dd.MM.yyyy}"
            : "Paketteki tarih girilmedi";
        ReasonResultText.Text = $"Önce gelen tarih geçerli → {p.RealExpiry:dd.MM.yyyy} " +
                                (p.PackageDateIsEarlier ? "(paket tarihi)" : "(açılış + süre)");

        FinishButton.Content = p.IsClosed ? "Tekrar aç" : "Bitti olarak işaretle";
        DiscardButton.IsVisible = !p.IsClosed;
    }

    // ───────────── ARAMA VE FİLTRE ─────────────

    private void OnFilterChanged(object? sender, EventArgs e)
    {
        RefreshList(ProductList.SelectedItem as Product);
    }

    private void OnChipClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button chip && chip.Tag is string filter)
        {
            activeFilter = filter;
            RefreshList(ProductList.SelectedItem as Product);
        }
    }

    private void OnClearFilter(object? sender, RoutedEventArgs e)
    {
        ResetFilters();
        RefreshList(ProductList.SelectedItem as Product);
        ShowMessage("Filtreler temizlendi, tüm ürünler gösteriliyor.", InfoColor);
    }

    private void ResetFilters()
    {
        SearchBox.Text = "";
        FilterCategoryBox.SelectedIndex = 0;
        activeFilter = "all";
    }

    // Bir ürün şu anki arama ve filtrelere uyuyor mu?
    private bool IsVisibleWithFilters(Product product)
    {
        // 1) Ada göre arama (Türkçe büyük/küçük harf duyarsız)
        string search = (SearchBox.Text ?? "").Trim().ToLower(Turkish);
        if (search != "" && !product.Name.ToLower(Turkish).Contains(search))
            return false;

        // 2) Kategori filtresi
        if (FilterCategoryBox.SelectedItem is string category &&
            category != AllCategoriesText &&
            product.Category != category)
            return false;

        // 3) Çip filtresi
        switch (activeFilter)
        {
            case "open": return !product.IsClosed;
            case "urgent": return product.IsUrgent;
            case "expired": return product.IsExpired;
            case "finished": return product.IsClosed; // bitti ya da atıldı
            default: return true; // "all"
        }
    }

    // Listeyi filtrelere göre yeniden oluşturur. keepSelected: yenilemeden sonra seçilecek ürün
    private void RefreshList(Product? keepSelected)
    {
        var visible = new List<Product>();
        foreach (var product in allProducts)
        {
            if (IsVisibleWithFilters(product))
                visible.Add(product);
        }

        // Sıralama seçeneğine göre sırala
        switch (SortBox.SelectedIndex)
        {
            case 1: // Ada göre (A-Z), Türkçe alfabe sırasıyla
                visible = visible.OrderBy(p => p.Name, StringComparer.Create(Turkish, true)).ToList();
                break;
            case 2: // En yeni açılan en üstte
                visible = visible.OrderByDescending(p => p.OpenedDate).ToList();
                break;
            default: // En acil önce: bitmemişler önce, en az günü kalan en üstte
                visible = visible.OrderBy(p => p.IsClosed).ThenBy(p => p.DaysLeft).ToList();
                break;
        }

        ProductList.ItemsSource = visible;

        if (keepSelected != null && visible.Contains(keepSelected))
            ProductList.SelectedItem = keepSelected;

        if (allProducts.Count == 0)
            ListInfoText.Text = "Henüz ürün yok. \"Yeni ürün\" ile başla.";
        else if (visible.Count == 0)
            ListInfoText.Text = "Aramaya ya da filtreye uyan ürün yok.";
        else
            ListInfoText.Text = $"{allProducts.Count} üründen {visible.Count} tanesi";

        UpdateSummary();
    }

    // ───────────── PANO: SAYILAR, UYARI, ÖNERİ, KATEGORİLER ─────────────

    private void UpdateSummary()
    {
        int openCount = 0;
        int finishedCount = 0;
        var urgentProducts = new List<Product>();
        var expiredProducts = new List<Product>();

        foreach (var product in allProducts)
        {
            if (product.IsClosed)
            {
                finishedCount++; // bitti + atıldı (kapanan ürünler)
                continue;
            }

            openCount++;
            if (product.IsUrgent)
                urgentProducts.Add(product);
            else if (product.IsExpired)
                expiredProducts.Add(product);
        }

        // İstatistik kutuları
        StatOpenText.Text = openCount.ToString();
        StatUrgentText.Text = urgentProducts.Count.ToString();
        StatExpiredText.Text = expiredProducts.Count.ToString();
        StatFinishedText.Text = allProducts.Count(p => p.Finished).ToString(); // sadece bitenler

        // Çiplerin üzerindeki sayılar ve seçili çip
        ChipAll.Content = $"Tümü  {allProducts.Count}";
        ChipOpen.Content = $"Açık  {openCount}";
        ChipUrgent.Content = $"Acil  {urgentProducts.Count}";
        ChipExpired.Content = $"Atılmalı  {expiredProducts.Count}";
        ChipFinished.Content = $"Kapanan  {finishedCount}";
        foreach (var chip in new[] { ChipAll, ChipOpen, ChipUrgent, ChipExpired, ChipFinished })
            chip.Classes.Set("active", (chip.Tag as string) == activeFilter);

        // Dikkat gerektirenler listesi (önce atılmalılar, sonra acil olanlar)
        var attention = new List<Product>();
        attention.AddRange(expiredProducts);
        attention.AddRange(urgentProducts);
        attention = attention.OrderBy(p => p.DaysLeft).ToList();
        AttentionList.ItemsSource = attention;
        AttentionEmptyText.IsVisible = attention.Count == 0;
        AttentionList.IsVisible = attention.Count > 0;

        UpdateWarning(urgentProducts, expiredProducts);
        UpdateSuggestion(urgentProducts);
        UpdateCategoryStats();
        UpdateHeroText(openCount, urgentProducts.Count, expiredProducts.Count);
        UpdateFridge();
        UpdateScoreAndBudget();
        UpdateWeek();
        UpdateActivityList();
    }

    // Tazelik skoru: kapanan ürünlerin yüzde kaçı çöpe gitmeden tüketildi?
    // Bütçe: fiyatı girilmiş ürünlerden kurtarılan, israf edilen ve dolaptaki değer.
    private void UpdateScoreAndBudget()
    {
        int finished = allProducts.Count(p => p.Finished);
        int discarded = allProducts.Count(p => p.Discarded);
        int closed = finished + discarded;

        if (closed == 0)
        {
            ScoreText.Text = "—";
            ScoreArc.SweepAngle = 0;
            ScoreDetailText.Text = "Ürünleri \"bitti\" ya da \"atıldı\" olarak işaretledikçe skorun oluşur.";
        }
        else
        {
            double score = finished * 100.0 / closed;
            ScoreText.Text = $"%{score:0}";
            ScoreArc.SweepAngle = 360 * score / 100;
            ScoreDetailText.Text = $"Kapanan {closed} ürünün {finished} tanesi zamanında tüketildi, {discarded} tanesi atıldı.";
        }

        decimal saved = allProducts.Where(p => p.Finished && p.Price.HasValue).Sum(p => p.Price!.Value);
        decimal wasted = allProducts.Where(p => p.Discarded && p.Price.HasValue).Sum(p => p.Price!.Value);
        decimal openValue = allProducts.Where(p => !p.IsClosed && p.Price.HasValue).Sum(p => p.Price!.Value);
        SavedMoneyText.Text = FormatMoney(saved);
        WastedMoneyText.Text = FormatMoney(wasted);
        OpenValueText.Text = FormatMoney(openValue);
    }

    private static string FormatMoney(decimal amount) => "₺" + amount.ToString("N2", Turkish);

    // Önümüzdeki 7 günün kartları: her gün için son günü o gün olan açık ürünler
    private void UpdateWeek()
    {
        var days = new List<DayInfo>();
        for (int i = 0; i < 7; i++)
        {
            DateTime day = DateTime.Today.AddDays(i);
            var due = allProducts.Where(p => !p.IsClosed && p.RealExpiry == day).ToList();

            var info = new DayInfo
            {
                DayName = i == 0 ? "BUGÜN" : day.ToString("ddd", Turkish).ToUpper(Turkish),
                DateText = day.ToString("d MMM", Turkish),
                CountText = due.Count == 0 ? "—" : $"{due.Count} ürün",
                NamesText = string.Join(", ", due.Select(p => p.Name)),
                CardBrush = new SolidColorBrush(Color.Parse(i == 0 ? "#F4EEFA" : "#FFFFFF")),
                CountBrush = new SolidColorBrush(Color.Parse(
                    due.Count == 0 ? "#C9C3D4" : (i <= 1 ? "#E08A2E" : "#6B3FA0")))
            };
            days.Add(info);
        }
        WeekList.ItemsSource = days;
    }

    // ───────────── SON HAREKETLER ─────────────

    // Bir işlemi geçmişe ekler (en yeni en üstte) ve dosyaya kaydeder
    private void AddActivity(string text, string kind)
    {
        activityLog.Insert(0, new Activity { Time = DateTime.Now, Text = text, Kind = kind });
        if (activityLog.Count > 50)
            activityLog.RemoveRange(50, activityLog.Count - 50); // en fazla 50 kayıt tut
        ProductStore.SaveLog(activityLog);
    }

    private void UpdateActivityList()
    {
        ActivityList.ItemsSource = activityLog.Take(6).ToList();
        ActivityEmptyText.IsVisible = activityLog.Count == 0;
    }

    // Karşılama bandındaki cümle
    private void UpdateHeroText(int openCount, int urgentCount, int expiredCount)
    {
        if (allProducts.Count == 0)
        {
            HeroText.Text = "Henüz ürün eklemedin. Açtığın ilk ürünü ekleyerek başla.";
            return;
        }

        string text = $"Dolabında {openCount} açık ürün var. ";
        text += urgentCount > 0
            ? $"{urgentCount} tanesi bugün ya da yarın bitmeli"
            : "Acil bitmesi gereken ürün yok";
        text += expiredCount > 0
            ? $", {expiredCount} tanesinin süresi geçti."
            : ".";
        HeroText.Text = text;
    }

    // "Dolabım" sayfası: bitmemiş ürünleri kategorilerine göre raflara dağıtır
    private void UpdateFridge()
    {
        FillShelf(ShelfDairy, ShelfDairyEmpty, ShelfDairyCount, new[] { "Süt", "Yoğurt", "Peynir" });
        FillShelf(ShelfDoor, ShelfDoorEmpty, ShelfDoorCount, new[] { "Sos", "Salça" });
        FillShelf(ShelfDrinks, ShelfDrinksEmpty, ShelfDrinksCount, new[] { "Meyve suyu", "Hazır yemek", "Diğer" });
        FillShelf(ShelfMeat, ShelfMeatEmpty, ShelfMeatCount, new[] { "Et / Tavuk", "Şarküteri" });
    }

    private void FillShelf(ListBox shelf, TextBlock emptyText, TextBlock countText, string[] categories)
    {
        var items = allProducts
            .Where(p => !p.IsClosed && categories.Contains(p.Category))
            .OrderBy(p => p.DaysLeft)
            .ToList();

        shelf.ItemsSource = items;
        shelf.IsVisible = items.Count > 0;
        emptyText.IsVisible = items.Count == 0;
        countText.Text = $"{items.Count} ürün";
    }

    private void UpdateWarning(List<Product> urgentProducts, List<Product> expiredProducts)
    {
        if (urgentProducts.Count == 0 && expiredProducts.Count == 0)
        {
            WarningBar.IsVisible = false;
            return;
        }

        var lines = new List<string>();
        if (urgentProducts.Count > 0)
            lines.Add("Bugün ya da yarın bitmeli: " + string.Join(", ", urgentProducts.Select(p => p.Name)));
        if (expiredProducts.Count > 0)
            lines.Add("Süresi geçti, atılmalı: " + string.Join(", ", expiredProducts.Select(p => p.Name)));

        WarningText.Text = string.Join("\n", lines);
        WarningBar.IsVisible = true;
    }

    // Acil ürünlerin kategorisine göre yemek önerisi yazar
    private void UpdateSuggestion(List<Product> urgentProducts)
    {
        if (urgentProducts.Count == 0)
        {
            SuggestionText.Text = "Şu an acil bitmesi gereken ürün yok. Dolabın kontrol altında!";
            return;
        }

        var lines = new List<string>();
        foreach (var product in urgentProducts)
        {
            if (Categories.Suggestions.TryGetValue(product.Category, out string? idea))
                lines.Add($"{product.Name} bitmek üzere: {idea} yapabilirsin.");
        }

        SuggestionText.Text = lines.Count > 0
            ? string.Join("\n", lines)
            : "Acil ürünlerini bugün tüketmeyi unutma.";
    }

    // Açık ürünleri kategoriye göre sayar ve çubuk listesi oluşturur
    private void UpdateCategoryStats()
    {
        var stats = new List<CategoryCount>();
        foreach (var name in Categories.Names)
        {
            int count = allProducts.Count(p => !p.IsClosed && p.Category == name);
            if (count > 0)
                stats.Add(new CategoryCount { Name = name, Count = count });
        }

        int max = stats.Count > 0 ? stats.Max(s => s.Count) : 1;
        foreach (var stat in stats)
            stat.Percent = stat.Count * 100.0 / max;

        CategoryList.ItemsSource = stats.OrderByDescending(s => s.Count).ToList();
        CategoryEmptyText.IsVisible = stats.Count == 0;
    }

    // ───────────── FORM İŞLEMLERİ ─────────────

    // Kategori seçilince dayanma süresi otomatik dolar
    private void OnCategoryChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (CategoryBox.SelectedItem is string category &&
            Categories.DefaultShelfDays.TryGetValue(category, out int days))
        {
            ShelfDaysBox.Text = days.ToString();
        }

        // Formun başındaki küçük çizim seçilen kategoriye göre değişir
        EditorIcon.Source = FoodIcons.ForCategory(CategoryBox.SelectedItem as string ?? "Diğer");
        Replay(EditorIconHost, "wiggle");
    }

    private void ClearForm()
    {
        NameBox.Text = "";
        CategoryBox.SelectedItem = null;
        EditorIcon.Source = FoodIcons.ForCategory("Diğer");
        OpenedBox.Text = DateTime.Today.ToString("dd.MM.yyyy");
        ShelfDaysBox.Text = "";
        PackageBox.Text = "";
        PriceBox.Text = "";
        FinishedCheck.IsChecked = false;
    }

    // Seçilen ürünün bilgilerini forma yazar (güncelleme için)
    private void FillForm(Product product)
    {
        NameBox.Text = product.Name;
        CategoryBox.SelectedItem = product.Category;      // Bu satır süreyi varsayılana çeker...
        ShelfDaysBox.Text = product.ShelfDays.ToString(); // ...o yüzden gerçek süreyi SONRA yazıyoruz.
        OpenedBox.Text = product.OpenedDate.ToString("dd.MM.yyyy");
        PackageBox.Text = product.PackageExpiry.HasValue
            ? product.PackageExpiry.Value.ToString("dd.MM.yyyy")
            : "";
        FinishedCheck.IsChecked = product.Finished;
        PriceBox.Text = product.Price.HasValue ? product.Price.Value.ToString("0.##", Turkish) : "";
    }

    // Formu okur ve kontrol eder. Her şey doğruysa yeni bir Product döndürür,
    // bir hata varsa formda mesaj gösterip null döndürür.
    private Product? ReadForm()
    {
        // 1) Ürün adı boş olamaz
        string name = (NameBox.Text ?? "").Trim();
        if (name == "")
            return Invalid("Ürün adı boş olamaz.", NameBox);
        if (name.Length > 40)
            return Invalid("Ürün adı en fazla 40 karakter olabilir.", NameBox);

        // 2) Kategori seçilmiş olmalı
        if (CategoryBox.SelectedItem is not string category)
            return Invalid("Lütfen bir kategori seç.", CategoryBox);

        // 3) Dayanma süresi 1 ile 365 arasında bir tam sayı olmalı
        if (!int.TryParse((ShelfDaysBox.Text ?? "").Trim(), out int shelfDays))
            return Invalid("Dayanma süresi bir tam sayı olmalı. Örnek: 3", ShelfDaysBox);
        if (shelfDays < 1 || shelfDays > 365)
            return Invalid("Dayanma süresi 1 ile 365 gün arasında olmalı.", ShelfDaysBox);

        // 4) Açılış tarihi geçerli olmalı ve gelecekte olmamalı
        if (!TryReadDate(OpenedBox.Text, out DateTime openedDate))
            return Invalid("Açılış tarihi geçersiz. Örnek: 12.12.2026", OpenedBox);
        if (openedDate > DateTime.Today)
            return Invalid("Açılış tarihi gelecekte olamaz.", OpenedBox);

        // 5) Paket tarihi isteğe bağlı: boşsa null, doluysa geçerli olmalı
        DateTime? packageExpiry = null;
        string packageText = (PackageBox.Text ?? "").Trim();
        if (packageText != "")
        {
            if (!TryReadDate(packageText, out DateTime packageDate))
                return Invalid("Paketteki tarih geçersiz. Boş bırakabilir ya da 30.12.2026 gibi yazabilirsin.", PackageBox);
            packageExpiry = packageDate;
        }

        // 6) Fiyat isteğe bağlı: boşsa null, doluysa 0 ile 100.000 arasında bir sayı olmalı
        decimal? price = null;
        string priceText = (PriceBox.Text ?? "").Replace("₺", "").Replace("TL", "").Trim();
        if (priceText != "")
        {
            // "42.50" yazılırsa da "42,50" gibi okunsun (Türkçede ondalık ayırıcı virgüldür)
            if (priceText.Contains('.') && !priceText.Contains(','))
                priceText = priceText.Replace('.', ',');

            if (!decimal.TryParse(priceText, NumberStyles.Number, Turkish, out decimal parsedPrice))
                return Invalid("Fiyat bir sayı olmalı. Örnek: 42,50", PriceBox);
            if (parsedPrice < 0 || parsedPrice > 100000)
                return Invalid("Fiyat 0 ile 100.000 ₺ arasında olmalı.", PriceBox);
            price = parsedPrice;
        }

        return new Product
        {
            Name = name,
            Category = category,
            OpenedDate = openedDate,
            ShelfDays = shelfDays,
            PackageExpiry = packageExpiry,
            Finished = FinishedCheck.IsChecked == true,
            Price = price
        };
    }

    // Formdaki kırmızı hata kutusunu gösterir ve hatalı alana odaklanır
    private Product? Invalid(string message, Control fieldToFocus)
    {
        EditorMessage.Text = message;
        EditorMessageBar.IsVisible = true;
        fieldToFocus.Focus();
        return null;
    }

    private static bool TryReadDate(string? text, out DateTime date)
    {
        return DateTime.TryParseExact((text ?? "").Trim(), DateFormats, Turkish,
                                      DateTimeStyles.None, out date);
    }

    // ───────────── PENCERE: KLAVYE VE DÜZEN ─────────────

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        // Esc: açık pencereyi kapatır
        if (e.Key == Key.Escape)
        {
            if (ConfirmPanel.IsVisible)
                OnDeleteCancel(sender, e);
            else if (EditorPanel.IsVisible)
                CloseEditor();
            e.Handled = true;
            return;
        }

        bool ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        bool overlayOpen = ConfirmPanel.IsVisible || EditorPanel.IsVisible;

        // Ctrl+N: yeni ürün
        if (ctrl && e.Key == Key.N && !overlayOpen)
        {
            OnNew(sender, e);
            e.Handled = true;
        }
        // Ctrl+F: aramaya git
        else if (ctrl && e.Key == Key.F && !overlayOpen)
        {
            ShowPage("products");
            SearchBox.Focus();
            e.Handled = true;
        }
    }

    private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        ApplyLayout(e.NewSize.Width);
    }

    // Pencere genişliğine göre düzeni ayarlar:
    // - 1100'den darsa sol menü sadece simgeleri gösterir
    // - içerik alanı darsa liste ve ayrıntı alt alta dizilir
    private void ApplyLayout(double windowWidth)
    {
        bool compactMenu = windowWidth < 1100;
        Sidebar.Width = compactMenu ? 76 : 240;
        BrandText.IsVisible = !compactMenu;
        SidebarFooter.IsVisible = !compactMenu;
        SidebarArt.IsVisible = !compactMenu;
        NavDashboardLabel.IsVisible = !compactMenu;
        NavProductsLabel.IsVisible = !compactMenu;
        NavNewLabel.IsVisible = !compactMenu;
        NavFridgeLabel.IsVisible = !compactMenu;
        var navAlign = compactMenu
            ? Avalonia.Layout.HorizontalAlignment.Center
            : Avalonia.Layout.HorizontalAlignment.Left;
        NavDashboardButton.HorizontalContentAlignment = navAlign;
        NavProductsButton.HorizontalContentAlignment = navAlign;
        NavNewButton.HorizontalContentAlignment = navAlign;
        NavFridgeButton.HorizontalContentAlignment = navAlign;

        double contentWidth = windowWidth - Sidebar.Width - 64;
        bool stacked = contentWidth < 900;

        // Karşılama bandındaki çizim dar alanda gizlenir
        HeroImage.IsVisible = contentWidth >= 760;

        // Ürünler sayfası: liste ve ayrıntı yan yana ya da alt alta
        Grid.SetColumn(ListPane, 0);
        Grid.SetRow(ListPane, 0);
        Grid.SetColumnSpan(ListPane, stacked ? 2 : 1);
        ListPane.Width = stacked ? double.NaN : 400;

        Grid.SetColumn(DetailPane, stacked ? 0 : 1);
        Grid.SetRow(DetailPane, stacked ? 1 : 0);
        Grid.SetColumnSpan(DetailPane, stacked ? 2 : 1);
        DetailPane.Margin = stacked ? new Thickness(0, 20, 0, 0) : new Thickness(20, 0, 0, 0);

        // Pano: iki sütun ya da alt alta
        Grid.SetColumn(DashLeft, 0);
        Grid.SetRow(DashLeft, 0);
        Grid.SetColumnSpan(DashLeft, stacked ? 2 : 1);
        DashLeft.Margin = stacked ? new Thickness(0) : new Thickness(0, 0, 10, 0);

        Grid.SetColumn(DashRight, stacked ? 0 : 1);
        Grid.SetRow(DashRight, stacked ? 1 : 0);
        Grid.SetColumnSpan(DashRight, stacked ? 2 : 1);
        DashRight.Margin = stacked ? new Thickness(0, 20, 0, 0) : new Thickness(10, 0, 0, 0);

        // Kutucuk sayısı: dar alanda 2'li, geniş alanda 4'lü
        StatsGrid.Columns = contentWidth < 640 ? 2 : 4;
        double detailWidth = stacked ? contentWidth : contentWidth - 420;
        DetailStatsGrid.Columns = detailWidth < 680 ? 2 : 4;
    }

    // ───────────── YARDIMCI METOTLAR ─────────────

    // Bir animasyon sınıfını kaldırıp hemen geri ekler; stil yeniden eşleşince animasyon baştan oynar.
    private static void Replay(Control control, string animationClass)
    {
        control.Classes.Remove(animationClass);
        Dispatcher.UIThread.Post(() => control.Classes.Add(animationClass));
    }

    private bool SaveAll()   // SORU 2: YAZMA - listeyi JSON dosyasına kaydeder
    {
        if (ProductStore.Save(allProducts, out string error))   // ProductStore.Save -> File.WriteAllText (ProductStore.cs 91)
            return true;

        ShowMessage(error, ErrorColor);
        return false;
    }

    // Sağ altta bildirim gösterir ve sol menüdeki "Son işlem" kutusuna yazar
    private void ShowMessage(string text, string color)
    {
        ToastText.Text = text;
        ToastDot.Background = new SolidColorBrush(Color.Parse(color));
        Toast.IsVisible = true;
        LastActionText.Text = text;

        toastTimer.Stop();  // önceki sayımı sıfırla
        toastTimer.Start();
    }

    private void OnToastTimerTick(object? sender, EventArgs e)
    {
        toastTimer.Stop();
        Toast.IsVisible = false;
    }
}
