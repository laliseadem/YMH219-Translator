namespace YMH219.Translator.Models;

/// <summary>Seçilebilir bir dil (görünen ad + API dil kodu).</summary>
public sealed record Dil(string Ad, string Kod)
{
    public override string ToString() => Ad;

    /// <summary>Açılır menüde gösterilen hazır dil listesi.</summary>
    public static IReadOnlyList<Dil> Hazirlar { get; } = new[]
    {
        new Dil("Türkçe", "tr"),
        new Dil("İngilizce", "en"),
        new Dil("Almanca", "de"),
        new Dil("Fransızca", "fr"),
        new Dil("İspanyolca", "es"),
        new Dil("İtalyanca", "it"),
        new Dil("Portekizce", "pt"),
        new Dil("Felemenkçe", "nl"),
        new Dil("Lehçe", "pl"),
        new Dil("Rusça", "ru"),
        new Dil("Arapça", "ar"),
        new Dil("Japonca", "ja"),
        new Dil("Korece", "ko"),
        new Dil("Çince (Basitleştirilmiş)", "zh-CN"),
    };
}
