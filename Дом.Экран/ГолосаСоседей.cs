// Личные голоса соседей (слово автора 28.12.2026: «можно приступать к обновлению
// диалоговой системы у персонажей»). У каждого соседа свои фразы на те случаи,
// где раньше все говорили одними и теми же: утверждены автором таблицами,
// лежат в `data/голоса_соседей.json` (раскладка — `конвейер/голоса_соседей.py`).
//
//   · **Есть своя — звучит своя, нет — общая** (`разговоры.json`). Место одно:
//     `Беседы.Свои` — путь, отношение, случай; прочий код слов не выбирает.
//   · **Без повторов.** Сказанное помнит `ПамятьСлов`: фраза не звучит второй раз,
//     пока не сказаны остальные из её списка, и круг не начинается с последней.
//     Память — этой жизни: лежит в сохранении игры, новая жизнь начинает заново.
//   · **О живых.** Фраза, в которой назван тот, кого в доме нет, не берётся:
//     Кирюха не скажет «Вован спит», когда Вована выгнали.
//   · **Только герою.** Между собой соседи говорят общими словами: личные
//     написаны герою — «внучок», «двенадцатая», «выручил».
//
// Слова ничего не решают: выбор — мимо `h.rng`, дом о голосах не знает.
// Без `Беседы.Личные` (консоль, старые проверки) всё, как было.

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Дом.Ядро;

namespace Дом.Экран;

/// <summary>Личные фразы всех соседей — как в файле.</summary>
public sealed class ГолосаСоседей
{
    public const string ФАЙЛ = "голоса_соседей.json";

    /// <summary>Фразы одного случая; <paramref name="условие"/> — когда (null — всегда).</summary>
    public sealed record Случай(string? условие, IReadOnlyList<string> фразы);

    /// <summary>Условия, которые умеет `Беседы.Условие_слов`, — чужое в файле падает при чтении.</summary>
    public static readonly IReadOnlyList<string> УСЛОВИЯ = new[]
    {
        "без_отопления", "без_воды", "без_света", "без_связи", "власть", "без_власти",
        "о_женщине", "о_мужчине", "вырос_при_ней", "не_при_ней",
        "есть_еда", "нет_еды", "просит_чужой", "просит_свой", "отказ", "костя_цел",
    };

    /// <summary>Один о другом («про Зою»): о ком — случаи; «*» — о любом, о ком слов нет.</summary>
    private readonly Dictionary<string, Dictionary<string, IReadOnlyList<Случай>>> _про = new(StringComparer.Ordinal);

    /// <summary>Привычки живущего рядом: хорошая и та, что раздражает.</summary>
    private readonly Dictionary<string, (string хорошая, string раздражает)> _привычки = new(StringComparer.Ordinal);

    /// <summary>О чём герой может спросить именно этого соседа (`Беседа.Личное.cs`).</summary>
    public IReadOnlyList<ЛичнаяТема> темы { get; private set; } = Array.Empty<ЛичнаяТема>();

    private readonly Dictionary<string, IReadOnlyList<string>> _слова_героя = new(StringComparer.Ordinal);

    /// <summary>Слова героя на случай («отдать», «пустить») — из его таблицы; нет — пусто.</summary>
    public IReadOnlyList<string> Слова_героя(string случай)
        => _слова_героя.TryGetValue(случай, out var с) ? с : Array.Empty<string>();

    /// <summary>Что <paramref name="id"/> думает именно об этом соседе.</summary>
    public IReadOnlyList<Случай> Про_соседа(string id, string о_ком)
        => _про.TryGetValue(id, out var п) && (п.TryGetValue(о_ком, out var с) || п.TryGetValue("*", out с))
           ? с : Array.Empty<Случай>();

    /// <summary>О ком у него есть такие слова — для проверки.</summary>
    public IReadOnlyCollection<string> Про_кого(string id) => _про.TryGetValue(id, out var п) ? п.Keys : Array.Empty<string>();

