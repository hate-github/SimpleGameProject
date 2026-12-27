// Голос героя (23.12.2026; автор: «у текста должна быть вариация и варианты
// на разное состояние игрока»). Что он думает у вещи, лежит в `data/голос.json`:
// у каждого повода — несколько фраз, у фразы — условия («знает», «вторая»,
// «сходит», «холод»…). Кто герой сейчас, говорит `КтоГоворит`.
//
// Сперва — о том, что сейчас давит на тело, потом с самыми точными условиями, потом
// общие; дальше — по кругу. Герой — только мужчина (автор, 23.12): рода у фраз нет.
// Без броска: загрузил — думает то же. Подходящих нет — молчит (null).

using System.Text.Json.Nodes;
using Дом.Ядро;

namespace Дом.Экран;

/// <summary>
/// Герой, каким он сейчас думает: <paramref name="до_метели"/>; сколько жизней
/// прожито; рассудок; что давит на тело (`Беседы.Нужда`: «голод», «холод»…,
/// «болен»); <paramref name="ещё"/> — признаки самого повода («горит», «ночь»).
/// </summary>
public sealed record КтоГоворит(bool до_метели, int жизней, Порог порог, string? нужда,
                                IReadOnlyCollection<string> ещё)
{
    public КтоГоворит С(params string[] признаки) => this with { ещё = ещё.Concat(признаки).ToList() };

    /// <summary>Верно ли условие; «!x» — неверно x.</summary>
    public bool Верно(string у) => у.StartsWith('!') ? !Верно(у[1..]) : у switch
    {
        "до" => до_метели,
        "метель" => !до_метели,
        // о метели знает, кто её уже прожил, — и всякий, когда она идёт
        "знает" => жизней > 0 || !до_метели,
        "вторая" => жизней > 0,
        "третья" => жизней > 1,
        "сходит" => порог != Порог.ОБЫЧНО,
        _ => у == нужда || ещё.Contains(у),
    };
}

public sealed class ГолосГероя
{
    public const string ФАЙЛ = "голос.json";

    /// <summary>Состояния тела и души — слова `Беседы.Нужда` и болезнь.</summary>
    public static readonly IReadOnlyList<string> СОСТОЯНИЯ =
        new[] { "голод", "жажда", "холод", "усталость", "ранен", "страх", "тоска", "болен" };

    /// <summary>Условия, которые знает сам `КтоГоворит`.</summary>
    public static readonly IReadOnlyList<string> УСЛОВИЯ =
        new[] { "до", "метель", "знает", "вторая", "третья", "сходит" };

    public sealed record Фраза(string т, IReadOnlyList<string> когда);

    private readonly Dictionary<string, IReadOnlyList<Фраза>> _фразы = new(StringComparer.Ordinal);

    public ГолосГероя(JsonObject о)
    {
        foreach (var (повод, у) in о)
        {
            if (повод.StartsWith('_'))
                continue;
            _фразы[повод] = у!.AsArray().Select(ф => ф is JsonObject с
                ? new Фраза(с["т"]!.GetValue<string>(), с["когда"]!.GetValue<string>().Split(' ', StringSplitOptions.RemoveEmptyEntries))
                : new Фраза(ф!.GetValue<string>(), Array.Empty<string>())).ToList();
        }
    }

    public static ГолосГероя Прочитать(string папка)
        => new(JsonNode.Parse(File.ReadAllText(Path.Combine(папка, ФАЙЛ)))!.AsObject());

    public IReadOnlyCollection<string> поводы => _фразы.Keys;

    /// <summary>Есть ли у повода фразы: пока автор их не утвердил, повода в файле нет, а место в игре уже есть.</summary>
    public bool Есть(string повод) => _фразы.ContainsKey(повод);
    public IReadOnlyList<Фраза> Все(string повод) => _фразы[повод];

    /// <summary>Что из повода годится сейчас: сперва о том, что давит на тело,
    /// потом — с самыми точными условиями.</summary>
    public IReadOnlyList<string> Подходят(string повод, КтоГоворит к)
        => _фразы[повод].Where(ф => ф.когда.All(к.Верно)).OrderByDescending(ф => ф.когда.Any(СОСТОЯНИЯ.Contains))
                        .ThenByDescending(ф => ф.когда.Count).Select(ф => ф.т).ToList();

    /// <summary>Что скажет в <paramref name="раз"/>-й раз; null — нечего.</summary>
    public string? Сказать(string повод, КтоГоворит к, int раз)
        => Подходят(повод, к) is { Count: > 0 } из ? из[((раз % из.Count) + из.Count) % из.Count] : null;
}
