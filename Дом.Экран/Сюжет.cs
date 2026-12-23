// Сюжет до истинной концовки (замысел автора, 23.12.2026): что делать
// с заключёнными, которых дорого содержать, — подключить к виртуальной
// реальности; прожитое и то, как человек отвечал, уходит датасетом для нейросети.
// Глаз — ИИ-агент, следит за качеством.
//
// Здесь — правила без движка: что герой помнит о самом мире и когда ему
// открывается следующее. Помнится строками в `Наследие.знания` с приставкой
// `ПРИСТАВКА`: новых полей у наследия нет. Знание, начинающееся с неё, —
// служебное, словами в монолог не идёт (кроме «за воротами прямо»).

using Дом.Ядро;

namespace Дом.Экран;

public static class Сюжет
{
    public const string ПРИСТАВКА = "сюжет:";

    /// <summary>Спросил у глаза: «сюжет:спросил:ад».</summary>
    public const string СПРОСИЛ = ПРИСТАВКА + "спросил:";
    /// <summary>Заметил лишнее во сне: «сюжет:лишнее:свет».</summary>
    public const string ЛИШНЕЕ = ПРИСТАВКА + "лишнее:";
    /// <summary>Приснилась белая стена за воротами: знает, куда идти.</summary>
    public const string СТЕНА = ПРИСТАВКА + "стена";
    /// <summary>Видел, как глаз моргнул.</summary>
    public const string МОРГНУЛ = ПРИСТАВКА + "моргнул";
    /// <summary>Видел в подвале ячейку со своим номером.</summary>
    public const string ЯЧЕЙКА = ПРИСТАВКА + "ячейка";

    /// <summary>Был в коридоре за миром.</summary>
    public const string ЗА_МИРОМ = ПРИСТАВКА + "был";
    /// <summary>Взял ключ рукой — отняли: второй раз догадается о кармане.</summary>
    public const string ОТНЯЛИ = ПРИСТАВКА + "отняли";
    /// <summary>Открыл ячейку и увидел рубильник.</summary>
    public const string РУБИЛЬНИК = ПРИСТАВКА + "открывал";

    /// <summary>Был в колонии и слышал, что это такое.</summary>
    public const string ПРАВДА = ПРИСТАВКА + "правда";
    /// <summary>Лёг обратно в капсулу — или ушёл в дверь, которую никто не открывал:
    /// глаз скажет об этом в ближайшем зале и забудет.</summary>
    public const string ЛЁГ = ПРИСТАВКА + "лёг", ВЫШЕЛ = ПРИСТАВКА + "вышел";

    /// <summary>Чем кончилась последняя жизнь, если не просто смертью:
    /// «сюжет:конец:некоторые». Живёт, пока герой не вышел из зала в дверь №12.</summary>
    public const string КОНЕЦ = ПРИСТАВКА + "конец:";
    /// <summary>Выбрал «жить» и досмотрел титры.</summary>
    public const string ЖИЛ = ПРИСТАВКА + "жил";

    /// <summary>Кто остался, когда герой дожил: «сюжет:дожили:лида=Лида,…» —
    /// для картины конца и титров; уходит вместе с концом.</summary>
    public const string ДОЖИЛИ = ПРИСТАВКА + "дожили:";

    /// <summary>Концы, где герой дожил: на каждый — свои слова и картина.</summary>
    public static readonly IReadOnlySet<string> ДОЖИЛ = new HashSet<string>(StringComparer.Ordinal)
        { "некоторые", "выстоял", "все", "чума", "один", "тёмная" };
    public const string НИКТО = "никто", НЕ_ВСТАЁТ = "не_встаёт";
    /// <summary>Двадцать минут ничего не делал, и глаз на это вышел (`Бездействие`).</summary>
    public const string СТОЯЛ = "стоял";

    /// <summary>Сколько разных лишних вещей заметить, чтобы приснилась стена.</summary>
    public const int ЛИШНЕГО_НАДО = 3;
    /// <summary>Умирает всё одинаково — стена приснится и так, но не раньше.</summary>
    public const int ЖИЗНЕЙ_НАДО = 6;

