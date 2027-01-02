// Живая беседа (просьба автора 02.12.2026: «переработай сами диалоги — они слишком неживые»).
//
//   · **лента** (`ЛентаБеседы`): реплики идут друг за другом, последние видны все;
//   · **герой говорит** (`Спросить`): тема — не кнопка, а его слова, на «вы» с чужим и на «ты» со знакомым,
//     свои до метели и в метель;
//   · **ремарка** (`Ремарка`): как сосед стоит в дверях — по тому, что с ним видно; не всякий раз;
//   · **повтор замечают** (`Ещё_раз`): спросил о том же второй раз за беседу — «я ж говорил{|а} уже»;
//   · **встречный вопрос** (`Встречный`, `Отклик`): сосед иногда спрашивает сам и ждёт ответа; на каждый —
//     своё слово, свой и чужой отвечают по-разному.
//
// Всё — только слова: бросок `Округа.Бросок` мимо `h.rng`, дом не меняется. Тексты — `data/разговоры.json`,
// раздел «беседа».

using System.Text;
using System.Text.Json;
using Дом.Ядро;

namespace Дом.Экран;

/// <summary>Реплика ленты: кто сказал (герой или сосед), что и как стоял.</summary>
public sealed record РепликаБеседы(bool герой, string текст, string? ремарка = null);

/// <summary>Прошлая беседа с соседом: в какой день и час, о каких темах.</summary>
public sealed record БылаБеседа(int день, double час, IReadOnlyList<string> темы);

/// <summary>Встречный вопрос соседа и ответы героя на него (ключ, подпись).</summary>
public sealed record Встречный(string вопрос, IReadOnlyList<(string ключ, string подпись)> ответы);

/// <summary>Лента одной беседы: с кем, что сказано, о чём спрашивали.</summary>
public sealed class ЛентаБеседы
{
    private readonly List<РепликаБеседы> _реплики = new();
    private readonly Dictionary<string, int> _тем = new(StringComparer.Ordinal);

    public const int ВИДНО = 6;

    /// <summary>С кем беседа — id соседа; null — беседы нет.</summary>
    public string? с_кем { get; private set; }

    /// <summary>На «вы» или на «ты» — как начали, так и до конца беседы: доверие,
    /// выросшее от разговора, не переводит героя на «ты» на полуслове.</summary>
    public string? обращение { get; private set; }

    /// <summary>Сосед спросил и ждёт ответа — или null.</summary>
    public Встречный? ждёт { get; set; }

    private readonly HashSet<string> _метки = new(StringComparer.Ordinal);

    /// <summary>Что проскочило в его словах и тянет вопрос героя («Что ты сказал?») — не тема: о ней не спрашивали.</summary>
    public IReadOnlyCollection<string> метки => _метки;
    public void Отметить(string метка) => _метки.Add(метка);

    public IReadOnlyList<РепликаБеседы> реплики => _реплики;

    /// <summary>Новая беседа: сосед встретил — ремаркой и приветствием.</summary>
    public void Начать(string кто, string привет, string? ремарка, string? обращение = null)
    {
        _реплики.Clear();
        _тем.Clear();
        _метки.Clear();
        ждёт = null;
        с_кем = кто;
        this.обращение = обращение;
        _реплики.Add(new РепликаБеседы(false, привет, ремарка));
    }

    public void Герой(string текст) => _реплики.Add(new РепликаБеседы(true, текст));

    public void Сосед(string текст, string? ремарка = null) => _реплики.Add(new РепликаБеседы(false, текст, ремарка));

    /// <summary>Сколько раз за беседу уже спрашивали о теме — и отметить ещё раз.</summary>
    public int Спрошено(string тема)
    {
        int было = _тем.TryGetValue(тема, out var н) ? н : 0;
        _тем[тема] = было + 1;
        return было;
    }

    /// <summary>Лента словами: последние реплики, герой — «ты: «…»», сосед —
    /// с тире, ремарка — в скобках перед словами.</summary>
    public string Текст(int видно = ВИДНО)
    {
        var т = new StringBuilder();
        int с = Math.Max(0, _реплики.Count - видно);
        if (с > 0)
            т.Append("…\n");
        for (int i = с; i < _реплики.Count; i++)
        {
            var р = _реплики[i];
            if (i > с)
                т.Append('\n');
            if (р.герой && р.текст.StartsWith('('))
                т.Append("ты ").Append(р.текст);           // «ты (пожимаешь плечами)»
            else if (р.герой)
                т.Append("ты: «").Append(р.текст).Append('»');
            else
            {
                if (р.ремарка is { Length: > 0 } рем)
                    т.Append(рем).Append(' ');
                т.Append("— ").Append(р.текст);
            }
        }
        return т.ToString();
    }

    /// <summary>Что сосед говорит сейчас — в пузырь у его головы (24.12.2026,
    /// `Пузырь`): сказанное после последних слов героя; промолчал — прежнее.
    /// Ни прошлых реплик, ни ремарок: как он стоит, видно и так, а ремарка
    /// о свече спорила с горящей лампой.</summary>
    public string Сейчас()
    {
        int с = _реплики.FindLastIndex(р => р.герой) + 1;
        if (с == _реплики.Count)
        {
            с = _реплики.FindLastIndex(р => !р.герой);
            while (с > 0 && !_реплики[с - 1].герой)
                с--;
        }
        return string.Join('\n', _реплики.Skip(Math.Max(0, с)).Where(р => !р.герой).Select(р => "— " + р.текст));
    }

    /// <summary>О чём спрашивали в этой беседе — по порядку первого вопроса.</summary>
    public IReadOnlyList<string> темы => _тем.Keys.ToList();

    /// <summary>Последняя реплика соседа (для журнала и проб).</summary>
    public string? Последняя_соседа => _реплики.LastOrDefault(р => !р.герой)?.текст;
}

public sealed partial class Беседы
{
    private readonly Dictionary<string, List<string>> _герой = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _ремарки = new(StringComparer.Ordinal);
    private readonly List<string> _ещё_раз = new();
    private readonly Dictionary<string, List<string>> _встречный = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _ответы_герою = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _отклик = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _по_виду = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _встретил = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _привет_по_часу = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _пока_по_часу = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _чай = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _толкнул = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _уставился = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _окликнуть = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _следом = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _жалоба_героя = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _жалоба = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _донести = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _ободрить = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _спасибо_за = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _снежок = new(StringComparer.Ordinal);

