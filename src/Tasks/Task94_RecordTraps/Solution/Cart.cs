namespace Tasks.Task94_RecordTraps.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 94. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Что генерирует компилятор для record: Equals, GetHashCode, ToString,
// ==/!=, Deconstruct и копирующий конструктор (для with). Equals сравнивает
// каждое поле через EqualityComparer<T>.Default. Для string и int это
// сравнение по значению, а для List<string> или IReadOnlyList<string>
// используется Object.Equals, то есть СРАВНЕНИЕ ССЫЛОК. Две корзины с
// одинаковыми по содержимому списками окажутся неравными.
//
// Решение: переопределить Equals(Cart?) и GetHashCode. Сравнение
// списков — SequenceEqual; хеш считаем по всем элементам (HashCode.Add) и
// по Id: равные объекты обязаны давать один хеш.
//
// `with` вызывает копирующий конструктор, который копирует поля как есть:
// поверхностно. Это нормально, если список неизменяемый. Если бы в записи лежал
// настоящий List<string>, копия и оригинал делили бы один и тот же список, и
// изменение через одну было бы видно в другой.
//
// Неизменяемость:
//   • Позиционный параметр Items генерирует свойство `{ get; init; }`
//     с присвоением напрямую. Чтобы скопировать значение, объявляем
//     СВОЁ свойство с тем же именем: `public IReadOnlyList<string> Items { get; } = ...`
//     (инициализатор видит параметр конструктора Items). Компилятор не
//     генерирует свойство, если оно уже объявлено.
//   • Array.AsReadOnly / ReadOnlyCollection<T> — обёртка, в которую нельзя
//     писать даже через приведение к IList<T> (IsReadOnly == true).
//     IReadOnlyList<T> сам по себе только интерфейс: за ним может
//     скрываться изменяемый List<T>, который можно привести обратно.
//     Для настоящей неизменяемости есть ImmutableArray<T>/ImmutableList<T>
//     из System.Collections.Immutable.
//
// WithItem создаёт новую корзину через конструктор, чтобы проходил тот же
// путь копирования, что и при обычном создании.
// ============================================================================

public sealed record Cart(string Id, IReadOnlyList<string> Items)
{
    public IReadOnlyList<string> Items { get; } =
        Items is null ? throw new ArgumentNullException(nameof(Items)) : Array.AsReadOnly(Items.ToArray());

    public bool Equals(Cart? other) =>
        other is not null
        && Id == other.Id
        && Items.SequenceEqual(other.Items);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Id);
        foreach (var item in Items)
            hash.Add(item);

        return hash.ToHashCode();
    }

    public Cart WithItem(string item) => new(Id, [.. Items, item]);
}
