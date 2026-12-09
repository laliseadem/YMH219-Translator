using YMH219.Translator.Models;
using YMH219.Translator.Services;

namespace YMH219.Translator;

/// <summary>
/// Ana pencere. Arayüz koddan kurulur (VS Code'da Designer olmadığı için).
/// Ağ/JSON/dosya işleri servis sınıflarındadır; burada yalnızca arayüz mantığı vardır.
/// </summary>
public sealed class MainForm : Form
{
    // Pastel renk paleti
    private static readonly Color Zemin = Color.FromArgb(250, 247, 255);
    private static readonly Color Lavanta = Color.FromArgb(214, 200, 250);
    private static readonly Color Nane = Color.FromArgb(190, 236, 210);
    private static readonly Color Gul = Color.FromArgb(252, 208, 222);
    private static readonly Color Yazi = Color.FromArgb(56, 48, 88);
    private static readonly Color Hata = Color.FromArgb(190, 50, 80);

    private readonly CeviriServisi _servis = new();
    private readonly GecmisServisi _gecmis = new();
    private readonly SesServisi _ses = new();
    private CancellationTokenSource? _iptal;
    private Dil? _sonHedef;

    private readonly ComboBox _cmbKaynak = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
    private readonly ComboBox _cmbHedef = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
    private readonly Button _btnDegistir = Buton("⇄", Lavanta, 46);
    private readonly TextBox _txtGiris = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = CeviriServisi.EnFazlaKarakter, Font = new Font("Segoe UI", 12f), BorderStyle = BorderStyle.FixedSingle };
    private readonly Label _lblSayac = new() { AutoSize = true, Margin = new Padding(10, 9, 0, 0) };
    private readonly Button _btnCevir = Buton("Çevir", Nane);
    private readonly Button _btnIptal = Buton("İptal", Gul, 90);
    private readonly Button _btnTemizle = Buton("Temizle", Lavanta, 90);
    private readonly ProgressBar _ilerleme = new() { Height = 6, Dock = DockStyle.Fill, MarqueeAnimationSpeed = 30 };
    private readonly TextBox _txtSonuc = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 12f), BorderStyle = BorderStyle.FixedSingle };
    private readonly Button _btnSesli = Buton("🔊 Sesli oku", Lavanta, 130);
    private readonly Button _btnKopyala = Buton("📋 Kopyala", Lavanta, 110);
    private readonly ListBox _lstAlt = new() { BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false };
    private readonly Label _lblDurum = new() { AutoSize = true, Padding = new Padding(0, 6, 0, 0) };
   private readonly ListBox _lstGecmis = new() { BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false, HorizontalScrollbar = true };
    private readonly Button _btnGecmisTemizle = Buton("Geçmişi sil", Gul, 110);
    private readonly Button _btnDisaAktar = Buton("Dosyaya kaydet", Lavanta, 130);

    private Dil Kaynak => (Dil)_cmbKaynak.SelectedItem!;
    private Dil Hedef => (Dil)_cmbHedef.SelectedItem!;

    public MainForm()
    {
        Text = "YMH219 – Çok Dilli Sözlük ve Çeviri";
        ClientSize = new Size(1020, 680);
        MinimumSize = new Size(860, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Zemin;
        ForeColor = Yazi;
        Font = new Font("Segoe UI", 10f);

        // Her ComboBox kendi listesine bağlanmalı; aynı listeyi paylaşırlarsa seçimleri birlikte değişir.
        _cmbKaynak.Items.AddRange(Dil.Hazirlar.Cast<object>().ToArray());
        _cmbHedef.Items.AddRange(Dil.Hazirlar.Cast<object>().ToArray());
        DilSec(_cmbKaynak, "en");
        DilSec(_cmbHedef, "tr");

        ArayuzuKur();
        OlaylariBagla();
        GecmisiListele();
        SayaciGuncelle();
        Mesgul(false);
        Durum("Hazır. Çevirmek için Ctrl+Enter da kullanabilirsiniz.");
    }

    // ---------------------------------------------------------------- Arayüz kurulumu

    private static Button Buton(string metin, Color renk, int genislik = 110)
    {
        var b = new Button
        {
            Text = metin,
            BackColor = renk,
            ForeColor = Yazi,
            FlatStyle = FlatStyle.Flat,
            Width = genislik,
            Height = 36,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 0),
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private static Label Baslik(string metin) => new()
    {
        Text = metin,
        AutoSize = true,
        Font = new Font("Segoe UI Semibold", 10f),
        Margin = new Padding(0, 10, 0, 4),
    };

    private static FlowLayoutPanel Satir(params Control[] kontroller)
    {
        var f = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
        f.Controls.AddRange(kontroller);
        return f;
    }

    private void ArayuzuKur()
    {
        _txtSonuc.BackColor = Color.White; // ReadOnly gri olmasın
        _lstAlt.BackColor = Color.White;
        _lstGecmis.BackColor = Color.White;

        var kok = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(16) };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        kok.Controls.Add(SolPanel(), 0, 0);
        kok.Controls.Add(SagPanel(), 1, 0);
        Controls.Add(kok);
    }

    private Control SolPanel()
    {
        var sol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(0, 0, 14, 0) };
        sol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void Ekle(Control c, SizeType tip = SizeType.AutoSize, float yuzde = 0)
        {
            sol.RowStyles.Add(new RowStyle(tip, yuzde));
            c.Dock = DockStyle.Fill;
            sol.Controls.Add(c);
        }

        var etiketKaynak = new Label { Text = "Kaynak dil:", AutoSize = true, Margin = new Padding(0, 9, 6, 0) };
        var etiketHedef = new Label { Text = "Hedef dil:", AutoSize = true, Margin = new Padding(0, 9, 6, 0) };
        _cmbKaynak.Margin = new Padding(0, 4, 8, 0);
        _cmbHedef.Margin = new Padding(0, 4, 0, 0);
        _btnDegistir.Margin = new Padding(0, 0, 8, 0);

        Ekle(Satir(etiketKaynak, _cmbKaynak, _btnDegistir, etiketHedef, _cmbHedef));
        Ekle(Baslik("Çevrilecek metin"));
        Ekle(_txtGiris, SizeType.Percent, 38);
        Ekle(Satir(_btnCevir, _btnIptal, _btnTemizle, _lblSayac));
        Ekle(_ilerleme);
        Ekle(Baslik("Çeviri"));
        Ekle(_txtSonuc, SizeType.Percent, 30);
        Ekle(Satir(_btnSesli, _btnKopyala));
        Ekle(Baslik("Sözlük – alternatif çeviriler (çift tıklayınca sonuca alınır)"));
        Ekle(_lstAlt, SizeType.Percent, 32);
        Ekle(_lblDurum);
        return sol;
    }

    private Control SagPanel()
    {
        var sag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        sag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sag.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sag.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var baslik = Baslik("Çeviri geçmişi (çift tıklayınca yeniden yüklenir)");
        baslik.Dock = DockStyle.Fill;
        _lstGecmis.Dock = DockStyle.Fill;
        var alt = Satir(_btnGecmisTemizle, _btnDisaAktar);

        sag.Controls.Add(baslik);
        sag.Controls.Add(_lstGecmis);
        sag.Controls.Add(alt);
        return sag;
    }

    private void OlaylariBagla()
    {
        _btnCevir.Click += async (_, _) => await CevirAsync();
        _btnIptal.Click += (_, _) => _iptal?.Cancel();
        _btnTemizle.Click += (_, _) => Temizle();
        _btnDegistir.Click += (_, _) => DilleriDegistir();
        _btnSesli.Click += (_, _) => Seslendir();
        _btnKopyala.Click += (_, _) => Kopyala();
        _btnGecmisTemizle.Click += (_, _) => GecmisiSil();
        _btnDisaAktar.Click += (_, _) => GecmisiDisaAktar();

        _txtGiris.TextChanged += (_, _) => SayaciGuncelle();
        _txtGiris.KeyDown += async (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await CevirAsync();
            }
        };

        _lstAlt.DoubleClick += (_, _) =>
        {
            if (_lstAlt.SelectedItem is string alt) _txtSonuc.Text = alt;
        };
        _lstGecmis.DoubleClick += (_, _) => GecmistenYukle();

        FormClosed += (_, _) =>
        {
            _iptal?.Cancel();
            _iptal?.Dispose();
            _servis.Dispose();
            _ses.Dispose();
        };
    }

    // ---------------------------------------------------------------- Çeviri

    private async Task CevirAsync()
    {
        if (!_btnCevir.Enabled) return; // zaten bir istek sürüyor (Ctrl+Enter ile çift tetiklenmesin)

        var metin = _txtGiris.Text.Trim();
        if (metin.Length == 0)
        {
            Durum("Lütfen çevrilecek bir metin girin.", hata: true);
            _txtGiris.Focus();
            return;
        }

        var kaynak = Kaynak;
        var hedef = Hedef;
        if (kaynak.Kod == hedef.Kod)
        {
            Durum("Kaynak ve hedef dil aynı olamaz.", hata: true);
            return;
        }

        _iptal?.Dispose();
        _iptal = new CancellationTokenSource();

        Mesgul(true);
        Durum("Çevriliyor…");
        try
        {
            // await sırasında arayüz iş parçacığı serbesttir => pencere donmaz.
            var sonuc = await _servis.CevirAsync(metin, kaynak, hedef, _iptal.Token);

            // await sonrası WinForms senkronizasyon bağlamı sayesinde yine arayüz iş parçacığındayız.
            _sonHedef = hedef;
            _txtSonuc.Text = sonuc.Metin;
            _lstAlt.Items.Clear();
            foreach (var alt in sonuc.Alternatifler) _lstAlt.Items.Add(alt);

            Durum(sonuc.Alternatifler.Count > 0
                ? $"Çeviri tamamlandı. {sonuc.Alternatifler.Count} alternatif bulundu."
                : "Çeviri tamamlandı.");

            GecmiseEkle(new GecmisKaydi(DateTime.Now, kaynak.Kod, hedef.Kod, metin, sonuc.Metin));
        }
        catch (CeviriHatasi ex)
        {
            Durum(ex.Message, hata: true);
            MessageBox.Show(this, ex.Message, "Çeviri yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (OperationCanceledException)
        {
            Durum("İstek iptal edildi.");
        }
        finally
        {
            Mesgul(false);
        }
    }

    private void DilleriDegistir()
    {
        var i = _cmbKaynak.SelectedIndex;
        _cmbKaynak.SelectedIndex = _cmbHedef.SelectedIndex;
        _cmbHedef.SelectedIndex = i;

        if (!string.IsNullOrWhiteSpace(_txtSonuc.Text))
        {
            _txtGiris.Text = _txtSonuc.Text;
            _txtSonuc.Clear();
            _lstAlt.Items.Clear();
        }
    }

    private void Temizle()
    {
        _txtGiris.Clear();
        _txtSonuc.Clear();
        _lstAlt.Items.Clear();
        Durum("Temizlendi.");
        _txtGiris.Focus();
    }

    private void Kopyala()
    {
        if (string.IsNullOrWhiteSpace(_txtSonuc.Text))
        {
            Durum("Kopyalanacak bir çeviri yok.", hata: true);
            return;
        }
        Clipboard.SetText(_txtSonuc.Text);
        Durum("Çeviri panoya kopyalandı.");
    }

    // ---------------------------------------------------------------- Sesli okuma

    private void Seslendir()
    {
        if (string.IsNullOrWhiteSpace(_txtSonuc.Text) || _sonHedef is null)
        {
            Durum("Önce bir çeviri yapın.", hata: true);
            return;
        }

        try
        {
            if (_ses.Konus(_txtSonuc.Text, _sonHedef.Kod))
                Durum("Sesli okunuyor…");
            else
                Durum($"Bu bilgisayarda {_sonHedef.Ad} için yüklü bir ses yok. Windows Ayarları > Konuşma bölümünden ses ekleyebilirsiniz.", hata: true);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or PlatformNotSupportedException)
        {
            Durum("Sesli okuma başlatılamadı: " + ex.Message, hata: true);
        }
    }

    // ---------------------------------------------------------------- Geçmiş

    private void GecmiseEkle(GecmisKaydi kayit)
    {
        try
        {
            _gecmis.Ekle(kayit);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Durum("Çeviri yapıldı ama geçmiş dosyaya yazılamadı: " + ex.Message, hata: true);
        }
        GecmisiListele();
    }

    private void GecmisiListele()
    {
        _lstGecmis.BeginUpdate();
        _lstGecmis.Items.Clear();
        foreach (var k in _gecmis.Kayitlar) _lstGecmis.Items.Add(k);
        _lstGecmis.EndUpdate();
    }

    private void GecmistenYukle()
    {
        if (_lstGecmis.SelectedItem is not GecmisKaydi k) return;

        DilSec(_cmbKaynak, k.KaynakKod);
        DilSec(_cmbHedef, k.HedefKod);
        _txtGiris.Text = k.Kaynak;
        _txtSonuc.Text = k.Ceviri;
        _lstAlt.Items.Clear();
        _sonHedef = Hedef;
        Durum("Geçmiş kaydı yüklendi.");
    }

    private void GecmisiSil()
    {
        if (_gecmis.Kayitlar.Count == 0)
        {
            Durum("Silinecek geçmiş yok.");
            return;
        }

        var cevap = MessageBox.Show(this, "Tüm çeviri geçmişi silinsin mi?", "Onay",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (cevap != DialogResult.Yes) return;

        try
        {
            _gecmis.Temizle();
            GecmisiListele();
            Durum("Geçmiş silindi.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Durum("Geçmiş silinemedi: " + ex.Message, hata: true);
        }
    }

    private void GecmisiDisaAktar()
    {
        if (_gecmis.Kayitlar.Count == 0)
        {
            Durum("Kaydedilecek geçmiş yok.", hata: true);
            return;
        }

        using var dlg = new SaveFileDialog
        {
            Title = "Çeviri geçmişini kaydet",
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = $"ceviri-gecmisi-{DateTime.Now:yyyyMMdd}.txt",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            _gecmis.DisaAktar(dlg.FileName);
            Durum("Geçmiş dosyaya kaydedildi.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Durum("Dosya kaydedilemedi: " + ex.Message, hata: true);
        }
    }

    // ---------------------------------------------------------------- Yardımcılar

   private static void DilSec(ComboBox kutu, string kod)
{
    for (var i = 0; i < kutu.Items.Count; i++)
    {
        if (kutu.Items[i] is Dil d && d.Kod == kod)
        {
            kutu.SelectedIndex = i;
            return;
        }
    }
}

    private void Mesgul(bool mesgul)
    {
        _btnCevir.Enabled = !mesgul;
        _btnIptal.Enabled = mesgul;
        _cmbKaynak.Enabled = !mesgul;
        _cmbHedef.Enabled = !mesgul;
        _btnDegistir.Enabled = !mesgul;
        _ilerleme.Style = mesgul ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
        if (!mesgul) _ilerleme.Value = 0;
    }

    private void SayaciGuncelle() =>
        _lblSayac.Text = $"{_txtGiris.TextLength}/{CeviriServisi.EnFazlaKarakter}";

    private void Durum(string mesaj, bool hata = false)
    {
        _lblDurum.ForeColor = hata ? Hata : Yazi;
        _lblDurum.Text = mesaj;
    }
}
