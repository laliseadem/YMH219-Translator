namespace YMH219.Translator.Models;

/// <summary>Çeviri geçmişindeki tek bir satır. JSON'a olduğu gibi yazılır.</summary>
public sealed record GecmisKaydi(
    DateTime Zaman,
    string KaynakKod,
    string HedefKod,
    string Kaynak,
    string Ceviri)
{
    public override string ToString() =>
        $"{Zaman:dd.MM HH:mm}  [{KaynakKod}→{HedefKod}]  {Kisalt(Kaynak)}  →  {Kisalt(Ceviri)}";

    private static string Kisalt(string metin, int sinir = 35)
    {
        var tek = metin.Replace("\r", " ").Replace("\n", " ");
        return tek.Length <= sinir ? tek : tek[..sinir] + "…";
    }
}
