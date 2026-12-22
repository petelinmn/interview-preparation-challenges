using System.Reflection;
using Tasks.Task91_Variance;

namespace Tasks.Tests;

public class Task91_VarianceWarmupTests
{
    [Fact]
    public void IProducer_IsCovariant()
    {
        var parameter = typeof(IProducer<>).GetGenericArguments()[0];

        Assert.True(parameter.GenericParameterAttributes.HasFlag(GenericParameterAttributes.Covariant));
        Assert.True(typeof(IProducer<Fruit>).IsAssignableFrom(typeof(ApplePicker)));
    }

    [Fact]
    public void IConsumer_IsContravariant()
    {
        var parameter = typeof(IConsumer<>).GetGenericArguments()[0];

        Assert.True(parameter.GenericParameterAttributes.HasFlag(GenericParameterAttributes.Contravariant));
        Assert.True(typeof(IConsumer<Apple>).IsAssignableFrom(typeof(FruitBasket)));
    }

    [Fact]
    public void AsFruits_ReturnsSameListWithoutCopy()
    {
        var apples = new List<Apple> { new() };

        var fruits = VarianceWarmup.AsFruits(apples);
        apples.Add(new Apple());

        Assert.Equal(2, fruits.Count);
        Assert.Same(apples[0], fruits[0]);
    }

    [Fact]
    public void TryStoreBanana_WorksForFruitArray_ButNotForAppleArray()
    {
        var fruits = new Fruit[1];
        Fruit[] disguised = new Apple[1];

        Assert.True(VarianceWarmup.TryStoreBanana(fruits));
        Assert.IsType<Banana>(fruits[0]);

        Assert.False(VarianceWarmup.TryStoreBanana(disguised));
        Assert.Null(disguised[0]);
    }

    [Fact]
    public void TryStoreBanana_EmptyArray_Throws() =>
        Assert.Throws<ArgumentException>(() => VarianceWarmup.TryStoreBanana([]));

    [Fact]
    public void Narrow_PassesAppleToFruitHandler()
    {
        Fruit? seen = null;

        var narrowed = VarianceWarmup.Narrow(f => seen = f);
        var apple = new Apple();
        narrowed(apple);

        Assert.Same(apple, seen);
    }

    [Fact]
    public void Widen_ReturnsFruitFromAppleFactory()
    {
        var widened = VarianceWarmup.Widen(() => new Apple());

        Assert.Equal("apple", widened().Name);
    }
}
