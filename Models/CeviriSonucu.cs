namespace YMH219.Translator.Models;

/// <summary>Bir çeviri isteğinin sonucu: ana çeviri + sözlük tarzı alternatifler.</summary>
public sealed record CeviriSonucu(string Metin, IReadOnlyList<string> Alternatifler);
