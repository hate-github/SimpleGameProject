// Зал между жизнями (22.12.2026, автор: «место куда попадает герой после
// смерти, это не просто меню а зал с прокачкой, сверху глаз который за ним
// наблюдает… само улучшение происходит на костровых чашах, чем сильнее горит
// огонь, тем прокачанее параметр»).
//
// Здесь — правила без движка: что говорит глаз и в каком порядке идёт первое
// попадание (`ХодЗала`), о какой смерти какая строка, где стоят чаши и как
// высоко горят. Слова — в `data/зал.json`; комната — `Дом.Годот/Зал3D.cs`,
// строки на экране — `Дом.Годот/ЗалUI.cs`, ход — `Дом.Годот/ДомУзел.Зал.cs`.
//
// Правила очков прежние (ГДД 8.2): засчитанный день — уголь, `очков_на_уровень`
// углей — уровень. Поменялся вид, а не счёт.

using System.Text.Json.Nodes;
using Дом.Ядро;

namespace Дом.Экран;

public enum ВидШагаЗала { МЫСЛЬ, ГЛАЗ, ПАУЗА, ДЕЛО, ЖДАТЬ, ВЫБОР }

/// <summary>Что может сказать герой и что будет в ответ.</summary>
public sealed record ОтветЗалу(string сказать, IReadOnlyList<ШагЗала> ответ);

/// <summary>Шаг зала. <paramref name="если"/> — метка жизни, при которой он есть.</summary>
public sealed record ШагЗала(ВидШагаЗала вид, string текст, double секунд, string? если, IReadOnlyList<ОтветЗалу> выбор)
{
    public static ШагЗала Глаз(string что) => new(ВидШагаЗала.ГЛАЗ, что, 0, null, Array.Empty<ОтветЗалу>());
    public static ШагЗала Дело(string что) => new(ВидШагаЗала.ДЕЛО, что, 0, null, Array.Empty<ОтветЗалу>());
    public static ШагЗала Пауза(double с) => new(ВидШагаЗала.ПАУЗА, "", с, null, Array.Empty<ОтветЗалу>());
}

/// <summary>Чаша: какой навык, что под прицелом, где стоит (оси зала: герой
/// встаёт в +Z и смотрит в −Z).</summary>
public sealed record Чаша(Навык навык, string что, float x, float z);

/// <summary>Огонь чаши: высота и ширина языка, м, и сила света. Света нет
/// у кармана на любом уровне.</summary>
public readonly record struct Огонь(float высота, float ширина, float свет);

public sealed class Зал
{
    public const string ФАЙЛ = "зал.json";

    /// <summary>Что делает зал по шагу «дело» — закрытый список: неизвестное
    /// слово — ошибка файла, а не молча пропущенный шаг.</summary>
    public static readonly IReadOnlySet<string> ДЕЛА = new HashSet<string>(StringComparer.Ordinal)
    {
        "темно", "открыть_глаза", "проснуться", "на_глаз", "резкость", "встать", "чаша_кармана", "коробок",
        "время_стоит", "время_идёт", "карман_выше", "угли", "дверь", "мел", "отвести_взгляд",
    };

    /// <summary>Чего ждут от игрока.</summary>
    public static readonly IReadOnlySet<string> СОБЫТИЯ = new HashSet<string>(StringComparer.Ordinal) { "поднял", "убрал" };

    /// <summary>Метки жизни для «если».</summary>
    public static readonly IReadOnlySet<string> МЕТКИ = new HashSet<string>(StringComparer.Ordinal)
        { "старик", "другая_смерть", "умер", "сам", "дожил", "углей_нет", "угли_мало", "угли_есть" };

    // ---------------------------------------------------------------- комната