    /// <summary>
    /// Чьими словами ответит сосед, в которого попал снежок (вечер 02.12): злой —
    /// всегда злыми; в метель прочим не до игр («метель»); до метели — по отношению.
    /// </summary>
    public static string Снежок_ключ(string отношение, bool метель)
        => отношение == "злой" ? "злой" : метель ? "метель" : отношение;

    /// <summary>Ответит ли тем же — снежком в героя (вечер 02.12): только свой и только
    /// до метели; прочие лишь говорят, в метель не до игр.</summary>
    public static bool Снежок_в_ответ(string отношение, bool метель) => отношение == "свой" && !метель;

    /// <summary>
    /// Сосед во дворе видит, что герой лёг в снег (<paramref name="дело"/> «лежит»),
    /// ест снег («ест»), пишет на снегу («пишет») (вечер 02.12): свой окликает — в метель всерьёз («так
    /// и замерзают»), знакомый — между делом, злой — колко, а в метель зло; чужой
    /// молча косится — null. Род героя — `{|а}`.
    /// </summary>
    public static string? Видит_во_дворе(string дело, string отношение, bool метель) => (дело, отношение, метель) switch
    {
        ("лежит", "свой", false) => "Ты чего {разлёгся|разлеглась}? Вставай, простынешь!",
        ("лежит", "свой", true) => "Вставай! Вставай, слышишь? Так и замерзают.",
        ("лежит", "знакомый", false) => "Эй, живой там?",
        ("лежит", "знакомый", true) => "Эй! Ты чего — вставай давай.",
        ("лежит", "злой", false) => "Валяется тут… Делать нечего.",
        ("лежит", "злой", true) => "Лежи-лежи. Замёрзнешь — нам больше останется.",
        ("ест", "свой", false) => "Снег не ешь — горло заболит!",
        ("ест", "свой", true) => "Не ешь сырой — растопи сначала. Хуже будет.",
        ("ест", "знакомый", false) => "Как {маленький|маленькая}, ей-богу.",
        ("ест", "знакомый", true) => "Воды нет, что ли?..",
        ("ест", "злой", true) => "Жри-жри. Больше никто не даст.",
        ("пишет", "свой", false) => "Что пишешь? А, ну-ну.",
        ("пишет", "свой", true) => "SOS?.. Думаешь, кто-то прочтёт?",
        ("пишет", "знакомый", true) => "Кому пишешь-то? Небу?",
        ("пишет", "злой", false) => "{Расписался|Расписалась} тут.",
        _ => null,
    };

    /// <summary>Что скажет сосед <paramref name="с"/>, когда в него попал снежок героя.</summary>
    public string Снежок(NPC я, NPC с, bool метель, long зерно, int раз)
        => (Снежок_ключ(Отношение(я, с), метель) == "метель" ? null
            : Своя(я, с, "беседа/снежок", Отношение(я, с), зерно, раз))
           ?? Слова(Одна(_снежок[Снежок_ключ(Отношение(я, с), метель)], зерно, "снежок", с.id, раз), с, я);

    /// <summary>Строки «снежок» — для проверки.</summary>
    public IReadOnlyList<string> Снежок_список(string ключ)
        => _снежок.TryGetValue(ключ, out var с) ? с : Array.Empty<string>();

    /// <summary>
    /// За что сосед <paramref name="id"/> скажет спасибо сегодня (вечер 02.12): за доброе
    /// дело героя вчера (`Добро` — донёс ношу, ободрил), если ещё не говорил
    /// (<paramref name="сказал"/> — ключи <see cref="Добро.Ключ"/>). Донести — прежде.
    /// Вчера пролога −1 — это первый день метели: дня 0 нет.
    /// </summary>
    public static Добро? Спасибо_за_что(IEnumerable<Добро> добро, string id, int сегодня, IReadOnlySet<string> сказал)
        => добро.Where(д => string.Equals(д.id, id, StringComparison.Ordinal) && (д.день == -1 ? 1 : д.день + 1) == сегодня
                            && !сказал.Contains(д.Ключ))
                .OrderBy(д => д.что == "донести" ? 0 : 1)
                .FirstOrDefault();

    /// <summary>Что сосед скажет в благодарность за <paramref name="за"/> («донести», «ободрить»).</summary>
    public string Спасибо(NPC я, NPC с, string за, long зерно, int раз)
        => Слова(Одна(_спасибо_за[за], зерно, "спасибо_за", с.id, раз), с, я);

    /// <summary>Строки «спасибо_за» — для проверки (слова — `Добро`).</summary>
    public IReadOnlyList<string> Спасибо_список(string за)
        => _спасибо_за.TryGetValue(за, out var с) ? с : Array.Empty<string>();

    /// <summary>Что сосед ответит, когда герой его ободрил (вечер 02.12): злой —
    /// отмахнётся, прочие — по тому, что давит: «тоска» или «страх».</summary>
    public string Ободрить(NPC я, NPC с, string нужда, long зерно, int раз)
        => Слова(Одна(_ободрить[Отношение(я, с) == "злой" ? "злой" : нужда], зерно, "ободрить", с.id, раз), с, я);

    /// <summary>От чего можно ободрить: «тоска» и «страх» из `Нужда`; прочее — нет.</summary>
    public static string? Ободрить_от(NPC с) => Нужда(с) is "тоска" or "страх" ? Нужда(с) : null;

    /// <summary>Строки «ободрить» — для проверки.</summary>
    public IReadOnlyList<string> Ободрить_список(string ключ)
        => _ободрить.TryGetValue(ключ, out var с) ? с : Array.Empty<string>();

    /// <summary>Что сосед скажет, когда герой взялся донести его ношу (вечер 02.12):
    /// свой — тепло, прочие — удивлённо, злой — не отдаст.</summary>
    public string Донести(NPC я, NPC с, long зерно, int раз)
        => Своя(я, с, "беседа/донести", Отношение(я, с), зерно, раз)
           ?? Слова(Одна(_донести[Донести_кто(я, с)], зерно, "донести", с.id, раз), с, я);

    /// <summary>Ключ списка «донести»: «свой», «злой» или «другой».</summary>
    public static string Донести_кто(NPC я, NPC с)
        => Отношение(я, с) switch { "свой" => "свой", "злой" => "злой", _ => "другой" };

    /// <summary>Строки «донести» — для проверки.</summary>
    public IReadOnlyList<string> Донести_список(string кто)
        => _донести.TryGetValue(кто, out var с) ? с : Array.Empty<string>();

