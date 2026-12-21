using Tasks.Task84_Interfaces;

namespace Tasks.Tests;

public class Task84_ExplicitInterfacesTests
{
    [Fact]
    public void Duck_ExplicitImplementations_GiveDifferentResults()
    {
        var duck = new Duck();

        Assert.Equal("fly", ((IFlyer)duck).Move());
        Assert.Equal("swim", ((ISwimmer)duck).Move());
        Assert.Equal("fly+swim", duck.Both());
    }

    [Fact]
    public void Duck_HasNoPublicMove() =>
        Assert.Null(typeof(Duck).GetMethod("Move", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance));

    [Fact]
    public void Square_UsesDefaultDescribe()
    {
        IShape square = new Square(3);

        Assert.Equal(9, square.Area);
        Assert.Equal("Shape with area 9", square.Describe());
    }

    [Fact]
    public void Square_DoesNotExposeDescribeAsClassMember() =>
        Assert.Null(typeof(Square).GetMethod("Describe"));

    [Fact]
    public void Square_DefaultDescribe_FormatsFraction()
    {
        IShape square = new Square(1.5);

        Assert.Equal("Shape with area 2.25", square.Describe());
    }

    [Fact]
    public void Circle_OverridesDescribe()
    {
        IShape circle = new Circle(1.5);

        Assert.Equal(Math.PI * 1.5 * 1.5, circle.Area, 10);
        Assert.Equal("Circle r=1.5", circle.Describe());
    }

    [Fact]
    public void Describe_IsCultureIndependent()
    {
        var previous = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("ru-RU");

            Assert.Equal("Shape with area 2.25", ((IShape)new Square(1.5)).Describe());
            Assert.Equal("Circle r=1.5", ((IShape)new Circle(1.5)).Describe());
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previous;
        }
    }
}
