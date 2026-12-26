// Увидели, как вещь исчезла (27.12.2026, правило автора 26.12): «если его увидят, то будет
// подозрение, и глаз будет не очень доволен… Он не дает очки после смерти. И игрок об этом
// узнает только когда умрет. И он скажет, кто заметил и когда.»
//
// Свидетеля жизни помнит округа (`Округа.Увидели`), после смерти — наследие, строкой среди
// знаний: новых полей у него не заводят. Хоть один за жизнь — и за неё нет углей, а лучшая
// жизнь остаётся прежней (`Петля.Закрыть`); накопленного не отнимают. До смерти об этом
// ни знака, ни мысли: говорит глаз на острове (`Дом.Экран.Зал`).

using System.Globalization;

namespace Дом.Ядро;

/// <summary>Кто увидел и когда.</summary>
/// <param name="кто">id соседа, «продавщица», «продавец» — или как зовут фигуру прохожего.</param>
/// <param name="кв">Квартира; ноль — не из этого дома.</param>
/// <param name="день">День метели; меньше единицы — было до неё.</param>
/// <param name="когда">«утро», «день», «вечер», «ночь».</param>
public readonly record struct Увидел(string кто, string пол, int кв, int день, string когда)
{
    /// <summary>Стоит за прилавком: зовётся делом, а не квартирой.</summary>
    public bool торгует => кто is ПриЛюдях.ПРОДАВЩИЦА or ПриЛюдях.ПРОДАВЕЦ;

    public string Строкой() => $"{кто}|{пол}|{кв.ToString(CultureInfo.InvariantCulture)}|{день.ToString(CultureInfo.InvariantCulture)}|{когда}";

    public static Увидел? Из(string строка)
        => строка.Split('|') is { Length: 5 } ч
           && int.TryParse(ч[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int кв)
           && int.TryParse(ч[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int день)
            ? new Увидел(ч[0], ч[1], кв, день, ч[4]) : null;
}

public static class ПриЛюдях
{
    public const string ПРОДАВЩИЦА = "продавщица", ПРОДАВЕЦ = "продавец";
    private const string ЗНАНИЕ = "при_людях:";

    /// <summary>Часть суток по часам мира — те же границы, что у соседей (`NPC.отрезок`).</summary>
    public static string Когда(double час) => час switch { < 5.0 => "ночь", < 12.0 => "утро", < 18.0 => "день", < 23.0 => "вечер", _ => "ночь" };

    /// <summary>Строки для наследия: жизнь, порядок, свидетель.</summary>
    public static IEnumerable<string> Знания(int жизнь, IReadOnlyList<Увидел> видели)
        => видели.Select((у, i) => $"{ЗНАНИЕ}{жизнь.ToString("0000", CultureInfo.InvariantCulture)}:{i.ToString("00", CultureInfo.InvariantCulture)}:{у.Строкой()}");

    /// <summary>Кто видел в эту жизнь — по порядку, как видели.</summary>
    public static IReadOnlyList<Увидел> Жизни(IEnumerable<string> знания, int жизнь)
        => Все(знания).Where(з => з.жизнь == жизнь).Select(з => з.у).ToList();

    /// <summary>Бывало ли такое в прежних жизнях.</summary>
    public static bool Раньше(IEnumerable<string> знания, int жизнь) => Все(знания).Any(з => з.жизнь < жизнь);

    private static IEnumerable<(int жизнь, Увидел у)> Все(IEnumerable<string> знания)
    {
        foreach (string з in знания.Where(з => з.StartsWith(ЗНАНИЕ, StringComparison.Ordinal)).OrderBy(з => з, StringComparer.Ordinal))
            if (з.Split(':', 4) is { Length: 4 } ч && int.TryParse(ч[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int жизнь)
                && Увидел.Из(ч[3]) is { } у)
                yield return (жизнь, у);
    }
}