    /// <summary>
    /// Ответ на жалобу героя (вечер 02.12): свой посочувствует и позовёт, знакомый —
    /// «всем несладко», чужой — «а кому легко», злой — «мне-то что». Только слова.
    /// </summary>
    public string Жалоба(NPC я, NPC с, long зерно, int раз)
        => Своя(я, с, "беседа/жалоба", Близкий(Отношение(я, с)), зерно, раз)
           ?? Слова(Одна(_жалоба[Отношение(я, с)], зерно, "жалоба", с.id, раз), с, я);

    /// <summary>Ответы на жалобу для отношения — для проверки.</summary>
    public IReadOnlyList<string> Жалоба_список(string кто)
        => _жалоба.TryGetValue(кто, out var с) ? с : Array.Empty<string>();

    /// <summary>Слова героя о том, что давит (`Нужда`), — для проверки.</summary>
    public IReadOnlyList<string> Жалоба_героя_список(string нужда)
        => _жалоба_героя.TryGetValue(нужда, out var с) ? с : Array.Empty<string>();

    /// <summary>Толкнул соседа — не чаще, секунд (у одного и того же).</summary>
    public const double ТОЛКНУЛ_НЕ_ЧАЩЕ = 20.0;

    /// <summary>
    /// Герой налетел на соседа (вечер 02.12): что тот скажет — по отношению
    /// к нему (свой — «полегче!», чужой — «смотреть надо», злой — с угрозой).
    /// Только слова: дом не трогается.
    /// </summary>
    public string Толкнул(NPC я, NPC с, long зерно, int раз)
        => Своя(я, с, "беседа/толкнул", Отношение(я, с), зерно, раз)
           ?? Слова(Одна(_толкнул[Отношение(я, с)], зерно, "толкнул", с.id, раз), с, я);

    /// <summary>Строки «толкнул» для отношения — для проверки.</summary>
    public IReadOnlyList<string> Толкнул_список(string кто)
        => _толкнул.TryGetValue(кто, out var с) ? с : Array.Empty<string>();

    /// <summary>Сколько секунд герой смотрит на соседа в упор, молча, пока тот
    /// не заметит (`ДомУзел.Уставился_кадр`).</summary>
    public const double УСТАВИЛСЯ_СЕКУНД = 3.0;

    /// <summary>Заметил взгляд — не чаще, секунд (у одного и того же).</summary>
    public const double УСТАВИЛСЯ_НЕ_ЧАЩЕ = 90.0;

    /// <summary>Сколько секунд после разговора взгляд на собеседника — не «уставился»
    /// (`ДомУзел.Мимоходом_кадр`): он только что говорил с героем — смотреть
    /// на него не странно, а окликнутый, с которым поговорили, уже не ждёт.</summary>
    public const double УСТАВИЛСЯ_ПОСЛЕ_РАЗГОВОРА = 15.0;

    /// <summary>Чьими словами сосед ответит на взгляд в упор: кто героя боится
    /// (`Сторонится` — страх перед ним или паника), тот — «я ничего, я просто
    /// стою», даже свой; прочие — по отношению (`Отношение`).</summary>
    public static string Уставился_кто(NPC я, NPC с)
        => Сторонится(с, я) ? "боится" : Отношение(я, с);

    /// <summary>
    /// Герой смотрит на соседа в упор и молчит (ночь 03.12, просьба автора: «NPC взаимодействовали с игроком
    /// правильно»): свой — «случилось что?», чужой — «вам что-то нужно?», злой — «чего уставился?», кто боится —
    /// «я просто стою». Только слова: дом не трогается.
    /// </summary>
    public string Уставился(NPC я, NPC с, long зерно, int раз)
        => _уставился.TryGetValue(Уставился_кто(я, с), out var из) && из.Count > 0
            ? Слова(Одна(из, зерно, "уставился", с.id, раз), с, я)
            : "…";

    /// <summary>Строки «уставился» одного вида — для проверки.</summary>
    public IReadOnlyList<string> Уставился_список(string кто)
        => _уставился.TryGetValue(кто, out var с) ? с : Array.Empty<string>();

    /// <summary>Идёт по пятам — ближе, метров (`ДомУзел.Следом_кадр`).</summary>
    public const float СЛЕДОМ_БЛИЖЕ = 3f;

    /// <summary>Сколько секунд подряд герой держится рядом с идущим, пока тот не обернётся.</summary>
    public const double СЛЕДОМ_СЕКУНД = 8.0;

    /// <summary>И сколько метров тот за это время прошёл: стоять рядом с идущим
    /// мимо или толкаться в заторе — не «следом».</summary>
    public const float СЛЕДОМ_ПРОШЁЛ = 4f;

    /// <summary>Обернулся — не чаще, секунд (у одного и того же).</summary>
    public const double СЛЕДОМ_НЕ_ЧАЩЕ = 180.0;

    /// <summary>
    /// Герой идёт за соседом по пятам (ночь 03.12, та же просьба автора): свой — «нам по пути?», чужой — «вы за мной
    /// идёте?», злой — «чего привязался?», кто боится — «не иди за мной». Как на взгляд в упор (`Уставился_кто`).
    /// Только слова: он идёт дальше.
    /// </summary>
    public string Следом(NPC я, NPC с, long зерно, int раз)
        => _следом.TryGetValue(Уставился_кто(я, с), out var из) && из.Count > 0
            ? Слова(Одна(из, зерно, "следом", с.id, раз), с, я)
            : "…";

    /// <summary>Строки «следом» одного вида — для проверки.</summary>
    public IReadOnlyList<string> Следом_список(string кто)
        => _следом.TryGetValue(кто, out var с) ? с : Array.Empty<string>();

    /// <summary>Как далеко окликают (луч героя `Герой.Окликнуть`), метров:
    /// рука дотягивается на 2.2, голос — через площадку и марш.</summary>
    public const float ОКЛИКНУТЬ_ДАЛЬШЕ = 9f;

    /// <summary>Сколько окликнутый ждёт, пока герой подойдёт, секунд.</summary>
    public const double ОКЛИКНУТ_ЖДЁТ = 10.0;

    /// <summary>Герой ушёл дальше — окликнутый не ждёт, метров.</summary>
    public const float ОКЛИКНУТ_УШЁЛ = 12f;

    /// <summary>Того же — не раньше чем через столько секунд; никого — столько после прошлого оклика.</summary>
    public const double ОКЛИКНУТЬ_СНОВА = 120.0, ОКЛИКНУТЬ_ПАУЗА = 20.0;