    /// <summary>Привычка <paramref name="id"/> словами: с кем ладят — хорошая, с кем терпят — другая.</summary>
    public string? Привычка(string id, bool хорошая)
        => _привычки.TryGetValue(id, out var п) ? хорошая ? п.хорошая : п.раздражает : null;

    private readonly Dictionary<string, Dictionary<string, IReadOnlyList<Случай>>> _пути = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, IReadOnlyList<string>>> _о_ком = new(StringComparer.Ordinal);
    private readonly HashSet<string> _выросли = new(StringComparer.Ordinal);

    /// <summary>У кого из соседей есть свой голос.</summary>
    public IReadOnlyCollection<string> кто => _пути.Keys;

    /// <summary>Разделы одного соседа — для проверки.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<Случай>> Разделы(string id)
        => _пути.TryGetValue(id, out var п) ? п : new Dictionary<string, IReadOnlyList<Случай>>();

    /// <summary>Вырос ли у Зои на глазах: о его смерти она говорит иначе.</summary>
    public bool Вырос_при_зое(string id) => _выросли.Contains(id);

    /// <summary>О ком <paramref name="id"/> умеет рассказать (Зоя — обо всех).</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>>? О_ком(string id)
        => _о_ком.TryGetValue(id, out var о) ? о : null;

    /// <summary>
    /// Фразы раздела: сперва ровно для этого отношения, потом «не_злой», потом «любой»
    /// (у соседа одна фраза на случай — она и для знакомого, и для своего). Без отношения —
    /// раздел как есть. Условные — только когда <paramref name="случай"/> их допускает.
    /// </summary>
    public IReadOnlyList<string> Фразы(string id, string путь, string? отношение = null, Func<string, bool>? случай = null)
    {
        if (!_пути.TryGetValue(id, out var пути))
            return Array.Empty<string>();
        foreach (string ключ in Ключи(путь, отношение))
            if (пути.TryGetValue(ключ, out var случаи))
            {
                var @out = случаи.Where(с => с.условие is null || случай?.Invoke(с.условие) == true)
                                 .SelectMany(с => с.фразы).ToList();
                if (@out.Count > 0)
                    return @out;
            }
        return Array.Empty<string>();
    }

    private static IEnumerable<string> Ключи(string путь, string? отношение)
    {
        if (отношение is null)
        {
            yield return путь;
            yield break;
        }
        yield return путь + "/" + отношение;
        if (отношение != "злой")
            yield return путь + "/не_злой";
        yield return путь + "/любой";
    }

    public static ГолосаСоседей Прочитать(string каталог)
    {
        var г = new ГолосаСоседей();
        using var поток = File.OpenRead(Path.Combine(каталог, ФАЙЛ));
        using var док = JsonDocument.Parse(поток);
        static List<string> Список(JsonElement э) => э.EnumerateArray().Select(x => x.GetString()!).ToList();
        foreach (string id in Список(док.RootElement.GetProperty("выросли_при_зое")))
            г._выросли.Add(id);
        List<Случай> Случаи(JsonElement э, string где)
        {
            var случаи = э.EnumerateArray()
                .Select(x => new Случай(x.TryGetProperty("условие", out var у) ? у.GetString() : null, Список(x.GetProperty("фразы"))))
                .ToList();
            if (случаи.FirstOrDefault(x => x.условие is string у && !УСЛОВИЯ.Contains(у)) is { } чужое)
                throw new InvalidDataException($"{ФАЙЛ}: {где} — условие «{чужое.условие}» никто не проверяет");
            return случаи;
        }
        foreach (var п in док.RootElement.GetProperty("привычки").EnumerateObject())
            г._привычки[п.Name] = (п.Value[0].GetString()!, п.Value[1].GetString()!);
        foreach (var с in док.RootElement.GetProperty("слова_героя").EnumerateObject())
            г._слова_героя[с.Name] = Список(с.Value);
        г.темы = док.RootElement.GetProperty("темы").EnumerateArray().Select(ЛичнаяТема.Прочитать).ToList();
        foreach (var с in док.RootElement.GetProperty("соседи").EnumerateObject())
        {
            var пути = г._пути[с.Name] = new(StringComparer.Ordinal);
            foreach (var п in с.Value.GetProperty("пути").EnumerateObject())
                пути[п.Name] = Случаи(п.Value, $"{с.Name}, «{п.Name}»");
            if (с.Value.TryGetProperty("про", out var про))
                г._про[с.Name] = про.EnumerateObject()
                    .ToDictionary(x => x.Name, x => (IReadOnlyList<Случай>)Случаи(x.Value, $"{с.Name} про «{x.Name}»"), StringComparer.Ordinal);
            if (!с.Value.TryGetProperty("о_ком", out var о))
                continue;
            г._о_ком[с.Name] = о.EnumerateObject()
                .ToDictionary(x => x.Name, x => (IReadOnlyList<string>)Список(x.Value), StringComparer.Ordinal);
        }
        return г;
    }
}

