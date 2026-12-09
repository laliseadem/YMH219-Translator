namespace YMH219.Translator.Services;

/// <summary>Kullanıcıya olduğu gibi gösterilebilecek, anlaşılır mesaj taşıyan hata.</summary>
public sealed class CeviriHatasi : Exception
{
    public CeviriHatasi(string mesaj) : base(mesaj) { }
    public CeviriHatasi(string mesaj, Exception ic) : base(mesaj, ic) { }
}