    /// <summary>
    /// Можно ли окликнуть (F2 31.12, № 37: «из этого положения могу бесконечно окликать соседей»): кто-то уже стоит
    /// и ждёт — нет; звал недавно — тоже. <paramref name="этого"/>, <paramref name="последнего"/> — когда звал, секунды.
    /// </summary>
    public static bool Можно_окликнуть(double сейчас, double? этого, double? последнего, bool ждёт_кто_то)
        => !ждёт_кто_то && (этого is not double э || сейчас - э >= ОКЛИКНУТЬ_СНОВА)
           && (последнего is not double п || сейчас - п >= ОКЛИКНУТЬ_ПАУЗА);

    /// <summary>
    /// Чем герой окликает соседа издали (ночь 03.12, просьба автора: «NPC
    /// на лестнице не был кликабельным» — идущего по маршу лучом в руку
    /// не догнать): знает, как зовут (`Знакомство.Знает`), — по имени, нет —
    /// «подождите!». Говорит герой: род — его.
    /// </summary>
    public string Зов(NPC я, NPC с, bool по_имени, long зерно, int раз)
        => _окликнуть.TryGetValue(по_имени ? "зов_по_имени" : Обращение(я, с) == "ты" ? "зов_ты" : "зов", out var из) && из.Count > 0
            ? Слова(Одна<string>(из, зерно, "зов", с.id, раз).Replace("{имя}", с.@short, StringComparison.Ordinal), я, я)
            : "Подождите!";

    /// <summary>Что окликнутый отвечает — как на взгляд в упор: кто боится —
    /// своими словами, прочие по отношению (`Уставился_кто`). Только слова.</summary>
    public string Отозвался(NPC я, NPC с, long зерно, int раз)
        => _окликнуть.TryGetValue(Уставился_кто(я, с), out var из) && из.Count > 0
            ? Слова(Одна(из, зерно, "отозвался", с.id, раз), с, я)
            : "…";

    /// <summary>Строки «окликнуть» одного вида — для проверки («молчит.свой»,
    /// «не_дождался.злой» — через точку).</summary>
    public IReadOnlyList<string> Окликнуть_список(string кто)
        => _окликнуть.TryGetValue(кто, out var с) ? с : Array.Empty<string>();

    /// <summary>Окликнутый дождался — а герой подошёл и молчит (`ДомУзел.Уставился_кадр`
    /// вместо «чего уставился?» — он же сам позвал): «звал — так говори».
    /// По отношению, кто боится — своими словами (`Уставился_кто`). Только слова.</summary>
    public string Окликнул_молчит(NPC я, NPC с, long зерно, int раз)
        => Из_окликнуть("молчит." + Уставился_кто(я, с), я, с, зерно, "молчит", раз);

    /// <summary>Окликнутый не дождался: срок вышел, герой в слышимости
    /// (ближе `ОКЛИКНУТ_УШЁЛ`), а так и не подошёл (`ДомУзел.Не_дождался`) —
    /// уходит со словами, а не молча. Только слова.</summary>
    public string Не_дождался(NPC я, NPC с, long зерно, int раз)
        => Из_окликнуть("не_дождался." + Уставился_кто(я, с), я, с, зерно, "не дождался", раз);

    private string Из_окликнуть(string ключ, NPC я, NPC с, long зерно, string повод, int раз)
        => _окликнуть.TryGetValue(ключ, out var из) && из.Count > 0
            ? Слова(Одна(из, зерно, повод, с.id, раз), с, я)
            : "…";

    /// <summary>Строка чая: «герой.вы», «герой.ты», «хозяин», «ремарка», «посидели» —
    /// своими словами соседа, у кого они есть (Зоя прощается по-своему).</summary>
    public string Чай(string что, NPC я, NPC с, long зерно, int раз)
        => Своя(я, с, "беседа/чай/" + что, null, зерно, раз)
           ?? Слова(Одна(_чай[что], зерно, "чай_" + что, с.id, раз), с, я);

    /// <summary>Строки чая одного вида — для проверки.</summary>
    public IReadOnlyList<string> Чай_список(string что)
        => _чай.TryGetValue(что, out var с) ? с : Array.Empty<string>();

    /// <summary>Пора суток для приветствия (вечер 02.12): утро — с шести
    /// до десяти, вечер — с шести до десяти вечера, поздно — ночью; днём — null.</summary>
    public static string? Пора(double час)
        => час >= 22.0 || час < 6.0 ? "поздно"
         : час < 10.0 ? "утро"
         : час >= 18.0 ? "вечер"
         : null;

    /// <summary>Приветствие по поре суток — или null: днём его нет, утром
    /// и вечером — через раз, ночью — всегда (ночной стук не бывает «просто так»).</summary>
    private string? Привет_по_часу(NPC я, NPC с, string кто, double час, long зерно, int раз)
    {
        if (Пора(час) is not string пора || !_привет_по_часу.TryGetValue(пора + "." + кто, out var из))
            return null;
        if (пора != "поздно" && Округа.Бросок(зерно, "привет_час", с.id, раз) >= 0.5)
            return null;
        if (Своя(я, с, "беседа/привет_по_часу/" + пора, кто, зерно, раз) is string своё)
            return своё;
        // утром и вечером своё приветствие соседа лучше общего «доброе утро»; ночью —
        // общее «ты время видел?»: дневными словами в полночь не встречают
        if (пора != "поздно" && Свои(я, с, "приветствие", кто) is not null)
            return null;
        return Слова(Одна(из, зерно, "привет_" + пора, с.id, раз), с, я);
    }

    /// <summary>Приветствия поры для отношения — для проверки.</summary>
    public IReadOnlyList<string> Приветы_поры(string пора, string кто)
        => _привет_по_часу.TryGetValue(пора + "." + кто, out var с) ? с : Array.Empty<string>();
    private readonly Dictionary<string, List<string>> _помнит = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _прощание_соседа = new(StringComparer.Ordinal);
    private readonly List<string> _подарок = new();
    private readonly Dictionary<string, List<string>> _о_соседе = new(StringComparer.Ordinal);

    /// <summary>Тема «о соседе» — с тем, о ком: «о_соседе:id».</summary>
    public const string О_СОСЕДЕ = "о_соседе:";

    /// <summary>Что сосед думает о третьем — виды ответа.</summary>
    public static readonly IReadOnlyList<string> О_СОСЕДЕ_ВИДЫ = new[] { "тепло", "так", "плохо", "злость", "умер", "я" };
    private readonly Dictionary<string, List<string>> _помочь = new(StringComparer.Ordinal);

    /// <summary>Чем помочь — виды ответа (вечер 02.12).</summary>
    public static readonly IReadOnlyList<string> ПОМОЧЬ = new[]
    {
        "голод", "жажда", "холод", "усталость", "ранен", "страх", "тоска", "ничего", "злой", "ребёнок",
    };
    private readonly Dictionary<string, string> _о_чём = new(StringComparer.Ordinal);