/// <summary>
/// Что каждый сосед уже сказал в этой жизни. Ключ — случай и сосед; внутри — отпечатки
/// фраз по порядку, последняя — последней. Тот же вопрос второй раз (то же «который раз»)
/// получает ту же фразу: окно могло спросить дважды.
/// </summary>
public sealed class ПамятьСлов
{
    private sealed class Круг
    {
        public readonly List<uint> сказано = new();
        public (long зерно, int раз)? когда;
        public string? последняя;
    }

    private readonly Dictionary<string, Круг> _круги = new(StringComparer.Ordinal);
    private readonly object _замок = new();         // сохранение пишет поток дома
    private (string ключ, uint фраза)? _взято;

    /// <summary>Фраза из списка: ещё не сказанная; сказаны все — круг заново, но не с недавней половины.</summary>
    public string Взять(string повод, string кто, IReadOnlyList<string> из, long зерно, int раз)
    {
        string ключ = повод + "|" + кто;
        lock (_замок)
        {
            if (!_круги.TryGetValue(ключ, out var к))
                _круги[ключ] = к = new Круг();
            if (к.когда == (зерно, раз) && к.последняя is string та && из.Contains(та))
                return та;
            var можно = из.Where(ф => !к.сказано.Contains(Отпечаток(ф))).ToList();
            if (можно.Count == 0)
            {
                // круг кончился: новый — без недавней половины, она прозвучит в его продолжении
                // (одна фраза в списке — её и повторит)
                var порядок = к.сказано.Where(о => из.Any(ф => Отпечаток(ф) == о)).ToList();
                foreach (uint о in порядок.Take(порядок.Count - порядок.Count / 2))
                    к.сказано.Remove(о);
                можно = из.Where(ф => !к.сказано.Contains(Отпечаток(ф))).ToList();
            }
            string слово = можно[(int)Math.Min(можно.Count - 1, Math.Floor(Округа.Бросок(зерно, повод, кто, раз) * можно.Count))];
            uint эта = Отпечаток(слово);
            к.сказано.Remove(эта);
            к.сказано.Add(эта);
            (к.когда, к.последняя) = ((зерно, раз), слово);
            _взято = (ключ, эта);
            return слово;
        }
    }

    /// <summary>Последняя взятая фраза — чтобы вернуть её, если вслух она не прозвучала.</summary>
    public (string ключ, uint фраза)? Взято
    {
        get { lock (_замок) return _взято; }
    }

    /// <summary>Фраза взята, но не сказана (сосед вместо приветствия вспомнил прошлый разговор).</summary>
    public void Вернуть((string ключ, uint фраза)? взято)
    {
        if (взято is not { } в)
            return;
        lock (_замок)
            if (_круги.TryGetValue(в.ключ, out var к) && к.сказано.Remove(в.фраза))
                (к.когда, к.последняя) = (null, null);
    }

    /// <summary>Сколько фраз этого списка он ещё не сказал.</summary>
    public int Осталось(string повод, string кто, IReadOnlyList<string> из)
    {
        lock (_замок)
            return _круги.TryGetValue(повод + "|" + кто, out var к) ? из.Count(ф => !к.сказано.Contains(Отпечаток(ф))) : из.Count;
    }

