// Лист дня (24.12.2026; автор: «в конце дня, когда там говорится + сколько то
// там еды, нужно как-то стильно оформить и грамотно поставить с точки зрения
// игрока»). Сводка строкой «запасы: еда -2, топливо +0.5» отвечала не на тот
// вопрос: игроку важно не на сколько убыло, а на сколько хватит. Поэтому еда,
// вода и топливо — всегда, с тем, сколько есть, и клетками по дням; прочее —
// только что изменилось. Числа и слова — те же, что в `Сеанс.Сводка`: лист
// их раскладывает, а не считает по-своему. В ленту J уходят прежние строки.

namespace Дом.Экран;

/// <summary>Строка полки: чего сколько, насколько сдвинулось за сутки
/// и на сколько дней хватит (null — днями не меряют).</summary>
public sealed record НаПолке(string что, double есть, double сдвиг, double? дней);

/// <summary>Лист дня: <paramref name="день"/> — прожитый, <paramref name="тепло"/> —
/// в квартире утром (null — до метели).</summary>
public sealed record ЛистДня(int день, IReadOnlyList<НаПолке> полка, double? тепло, double тепло_было,
                             IReadOnlyList<string> заметили, IReadOnlyList<(string слово, bool хуже)> тело)
{
    /// <summary>Клеток в ряду: неделя.</summary>
    public const int КЛЕТОК = 7;

    /// <summary>Меньше этого — красным: завтра уже не хватит.</summary>
    public const double МАЛО = 1.5;

    /// <summary>Мысль утра — подписью под листом, или пусто.</summary>
    public string мысль { get; init; } = "";

    /// <summary>Лист не об одних запасах (26.12): утро метели и конец жизни говорят словами —
    /// крупно под заголовком; <see cref="счёт"/> — что и сколько; <see cref="приписки"/> — мелко внизу.</summary>
    public IReadOnlyList<string> слова { get; init; } = Array.Empty<string>();
    public IReadOnlyList<(string что, string сколько)> счёт { get; init; } = Array.Empty<(string, string)>();
    public IReadOnlyList<string> приписки { get; init; } = Array.Empty<string>();

    /// <summary>Лист одних слов: день — тот, что кончился, под ним откроется следующий.</summary>
    public static ЛистДня Словами(int день, IReadOnlyList<string> слова)
        => new(день, Array.Empty<НаПолке>(), null, 0, Array.Empty<string>(), Array.Empty<(string, bool)>()) { слова = слова };

    /// <summary>Закрашена ли клетка <paramref name="n"/> (с нуля) и на какую долю.</summary>
    public static double Клетка(double дней, int n) => Math.Clamp(дней - n, 0.0, 1.0);

    /// <summary>Чем меряют жизнь — всегда на листе; топлива до метели не жгут.</summary>
    public static IReadOnlyList<string> Главное(bool метель)
        => метель ? new[] { "еда", "вода", "топливо" } : new[] { "еда", "вода" };
}
