using System.Text;
using System.Text.Json;
using YMH219.Translator.Models;

namespace YMH219.Translator.Services;

/// <summary>
/// Çeviri geçmişini bellekte tutar ve %AppData%\YMH219-Translator\gecmis.json dosyasına kaydeder.
/// Uygulama açılırken geçmiş otomatik yüklenir.
/// </summary>
public sealed class GecmisServisi
{
    private const int EnFazlaKayit = 200;
    private static readonly JsonSerializerOptions Secenekler = new() { WriteIndented = true };

    private readonly string _dosyaYolu;
    private readonly List<GecmisKaydi> _kayitlar = new();

    /// <summary>En yeni kayıt en başta.</summary>
    public IReadOnlyList<GecmisKaydi> Kayitlar => _kayitlar;

    public GecmisServisi()
    {
        _dosyaYolu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "YMH219-Translator",
            "gecmis.json");
        Yukle();
    }

    public void Ekle(GecmisKaydi kayit)
    {
        _kayitlar.Insert(0, kayit);
        if (_kayitlar.Count > EnFazlaKayit)
            _kayitlar.RemoveRange(EnFazlaKayit, _kayitlar.Count - EnFazlaKayit);
        Kaydet();
    }

    public void Temizle()
    {
        _kayitlar.Clear();
        Kaydet();
    }

    /// <summary>Geçmişi kullanıcının seçtiği yere okunabilir bir metin dosyası olarak yazar.</summary>
    public void DisaAktar(string yol)
    {
        var sb = new StringBuilder();
        sb.AppendLine("YMH219 Çeviri Geçmişi");
        sb.AppendLine(new string('=', 40));
        foreach (var k in _kayitlar)
        {
            sb.AppendLine($"[{k.Zaman:dd.MM.yyyy HH:mm}] {k.KaynakKod} -> {k.HedefKod}");
            sb.AppendLine($"  {k.Kaynak}");
            sb.AppendLine($"  => {k.Ceviri}");
            sb.AppendLine();
        }
        File.WriteAllText(yol, sb.ToString(), Encoding.UTF8);
    }

    private void Yukle()
    {
        try
        {
            if (!File.Exists(_dosyaYolu)) return;
            var json = File.ReadAllText(_dosyaYolu);
            var liste = JsonSerializer.Deserialize<List<GecmisKaydi>>(json);
            if (liste is not null) _kayitlar.AddRange(liste);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Bozuk/okunamayan dosya uygulamayı durdurmamalı: boş geçmişle devam edilir.
        }
    }

    private void Kaydet()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_dosyaYolu)!);
        File.WriteAllText(_dosyaYolu, JsonSerializer.Serialize(_kayitlar, Secenekler));
    }
}