    /// <summary>Запомнить, что это было (спросили, рассказала, сказал сегодня), — не фраза, а след; на всю жизнь.</summary>
    public void Отметить(string что, string кто)
    {
        lock (_замок)
        {
            if (!_круги.TryGetValue(СЛЕД + что + "|" + кто, out var к))
                _круги[СЛЕД + что + "|" + кто] = к = new Круг();
            if (к.сказано.Count == 0)
                к.сказано.Add(1);
        }
    }

    /// <summary>Был ли такой след.</summary>
    public bool Отмечено(string что, string кто) => Говорил(СЛЕД + что, кто);

    private const string СЛЕД = "след/";

    /// <summary>Говорил ли он уже это — хоть раз.</summary>
    public bool Говорил(string повод, string кто)
    {
        lock (_замок)
            return _круги.TryGetValue(повод + "|" + кто, out var к) && к.сказано.Count > 0;
    }

    /// <summary>Для сохранения игры: «случай|сосед» — отпечатки по порядку.</summary>
    public JsonObject Сложить()
    {
        var о = new JsonObject();
        lock (_замок)
            foreach (var (ключ, к) in _круги.Where(п => п.Value.сказано.Count > 0).OrderBy(п => п.Key, StringComparer.Ordinal))
                о[ключ] = new JsonArray(к.сказано.Select(ф => (JsonNode)JsonValue.Create(ф)).ToArray());
        return о;
    }

    /// <summary>Поднять из сохранения; в старом его нет — никто ничего не говорил.</summary>
    public void Разложить(JsonObject? о)
    {
        lock (_замок)
        {
            _круги.Clear();
            if (о is null)
                return;
            foreach (var (ключ, фразы) in о)
            {
                var к = _круги[ключ] = new Круг();
                к.сказано.AddRange(фразы!.AsArray().Select(ф => ф!.GetValue<uint>()));
            }
        }
    }

    /// <summary>Отпечаток фразы (FNV-1a): в сохранении — числа, а не слова.</summary>
    public static uint Отпечаток(string фраза)
    {
        uint x = 2166136261;
        foreach (byte b in Encoding.UTF8.GetBytes(фраза))
            x = (x ^ b) * 16777619;
        return x;
    }
}

/// <summary>Голоса этой жизни: чьи, кому и что уже сказано.</summary>
public sealed class ЛичныеСлова
{
    public ГолосаСоседей голоса { get; }
    public ПамятьСлов память { get; } = new();
    public House дом { get; }

    /// <summary>Кому говорят: личные фразы — только герою.</summary>
    public string герой { get; }

    public ЛичныеСлова(ГолосаСоседей голоса, House дом, string герой)
        => (this.голоса, this.дом, this.герой) = (голоса, дом, герой);

    /// <summary>Есть ли у этого человека свой голос (и потому память сказанного).</summary>
    public bool Свой_голос(string id) => голоса.кто.Contains(id);

    /// <summary>Фразы на случай — без тех, где назван человек, которого в доме уже нет.</summary>
    public List<string> Пул(string id, string путь, string? отношение = null, Func<string, bool>? случай = null)
        => О_живых(id, путь, голоса.Фразы(id, путь, отношение, случай));

    /// <summary>Отсев ушедших: фраза называет того, кого в доме нет, — не берётся. О самой смерти
    /// (<see cref="О_МЁРТВЫХ"/>) — как раз о них.</summary>
    public List<string> О_живых(string id, string путь, IReadOnlyList<string> фразы)
    {
        if (фразы.Count == 0 || О_МЁРТВЫХ.Any(п => путь.StartsWith(п, StringComparison.Ordinal)))
            return фразы.ToList();
        var нет = Кого_нет(дом, кроме: id);
        return фразы.Where(ф => !нет.Any(имя => Назван(ф, имя))).ToList();
    }

    /// <summary>Разделы, где ушедшего и поминают: убитый Толик, умерший друг, Ваня без Оксаны.</summary>
    public static readonly IReadOnlyList<string> О_МЁРТВЫХ = new[] { "дом/убили_", "горе/друга_нет", "ваня/" };

