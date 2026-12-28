namespace Tasks.CodeReview.Task158_Transfer;

// ============================================================================
// Задача 158 (code review): перевод денег
// ============================================================================
//
// Сервис один. Клиент при таймауте повторяет запрос с тем же requestId.
//
// Что должен делать класс:
//   • amount <= 0 или from == to -> false, ничего не меняется.
//   • Перевод только если на счёте хватает денег; одновременные переводы
//     не уводят баланс в минус и не теряют обновления.
//   • Повтор с тем же requestId не списывает второй раз и возвращает true.
//   • Если зачисление упало, списанные деньги возвращаются, исключение
//     пробрасывается, а повтор с тем же requestId выполняется заново.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task158_"
// ============================================================================

public interface IAccounts
{
    Task<decimal> GetBalanceAsync(string account);

    Task SetBalanceAsync(string account, decimal balance);
}

public sealed class TransferService(IAccounts accounts)
{
    public async Task<bool> TransferAsync(Guid requestId, string from, string to, decimal amount)
    {
        var fromBalance = await accounts.GetBalanceAsync(from);
        var toBalance = await accounts.GetBalanceAsync(to);
        if (fromBalance < amount)
            return false;

        await accounts.SetBalanceAsync(from, fromBalance - amount);
        await accounts.SetBalanceAsync(to, toBalance + amount);
        return true;
    }
}
