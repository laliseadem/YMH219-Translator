using System.Globalization;
using System.Speech.Synthesis;

namespace YMH219.Translator.Services;

/// <summary>Windows'un yüklü seslerini kullanarak metni sesli okur (System.Speech).</summary>
public sealed class SesServisi : IDisposable
{
    private readonly SpeechSynthesizer _sentezleyici = new();

    /// <returns>İlgili dil için yüklü bir ses bulunup okuma başladıysa true.</returns>
    public bool Konus(string metin, string dilKodu)
    {
        Durdur();

        var iki = new CultureInfo(dilKodu).TwoLetterISOLanguageName;
        var ses = _sentezleyici.GetInstalledVoices()
            .FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == iki);

        if (ses is null) return false;

        _sentezleyici.SelectVoice(ses.VoiceInfo.Name);
        _sentezleyici.SpeakAsync(metin); // arayüzü bloklamaz
        return true;
    }

    public void Durdur() => _sentezleyici.SpeakAsyncCancelAll();

    public void Dispose() => _sentezleyici.Dispose();
}
