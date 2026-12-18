using System;
using System.Text.Json.Serialization;   // JsonIgnore etiketi için JSON kütüphanesi
using Avalonia.Media;

namespace FinalProjem;

// "Son hareketler" listesindeki tek bir kayıt: ne zaman, ne oldu?
// Bu liste hareketler.json dosyasında saklanır.
public class Activity 
{
    public DateTime Time { get; set; }
    public string Text { get; set; } = "";   // "\"Süt\" eklendi."
    public string Kind { get; set; } = "";   // add, update, finish, discard, reopen, delete

    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public string TimeText => Time.ToString("dd.MM · HH:mm");

    // Hareket türüne göre küçük nokta rengi
    [JsonIgnore]   // JSON dosyasına yazılmaz, hesaplanır
    public IBrush KindBrush
    {
        get
        {
            string color = Kind switch
            {
                "add" => "#6B3FA0",
                "finish" => "#2FA57A",
                "discard" => "#D64550",
                "delete" => "#9A94A6",
                _ => "#E08A2E"   // update, reopen
            };
            return new SolidColorBrush(Color.Parse(color));
        }
    }
}
