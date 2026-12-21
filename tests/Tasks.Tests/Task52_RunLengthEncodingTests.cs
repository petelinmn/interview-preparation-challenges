using Tasks.Task52_RunLength;

namespace Tasks.Tests;

public class Task52_RunLengthEncodingTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("a", "1a")]
    [InlineData("aaabcc", "3a1b2c")]
    [InlineData("abc", "1a1b1c")]
    [InlineData("aaaaaaaaaaaa", "12a")]
    [InlineData("aabbaa", "2a2b2a")]
    [InlineData("  x", "2 1x")]
    public void Encode(string text, string expected) => Assert.Equal(expected, RunLengthEncoding.Encode(text));

    [Theory]
    [InlineData("a1")]
    [InlineData("11")]
    public void Encode_Digits_Throw(string text) =>
        Assert.Throws<ArgumentException>(() => RunLengthEncoding.Encode(text));

    [Theory]
    [InlineData("", "")]
    [InlineData("1a", "a")]
    [InlineData("3a1b2c", "aaabcc")]
    [InlineData("12a", "aaaaaaaaaaaa")]
    [InlineData("2 1x", "  x")]
    public void Decode(string encoded, string expected) => Assert.Equal(expected, RunLengthEncoding.Decode(encoded));

    [Theory]
    [InlineData("a")]
    [InlineData("a3a")]
    [InlineData("3")]
    [InlineData("0a")]
    [InlineData("2a3")]
    [InlineData("99999999999a")]
    public void Decode_Invalid_Throws(string encoded) =>
        Assert.Throws<FormatException>(() => RunLengthEncoding.Decode(encoded));

    [Fact]
    public void Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => RunLengthEncoding.Encode(null!));
        Assert.Throws<ArgumentNullException>(() => RunLengthEncoding.Decode(null!));
    }

    [Fact]
    public void RoundTrip_RandomStrings()
    {
        var random = new Random(7);
        for (var i = 0; i < 500; i++)
        {
            var text = new string(Enumerable.Range(0, random.Next(0, 60)).Select(_ => (char)('a' + random.Next(3))).ToArray());

            Assert.Equal(text, RunLengthEncoding.Decode(RunLengthEncoding.Encode(text)));
        }
    }

    [Fact(Timeout = 10_000)]
    public async Task LongInput_IsLinear() => await Task.Run(() =>
    {
        var text = new string('a', 1_000_000) + new string('b', 1_000_000);

        Assert.Equal("1000000a1000000b", RunLengthEncoding.Encode(text));
    });
}