    /// <summary>Когда была прошлая беседа — виды «помнит».</summary>
    public static readonly IReadOnlyList<string> ПОМНИТ = new[] { "только_что", "сегодня", "вчера" };

    /// <summary>Что видно по соседу — виды (вечер 02.12, «присмотреться»).</summary>
    public static readonly IReadOnlyList<string> ПО_ВИДУ = new[]
    {
        "болен", "ранен", "холод", "голод", "жажда", "усталость", "страх", "тоска", "ничего", "до_метели",
    };

    /// <summary>Темы, у которых есть слова героя, — проверка сверяет с темами беседы.</summary>
    public IReadOnlyCollection<string> слова_героя => _герой.Keys;

    /// <summary>Виды ремарок — проверка сверяет со списком.</summary>
    public static readonly IReadOnlyList<string> РЕМАРКИ = new[]
    {
        "болен", "ранен", "холод", "голод", "жажда", "усталость", "страх", "тоска",
        "злой", "свой", "ночь", "до_метели", "метель", "в_руках",
    };

    /// <summary>Ответы героя на встречный вопрос — ключи.</summary>
    public static readonly IReadOnlyList<string> ОТВЕТЫ_ГЕРОЯ = new[] { "держусь", "плохо", "молчать" };

    private void Прочитать_беседу(JsonElement к)
    {
        var б = к.GetProperty("беседа");
        List<string> Список(JsonElement э) => э.EnumerateArray().Select(x => x.GetString()!).ToList();
        foreach (var тема in б.GetProperty("герой").EnumerateObject())
            foreach (var к_ in тема.Value.EnumerateObject())
                _герой[тема.Name + "." + к_.Name] = Список(к_.Value);
        Прочитать_тон(б);
        foreach (var x in б.GetProperty("ремарки").EnumerateObject())
            _ремарки[x.Name] = Список(x.Value);
        _ещё_раз.AddRange(Список(б.GetProperty("ещё_раз")));
        foreach (var x in б.GetProperty("встречный").EnumerateObject())
            _встречный[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("ответы_героя").EnumerateObject())
            _ответы_герою[x.Name] = x.Value.GetString()!;
        foreach (var x in б.GetProperty("о_соседе").EnumerateObject())
            _о_соседе[x.Name] = Список(x.Value);
        _подарок.AddRange(Список(б.GetProperty("подарок")));
        foreach (var x in б.GetProperty("прощание_соседа").EnumerateObject())
            _прощание_соседа[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("помочь").EnumerateObject())
            _помочь[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("помнит").EnumerateObject())
            foreach (var к_ in x.Value.EnumerateObject())
                _помнит[x.Name + "." + к_.Name] = Список(к_.Value);
        foreach (var x in б.GetProperty("о_чём").EnumerateObject())
            _о_чём[x.Name] = x.Value.GetString()!;
        foreach (var x in б.GetProperty("по_виду").EnumerateObject())
            _по_виду[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("жалоба_героя").EnumerateObject())
            _жалоба_героя[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("донести").EnumerateObject())
            _донести[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("ободрить").EnumerateObject())
            _ободрить[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("спасибо_за").EnumerateObject())
            _спасибо_за[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("снежок").EnumerateObject())
            _снежок[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("жалоба").EnumerateObject())
            _жалоба[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("толкнул").EnumerateObject())
            _толкнул[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("уставился").EnumerateObject())
            _уставился[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("следом").EnumerateObject())
            _следом[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("окликнуть").EnumerateObject())
            if (x.Value.ValueKind == JsonValueKind.Object)          // «молчит», «не_дождался» — по отношению
                foreach (var к_ in x.Value.EnumerateObject())
                    _окликнуть[x.Name + "." + к_.Name] = Список(к_.Value);
            else
                _окликнуть[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("чай").EnumerateObject())
            if (x.Value.ValueKind == JsonValueKind.Object)
                foreach (var к_ in x.Value.EnumerateObject())
                    _чай[x.Name + "." + к_.Name] = Список(к_.Value);
            else
                _чай[x.Name] = Список(x.Value);
        foreach (var x in б.GetProperty("пока_по_часу").EnumerateObject())
            foreach (var к_ in x.Value.EnumerateObject())
                _пока_по_часу[x.Name + "." + к_.Name] = Список(к_.Value);
        foreach (var x in б.GetProperty("встретил").EnumerateObject())
            foreach (var к_ in x.Value.EnumerateObject())
                _встретил[x.Name + "." + к_.Name] = Список(к_.Value);
        foreach (var x in б.GetProperty("привет_по_часу").EnumerateObject())
            foreach (var к_ in x.Value.EnumerateObject())
                _привет_по_часу[x.Name + "." + к_.Name] = Список(к_.Value);
        foreach (var x in б.GetProperty("отклик").EnumerateObject())
            foreach (var к_ in x.Value.EnumerateObject())
                _отклик[x.Name + "." + к_.Name] = Список(к_.Value);
    }

    /// <summary>Списки слов героя по теме и обращению — для проверки.</summary>
    public IReadOnlyList<string> Слова_героя(string тема, string обращение)
        => _герой.TryGetValue(тема + "." + обращение, out var с) ? с : Array.Empty<string>();

    /// <summary>Ремарки одного вида — для проверки.</summary>
    public IReadOnlyList<string> Ремарки(string вид)
        => _ремарки.TryGetValue(вид, out var с) ? с : Array.Empty<string>();

    /// <summary>Как тема зовётся в окне — «расспросить о ней», если перед
    /// героем соседка (в данных тема одна, «о нём»).</summary>
    public static string Имя_темы(ТемаБеседы т, NPC с)
        => с.sex == "ж" ? т.имя.Replace("о нём", "о ней", StringComparison.Ordinal) : т.имя;

    /// <summary>На «ты» герой с тем, кого знает (знакомый, свой) и с тем, кто
    /// сам с ним на «ты» от злости; с чужим — на «вы».</summary>
    /// Возраст старше отношения (F2 31.12, № 33: «почему ко всем на вы, может по возрасту, например к даниле на ты»):
    /// кто заметно моложе — на «ты» и чужому; старику — на «вы» и своему, пока не разругались.
    public static string Обращение(NPC я, NPC с)
    {
        // с Мариной — на «вы» всегда, как и она с ним (слово автора, таблица слов героя)
        if (с.id == "марина")
            return "вы";
        string кто = Отношение(я, с);
        return я.age - с.age >= МЛАДШЕ_НА ? "ты" : с.age >= СТАРИК_С && кто != "злой" ? "вы" : кто == "чужой" ? "вы" : "ты";
    }