    /// <summary>Имена тех, кого в доме больше нет, — всеми падежами. Ребёнок — пока жив хоть у кого.</summary>
    public static IReadOnlyList<string> Кого_нет(House дом, string? кроме = null)
    {
        var @out = new List<string>();
        foreach (var p in дом.people.Значения)
            if (!p.здесь() && !string.Equals(p.id, кроме, StringComparison.Ordinal))
                foreach (string падеж in ПАДЕЖИ)
                    @out.Add(p.form(падеж));
        if (дом.people.Есть("данила") && !дом.people["данила"].здесь())
            @out.AddRange(ДАНЬКА);
        if (!дом.people.Значения.Any(p => p.здесь() && p.дети.Any(р => р.имя == "Ваня")))
            @out.AddRange(ВАНЯ);
        return @out;
    }

    private static readonly string[] ПАДЕЖИ = { "short", "gen", "dat", "acc", "ins" };
    private static readonly string[] ДАНЬКА = { "Данька", "Даньки", "Даньке", "Даньку", "Данькой" };
    private static readonly string[] ВАНЯ =
        { "Ваня", "Вани", "Ване", "Ваню", "Ваней", "Ванин", "Ванина", "Ванино", "Ванину", "Ванины" };

    /// <summary>Звучит ли имя в строке целым словом.</summary>
    public static bool Назван(string строка, string имя)
    {
        for (int i = строка.IndexOf(имя, StringComparison.Ordinal); i >= 0; i = строка.IndexOf(имя, i + 1, StringComparison.Ordinal))
            if ((i == 0 || !char.IsLetter(строка[i - 1]))
                && (i + имя.Length == строка.Length || !char.IsLetter(строка[i + имя.Length])))
                return true;
        return false;
    }

    private static readonly Regex _РОД = new("<([^<>|]*)\\|([^<>|]*)>", RegexOptions.Compiled);
    // «у Лиды», «для Лиды», «долг Лиды», «Лиды не стало» — но «поймала Лиду», «про Лиду»
    private static readonly Regex _У_КОГО = new(@"(\b(?:у|от|для|долг|страницу)\s+)\(кого\)|\(кого\)(?=\s+не стало)",
                                                RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// О ком речь: «&lt;жмётся|жмётся&gt;» — по его роду (мужской|женский), «(Кто)», «(кого)»,
    /// «(кому)», «(кем)», «(Умерший)», «(Умершего)» — его имя в падеже. Сосед называет соседа
    /// так, как зовёт его сам.
    /// </summary>
    public static string Про(string текст, NPC? о_ком)
    {
        if (о_ком is null)
            return текст;
        текст = Род_о(текст, о_ком);
        текст = _У_КОГО.Replace(текст, м => м.Groups[1].Value + о_ком.form("gen"));
        foreach (var (метка, падеж) in МЕТКИ)
            if (текст.Contains(метка, StringComparison.OrdinalIgnoreCase))
                текст = текст.Replace(метка, о_ком.form(падеж), StringComparison.OrdinalIgnoreCase);
        return текст;
    }

    /// <summary>Только род: «&lt;ему|ей&gt;» — по этому человеку. В «знаю, кто (кого) убил. Недолго &lt;ему|ей&gt; ходить»
    /// имя и род — разных людей.</summary>
    public static string Род_о(string текст, NPC? о)
        => о is null ? текст : _РОД.Replace(текст, м => м.Groups[string.Equals(о.sex, "ж", StringComparison.Ordinal) ? 2 : 1].Value);

    /// <summary>Метки имени в личных фразах и падеж, в котором их читают.</summary>
    public static readonly IReadOnlyList<(string метка, string падеж)> МЕТКИ = new[]
    {
        ("(кто)", "short"), ("(кого)", "acc"), ("(кому)", "dat"), ("(кем)", "ins"),
        ("(умерший)", "short"), ("(умершего)", "acc"),
    };
}
