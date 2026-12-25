using Shop.Identity.Domain;

namespace Shop.UnitTests.Identity;

public class PasswordHasherTests
{
    private const int Fast = 1000;   // в тестах хватит малого числа итераций

    [Fact]
    public void CorrectPassword_Verifies() =>
        Assert.True(PasswordHasher.Verify("пароль-12345", PasswordHasher.Hash("пароль-12345", Fast)));

    [Fact]
    public void WrongPassword_DoesNotVerify() =>
        Assert.False(PasswordHasher.Verify("другой", PasswordHasher.Hash("пароль-12345", Fast)));

    [Fact]
    public void SamePassword_GivesDifferentHashes_BecauseOfSalt() =>
        Assert.NotEqual(PasswordHasher.Hash("abc12345", Fast), PasswordHasher.Hash("abc12345", Fast));

    [Fact]
    public void Hash_DoesNotContainPassword() =>
        Assert.DoesNotContain("секретный", PasswordHasher.Hash("секретный-пароль", Fast));

    [Theory]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("v1.abc.AAAA.BBBB")]
    [InlineData("v2.1000.AAAA.BBBB")]
    [InlineData("v1.1000.!!!.???")]
    public void MalformedStoredHash_IsRejected_WithoutThrowing(string stored) =>
        Assert.False(PasswordHasher.Verify("x", stored));

    [Fact]
    public void OldIterationCount_StillVerifies_ButNeedsRehash()
    {
        var old = PasswordHasher.Hash("пароль-12345", Fast);
        Assert.True(PasswordHasher.Verify("пароль-12345", old));
        Assert.True(PasswordHasher.NeedsRehash(old));
        Assert.False(PasswordHasher.NeedsRehash(PasswordHasher.Hash("x", PasswordHasher.DefaultIterations)));
    }
}

public class CredentialsTests
{
    [Theory]
    [InlineData("a@b.c", "12345678", null)]
    [InlineData("", "12345678", "Некорректный email")]
    [InlineData("no-at-sign", "12345678", "Некорректный email")]
    [InlineData("@b.c", "12345678", "Некорректный email")]
    [InlineData("a@b.c", "1234567", "Пароль короче 8 символов")]
    [InlineData("a@b.c", null, "Пароль короче 8 символов")]
    public void Validate(string? email, string? password, string? expected) =>
        Assert.Equal(expected, Credentials.Validate(email, password));

    [Fact]
    public void Email_IsNormalized() => Assert.Equal("user@shop.test", Credentials.NormalizeEmail("  User@Shop.TEST "));
}
