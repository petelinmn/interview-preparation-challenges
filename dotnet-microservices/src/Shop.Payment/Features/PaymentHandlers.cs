using Microsoft.EntityFrameworkCore;
using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;
using Shop.Payment.Data;
using Shop.Payment.Domain;

namespace Shop.Payment.Features;

/// <summary>
/// Списание. Обращение к шлюзу выполняется ВНЕ транзакции базы (не держим соединение и блокировки на время сетевого вызова),
/// а запись результата и ответное сообщение фиксируются вместе. Если процесс упадёт между списанием и записью,
/// повторная доставка снова вызовет шлюз с тем же ключом идемпотентности и получит тот же результат.
/// </summary>
public sealed class ChargePaymentHandler(PaymentDb db, IPaymentGateway gateway, TimeProvider time, ILogger<ChargePaymentHandler> log)
    : IMessageHandler<ChargePayment>
{
    public async Task HandleAsync(ChargePayment message, CancellationToken ct)
    {
        var existing = await db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.OrderId == message.OrderId, ct);
        ChargeResult? result = null;
        string? failure = null;
        if (existing is null)
        {
            try
            {
                result = await gateway.ChargeAsync(message.OrderId, message.AmountCents, ct);
            }
            catch (PaymentGatewayUnavailableException e)
            {
                log.LogWarning(e, "Шлюз недоступен для заказа {OrderId}", message.OrderId);
                failure = e.Message;
            }
        }

        await Inbox.RunOnceAsync(db, message.MessageId, nameof(ChargePayment), async () =>
        {
            var record = await db.Payments.FirstOrDefaultAsync(p => p.OrderId == message.OrderId, ct);
            if (record is null)
            {
                var now = time.GetUtcNow();
                record = new PaymentRecord
                {
                    OrderId = message.OrderId, AmountCents = message.AmountCents, CreatedAt = now, UpdatedAt = now,
                    Status = result switch
                    {
                        { Approved: true } => PaymentStatus.Succeeded,
                        { Approved: false } => PaymentStatus.Declined,
                        _ => PaymentStatus.GatewayUnavailable,
                    },
                    Reason = result?.DeclineReason ?? failure,
                    Reference = result?.Reference,
                };
                db.Payments.Add(record);
            }

            // Ответ строим по сохранённой записи: повторный запрос по тому же заказу получит тот же исход.
            db.EnqueueRabbit(record.Charged
                ? new PaymentSucceeded(message.OrderId)
                : new PaymentFailed(message.OrderId, record.Reason ?? "Платёж не выполнен"));
        }, ct);
    }
}

/// <summary>Возврат денег за заказ, который закрылся раньше, чем пришло подтверждение оплаты.</summary>
public sealed class RefundPaymentHandler(PaymentDb db, TimeProvider time, ILogger<RefundPaymentHandler> log)
    : IMessageHandler<RefundPayment>
{
    public async Task HandleAsync(RefundPayment message, CancellationToken ct)
    {
        await Inbox.RunOnceAsync(db, message.MessageId, nameof(RefundPayment), async () =>
        {
            var record = await db.Payments.FirstOrDefaultAsync(p => p.OrderId == message.OrderId, ct);
            if (record is not { Status: PaymentStatus.Succeeded })
                return;   // нечего возвращать или уже возвращено
            record.Status = PaymentStatus.Refunded;
            record.UpdatedAt = time.GetUtcNow();
            log.LogInformation("Возврат по заказу {OrderId}: {Amount} коп.", record.OrderId, record.AmountCents);
        }, ct);
    }
}
