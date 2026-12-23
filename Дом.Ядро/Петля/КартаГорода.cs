// Отметки героя на карте города (24.12.2026, план вылазок, 3.9). Карта лежит
// в нише у полки; на ней — только то, что герой видел сам: какой дом закрыт
// и почему, чья дверь заперта, что лежало в обысканном и что осталось.
//
// Между жизнями переходит не бумага, а память: отметка — строка-знание
// (`Округа.знания` → `Наследие.знания`) с приставкой «карта:». Город от зерна
// тот же, и отметка прошлой жизни говорит, что там лежало, а не что оно
// ещё там.
//
//   карта:жизнь|место|слово|нашёл|осталось
//     садовая/2                      — дом: слово причины, почему не войти
//     садовая/1/3                    — квартира: какая дверь
//     садовая/1/3/кухня/холодильник  — обысканная вещь: «еда=2,вода=1»

using System.Globalization;

namespace Дом.Ядро;

/// <summary>Одна отметка: в какой жизни, где, чем и что там лежало.</summary>
public sealed record Отметка(int жизнь, string где, string слово,
                             IReadOnlyDictionary<string, double> нашёл, IReadOnlyDictionary<string, double> осталось)
{
    public static Отметка Слово(int жизнь, string где, string слово) => new(жизнь, где, слово, КартаГорода.ПУСТО, КартаГорода.ПУСТО);
}

public static class КартаГорода
{
    /// <summary>Приставка отметок в знаниях.</summary>
    public const string ПРИСТАВКА = "карта:";

    public static readonly IReadOnlyDictionary<string, double> ПУСТО = new Dictionary<string, double>();

    public static bool Отметка_ли(string знание) => знание.StartsWith(ПРИСТАВКА, StringComparison.Ordinal);

    private static string Числа(IReadOnlyDictionary<string, double> ч)
        => string.Join(",", ч.Where(п => п.Value > 1e-9).OrderBy(п => п.Key, StringComparer.Ordinal)
                              .Select(п => $"{п.Key}={п.Value.ToString("0.##", CultureInfo.InvariantCulture)}"));

    private static IReadOnlyDictionary<string, double>? Числа(string с)
    {
        var @out = new SortedDictionary<string, double>(StringComparer.Ordinal);
        foreach (string пара in с.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            int i = пара.IndexOf('=');
            if (i <= 0 || !double.TryParse(пара[(i + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                return null;
            @out[пара[..i]] = v;
        }
        return @out;
    }

    public static string Строкой(Отметка о)
        => $"{ПРИСТАВКА}{о.жизнь.ToString(CultureInfo.InvariantCulture)}|{о.где}|{о.слово}|{Числа(о.нашёл)}|{Числа(о.осталось)}";

    /// <summary>Строка — отметкой; не отметка или испорчена — null.</summary>
    public static Отметка? Разобрать(string знание)
        => Отметка_ли(знание) && знание[ПРИСТАВКА.Length..].Split('|') is [var ж, var где, var слово, var н, var о] && где.Length > 0
           && int.TryParse(ж, NumberStyles.None, CultureInfo.InvariantCulture, out int жизнь)
           && Числа(н) is { } нашёл && Числа(о) is { } осталось
            ? new Отметка(жизнь, где, слово, нашёл, осталось) : null;

    /// <summary>Отметки по местам: у каждого — последняя.</summary>
    public static SortedDictionary<string, Отметка> Все(IEnumerable<string> знания)
    {
        var @out = new SortedDictionary<string, Отметка>(StringComparer.Ordinal);
        foreach (string з in знания)
            if (Разобрать(з) is { } о && (!@out.TryGetValue(о.где, out var была) || о.жизнь >= была.жизнь))
                @out[о.где] = о;
        return @out;
    }

    /// <summary>Поставить отметку: прежняя о том же месте стирается.</summary>
    public static void Отметить(Округа о, Отметка отметка)
        => о.Заменить(з => Разобрать(з)?.где == отметка.где, Строкой(отметка));

    /// <summary>В наследии о каждом месте — одна отметка, последняя; испорченных нет.</summary>
    public static void Подшить(ISet<string> знания)
    {
        var живые = Все(знания).Values.Select(Строкой).ToHashSet(StringComparer.Ordinal);
        foreach (string з in знания.Where(з => Отметка_ли(з) && !живые.Contains(з)).ToList())
            знания.Remove(з);
    }
}