    /// <summary>Где герой открывает глаза, где дверь и центр глаза; радиус круга,
    /// за который не уйти: стен в зале нет, есть темнота.</summary>
    public const float НАЧАЛО_Z = 4.6f, ДВЕРЬ_Z = -5.6f, КРУГ = 9.5f;
    public const float ГЛАЗ_Y = 11.0f, ГЛАЗ_Z = -9.5f, ГЛАЗ_РАДИУС = 7.4f;
    /// <summary>Коробок спичек — на полу перед героем.</summary>
    public const float КОРОБОК_X = 0.35f, КОРОБОК_Z = 2.9f;
    /// <summary>Мел — у дальней от входа чаши.</summary>
    public const float МЕЛ_X = -4.9f, МЕЛ_Z = 1.8f;
    /// <summary>Край чаши над полом.</summary>
    public const float ЧАША_ВЕРХ = 0.92f, ЧАША_РАДИУС = 0.46f;

    /// <summary>Чаши полукругом, слева направо; карман — крайняя.</summary>
    private static readonly (Навык навык, float x, float z)[] МЕСТА =
    {
        (Навык.ФИЗИКА, -3.7f, -0.7f), (Навык.УСТОЙЧИВОСТЬ, -1.65f, -2.7f),
        (Навык.СМЕКАЛКА, 1.65f, -2.7f), (Навык.КАРМАН, 3.7f, -0.7f),
    };

    /// <summary>
    /// Огонь на уровне: угли, язычок, костёр, пламя выше костра, пламя в рост,
    /// столб. Между уровнями — плавно (<paramref name="уровень"/> дробный, пока
    /// чаша разгорается). У Устойчивости пламя ниже и шире, у остальных — как есть.
    /// </summary>
    public static Огонь Горит(Навык н, float уровень)
    {
        ReadOnlySpan<float> высота = stackalloc float[] { 0.10f, 0.42f, 0.85f, 1.35f, 1.95f, 4.2f };
        ReadOnlySpan<float> ширина = stackalloc float[] { 0.42f, 0.44f, 0.66f, 0.84f, 0.98f, 1.12f };
        ReadOnlySpan<float> свет = stackalloc float[] { 0.7f, 1.0f, 1.5f, 2.0f, 2.6f, 3.6f };
        float у = Math.Clamp(уровень, 0f, высота.Length - 1);
        int i = Math.Min((int)у, высота.Length - 2);
        float t = у - i;
        float М(ReadOnlySpan<float> a) => a[i] + (a[i + 1] - a[i]) * t;
        var (в, ш, с) = (М(высота), М(ширина), М(свет));
        return н switch
        {
            Навык.УСТОЙЧИВОСТЬ => new Огонь(в * 0.62f, Math.Min(ш * 1.12f, 1.2f), с),
            Навык.КАРМАН => new Огонь(в, ш, 0f),
            _ => new Огонь(в, ш, с),
        };
    }

    // ------------------------------------------------------------------ слова

    public IReadOnlyList<Чаша> чаши { get; }
    public IReadOnlyList<ШагЗала> первый { get; }
    public IReadOnlyList<ШагЗала> у_двери { get; }
    public string рекорд { get; }
    public string нирвана { get; }
    public string мел { get; }
    /// <summary>Углей меньше горсти, а бросает.</summary>
    public string мало { get; }
    /// <summary>Ключ конца → что сказать в первый раз и что при повторах.</summary>
    public IReadOnlyDictionary<string, (string? раз, IReadOnlyList<string> опять)> концы { get; }

    private Зал(JsonObject о)
    {
        var что = о["чаши"]!.AsObject();
        чаши = МЕСТА.Select(м => new Чаша(м.навык, что[м.навык.ToString()]!.GetValue<string>(), м.x, м.z)).ToList();
        if (что.Count != МЕСТА.Length)
            throw new InvalidDataException($"{ФАЙЛ}: чаш {что.Count}, а в зале их {МЕСТА.Length}");
        первый = Шаги(о["первый"]!.AsArray());
        у_двери = Шаги(о["у_двери"]!.AsArray());
        рекорд = о["рекорд"]!.GetValue<string>();
        нирвана = о["нирвана"]!.GetValue<string>();
        мел = о["мел"]!.GetValue<string>();
        мало = о["мало"]!.GetValue<string>();
        концы = о["концы"]!.AsObject().ToDictionary(к => к.Key,
            к => (к.Value!["раз"]?.GetValue<string>(),
                  (IReadOnlyList<string>)(к.Value["опять"]?.AsArray().Select(x => x!.GetValue<string>()).ToList() ?? new List<string>())),
            StringComparer.Ordinal);
    }