    /// <summary>Заметка в телефоне после сна о стене: сама, никто её не писал.</summary>
    public const string ЗАМЕТКА_О_СТЕНЕ = "за воротами прямо";

    /// <summary>Какой это конец для зала; null — обычная смерть. <paramref name="жив"/> —
    /// дожил ли сам герой.</summary>
    public static string? Какой(Развязка р, bool жив)
    {
        if (р.какая == Концовка.ПЕРЕСТАЛ_ВОЗВРАЩАТЬСЯ)
            return НЕ_ВСТАЁТ;
        if (!жив)
            return р.дожило == 0 ? НИКТО : null;
        return р.какая switch
        {
            Концовка.ЭПИДЕМИЯ => "чума",
            Концовка.ТЁМНАЯ => "тёмная",
            Концовка.ОДИНОЧКА => "один",
            Концовка.ВСЕ_ЖИВЫ => "все",
            Концовка.ДОМ_ВЫСТОЯЛ => "выстоял",
            // «нирвана» имени конца не говорит — считаем по людям
            Концовка.НИРВАНА when р.дожило == р.всего => "все",
            Концовка.НИРВАНА when р.дожило <= 1 => "один",
            _ => "некоторые",
        };
    }

    /// <summary>Запомнить, чем кончилось (null — забыть): конец помнится один.</summary>
    public static void Помнить_конец(ICollection<string> знания, string? конец)
    {
        foreach (string з in знания.Where(з => з == ЖИЛ || з.StartsWith(КОНЕЦ, StringComparison.Ordinal)
                                         || з.StartsWith(ДОЖИЛИ, StringComparison.Ordinal)).ToList())
            знания.Remove(з);
        if (конец is not null)
            знания.Add(КОНЕЦ + конец);
    }

    /// <summary>Запомнить доживших — после `Помнить_конец`: тот прежних снимает.</summary>
    public static void Помнить_доживших(ICollection<string> знания, IEnumerable<(string id, string имя)> кто)
        => знания.Add(ДОЖИЛИ + string.Join(",", кто.Select(к => $"{к.id}={к.имя}")));

    public static IReadOnlyList<(string id, string имя)> Дожившие(IEnumerable<string> знания)
        => знания.FirstOrDefault(з => з.StartsWith(ДОЖИЛИ, StringComparison.Ordinal))?[ДОЖИЛИ.Length..]
               .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(п => п.Split('=')).Where(п => п.Length == 2)
               .Select(п => (п[0], п[1])).ToList() ?? new List<(string, string)>();

    /// <summary>Глаз сказал, как герой ушёл из колонии, — второй раз не скажет.
    /// После особого конца он говорил о другом: тогда ещё скажет.</summary>
    public static void Сказано(ICollection<string> знания)
    {
        if (Конец(знания) is not null)
            return;
        знания.Remove(ЛЁГ);
        знания.Remove(ВЫШЕЛ);
    }

    public static string? Конец(IEnumerable<string> знания)
        => знания.FirstOrDefault(з => з.StartsWith(КОНЕЦ, StringComparison.Ordinal))?[КОНЕЦ.Length..];

    public static bool Служебное(string знание) => знание.StartsWith(ПРИСТАВКА, StringComparison.Ordinal);

    /// <summary>Пора ли присниться стене: заметил достаточно — и ещё не снилась.</summary>
    public static bool Пора_стене(IReadOnlyCollection<string> знания, int жизней)
        => !знания.Contains(СТЕНА)
           && (жизней >= ЖИЗНЕЙ_НАДО || знания.Count(з => з.StartsWith(ЛИШНЕЕ, StringComparison.Ordinal)) >= ЛИШНЕГО_НАДО);

    /// <summary>Знания сюжета — метками сцен: «сюжет:ячейка» → «ячейка».</summary>
    public static IEnumerable<string> Метки(IEnumerable<string> знания)
        => знания.Where(Служебное).Select(з => з[ПРИСТАВКА.Length..]).Where(м => !м.Contains(':'));

    /// <summary>Чем это знание звучит в монологе новой жизни; null — ничем.</summary>
    public static string? Словами(string знание) => знание == СТЕНА ? "за воротами — прямо, пока не кончится снег" : null;
}
