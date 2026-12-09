using System.Net;
using System.Text.Json;
using YMH219.Translator.Models;

namespace YMH219.Translator.Services;

/// <summary>
/// MyMemory (anahtarsız, ücretsiz) çeviri API'sini saran servis sınıfı.
/// Arayüzden bağımsızdır: tüm ağ ve JSON işi burada yapılır.
/// </summary>
public sealed class CeviriServisi : IDisposable
{
    public const int EnFazlaKarakter = 500; // MyMemory tek istekte en fazla 500 bayt/karakter kabul eder

    private const string TemelAdres = "https://api.mymemory.translated.net/get";
    private readonly HttpClient _http;

    public CeviriServisi()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    }

    public async Task<CeviriSonucu> CevirAsync(string metin, Dil kaynak, Dil hedef, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(metin))
            throw new CeviriHatasi("Çevrilecek metin boş olamaz.");
        if (metin.Length > EnFazlaKarakter)
            throw new CeviriHatasi($"Metin en fazla {EnFazlaKarakter} karakter olabilir.");
        if (kaynak.Kod == hedef.Kod)
            throw new CeviriHatasi("Kaynak ve hedef dil aynı olamaz.");

        var adres = $"{TemelAdres}?q={Uri.EscapeDataString(metin)}" +
                    $"&langpair={Uri.EscapeDataString($"{kaynak.Kod}|{hedef.Kod}")}";

        try
        {
            using var yanit = await _http.GetAsync(adres, iptal);
            yanit.EnsureSuccessStatusCode();
            var json = await yanit.Content.ReadAsStringAsync(iptal);
            return Coz(json);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            // Durum kodu yok => bağlantı hiç kurulamadı (çevrimdışı, DNS, güvenlik duvarı...)
            throw new CeviriHatasi("Çeviri servisine ulaşılamadı. İnternet bağlantınızı kontrol edin.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new CeviriHatasi($"Servis hata döndürdü (HTTP {(int)ex.StatusCode!}). Lütfen daha sonra tekrar deneyin.", ex);
        }
        catch (TaskCanceledException ex) when (!iptal.IsCancellationRequested)
        {
            // Kullanıcı iptal etmediği halde iptal oldu => zaman aşımı
            throw new CeviriHatasi("İstek zaman aşımına uğradı. Bağlantınız yavaş olabilir, tekrar deneyin.", ex);
        }
        catch (JsonException ex)
        {
            throw new CeviriHatasi("Servisten gelen cevap okunamadı.", ex);
        }
    }

    /// <summary>MyMemory JSON cevabını çözümler (System.Text.Json).</summary>
    private static CeviriSonucu Coz(string json)
    {
        using var belge = JsonDocument.Parse(json);
        var kok = belge.RootElement;

        // responseStatus bazen sayı (200), hata durumunda bazen metin ("403") gelir.
        var durum = 200;
        if (kok.TryGetProperty("responseStatus", out var d))
        {
            if (d.ValueKind == JsonValueKind.Number) durum = d.GetInt32();
            else if (d.ValueKind == JsonValueKind.String && int.TryParse(d.GetString(), out var n)) durum = n;
        }

        if (durum != 200)
        {
            if (durum == 429)
                throw new CeviriHatasi("Günlük ücretsiz çeviri sınırına ulaşıldı. Daha sonra tekrar deneyin.");

            var detay = kok.TryGetProperty("responseDetails", out var det) ? det.GetString() : null;
            throw new CeviriHatasi($"Servis çeviriyi yapamadı ({durum}): {detay}");
        }

        string? ceviri = null;
        if (kok.TryGetProperty("responseData", out var veri) &&
            veri.ValueKind == JsonValueKind.Object &&
            veri.TryGetProperty("translatedText", out var t))
        {
            ceviri = t.GetString();
        }

        if (string.IsNullOrWhiteSpace(ceviri))
            throw new CeviriHatasi("Servisten çeviri alınamadı.");

        if (ceviri.StartsWith("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase))
            throw new CeviriHatasi("Günlük ücretsiz çeviri sınırına ulaşıldı. Daha sonra tekrar deneyin.");

        ceviri = WebUtility.HtmlDecode(ceviri).Trim();

        // "matches" dizisi: topluluk çevirileri => sözlük tarzı alternatifler
        var alternatifler = new List<string>();
        if (kok.TryGetProperty("matches", out var eslesmeler) && eslesmeler.ValueKind == JsonValueKind.Array)
        {
            foreach (var e in eslesmeler.EnumerateArray())
            {
                if (!e.TryGetProperty("translation", out var tr)) continue;
                var ham = tr.GetString();
                if (string.IsNullOrWhiteSpace(ham)) continue;

                var temiz = WebUtility.HtmlDecode(ham).Trim();
                if (temiz.Equals(ceviri, StringComparison.OrdinalIgnoreCase)) continue;
                if (alternatifler.Contains(temiz, StringComparer.OrdinalIgnoreCase)) continue;

                alternatifler.Add(temiz);
                if (alternatifler.Count == 5) break;
            }
        }

        return new CeviriSonucu(ceviri, alternatifler);
    }

    public void Dispose() => _http.Dispose();
}