    public static Зал Прочитать(string папка)
        => new(JsonNode.Parse(File.ReadAllText(Path.Combine(папка, ФАЙЛ)))!.AsObject());

    private static IReadOnlyList<ШагЗала> Шаги(JsonArray а) => а.Select(x => Шаг(x!.AsObject())).ToList();

    private static ШагЗала Шаг(JsonObject о)
    {
        string? если = о["если"]?.GetValue<string>();
        if (если is not null && !МЕТКИ.Contains(если.TrimStart('!')))
            throw new InvalidDataException($"{ФАЙЛ}: неизвестная метка «{если}»");
        var виды = о.Select(п => п.Key).Where(к => к != "если").ToList();
        if (виды.Count != 1)
            throw new InvalidDataException($"{ФАЙЛ}: в шаге не одно дело, а {виды.Count}: {о.ToJsonString()}");
        var пусто = Array.Empty<ОтветЗалу>();
        string С() => о[виды[0]]!.GetValue<string>();
        return виды[0] switch
        {
            "мысль" => new(ВидШагаЗала.МЫСЛЬ, С(), 0, если, пусто),
            "глаз" => new(ВидШагаЗала.ГЛАЗ, С(), 0, если, пусто),
            "пауза" => new(ВидШагаЗала.ПАУЗА, "", о["пауза"]!.GetValue<double>(), если, пусто),
            "дело" when ДЕЛА.Contains(С()) => new(ВидШагаЗала.ДЕЛО, С(), 0, если, пусто),
            "ждать" when СОБЫТИЯ.Contains(С()) => new(ВидШагаЗала.ЖДАТЬ, С(), 0, если, пусто),
            "выбор" => new(ВидШагаЗала.ВЫБОР, "", 0, если, о["выбор"]!.AsArray()
                .Select(x => new ОтветЗалу(x!["сказать"]!.GetValue<string>(), Шаги(x["ответ"]!.AsArray()))).ToList()),
            _ => throw new InvalidDataException($"{ФАЙЛ}: неизвестный шаг {о.ToJsonString()}"),
        };
    }

    // ----------------------------------------------------------------- о чём

    /// <summary>
    /// Каким концом кончилась жизнь — ключ строки. Причина в доме — свободная
    /// строка (`NPC.cause`), и собирают её в десяти местах: здесь — по приметам,
    /// незнакомая — «прочее», глаз не молчит и на ней.
    /// </summary>
    public static string Ключ(string? причина)
    {
        bool Есть(string x) => причина!.Contains(x, StringComparison.Ordinal);
        return причина switch
        {
            null => "дожил",
            _ when причина == Рассудок.УШЁЛ_САМ => "сам",
            _ when причина == Заражение.ПРИЧИНА => "болезнь",
            _ when Есть("в чужой квартире") => "старик",
            _ when Есть("ночью, в собственной") => "ночью",
            _ when Есть("убит") => "убит",
            _ when Есть("угорел") => "угорел",
            _ when Есть("изгнан") => "изгнан",
            _ when Есть("ушёл") || Есть("ушла") => "ушёл",
            _ when Есть("ран") => "раны",
            _ when Есть("болезн") => "хворь",
            _ when Есть("холод") || Есть("замёрз") => "холод",
            _ when Есть("голод") => "голод",
            _ when Есть("обезвоживание") || Есть("жажда") => "жажда",
            _ when Есть("истощение") => "истощение",
            _ => "прочее",
        };
    }

