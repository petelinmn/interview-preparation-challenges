using System.Collections.Concurrent;
using System.Collections.ObjectModel;

namespace Tasks.Task13_RequestCounter;

// ============================================================================
// Задача 13: потокобезопасный счётчик запросов
// ============================================================================
//
// Контекст. Middleware в ASP.NET Core считает, сколько раз вызывался каждый
// эндпоинт, а /metrics отдаёт статистику. Счётчик — singleton, Increment
// вызывается на каждый запрос из многих потоков одновременно.
//
// Требования:
//   1. Increment(endpoint) увеличивает счётчик эндпоинта на 1.
//   2. Get(endpoint) — текущее значение (0, если вызовов не было).
//   3. Total — сумма по всем эндпоинтам.
//   4. Snapshot() — копия всех счётчиков на текущий момент. Это именно
//      копия: последующие Increment её не меняют.
//   5. Регистр в пути не важен: "/api/Users" и "/API/users" — один эндпоинт.
//   6. endpoint == null -> ArgumentNullException.
//   7. Потокобезопасность: 8 потоков по 100 000 Increment — ни одного
//      потерянного увеличения.
//
// Подумай, прежде чем писать:
//   • Почему _count++ не потокобезопасен, даже для одного поля?
//   • Почему ConcurrentDictionary тут не спасает: dict[key]++ — это сколько операций?
//   • Три варианта: lock + Dictionary; ConcurrentDictionary.AddOrUpdate;
//     ConcurrentDictionary<string, StrongBox<long>> + Interlocked.Increment.
//     Чем они отличаются под нагрузкой?
//   • Чем long опаснее int при чтении на 32-битной платформе? (Interlocked.Read)
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task13"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Самое простое корректное решение — обычный Dictionary и один lock
//      на каждую операцию. Начни с него.
//   2. Регистронезависимость — это параметр конструктора словаря
//      (StringComparer.OrdinalIgnoreCase).
// ============================================================================

public sealed class RequestCounter
{
    private readonly ConcurrentDictionary<string, long> _dict = new(StringComparer.OrdinalIgnoreCase);

    public long Total { 
        get {
            return _dict.Sum(i => i.Value);
        }
    }

    public void Increment(string endpoint)
    {
        EnsureEndpointIsValid(endpoint);
        

        _dict.AddOrUpdate(endpoint, 1, static (_, v) => v + 1);
    }

    public long Get(string endpoint)
    {
        EnsureEndpointIsValid(endpoint);

        if (_dict.TryGetValue(endpoint, out var value)) return value;

        return 0;
    }

    public IReadOnlyDictionary<string, long> Snapshot()
    {
        return new ReadOnlyDictionary<string, long>(_dict.ToDictionary(i => i.Key, i => i.Value, StringComparer.OrdinalIgnoreCase));
    }

    void EnsureEndpointIsValid(string endpoint)
    {
        if (endpoint ==  null)
        {
            throw new ArgumentNullException(nameof(endpoint));
        }
    }
}




/*
 public sealed class RequestCounter
{
    Dictionary<string, long> _dict = new(StringComparer.OrdinalIgnoreCase);
    Lock _lock = new();

    public long Total { 
        get {
            lock(_lock)
            {
                return _dict.Sum(i => i.Value);
            };
        }
    }

    public void Increment(string endpoint)
    {
        EnsureEndpointIsValid(endpoint);
        
        lock(_lock)
        {
            if (!_dict.TryGetValue(endpoint, out var curVal))
            {
                _dict[endpoint] = 1;
            } else
            {
                _dict[endpoint] = curVal + 1;
            }
        }
    }

    public long Get(string endpoint)
    {
        EnsureEndpointIsValid(endpoint);

        lock(_lock)
        {
            if (_dict.TryGetValue(endpoint, out var value)) return value;

            return 0;
        }
    }

    public IReadOnlyDictionary<string, long> Snapshot()
    {
        lock(_lock)
        {
            return new ReadOnlyDictionary<string, long>(_dict.ToDictionary(i => i.Key, i => i.Value, StringComparer.OrdinalIgnoreCase));
        }
    }

    void EnsureEndpointIsValid(string endpoint)
    {
        if (endpoint ==  null)
        {
            throw new ArgumentNullException(nameof(endpoint));
        }
    }
}
 */