    /// <summary>На сколько лет моложе героя — уже «ты»; с какого возраста — всегда «вы».</summary>
    public const int МЛАДШЕ_НА = 7, СТАРИК_С = 60;

    /// <summary>Что говорит герой, заводя тему: своими словами, на «вы» или «ты»;
    /// быт в метель — свои слова. Нет слов на тему — пусто.</summary>
    public string Спросить(NPC я, NPC с, string тема, bool пролог, long зерно, int раз, string? обращение = null)
    {
        // говорит герой: «{|а}» — по нему же
        return Сырая(я, с, тема, пролог, зерно, раз, обращение) is { } т ? Слова(т, я, я) : "";
    }

    /// <summary>То же, как записано в данных, — по этой записи и тон (`Тон_фразы`).</summary>
    private string? Сырая(NPC я, NPC с, string тема, bool пролог, long зерно, int раз, string? обращение)
    {
        // жалуется герой — на то, что давит на него самого; ничего не давит — общими словами
        if (тема == "пожаловаться" && Нужда(я) is string нужда && _жалоба_героя.TryGetValue(нужда, out var своё))
            return Одна<string>(своё, зерно, "герой_жалоба", с.id, раз);
        // доверяет — уже не чужие: «живём рядом, а не знакомы» говорить поздно
        string ключ = тема == "быт" && !пролог ? "быт_метель" : тема == "о_себе" && Доверяет(я, с) ? "о_себе_знакомому" : тема;
        return _герой.TryGetValue(ключ + "." + (обращение ?? Обращение(я, с)), out var из) && из.Count > 0
            ? Одна<string>(из, зерно, "герой_" + тема, с.id, раз) : null;
    }

    /// <summary>
    /// Как сосед стоит в дверях — ремарка в скобках или null. По тому, что
    /// с ним видно (болен — первым, потом рана и то, что давит сильнее всего),
    /// ночью — сонный, злой на героя — через цепочку, свой — рад, до метели —
    /// быт за спиной. Три раза из четырёх: не всякая встреча с ремаркой.
    /// </summary>
    public string? Ремарка(House h, NPC я, NPC с, bool пролог, double час, bool болен_на_вид,
                           long зерно, int раз)
    {
        if (Округа.Бросок(зерно, "ремарка_есть", с.id, раз) >= 0.75)
            return null;
        // топор, монтировка, нож в руке героя видно первым — до чужих бед
        string? в_руках = я.снаряжение?.в_руках;
        string? вид = в_руках is not null ? "в_руках"
            : болен_на_вид ? "болен"
            : Ранен_на_вид(с) ? "ранен"
            : !пролог && Нужда(с) is string нужда && нужда != "ранен" ? нужда
            : час >= 22 || час < 6 ? "ночь"
            : Отношение(я, с) == "злой" ? "злой"
            : Отношение(я, с) == "свой" ? "свой"
            : пролог ? "до_метели"
            : "метель";
        if (!_ремарки.TryGetValue(вид, out var из) || из.Count == 0)
            return null;
        string т = Одна<string>(из, зерно, "ремарка_" + вид, с.id, раз);
        if (в_руках is not null)
            т = т.Replace("{что}", в_руках, StringComparison.Ordinal);
        return Слова(т, с, я);
    }

    /// <summary>
    /// Ремарка гостя (вечер 02.12): сосед пришёл к двери героя — видно, как он
    /// стоит: болен, ранен, мёрзнет, голоден, еле стоит, боится. Только тело —
    /// «через цепочку» и «за спиной телевизор» — про его дверь, не про твою.
    /// Ничего такого — null.
    /// </summary>
    public string? Ремарка_гостя(NPC я, NPC с, bool болен_на_вид, long зерно, int раз)
    {
        string? вид = болен_на_вид ? "болен" : Ранен_на_вид(с) ? "ранен" : Нужда(с);
        if (вид is null || !_ремарки.TryGetValue(вид, out var из) || из.Count == 0
            || Округа.Бросок(зерно, "ремарка_гостя", с.id, раз) >= 0.8)
            return null;
        return Слова(Одна<string>(из, зерно, "ремарка_гостя_" + вид, с.id, раз), с, я);
    }

    /// <summary>Спросили второй раз за беседу — сосед это замечает.</summary>
    public string Ещё_раз(NPC я, NPC с, long зерно, int раз)
        => Своя(я, с, "беседа/ещё_раз", null, зерно, раз)
           ?? Слова(Одна(_ещё_раз, зерно, "ещё_раз", с.id, раз), с, я);

    /// <summary>
    /// Встречный вопрос — сосед спрашивает сам и ждёт ответа. Злой не спрашивает,
    /// чужой — редко, знакомый и свой — чаще; не два раза подряд за беседу
    /// (<paramref name="уже"/> — сколько встречных было).
    /// </summary>
    public Встречный? Спросит_сам(NPC я, NPC с, bool пролог, long зерно, int раз, int уже)
    {
        // в горе и со страха ни о чём не спрашивают
        if (Герою(я, с) && (с.боится(я.id) >= ЧтоСНим.БОИТСЯ || ЧтоСНим.По_кому(Личные!.дом, я, с) is { дней: <= 1 }))
            return null;
        string кто = Отношение(я, с);
        double шанс = кто switch { "злой" => 0, "чужой" => 0.15, "знакомый" => 0.35, _ => 0.5 } / (1 + уже);
        if (Округа.Бросок(зерно, "встречный", с.id, раз) >= шанс)
            return null;
        var из = _встречный[пролог ? "пролог" : "метель"];
        string вопрос = Слова(Одна(из, зерно, "встречный_вопрос", с.id, раз), с, я);
        return new Встречный(вопрос, ОТВЕТЫ_ГЕРОЯ.Select(к => (к, Слова(_ответы_герою[к], я, я))).ToList());
    }

    /// <summary>Как сосед смотрит на героя — по тому же отношению, каким встречает.</summary>
    public static string Как_смотрит(NPC я, NPC с) => Отношение(я, с) switch
    {
        "свой" => "На тебя смотрит по-доброму.",
        "знакомый" => "Кивает тебе.",
        "злой" => "Смотрит зло, исподлобья.",
        _ => "На тебя — настороженно.",
    };

    /// <summary>Строки «о соседе» одного вида — для проверки.</summary>
    public IReadOnlyList<string> О_соседе_список(string вид)
        => _о_соседе.TryGetValue(вид, out var с) ? с : Array.Empty<string>();

