using Tasks.CodeReview.Task156_Dashboard;

namespace Tasks.Tests;

public class Task156_DashboardTests
{
    [Fact]
    public void Dispose_отписывается()
    {
        var feed = new PriceFeed();
        var dashboard = new Dashboard(feed);
        dashboard.Start();

        dashboard.Dispose();

        Assert.Equal(0, feed.SubscriberCount);
    }

    [Fact]
    public void Повторный_Start_не_подписывает_дважды()
    {
        var feed = new PriceFeed();
        using var dashboard = new Dashboard(feed);
        dashboard.Start();
        dashboard.Start();

        feed.Publish(1);

        Assert.Single(dashboard.History);
    }

    [Fact]
    public void Start_после_Dispose_запрещён()
    {
        var dashboard = new Dashboard(new PriceFeed());
        dashboard.Dispose();
        dashboard.Dispose();

        Assert.Throws<ObjectDisposedException>(dashboard.Start);
    }

    [Fact]
    public void История_ограничена()
    {
        var feed = new PriceFeed();
        using var dashboard = new Dashboard(feed);
        dashboard.Start();

        for (var i = 1; i <= Dashboard.Capacity + 5; i++) feed.Publish(i);

        Assert.Equal(Dashboard.Capacity, dashboard.History.Count);
        Assert.Equal(6, dashboard.History[0]);
    }

    [Fact]
    public void История_это_снимок()
    {
        var feed = new PriceFeed();
        using var dashboard = new Dashboard(feed);
        dashboard.Start();
        feed.Publish(1);
        var snapshot = dashboard.History;

        feed.Publish(2);

        Assert.Single(snapshot);
    }
}
