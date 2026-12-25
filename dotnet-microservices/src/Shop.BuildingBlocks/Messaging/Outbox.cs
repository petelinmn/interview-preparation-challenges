using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Shop.Contracts.Messages;

namespace Shop.BuildingBlocks.Messaging;

public static class Destinations
{
    public const string Rabbit = "rabbit";
    public const string Kafka = "kafka";
}

/// <summary>Сообщение, записанное в той же транзакции, что и бизнес-данные. Его отправит фоновый публикатор.</summary>
public sealed class OutboxMessage
{
    public long Id { get; set; }
    public string Destination { get; set; } = "";   // rabbit | kafka
    public string Target { get; set; } = "";        // для Kafka тема; для RabbitMQ пусто (ключ маршрутизации = Type)
    public string? Key { get; set; }                // ключ партиции Kafka
    public string Type { get; set; } = "";
    public Guid MessageId { get; set; }
    public string Payload { get; set; } = "";
    public string? TraceParent { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public int Attempts { get; set; }
}

/// <summary>Запись «это сообщение этим потребителем уже обработано». Первичный ключ даёт идемпотентность.</summary>
public sealed class InboxMessage
{
    public Guid MessageId { get; set; }
    public string Consumer { get; set; } = "";
    public DateTimeOffset ProcessedAt { get; set; }
}

public static class OutboxModel
{
    public const string OutboxTable = "outbox_messages";
    public const string InboxTable = "inbox_messages";

    /// <summary>Вызывается из OnModelCreating каждого сервиса, у которого есть outbox/inbox.</summary>
    public static void ApplyOutboxInbox(this ModelBuilder b)
    {
        b.Entity<OutboxMessage>(e =>
        {
            e.ToTable(OutboxTable);
            e.HasKey(x => x.Id);
            e.Property(x => x.Destination).HasMaxLength(16);
            e.Property(x => x.Type).HasMaxLength(200);
            e.Property(x => x.Payload).HasColumnType("jsonb");
            // Частичный индекс: быстро находим только неотправленные.
            e.HasIndex(x => x.Id).HasFilter("\"SentAt\" IS NULL").HasDatabaseName("ix_outbox_unsent");
        });
        b.Entity<InboxMessage>(e =>
        {
            e.ToTable(InboxTable);
            e.HasKey(x => new { x.MessageId, x.Consumer });
        });
    }

    /// <summary>Добавляет команду/событие для RabbitMQ. Сохраняется вместе с остальными изменениями (SaveChanges).</summary>
    public static void EnqueueRabbit(this DbContext db, Message message) =>
        db.Set<OutboxMessage>().Add(Create(Destinations.Rabbit, "", null, message));

    /// <summary>Добавляет событие для Kafka (тема без префикса, ключ определяет партицию).</summary>
    public static void EnqueueKafka(this DbContext db, string topic, string key, Message message) =>
        db.Set<OutboxMessage>().Add(Create(Destinations.Kafka, topic, key, message));

    public static OutboxMessage Create(string destination, string target, string? key, Message message) => new()
    {
        Destination = destination,
        Target = target,
        Key = key,
        Type = message.GetType().Name,
        MessageId = message.MessageId,
        Payload = Json.Serialize(message),
        TraceParent = Activity.Current?.Id,
        CreatedAt = DateTimeOffset.UtcNow,
    };
}

/// <summary>Идемпотентная обработка: бизнес-действие и отметка «обработано» фиксируются одной транзакцией.</summary>
public static class Inbox
{
    /// <returns>true, если сообщение обработано сейчас; false, если это повтор и действие пропущено.</returns>
    public static async Task<bool> RunOnceAsync(DbContext db, Guid messageId, string consumer, Func<Task> action,
        CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var rows = await db.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO inbox_messages ("MessageId","Consumer","ProcessedAt") VALUES ({messageId},{consumer},{DateTimeOffset.UtcNow}) ON CONFLICT DO NOTHING""",
            ct);
        if (rows == 0)
        {
            await tx.RollbackAsync(ct);
            return false;
        }

        await action();
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
