using Tasks.CodeReview.Task158_Transfer;

namespace Tasks.Tests;

public class Task158_TransferTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Accounts : IAccounts
    {
        public readonly Dictionary<string, decimal> Balances = new() { ["a"] = 100, ["b"] = 100 };
        public bool FailCredit;

        public async Task<decimal> GetBalanceAsync(string account)
        {
            var balance = Balances[account];
            await Task.Yield();
            await Task.Delay(10);
            return balance;
        }

        public Task SetBalanceAsync(string account, decimal balance)
        {
            if (FailCredit && account == "b") throw new IOException("нет связи");
            lock (Balances) Balances[account] = balance;
            return Task.CompletedTask;
        }
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("a", "b", -50)]
    [InlineData("a", "a", 50)]
    public async Task Неверный_перевод_отклоняется(string from, string to, int amount)
    {
        var accounts = new Accounts();

        Assert.False(await new TransferService(accounts).TransferAsync(Guid.NewGuid(), from, to, amount));
        Assert.Equal(100, accounts.Balances["a"]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Параллельные_переводы_не_тратят_деньги_дважды()
    {
        var accounts = new Accounts();
        var service = new TransferService(accounts);

        var results = await Task.WhenAll(
            service.TransferAsync(Guid.NewGuid(), "a", "b", 80),
            service.TransferAsync(Guid.NewGuid(), "a", "b", 80));

        Assert.Single(results, r => r);
        Assert.Equal(20, accounts.Balances["a"]);
        Assert.Equal(180, accounts.Balances["b"]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Повтор_запроса_не_списывает_дважды()
    {
        var accounts = new Accounts();
        var service = new TransferService(accounts);
        var id = Guid.NewGuid();

        Assert.True(await service.TransferAsync(id, "a", "b", 30));
        Assert.True(await service.TransferAsync(id, "a", "b", 30));

        Assert.Equal(70, accounts.Balances["a"]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Сбой_зачисления_возвращает_деньги()
    {
        var accounts = new Accounts { FailCredit = true };
        var service = new TransferService(accounts);
        var id = Guid.NewGuid();

        await Assert.ThrowsAsync<IOException>(() => service.TransferAsync(id, "a", "b", 30));
        Assert.Equal(100, accounts.Balances["a"]);

        accounts.FailCredit = false;
        Assert.True(await service.TransferAsync(id, "a", "b", 30));
        Assert.Equal(70, accounts.Balances["a"]);
    }
}
