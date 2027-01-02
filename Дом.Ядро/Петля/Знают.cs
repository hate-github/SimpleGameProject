// Что соседи знают друг о друге сверх того, что помнит ядро (02.01.2027; просьба автора: «я же
// недаром писал все фразы для персонажей, а почему они как будто бы и не звучат»).
//
// Ядро двигает числа — страх, злость, близость, — а откуда они, не хранит: «знает, кто убил»
// и «видел, что ты вышел на мой крик» из них не прочесть. Здесь это записано рядом, глазами того,
// кто видел: смерть — с убийцей и свидетелями, налёт — с теми, кто ломал, и выходил ли герой.
//
// Наблюдатель: дом не трогает, пишет только в округу героя; без игрока его нет. Свидетель узнаётся
// по самому действию ядра: `Конфликт.on_death` роняет доверие видевших к убийце ровно на 2.5
// с ненавистью от 25, `Конфликт.run_siege` поднимает доверие жертвы к вышедшему на «доверие_за_защиту».

using System.Text.Json.Nodes;

namespace Дом.Ядро;

/// <summary>Налёт, каким его помнит дом: день, к кому, кто привёл и кто был, вышел ли герой.</summary>
public sealed record БылНалёт(int день, string кому, string вожак, IReadOnlyList<string> кто, bool герой_вышел = false);

public sealed class Знают
{
    private readonly Dictionary<string, (string убийца, HashSet<string> видели)> _убиты = new(StringComparer.Ordinal);
    private readonly List<БылНалёт> _налёты = new();
    private readonly HashSet<string> _герой_видел = new(StringComparer.Ordinal);
    private string? _сейчас_убит;

    /// <summary>Налёты этой жизни по порядку.</summary>
    public IReadOnlyList<БылНалёт> налёты => _налёты;

    /// <summary>Кто убил <paramref name="кого"/> — правда мира, а не знание; null — умер сам.</summary>
    public string? Убийца(string кого) => _убиты.TryGetValue(кого, out var у) ? у.убийца : null;

    /// <summary>Знает ли <paramref name="кто"/>, чьих это рук дело: видел сам.</summary>
    public bool Знает_убийцу(string кто, string кого) => _убиты.TryGetValue(кого, out var у) && у.видели.Contains(кто);

    /// <summary>Убил ли <paramref name="кто"/> кого-то на глазах у <paramref name="кого"/> — или null.</summary>
    public string? Видел_убийство(string видел, string убил)
        => _убиты.Where(п => п.Value.убийца == убил && п.Value.видели.Contains(видел)).Select(п => п.Key)
                 .OrderBy(x => x, StringComparer.Ordinal).FirstOrDefault();

    /// <summary>Видел ли герой эту смерть сам, а не узнал со слов.</summary>
    public bool Герой_видел(string кого) => _герой_видел.Contains(кого);

    /// <summary>Последний налёт к этому соседу не раньше чем <paramref name="дней"/> назад — или null.</summary>
    public БылНалёт? К_нему(string кому, int сегодня, int дней)
        => _налёты.LastOrDefault(н => н.кому == кому && сегодня - н.день <= дней);

    public void Слушать(House h, string герой)
    {
        h.hooks.on_событие.Add((дом, с) =>
        {
            _сейчас_убит = null;
            if (с.вид == ВидСобытия.СМЕРТЬ && с.кто is string умер)
            {
                if (с.кому is not string убийца)
                    return;
                _убиты[умер] = (убийца, new HashSet<string>(StringComparer.Ordinal));
                _сейчас_убит = умер;
            }
            else if (с.вид == ВидСобытия.НАЛЁТ && с.кому is string кому && с.кто is string вожак)
                _налёты.Add(new БылНалёт(с.день, кому, вожак, дом.сутки.состав_налёта.ToList()));
        });
        h.hooks.on_adjust.Add((кто, о_ком, доверие, злоба, _, _) =>
        {
            if (_сейчас_убит is string убит && _убиты[убит].убийца == о_ком && доверие == -2.5 && злоба >= 25)
                _убиты[убит].видели.Add(кто.id);
            else if (_налёты.Count > 0 && _налёты[^1] is { герой_вышел: false } н && н.кому == кто.id && н.день == h.day
                     && string.Equals(о_ком, герой, StringComparison.Ordinal) && доверие == h.B["доверие_за_защиту"])
                _налёты[^1] = н with { герой_вышел = true };
        });
        h.hooks.after_узнал_о_смерти.Add((дом, кто, умерший, итог) =>
        {
            _сейчас_убит = null;                // видевшие злятся раньше, чем узнают (`Конфликт.on_death`)
            // весть в ту же минуту, что и сама смерть, — видел своими глазами; позже — рассказали
            if (итог && string.Equals(кто.id, герой, StringComparison.Ordinal) && дом.события.Count > 0
                && дом.события[^1] is { вид: ВидСобытия.СМЕРТЬ } с && с.кто == умерший.id)
                _герой_видел.Add(умерший.id);
        });
    }

    private static JsonArray Строки(IEnumerable<string> что)
        => new(что.OrderBy(x => x, StringComparer.Ordinal).Select(x => (JsonNode?)x).ToArray());

    public JsonObject Сложить()
    {
        var убиты = new JsonObject();
        foreach (var (кого, у) in _убиты.OrderBy(п => п.Key, StringComparer.Ordinal))
            убиты[кого] = new JsonObject { ["убийца"] = у.убийца, ["видели"] = Строки(у.видели) };
        return new JsonObject
        {
            ["убиты"] = убиты,
            ["герой_видел"] = Строки(_герой_видел),
            ["налёты"] = new JsonArray(_налёты.Select(н => (JsonNode?)new JsonObject
            {
                ["день"] = н.день, ["кому"] = н.кому, ["вожак"] = н.вожак, ["кто"] = Строки(н.кто), ["вышел"] = н.герой_вышел,
            }).ToArray()),
        };
    }

    /// <summary>Поднять из сохранения; в старом этого нет — никто ничего не видел.</summary>
    public void Разложить(JsonObject? о)
    {
        static IEnumerable<string> Из(JsonNode? а) => (а as JsonArray)?.Select(x => x!.GetValue<string>()) ?? Array.Empty<string>();
        _убиты.Clear();
        _налёты.Clear();
        _герой_видел.Clear();
        _сейчас_убит = null;
        if (о is null)
            return;
        foreach (var (кого, у) in о["убиты"]!.AsObject())
            _убиты[кого] = (у!["убийца"]!.GetValue<string>(), Из(у["видели"]).ToHashSet(StringComparer.Ordinal));
        _герой_видел.UnionWith(Из(о["герой_видел"]));
        foreach (var н in о["налёты"]!.AsArray())
            _налёты.Add(new БылНалёт(н!["день"]!.GetValue<int>(), н["кому"]!.GetValue<string>(), н["вожак"]!.GetValue<string>(),
                                     Из(н["кто"]).ToList(), н["вышел"]!.GetValue<bool>()));
    }
}