    /// <summary>
    /// Что <paramref name="с"/> думает о соседе <paramref name="кто"/> (вечер 02.12):
    /// по своему доверию и злобе к нему — тепло, никак, с недоверием, со злостью;
    /// об умершем — коротко; о самом себе — «это ты про меня?». Сосед говорит
    /// о своём отношении — то, что знает лучше всех.
    /// </summary>
    public static string О_соседе_вид(House h, NPC с, string кто)
    {
        if (string.Equals(кто, с.id, StringComparison.Ordinal))
            return "я";
        // о смерти говорит только тот, кто о ней узнал: прочие — как о живом
        if (h.get(кто) is not NPC о || !о.alive && с.знает_о_смерти.Contains(кто))
            return "умер";
        double доверие = с.trust.Взять(о.id, 3.0), злоба = с.hate.Взять(о.id, 0.0);
        return злоба > 30 ? "злость" : доверие >= 4.5 ? "тепло" : доверие < 2.0 ? "плохо" : "так";
    }

    public string О_соседе(House h, NPC я, NPC с, string кто, long зерно, int раз)
    {
        string вид = О_соседе_вид(h, с, кто);
        if (h.get(кто) is NPC тот)
        {
            // особенное — прежде общего: боится его, не простит, тот не вышел на крик (`Беседа.Положение.cs`)
            if (вид != "я" && О_нём(h, я, с, тот, зерно, раз) is string особое)
                return особое;
            // выгнали — о нём и речь: как о живущем в доме о нём уже не говорят
            if (тот.exiled && !тот.ушёл && Своя(я, с, "мимоходом/изгнание", null, зерно, раз, тот) is string изгнан)
                return изгнан;
            string пол = string.Equals(тот.sex, "ж", StringComparison.Ordinal) ? "о_женщине" : "о_мужчине";
            string? своё = (вид is "я" or "умер" ? null : Расскажет_о(я, с, тот, зерно, раз))
                           ?? Своя(я, с, "беседа/о_соседе/" + вид, null, зерно, раз, тот, у => у == пол);
            if (своё is not null)
                return своё;
        }
        string т = Одна(_о_соседе[вид], зерно, "о_соседе_" + вид, с.id + кто, раз);
        if (h.get(кто) is NPC о)
            т = т.Replace("{кто}", о.form("short"), StringComparison.Ordinal)
                 .Replace("{кому}", о.form("dat"), StringComparison.Ordinal)
                 .Replace("{кем}", о.form("ins"), StringComparison.Ordinal)
                 .Replace("{кого}", о.form("gen"), StringComparison.Ordinal);
        return Слова(т, с, я);
    }

    /// <summary>Как герой спрашивает о соседе — на «вы» или «ты», с его именем
    /// так, как герой его знает (<paramref name="как_зовут"/> — винительный).</summary>
    public string Спросить_о(NPC я, NPC с, string как_зовут, long зерно, int раз, string? обращение = null)
    {
        string т = Спросить(я, с, "о_соседе", false, зерно, раз, обращение);
        return т.Replace("{вин}", как_зовут, StringComparison.Ordinal)
                .Replace("{Вин}", СЗаглавной(как_зовут), StringComparison.Ordinal);
    }

    /// <summary>Сосед нашёл под дверью воду — и говорит об этом при встрече,
    /// не зная, кто оставил (`Петля/Подарок.cs`).</summary>
    public string О_подарке(NPC я, NPC с, long зерно, int раз)
        => Слова(Одна(_подарок, зерно, "подарок", с.id, раз), с, я);

    /// <summary>
    /// Сосед прощается с уходящим героем: свой — тепло, прочие — коротко.
    /// По поре суток (вечер 02.12, `Пора`): утром — «хорошего дня», вечером —
    /// «спокойной ночи», ночью — «иди спи»; ночью всегда, утром и вечером через
    /// раз; днём — как было.
    /// </summary>
    public string Прощание_соседа(NPC я, NPC с, long зерно, int раз, double? час = null)
    {
        if (с.id == "костя" && Герою(я, с) && ЧтоСНим.Ограблен(Личные!.дом, с.id) && Своя(я, с, "ограблен/прощание", null, зерно, раз) is string ладно)
            return ладно;
        string кто = Отношение(я, с) == "свой" ? "свой" : "другой";
        if (час is double ч && Пора(ч) is string пора && _пока_по_часу.TryGetValue(пора + "." + кто, out var из)
            && (пора == "поздно" || Округа.Бросок(зерно, "пока_час", с.id, раз) < 0.5)
            && Свои(я, с, "беседа/прощание_соседа", кто) is null)
            return Слова(Одна(из, зерно, "пока_" + пора, с.id, раз), с, я);
        return Своя(я, с, "беседа/прощание_соседа", кто, зерно, раз)
               ?? Слова(Одна(_прощание_соседа[кто], зерно, "прощание_соседа", с.id, раз), с, я);
    }

    /// <summary>Прощания поры для «свой»/«другой» — для проверки.</summary>
    public IReadOnlyList<string> Пока_поры(string пора, string кто)
        => _пока_по_часу.TryGetValue(пора + "." + кто, out var с) ? с : Array.Empty<string>();

    /// <summary>
    /// Былое в дверях (вечер 02.12): что было между героем и соседом за два дня —
    /// помог, вылечил, отнял, поменялись, должок (`Прошлое`, те же события, что
    /// сосед поминает на ходу) — словами тех же списков; не всякий раз.
    /// </summary>
    public string? Былое_в_дверях(House h, NPC я, NPC с, long зерно, int раз)
    {
        if (Прошлое(h, я, с) is not string список || Округа.Бросок(зерно, "былое_двери", с.id, раз) >= 0.7)
            return null;
        return Своя(я, с, "мимоходом/" + список, null, зерно, раз)
               ?? Слова(Одна(_мимоходом[список], зерно, "былое_" + список, с.id, раз), с, я);
    }

    /// <summary>Строки «помочь» одного вида — для проверки.</summary>
    public IReadOnlyList<string> Помочь_список(string вид)
        => _помочь.TryGetValue(вид, out var с) ? с : Array.Empty<string>();

