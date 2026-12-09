# YMH219-Translator — Çok Dilli Sözlük ve Çeviri Uygulaması

Nesne Tabanlı Programlama (YMH 219) ek uygulama ödevi.
Kullanıcının girdiği metni bir web servisi (API) üzerinden seçilen başka bir dile çeviren Windows Forms uygulaması.

**Öğrenci:** Lalise Adem Wado — **Öğrenci No:** 240541610   

## Kullanılan Teknolojiler

- C# / .NET 10, Windows Forms (VS Code ile geliştirildi)
- `HttpClient` + `async/await` (arayüzü bloklamayan ağ çağrıları)
- `System.Text.Json` (JSON cevabını çözümleme ve geçmişi kaydetme)
- NuGet: `System.Speech` 9.0.0 (çevrilen metni sesli okutma)
- **API tercihi:** [MyMemory Translated](https://mymemory.translated.net/doc/spec.php) — ücretsiz ve **anahtarsız** olduğu için
  repoda herhangi bir API anahtarı bulunmaz. (Anonim kullanımda günlük kota sınırlıdır.)

## Kurulum ve Çalıştırma

Gereksinimler: Windows, [.NET 10 SDK](https://dotnet.microsoft.com/download), internet bağlantısı.

```bash
git clone https://github.com/laliseadem/YMH219-Translator.git
cd YMH219-Translator
dotnet run
```

VS Code'da klasörü açıp `F5` (C# Dev Kit) ya da terminalde `dotnet run` yeterlidir.

## Temel Özellikler

- Kaynak ve hedef dil seçimi (14 dillik hazır liste), diller arası **⇄ değiştirme** düğmesi
- Asenkron çeviri: istek sürerken ilerleme çubuğu görünür, arayüz donmaz, **İptal** düğmesi vardır
- `Ctrl+Enter` ile hızlı çeviri, 500 karakter sayacı
- **Sözlük görünümü:** servisin döndürdüğü alternatif çeviriler listelenir; çift tıklayınca sonuca alınır
- **Çeviri geçmişi:** listelenir, çift tıklayarak yeniden yüklenir, silinebilir
- **Geçmişi dosyaya kaydetme:** otomatik olarak `%AppData%\YMH219-Translator\gecmis.json` dosyasına yazılır; ayrıca `.txt` olarak dışa aktarılabilir
- **Sesli okuma:** çeviri, Windows'ta yüklü sesle okunur
- Hata yönetimi: çevrimdışı, zaman aşımı, kota aşımı, bozuk cevap durumlarında anlaşılır mesaj gösterilir; uygulama kapanmaz

## Proje Yapısı

```
Models/     Dil, CeviriSonucu, GecmisKaydi
Services/   CeviriServisi (API + JSON), GecmisServisi (dosya), SesServisi (TTS), CeviriHatasi
MainForm.cs Arayüz (yalnızca kullanıcı etkileşimi)
```

## Ekran Görüntüleri

| Çeviri | Çevrimdışı hata mesajı |
| --- | --- |
| ![Çeviri](docs/ekran1.png) | ![Hata](docs/ekran3.png) |
| ![Çeviri](docs/ekran2.png) |



## Bilinen Sınırlamalar / Geliştirme Notları

- Tek istekte en fazla 500 karakter çevrilebilir (MyMemory sınırı); anonim kullanımda günlük kota vardır.
- Sesli okuma `System.Speech` kullanır; bilgisayarda hedef dil için yüklü ses yoksa uyarı gösterilir.
- Uygulama yalnızca Windows'ta çalışır (Windows Forms).
- Geliştirme fikri: kaynak dili otomatik algılama, geçmişte arama/filtreleme.
