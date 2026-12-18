using Avalonia.Media;

namespace FinalProjem;

// Panodaki "Önümüzdeki 7 gün" şeridinde bir günün kartı
public class DayInfo
{
    public string DayName { get; set; } = "";    // Pzt, Bugün
    public string DateText { get; set; } = "";   // 15 Ara
    public string CountText { get; set; } = "";  // 2 ürün ya da "—"
    public string NamesText { get; set; } = "";  // Süt, Peynir
    public IBrush CardBrush { get; set; } = Brushes.White;      // kartın zemini
    public IBrush CountBrush { get; set; } = Brushes.Gray;      // sayının rengi
}
