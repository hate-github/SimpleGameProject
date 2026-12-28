// Переписка в телефоне — мессенджером (08.12.2026, `ошибки.docx` автора:
// «сделать переписку в телефоне как в мессенджере: профили, нажимаешь
// на профиль — открывается переписка (есть мама, но нет начальника)»).
// Правило без движка; экран — `ТелефонUI` («сообщения»), письма даёт узел
// (`ДомУзел.Мама.cs`: мамины, свои ответы, сообщения сценария).
//
//  - **Письмо** — с кем чат (ключ), от героя ли, день, час, слова и дошло ли
//    (в метель своё «не доставлено»).
//  - **Чаты** — контакты телефона (`КОНТАКТЫ`: мама и начальник — есть
//    всегда, даже без писем) и всякий, кто писал (сценарий шлёт «от»).
//    Сверху — где последнее письмо позже; пустые — внизу, в порядке контактов.
//  - **Новых** — входящие письма после того, сколько герой видел в этом
//    чате; своё новым не бывает.

namespace Дом.Экран;

/// <summary>Одно письмо переписки; «видео» — вместо слов ролик, который
/// не грузится (правка автора 23.12).</summary>
public sealed record Письмо(string с_кем, bool моё, int день, double час, string текст, bool доставлено = true, bool видео = false,
                            bool прежнее = false);         // писано до начала игры — давно прочитано

/// <summary>Чат телефона с одним человеком (не `Дом.Ядро.Чат` — общий чат жильцов): письма по времени и сколько из них новых.</summary>
public sealed record ЧатТелефона(string с_кем, string имя, IReadOnlyList<Письмо> письма, int новых)
{
    public Письмо? последнее => письма.Count > 0 ? письма[^1] : null;
}

public static class Переписка
{
    public const string МАМА = "мама";
    public const string НАЧАЛЬНИК = "начальник";

    /// <summary>Кто есть в телефоне всегда, даже когда писем нет.</summary>
    public static readonly IReadOnlyList<string> КОНТАКТЫ = new[] { МАМА, НАЧАЛЬНИК };

    /// <summary>Файл прежней переписки (F2 29.12, № 18: «почему нет истории переписки с начальником и мамой?»).</summary>
    public const string ФАЙЛ_ПРЕЖНЕЙ = "переписка_до.json";

    /// <summary>Письма до начала игры — уже читанные. Слова в них — новые, и пока автор их не одобрил
    /// («показывать»: false), их нет.</summary>
    public static IReadOnlyList<Письмо> Прежняя(string папка)
    {
        string путь = Path.Combine(папка, ФАЙЛ_ПРЕЖНЕЙ);
        if (!File.Exists(путь) || System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(путь)) is not System.Text.Json.Nodes.JsonObject корень
            || корень["показывать"]?.GetValue<bool>() != true)
            return Array.Empty<Письмо>();
        return Прежняя_вся(корень);
    }

    /// <summary>Все письма файла — и неодобренные: их сверяет проверка.</summary>
    public static IReadOnlyList<Письмо> Прежняя_вся(System.Text.Json.Nodes.JsonObject корень)
        => ((System.Text.Json.Nodes.JsonArray)корень["письма"]!).Select(п => new Письмо(
            Ключ(п!["чат"]!.GetValue<string>()), п["моё"]?.GetValue<bool>() == true, п["день"]!.GetValue<int>(), п["час"]!.GetValue<double>(),
            п["текст"]!.GetValue<string>(), прежнее: true)).OrderBy(п => п.день).ThenBy(п => п.час).ToList();

    /// <summary>Сколько знаков последнего письма видно в списке чатов.</summary>
    public const int ПРЕВЬЮ = 32;

    /// <summary>Ключ чата по подписи «от» («Начальник», « мама ») — строчными, без краёв.</summary>
    public static string Ключ(string от) => от.Trim().ToLowerInvariant();

    /// <summary>Как чат называется в списке: с большой буквы.</summary>
    public static string Имя(string с_кем)
        => с_кем.Length == 0 ? с_кем : char.ToUpperInvariant(с_кем[0]) + с_кем[1..];

    /// <summary>
    /// Чаты телефона: контакты всегда, прочие — если писали. <paramref name="видел"/> —
    /// сколько писем чата герой уже видел (по ключу).
    /// </summary>
    public static IReadOnlyList<ЧатТелефона> Чаты(IEnumerable<Письмо> письма, IReadOnlyDictionary<string, int> видел)
    {
        var по = new Dictionary<string, List<Письмо>>(StringComparer.Ordinal);
        foreach (var п in письма)
        {
            if (!по.TryGetValue(п.с_кем, out var список))
                по[п.с_кем] = список = new List<Письмо>();
            список.Add(п);
        }
        var ключи = КОНТАКТЫ.Concat(по.Keys.Where(к => !КОНТАКТЫ.Contains(к)).OrderBy(к => к, StringComparer.Ordinal)).ToList();
        var чаты = new List<ЧатТелефона>();
        foreach (var к in ключи)
        {
            // по времени; равные — как пришли (OrderBy устойчив)
            var п = по.TryGetValue(к, out var с) ? с.OrderBy(x => x.день).ThenBy(x => x.час).ToList() : new List<Письмо>();
            int было = Math.Clamp(видел.TryGetValue(к, out var в) ? в : 0, 0, п.Count);
            чаты.Add(new ЧатТелефона(к, Имя(к), п, п.Skip(было).Count(x => !x.моё && !x.прежнее)));
        }
        return чаты
            .OrderBy(ч => ч.письма.Count == 0 ? 1 : 0)
            .ThenByDescending(ч => ч.последнее?.день ?? int.MinValue)
            .ThenByDescending(ч => ч.последнее?.час ?? 0.0)
            .ThenBy(ч => ключи.IndexOf(ч.с_кем))
            .ToList();
    }

    /// <summary>Сколько новых писем во всех чатах.</summary>
    public static int Новых(IEnumerable<ЧатТелефона> чаты) => чаты.Sum(ч => ч.новых);

    /// <summary>Строка под именем в списке: начало последнего письма («вы: …» — своё),
    /// не длиннее <see cref="ПРЕВЬЮ"/> знаков; писем нет — «нет сообщений».</summary>
    public static string Превью(ЧатТелефона ч)
    {
        if (ч.последнее is not { } п)
            return "нет сообщений";
        string т = (п.моё ? "вы: " : "") + п.текст.Replace('\n', ' ');
        return т.Length <= ПРЕВЬЮ ? т : т[..(ПРЕВЬЮ - 1)].TrimEnd() + "…";
    }

    /// <summary>Когда — коротко: «29 ноября, 14:00».</summary>
    public static string Когда(int день, double час)
    {
        int ч = (int)Math.Floor(час), м = (int)Math.Round((час - ч) * 60);
        if (м == 60)
        {
            ч++;
            м = 0;
        }
        return $"{Календарь.Дата(день)}, {ч % 24:00}:{м:00}";
    }

    /// <summary>Подпись под письмом: время и, у своего недошедшего, «не доставлено».</summary>
    public static string Подпись(Письмо п)
        => Когда(п.день, п.час).Split(", ")[^1] + (п.моё && !п.доставлено ? " · не доставлено" : "");
}
