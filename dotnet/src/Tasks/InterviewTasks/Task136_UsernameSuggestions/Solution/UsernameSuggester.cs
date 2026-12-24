namespace Tasks.InterviewTasks.Task136_UsernameSuggestions.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 136. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Резервные и оскорбительные имена? Их нужно исключать до проверки в БД.
//   • Нужны ли «красивые» варианты (имя_2026, the_имя) или годятся числа?
//
// Разбор. Запрос на каждого кандидата — это 10 обращений к БД ради
// одного ответа. Пачка из 10 кандидатов — один запрос. Если первые
// кандидаты свободны, второй запрос не делается вообще.
//
// Длина. Суффикс не должен вылезти за 20 символов: у имени из 20 символов
// сначала откусывается хвост, потом дописывается число.
//
// Регистр. Каталог мог сохранить «Anna» и вернуть именно так. Мы сводим
// ответ к нижнему регистру, иначе кандидат «anna» окажется «свободным».
//
// Что обычно спрашивают дальше:
//   • Как сделать то же без перебора (поиск ближайших свободных по индексу)?
//   • Как не допустить гонку между подсказкой и регистрацией?
// ============================================================================

public interface IUserDirectory
{
    /// <summary>Возвращает из переданных имён те, что уже заняты.</summary>
    Task<IReadOnlyCollection<string>> FindTakenAsync(
        IReadOnlyCollection<string> candidates, CancellationToken ct);
}

public class UsernameSuggester
{
    public const int MinLength = 3;
    public const int MaxLength = 20;
    public const int BatchSize = 10;
    public const int MaxBatches = 10;

    private readonly IUserDirectory _directory;

    public UsernameSuggester(IUserDirectory directory)
    {
        _directory = directory ?? throw new ArgumentNullException(nameof(directory));
    }

    public async Task<IReadOnlyList<string>> SuggestAsync(
        string desired, int count = 3, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(desired);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, 10);

        var name = Normalize(desired);
        var result = new List<string>();

        for (var batch = 0; batch < MaxBatches && result.Count < count; batch++)
        {
            var candidates = new List<string>(BatchSize);
            for (var i = 0; i < BatchSize; i++)
            {
                var number = batch * BatchSize + i;
                candidates.Add(number == 0 ? name : WithSuffix(name, number));
            }

            var taken = await _directory.FindTakenAsync(candidates, ct);
            var takenSet = new HashSet<string>(taken.Select(t => t.ToLowerInvariant()));

            foreach (var candidate in candidates)
            {
                if (takenSet.Contains(candidate))
                    continue;
                result.Add(candidate);
                if (result.Count == count)
                    break;
            }
        }

        return result;
    }

    private static string Normalize(string desired)
    {
        var chars = desired.Trim().ToLowerInvariant()
            .Where(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '_' or '.')
            .Take(MaxLength)
            .ToArray();
        if (chars.Length < MinLength)
            throw new ArgumentException("Имя слишком короткое", nameof(desired));
        return new string(chars);
    }

    private static string WithSuffix(string name, int number)
    {
        var suffix = number.ToString();
        var keep = Math.Min(name.Length, MaxLength - suffix.Length);
        return name[..keep] + suffix;
    }
}
