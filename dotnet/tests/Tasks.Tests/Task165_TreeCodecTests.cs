using Tasks.Task165_TreeCodec;

namespace Tasks.Tests;

public class Task165_TreeCodecTests
{
    [Fact]
    public void Туда_и_обратно()
    {
        var tree = new Node(1, new Node(1, Right: new Node(-5)), new Node(int.MaxValue));

        Assert.Equal(tree, TreeCodec.Deserialize(TreeCodec.Serialize(tree)));
        Assert.Null(TreeCodec.Deserialize(TreeCodec.Serialize(null)));
    }

    [Fact]
    public void Разные_формы_дают_разные_строки() =>
        Assert.NotEqual(TreeCodec.Serialize(new Node(1, new Node(2))), TreeCodec.Serialize(new Node(1, Right: new Node(2))));

    [Theory]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("abc")]
    public void Битая_строка(string text) => Assert.Throws<FormatException>(() => TreeCodec.Deserialize(text));
}
