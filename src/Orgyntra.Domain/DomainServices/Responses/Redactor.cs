using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Orgyntra.DomainServices.Responses;

/// <summary>
/// Takes contact details, numbers and the names of the company's people out of a written answer before it is stored.
/// Not perfect, so nobody is shown the comments themselves either.
/// </summary>
public static partial class Redactor
{
    /// <summary>
    /// Names that are ordinary words too. Written in lower case they are taken as words: without "güven" or "umut"
    /// a comment would lose its meaning.
    /// </summary>
    private static readonly HashSet<string> OrdinaryWords =
    [
        "acar", "ada", "ak", "altin", "aslan", "ata", "ay", "aydin", "baris", "basak", "basar", "bilge", "bilgi", "bulut", "cagri", "can",
        "celik", "cesur", "cetin", "dal", "demir", "deniz", "destek", "doga", "dogan", "duman", "durmus", "emek", "er", "erken", "eski",
        "genc", "gul", "guler", "gumus", "gunes", "guven", "guzel", "hayat", "ilgi", "inan", "ipek", "kara", "kaya", "kisa", "koc", "kurt",
        "olgun", "onur", "ozen", "ozgur", "sahin", "savas", "saygi", "sen", "sert", "sevgi", "sevinc", "su", "tas", "toprak", "umit",
        "umut", "usta", "uygun", "uzun", "yalcin", "yeni", "yildiz", "zafer"
    ];

    /// <summary>Endings that follow a name without an apostrophe in careless writing, longest first.</summary>
    private static readonly string[] Endings =
    [
        "nin", "nun", "dan", "den", "tan", "ten", "yla", "yle", "lar", "ler", "gil",
        "ya", "ye", "yi", "yu", "in", "un", "da", "de", "ta", "te", "la", "le", "a", "e", "i", "u"
    ];

    /// <param name="names">First names and surnames, one word each.</param>
    public static string Redact(string text, IEnumerable<string> names)
    {
        text = text.Normalize(NormalizationForm.FormC);
        text = Email().Replace(text, "[e-posta]");
        text = Link().Replace(text, "[bağlantı]");
        text = Handle().Replace(text, "[kullanıcı]");
        text = Iban().Replace(text, "[iban]");
        text = LongNumber().Replace(text, "[numara]");

        var known = names.Select(Fold).Where(n => n.Length > 1).ToHashSet();
        return Word().Replace(text, word => IsName(word, known) ? "[isim]" : word.Value);
    }

    private static bool IsName(Match word, HashSet<string> known)
    {
        var written = word.Groups["stem"].Value;
        var stem = Fold(written);
        var name = known.Contains(stem)
            ? stem
            : Endings.Where(e => stem.Length - e.Length >= 4 && stem.EndsWith(e, StringComparison.Ordinal))
                .Select(e => stem[..^e.Length]).FirstOrDefault(known.Contains);
        return name is not null && (char.IsUpper(written[0]) || !OrdinaryWords.Contains(name));
    }

    /// <summary>One form for "Işıl", "ışıl", "IŞIL" and "isil".</summary>
    private static string Fold(string word)
    {
        var folded = new StringBuilder(word.Length);
        foreach (var letter in word.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)
            {
                folded.Append(letter == 'ı' ? 'i' : char.ToLowerInvariant(letter));
            }
        }

        return folded.ToString();
    }

    [GeneratedRegex(@"[\p{L}\d._%+-]+@[\p{L}\d-]+(\.[\p{L}\d-]+)+")]
    private static partial Regex Email();

    [GeneratedRegex(@"\b(https?://|www\.)\S+|\b[a-z\d-]+(\.[a-z\d-]+)*\.(com|net|org|io|tr|me|co)\b(/\S*)?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Link();

    [GeneratedRegex(@"(?<![\p{L}\d])@[\p{L}\d._]{2,}")]
    private static partial Regex Handle();

    [GeneratedRegex(@"\b[A-Z]{2}\d{2}(\s?[A-Z\d]{4}){3,7}(\s?[A-Z\d]{1,3})?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Iban();

    /// <summary>Telephone, identity and card numbers: ten digits or more, however they are spaced.</summary>
    [GeneratedRegex(@"\+?\(?\d([\s().-]{0,2}\d){9,}")]
    private static partial Regex LongNumber();

    [GeneratedRegex(@"(?<stem>\p{L}+)(['’‘`]\p{L}+)?")]
    private static partial Regex Word();
}