    /// <summary>О чём говорить: убил тот, кому помогал, — прежде причины;
    /// погиб в первый же день — тоже.</summary>
    public static string О_чём(КонецЖизни к)
    {
        string ключ = Ключ(к.причина);
        return ключ is "дожил" or "сам" ? ключ : к.свой ? "свой" : к.прожито <= 1 ? "первый_день" : ключ;
    }

    /// <summary>Метки последней жизни: чем кончилась и сколько углей.</summary>
    public static HashSet<string> Метки(Наследие н, РучкиПетли ручки)
    {
        var @out = new HashSet<string>(StringComparer.Ordinal);
        string ключ = н.концы.Count > 0 ? Ключ(н.концы[^1].причина) : "прочее";
        if (ключ is "дожил" or "сам")
            @out.Add(ключ);
        else
        {
            @out.Add("умер");
            @out.Add(ключ == "старик" ? "старик" : "другая_смерть");
        }
        @out.Add(н.очки <= 0 ? "углей_нет" : Хватает(н, ручки) ? "угли_есть" : "угли_мало");
        return @out;
    }

    /// <summary>Хватает ли углей хоть на одну чашу.</summary>
    public static bool Хватает(Наследие н, РучкиПетли ручки) => н.очки >= (int)ручки["очков_на_уровень"];

    /// <summary>Горит ли чаша в полную силу.</summary>
    public static bool Полна(Наследие н, Навык навык, РучкиПетли ручки) => н.Уровень(навык) >= (int)ручки["уровней_навыка"];

    /// <summary>Что глаз скажет о последней жизни — ни одной, одна или две строки.</summary>
    public IReadOnlyList<string> О_жизни(Наследие н)
    {
        var @out = new List<string>();
        if (н.концы.Count == 0)
        {
            // жизнь прожита до зала (старое сохранение): причины не осталось
            @out.Add(концы["прочее"].раз!);
            return @out;
        }
        var к = н.концы[^1];
        string о = О_чём(к);
        int раньше = н.концы.Take(н.концы.Count - 1).Count(х => О_чём(х) == о);
        var (раз, опять) = концы[о];
        if (раз is null)
            return @out;                    // «ушёл сам»: глаз молчит
        @out.Add(раньше == 0 || опять.Count == 0 ? раз : опять[Math.Min(раньше, опять.Count) - 1]);
        if (к.рекорд)
            @out.Add(рекорд);
        return @out;
    }

    /// <summary>
    /// Что будет в зале на этот раз. Первый — с подарком; дальше глаз говорит
    /// строку-две и замолкает, а угли раскладывают молча.
    /// </summary>
    public ХодЗала Ход(Наследие н, РучкиПетли ручки, string пол, bool просветлён = false)
    {
        var метки = Метки(н, ручки);
        if (!н.был_в_зале)
            return new ХодЗала(первый, метки, пол);
        var шаги = new List<ШагЗала> { ШагЗала.Дело("темно"), ШагЗала.Пауза(0.8), ШагЗала.Дело("проснуться") };
        if (Мел_тут(н))
            шаги.Add(ШагЗала.Дело("мел"));
        шаги.Add(ШагЗала.Пауза(1.4));
        var строки = просветлён ? new[] { нирвана } : О_жизни(н);
        if (строки.Count == 0)
            шаги.Add(ШагЗала.Дело("отвести_взгляд"));
        шаги.AddRange(строки.Select(ШагЗала.Глаз));
        шаги.Add(ШагЗала.Дело("угли"));
        шаги.Add(ШагЗала.Дело("дверь"));
        return new ХодЗала(шаги, метки, пол);
    }

    /// <summary>Напутствие у двери — только в первый раз.</summary>
    public ХодЗала Напутствие(Наследие н, РучкиПетли ручки, string пол) => new(у_двери, Метки(н, ручки), пол);

    /// <summary>Мел на полу — с третьей жизни: позади две.</summary>
    public static bool Мел_тут(Наследие н) => н.жизней >= 2;