    /// <summary>Какой ответ на «чем помочь»: злой — «своё береги»; мать
    /// голодного или мёрзнущего ребёнка — о нём; дальше — что давит сильнее
    /// всего; чужой о своей беде говорит, только если она велика (вдвое ниже
    /// порога), иначе «держимся».</summary>
    public static string Помочь_вид(NPC я, NPC с)
    {
        string кто = Отношение(я, с);
        if (кто == "злой")
            return "злой";
        if (с.дети.Any(д => д.у is null && (д.сытость < 40 || д.тепло < 40)))
            return "ребёнок";
        if (Нужда(с) is not string нужда)
            return "ничего";
        if (кто == "чужой")
        {
            bool велика = нужда switch
            {
                "голод" => с.satiety < 15, "жажда" => с.hydration < 15, "холод" => с.warmth < 18,
                "усталость" => с.rest < 12, "ранен" => с.health < 20, "страх" => с.panic > 80, "тоска" => с.mood < 12,
                _ => false,
            };
            if (!велика)
                return "ничего";
        }
        return нужда;
    }

    /// <summary>
    /// «Спросить, чем помочь» (вечер 02.12, тема беседы в метель): сосед говорит,
    /// чего ему не хватает, — по тому, что давит сильнее всего (`Помочь_вид`).
    /// Только слова: дом не меняется; что ему нужно, герой узнаёт ушами.
    /// </summary>
    public string Чем_помочь(NPC я, NPC с, long зерно, int раз)
        => Своя(я, с, "беседа/помочь/" + Помочь_вид(я, с), null, зерно, раз)
           ?? Слова(Одна(_помочь[Помочь_вид(я, с)], зерно, "помочь", с.id, раз), с, я);

    /// <summary>Строки «помнит» одного вида и отношения — для проверки.</summary>
    public IReadOnlyList<string> Помнит_список(string когда, string кто)
        => _помнит.TryGetValue(когда + "." + кто, out var с) ? с : Array.Empty<string>();

    /// <summary>Как назвать тему в «вчера про … спрашивал» — для проверки.</summary>
    public string? О_чём(string тема) => _о_чём.TryGetValue(тема, out var с) ? с : null;

    /// <summary>
    /// Сосед помнит прошлую беседу (вечер 02.12): говорили меньше трёх часов
    /// назад — «опять ты?»; сегодня — «мы ж утром говорили»; вчера — «вчера
    /// про город спрашивал[|а]» (если о чём-то спрашивали). Раньше — не помнит,
    /// злой — тоже не вспоминает: у него на героя слова другие. null — нечего.
    /// </summary>
    public string? Помнит(NPC я, NPC с, БылаБеседа? была, int день, double час, long зерно, int раз, bool встретил = false)
    {
        if (была is null || Отношение(я, с) == "злой" || Встреча_(я, с, встретил) is not null)
            return null;
        string? когда = день == была.день ? (час - была.час < 3.0 ? "только_что" : "сегодня")
                      : день == была.день + 1 ? "вчера"
                      : null;
        if (когда is null)
            return null;
        string кто = Отношение(я, с) == "свой" ? "свой" : "другой";
        if (Свои(я, с, "беседа/помнит/" + когда, кто) is { } свои && (!встретил || (свои = Не_в_дверях(свои)).Count > 0))
            return ЛичныеСлова.Про(Одна(свои, зерно, "беседа/помнит/" + когда, с.id, раз), null);
        var из = _помнит[когда + "." + кто];
        if (встретил && (из = Не_в_дверях(из)).Count == 0)
            return null;                     // всё — про дверь: поздоровается, как встречный
        string? тема = была.темы.FirstOrDefault(т => _о_чём.ContainsKey(т));
        if (когда == "вчера")
        {
            // «про {о_чём}» — только если о чём-то спрашивали; нет — строки без темы
            var годные = из.Where(с_ => тема is not null || !с_.Contains("{о_чём}", StringComparison.Ordinal)).ToList();
            if (годные.Count == 0)
                return null;
            из = годные;
        }
        string слова = Одна(из, зерно, "помнит_" + когда, с.id, раз);
        string в = была.час < 12 ? "утром" : была.час < 17 ? "днём" : "вечером";
        слова = слова.Replace("{когда}", в, StringComparison.Ordinal)
                     .Replace("{Когда}", СЗаглавной(в), StringComparison.Ordinal);
        if (тема is not null)
            слова = слова.Replace("{о_чём}", _о_чём[тема], StringComparison.Ordinal);
        return Слова(слова, с, я);
    }

    /// <summary>Строки «по виду» одного вида — для проверки.</summary>
    public IReadOnlyList<string> По_виду_список(string вид)
        => _по_виду.TryGetValue(вид, out var с) ? с : Array.Empty<string>();

    /// <summary>
    /// Присмотреться к соседу (вечер 02.12): что по нему видно — без слов
    /// и без времени. Болезнь и рана — первыми, потом то, что давит сильнее
    /// всего (в метель); до метели — по-житейски; ничего не видно — так
    /// и сказано. Не больше двух черт.
    /// </summary>
    public string По_виду(NPC я, NPC с, bool до_метели, bool болен_на_вид, long зерно, int раз)
    {
        var виды = new List<string>();
        if (болен_на_вид)
            виды.Add("болен");
        if (Ранен_на_вид(с))
            виды.Add("ранен");
        if (!до_метели && Нужда(с) is string нужда && нужда != "ранен" && виды.Count < 2)
            виды.Add(нужда);
        if (виды.Count == 0)
            виды.Add(до_метели ? "до_метели" : "ничего");
        var черты = виды.Select(в => Слова(Одна<string>(_по_виду[в], зерно, "по_виду_" + в, с.id, раз), с, я));
        string т = string.Join("; ", черты);
        return СЗаглавной(т) + ". " + Как_смотрит(я, с);
    }

    /// <summary>Что сосед скажет на ответ героя: свой — по-доброму, прочие — как придётся.</summary>
    public string Отклик(NPC я, NPC с, string ответ, long зерно, int раз)
    {
        // ответ из таблицы автора — и откликается он своим разделом («Не брошу» → «Ну вот. Теперь хоть спать буду»)
        if (ответ.StartsWith(ОТВЕТИТ, StringComparison.Ordinal))
            return Своя(я, с, ответ[ОТВЕТИТ.Length..], null, зерно, раз) ?? "…";
        string кто = Отношение(я, с) == "свой" ? "свой" : "другой";
        return Слова(Одна(_отклик[ответ + "." + кто], зерно, "отклик_" + ответ, с.id, раз), с, я);
    }
}

/// <summary>Доброе дело героя соседу (вечер 02.12): кому, в какой день (пролога или метели)
/// и что — «донести», «ободрить». Сосед скажет спасибо назавтра (`Беседы.Спасибо_за_что`).</summary>
public sealed record Добро(string id, int день, string что)
{
    /// <summary>Ключ «поблагодарил»: id@день@что.</summary>
    public string Ключ => $"{id}@{день}@{что}";
}
