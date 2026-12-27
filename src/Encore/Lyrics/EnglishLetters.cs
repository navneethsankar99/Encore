using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Encore.Lyrics;

/// <summary>
/// Spells lyrics from other scripts in English letters, using the ICU library built into Windows.
/// This spells the sounds; it does not translate.
/// </summary>
/// <remarks>Known limits: Japanese kanji come out as Chinese readings, and Urdu loses its unwritten vowels.</remarks>
public static partial class EnglishLetters
{
    private static readonly Lazy<IntPtr> ToLatin = new(() =>
        utrans_openU("Any-Latin", -1, 0, IntPtr.Zero, 0, IntPtr.Zero, out _));

    [GeneratedRegex(@"[^\W\d_\u0000-\u024F\u1E00-\u1EFF]")]
    private static partial Regex OtherScript();

    public static bool IsEnglish(string text) => !OtherScript().IsMatch(text);

    public static string Convert(string text)
    {
        if (IsEnglish(text)) return text;

        var buffer = new char[text.Length * 8 + 16];
        text.CopyTo(0, buffer, 0, text.Length);
        int length = text.Length, limit = text.Length, status = 0;
        utrans_transUChars(ToLatin.Value, buffer, ref length, buffer.Length, 0, ref limit, ref status);
        if (status > 0) return text;       // positive ICU codes are errors; the original beats nothing
        var latin = new string(buffer, 0, length);

        if (Regex.IsMatch(text, @"[\u0900-\u0D7F]")) latin = UseIndianSpelling(latin, isNorthern: Regex.IsMatch(text, @"[\u0900-\u0AFF]"));
        return Regex.Replace(latin.Normalize(NormalizationForm.FormD), @"\p{Mn}", "");
    }

    /// <summary>Everyday Indian spelling (ch, sh, n for nasal vowels) instead of the scholarly one.</summary>
    private static string UseIndianSpelling(string text, bool isNorthern)
    {
        text = Regex.Replace(text, "c(?!h)", "ch");
        text = Regex.Replace(text, @"[\u015B\u1E63]", "sh");
        if (!isNorthern) return text;
        text = Regex.Replace(text, @"[\u1E41\u1E43](?![pbm])|m\u0310", "n");
        // Hindi and its neighbours do not pronounce a short final "a" (prema -> prem).
        return Regex.Replace(text, @"(?<=\p{L}[bcdfghjklmnpqrstvwxyz\u1E00-\u1EFF])a(?![\p{L}\p{M}])", "");
    }

    [DllImport("icu.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr utrans_openU(string id, int idLength, int direction, IntPtr rules, int rulesLength, IntPtr error, out int status);

    [DllImport("icu.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
    private static extern void utrans_transUChars(IntPtr transliterator, [In, Out] char[] text, ref int length, int capacity, int start, ref int limit, ref int status);
}
