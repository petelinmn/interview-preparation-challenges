using Tasks.Task30_Strings;

namespace Tasks.Tests;

public class Task30_TextUtilsTests
{
    [Theory]
    // [InlineData("", true)]
    // [InlineData("a", true)]
    // [InlineData("level", true)]
    // [InlineData("Level", true)]
    // [InlineData("A man, a plan, a canal: Panama", true)]
    // [InlineData("12321", true)]
    // [InlineData("Нажал кабан на баклажан", true)]
    // [InlineData("hello", false)]
    // [InlineData("ab", false)]
    [InlineData("0P", false)]
    public void IsPalindrome(string text, bool expected) =>
        Assert.Equal(expected, TextUtils.IsPalindrome(text));

    [Theory]
    [InlineData("hello world", "world hello")]
    [InlineData("  one   two  three ", "three two one")]
    [InlineData("single", "single")]
    [InlineData("a\tb\nc", "c b a")]
    [InlineData("   ", "")]
    [InlineData("", "")]
    public void ReverseWords(string text, string expected) =>
        Assert.Equal(expected, TextUtils.ReverseWords(text));

    [Theory]
    [InlineData("", 0)]
    [InlineData("hello", 2)]
    [InlineData("AEIOU aeiou", 10)]
    [InlineData("rhythm", 0)]
    [InlineData("Привет", 0)]
    public void CountVowels(string text, int expected) =>
        Assert.Equal(expected, TextUtils.CountVowels(text));

    [Fact]
    public void Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => TextUtils.IsPalindrome(null!));
        Assert.Throws<ArgumentNullException>(() => TextUtils.ReverseWords(null!));
        Assert.Throws<ArgumentNullException>(() => TextUtils.CountVowels(null!));
    }
}