    /// <summary>Пепел идёт снизу вверх — с тревоги (ГДД 11: «отголоски ярче»).</summary>
    public static bool Пепел_вверх(Наследие н, РучкиПетли ручки) => Рассудок.Где(н.рассудок, ручки) >= Порог.ТРЕВОГА;

    /// <summary>В чашах отражается белый потолок с лампами — с отстранения.</summary>
    public static bool Лампы_в_чашах(Наследие н, РучкиПетли ручки) => Рассудок.Где(н.рассудок, ручки) >= Порог.ОТСТРАНЕНИЕ;

    // -------------------------------------------------------------- на экране

    /// <summary>«{прожил|прожила}» — по роду героя.</summary>
    public static string По_роду(string текст, string? пол)
        => System.Text.RegularExpressions.Regex.Replace(текст, @"\{([^|{}]*)\|([^|{}]*)\}",
            м => м.Groups[string.Equals(пол, "ж", StringComparison.Ordinal) ? 2 : 1].Value);

    /// <summary>Знаков в секунду: глаз не торопится.</summary>
    public const double ПЕЧАТЬ_ГЛАЗА = 21.0, ПЕЧАТЬ_МЫСЛИ = 32.0;

    /// <summary>Сколько строка держится после печати: короткая — чтобы её
    /// услышали, длинная — чтобы дочитали.</summary>
    public static double Дочитать(string текст) => 0.9 + текст.Length * 0.028;
}

/// <summary>
/// Ход зала: по шагам, с выбором и ожиданием. Узел спрашивает текущий шаг,
/// показывает его и зовёт `Дальше`; ответ игрока вставляет свои шаги сразу
/// за выбором.
/// </summary>
public sealed class ХодЗала
{
    private readonly List<ШагЗала> _шаги;
    private readonly HashSet<string> _метки;
    private readonly string _пол;
    private int _i;

    public ХодЗала(IReadOnlyList<ШагЗала> шаги, HashSet<string> метки, string пол)
    {
        _шаги = шаги.ToList();
        _метки = метки;
        _пол = пол;
        Пропустить();
    }

    /// <summary>Шаг сейчас — слова уже в роде героя; null — ход кончился.</summary>
    public ШагЗала? шаг => _i >= _шаги.Count ? null
        : _шаги[_i] with { текст = Зал.По_роду(_шаги[_i].текст, _пол) };

    /// <summary>Что можно сказать на шаге «выбор».</summary>
    public IReadOnlyList<string> сказать
        => _i >= _шаги.Count ? Array.Empty<string>() : _шаги[_i].выбор.Select(о => Зал.По_роду(о.сказать, _пол)).ToList();

    private bool Есть(ШагЗала ш)
        => ш.если is not { } е || (е.StartsWith('!') ? !_метки.Contains(е[1..]) : _метки.Contains(е));

    private void Пропустить()
    {
        while (_i < _шаги.Count && !Есть(_шаги[_i]))
            _i++;
    }

    /// <summary>Шаг сделан.</summary>
    public void Дальше()
    {
        if (_i >= _шаги.Count)
            return;
        _i++;
        Пропустить();
    }

    /// <summary>Герой выбрал, что сказать.</summary>
    public void Выбрать(int номер)
    {
        if (_i >= _шаги.Count || _шаги[_i].вид != ВидШагаЗала.ВЫБОР)
            return;
        var ответ = _шаги[_i].выбор[Math.Clamp(номер, 0, _шаги[_i].выбор.Count - 1)].ответ;
        _шаги.InsertRange(_i + 1, ответ);
        Дальше();
    }

    /// <summary>Игрок сделал то, чего ждали? Не ждали — ничего.</summary>
    public bool Случилось(string что)
    {
        if (шаг is not { вид: ВидШагаЗала.ЖДАТЬ } ш || ш.текст != что)
            return false;
        Дальше();
        return true;
    }
}
