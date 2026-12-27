using Encore.Lyrics;

namespace Encore.Tests;

public class EnglishLettersTests
{
    [Theory]
    [InlineData("अब क्या करें ये इश्क़ में", "ab kya karen ye ishq men")]
    [InlineData("മലയാളം", "malayalam")]
    [InlineData("사랑해", "salanghae")]
    [InlineData("Beyoncé", "Beyoncé")]
    [InlineData("", "")]
    public void Spells_other_scripts_in_english_letters(string text, string expected) => Assert.Equal(expected, EnglishLetters.Convert(text));

    [Fact]
    public void Punctuation_and_notes_count_as_english() => Assert.True(EnglishLetters.IsEnglish("♫ [00:01.00] Hello, world…"));
}
