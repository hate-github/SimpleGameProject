// Самоделки и рецепт (24.12.2026, план вылазок, 3.7; автор: «простое герой
// придумывает сам, если прокачан ум; рецепт — это сложное»).
//
// Простое открывает Смекалка: обмотки на ноги (тише на лестнице, снашиваются),
// банки на леске у порога (вора спугнут, а вернулся — видно, что входили),
// белая накидка (хуже видно из окон), волокуша (унести много разом — но за ней
// след, он виден и ночью, и утром, а по ступеням она гремит). Там же — снять
// замок с чужой открытой двери и врезать в свою (`Замок.Сменить`).
// Отмычка (25.12, пересмотр мини-игр, 6.6) — ещё и со знанием «механик»,
// тем же, что у ловушки. Она вещь, а не запись: лежит в снаряжении,
// отняли — делай новую.
//
// Рецепт сам не придумается: нужна книга — она в городе, место от зерна, —
// особая деталь оттуда же, материалы и инструмент, и шаги на разные дни.
// Испортил — часть материала пропала, шаг заново. Что по нему сделано,
// с жизнью кончается; сам рецепт — знание (`Округа.знания`), но в новой жизни
// его можно и забыть: бросок от зерна, рецепта и номера жизни, шанс — по
// Смекалке (`Рецепты.Забыть`). Где лежала книга, помнит карта города.
//
// Только у героя: живёт в округе (`Округа.самоделки`), дом без игрока о них
// не знает; действий в справочник не добавляет. Часы тратит зовущий.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Дом.Ядро;

/// <summary>Что можно придумать самому: с какой Смекалки, чего стоит, что даёт;
/// `знать` — знание (`Округа.знания`), без которого и умный не додумается.</summary>
public sealed record Самоделка(string id, string имя, int смекалка, double материалов, double часов, string зачем, string? знать = null);

/// <summary>Шаг рецепта: что делают, сколько стоит, чем играют (ключ сценки) и чем делают
/// (null — инструментом рецепта).</summary>
public sealed record ШагРецепта(string имя, double материалов, double часов, string сценка, string? инструмент = null);

/// <summary>Рецепт: вещь, которая выйдет; книга и деталь — имя и в чём их ищут; инструмент; шаги.</summary>
public sealed record РецептВещи(string id, string имя, string вещь, string книга, IReadOnlyList<string> книга_в,
                            string деталь, IReadOnlyList<string> деталь_в, string инструмент, IReadOnlyList<ШагРецепта> шаги);

/// <summary>Данные (`data/рецепты.json`).</summary>
public sealed class ДанныеСамоделок
{
    public const string ОБМОТКИ = "обмотки", БАНКИ = "банки", НАКИДКА = "накидка", ВОЛОКУША = "волокуша", ЗАМОК = "замок", ОТМЫЧКА = "отмычка";
    public static readonly IReadOnlyList<string> ВСЕ = new[] { ОБМОТКИ, БАНКИ, НАКИДКА, ОТМЫЧКА, ВОЛОКУША, ЗАМОК };

    public required IReadOnlyDictionary<string, Самоделка> самоделки { get; init; }
    public required IReadOnlyDictionary<string, РецептВещи> рецепты { get; init; }
    /// <summary>Инструменты, что лежат в городе, — и в каких вещах их искать, по порядку.</summary>
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> находки { get; init; }
    /// <summary>С каким шансом находка в городе вообще есть; не сказано — есть всегда.</summary>
    public required IReadOnlyDictionary<string, double> редкость { get; init; }
    /// <summary>Шанс забыть рецепт с новой жизнью — по уровню Смекалки, от нуля до пяти.</summary>
    public required IReadOnlyList<double> забыть { get; init; }
    /// <summary>На сколько возвращений хватает обмоток.</summary>
    public required int обмоток_хватает { get; init; }
    /// <summary>Во сколько раз хуже видно в накидке.</summary>
    public required double накидка_видно { get; init; }
    /// <summary>Сколько ещё влезет, если тащить волокушу.</summary>
    public required double волокуша_мест { get; init; }
    /// <summary>Во сколько раз заметнее гружёная волокуша — и насколько её след виден без света.</summary>
    public required double волокуша_видно { get; init; }
    public required double волокуша_след { get; init; }
    /// <summary>Хуже этого качества — шаг рецепта испорчен; какая доля материалов пропала.</summary>
    public required double испорчено { get; init; }
    public required double пропало { get; init; }

    public static ДанныеСамоделок? Прочитать(string каталог)
    {
        string файл = Path.Combine(каталог, "рецепты.json");
        if (!File.Exists(файл))
            return null;
        using var док = JsonDocument.Parse(File.ReadAllText(файл));
        return Разобрать(док.RootElement);
    }

    public static ДанныеСамоделок Разобрать(JsonElement к)
    {
        static string С(JsonElement е, string поле) => е.GetProperty(поле).GetString()!;
        static double Ч(JsonElement е, string поле) => е.GetProperty(поле).GetDouble();
        static IReadOnlyList<string> Список(JsonElement е, string поле) => е.GetProperty(поле).EnumerateArray().Select(x => x.GetString()!).ToList();
        var числа = к.GetProperty("числа");
        var д = new ДанныеСамоделок
        {
            самоделки = к.GetProperty("самоделки").EnumerateObject().ToDictionary(п => п.Name, п => new Самоделка(
                п.Name, С(п.Value, "имя"), п.Value.GetProperty("смекалка").GetInt32(), Ч(п.Value, "материалов"), Ч(п.Value, "часов"), С(п.Value, "зачем"),
                п.Value.TryGetProperty("знать", out var знать) ? знать.GetString() : null)),
            рецепты = к.GetProperty("рецепты").EnumerateObject().ToDictionary(п => п.Name, п => new РецептВещи(
                п.Name, С(п.Value, "имя"), С(п.Value, "вещь"), С(п.Value, "книга"), Список(п.Value, "книга_в"),
                С(п.Value, "деталь"), Список(п.Value, "деталь_в"), С(п.Value, "инструмент"),
                п.Value.GetProperty("шаги").EnumerateArray().Select(ш => new ШагРецепта(С(ш, "имя"), Ч(ш, "материалов"), Ч(ш, "часов"), С(ш, "сценка"),
                    ш.TryGetProperty("инструмент", out var чем) ? чем.GetString() : null)).ToList())),
            находки = к.GetProperty("находки").EnumerateObject().ToDictionary(п => п.Name, п => Список(к.GetProperty("находки"), п.Name)),
            редкость = к.GetProperty("редкость").EnumerateObject().ToDictionary(п => п.Name, п => п.Value.GetDouble()),
            забыть = к.GetProperty("забыть").EnumerateArray().Select(x => x.GetDouble()).ToList(),
            обмоток_хватает = числа.GetProperty("обмоток_хватает").GetInt32(),
            накидка_видно = Ч(числа, "накидка_видно"), волокуша_мест = Ч(числа, "волокуша_мест"),
            волокуша_видно = Ч(числа, "волокуша_видно"), волокуша_след = Ч(числа, "волокуша_след"),
            испорчено = Ч(числа, "испорчено"), пропало = Ч(числа, "пропало"),
        };
        if (!д.самоделки.Keys.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(ВСЕ.OrderBy(x => x, StringComparer.Ordinal)))
            throw new InvalidDataException("рецепты.json: самоделок должно быть ровно столько, сколько знает код: " + string.Join(", ", ВСЕ));
        if (д.самоделки.Values.Any(с => с.смекалка is < 1 or > 5 || с.материалов < 0 || с.часов <= 0))
            throw new InvalidDataException("рецепты.json: у самоделки Смекалка от 1 до 5, материалы не меньше нуля, часы больше нуля");
        if (д.забыть.Count != 6 || д.забыть.Any(x => x is < 0 or > 1) || д.забыть.Zip(д.забыть.Skip(1)).Any(п => п.Second > п.First) || д.забыть[5] != 0)
            throw new InvalidDataException("рецепты.json: «забыть» — шесть шансов по Смекалке от 0 до 5, не растут, последний — ноль");
        if (д.рецепты.Values.Any(р => р.шаги.Count is < 2 or > 3 || р.шаги.Any(ш => ш.материалов <= 0 || ш.часов <= 0)
                                      || р.книга_в.Count == 0 || р.деталь_в.Count == 0 || р.книга == р.деталь))
            throw new InvalidDataException("рецепты.json: у рецепта два-три шага с материалами и часами, книга и деталь — разные и лежат в вещах города");
        if (д.находки.Values.Any(в => в.Count == 0))
            throw new InvalidDataException("рецепты.json: у находки не сказано, в чём её искать");
        if (д.редкость.Any(п => !д.находки.ContainsKey(п.Key) || п.Value is <= 0 or > 1))
            throw new InvalidDataException("рецепты.json: «редкость» — шанс от 0 до 1 у того, что названо в находках");
        if (д.обмоток_хватает < 1 || д.накидка_видно is <= 0 or >= 1 || д.волокуша_мест <= 0 || д.волокуша_видно < 1
            || д.волокуша_след is < 0 or > 1 || д.испорчено is <= 0 or >= 1 || д.пропало is <= 0 or > 1)
            throw new InvalidDataException("рецепты.json: «числа» вне границ");
        return д;
    }
}

/// <summary>Что вышло из шага рецепта.</summary>
public enum ИсходШага { СДЕЛАН, ИСПОРЧЕН, ГОТОВО }

public sealed class Самоделки
{
    public ДанныеСамоделок данные { get; }
    private readonly long _зерно;
    private readonly HashSet<string> _сделаны = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _сняты = new(StringComparer.Ordinal);      // замки чужих дверей — по ключу квартиры
    private readonly SortedSet<string> _взято = new(StringComparer.Ordinal);      // книги и детали, что герой уже нашёл
    private readonly SortedDictionary<string, (int шагов, int день)> _рецепты = new(StringComparer.Ordinal);
    private int _обмоток;                                                          // на сколько возвращений ещё хватит
    private readonly object _замок = new();
    private bool _сбиты;                                                           // банки сбили — и герой этого ещё не видел
    private bool _спугнули;                                                        // …и он был дома

    private readonly Func<string, bool> _знает;

    /// <param name="знает">Есть ли у героя такое знание (`Округа.Знает`).</param>
    public Самоделки(ДанныеСамоделок данные, long зерно, Func<string, bool>? знает = null)
    {
        this.данные = данные;
        _зерно = зерно;
        _знает = знает ?? (_ => false);
    }

    /// <summary>Приставка знания «этот рецепт герой читал».</summary>
    public const string ЗНАНИЕ = "рецепт:";

    // ------------------------------------------------------------ простое

    /// <summary>Додумался ли — по Смекалке, а где надо, и по знанию; нет — и речи о ней нет.</summary>
    public bool Додумался(NPC я, string id)
        => данные.самоделки[id] is var с && Уровень(я) >= с.смекалка && (с.знать is not string что || _знает(что));

    private static int Уровень(NPC я) => я.умения?.наследие.Уровень(Навык.СМЕКАЛКА) ?? 0;

    /// <summary>Есть ли она и в деле ли: обмотки не сношены, банки натянуты.</summary>
    public bool Есть(string id) => id switch
    {
        ДанныеСамоделок.ОБМОТКИ => _обмоток > 0,
        ДанныеСамоделок.ЗАМОК => замков > 0,
        _ => _сделаны.Contains(id),
    };

    /// <summary>То же для вещи, что лежит в снаряжении: отмычку могли и отнять.</summary>
    public bool Есть(NPC я, string id) => id == ДанныеСамоделок.ОТМЫЧКА ? При_нём(я, id) : Есть(id);

    public int обмоток => _обмоток;

    /// <summary>Снятых и ещё не врезанных замков.</summary>
    public int замков { get; private set; }

    /// <summary>Тащит ли герой волокушу с собой: решает он сам, дома.</summary>
    public bool волокуша_с_собой { get; private set; }

    /// <summary>Почему не сделать — или null. Не додумался — тоже причина, но экран о ней молчит.</summary>
    public string? Нельзя(NPC я, string id)
    {
        var с = данные.самоделки[id];
        if (id == ДанныеСамоделок.ЗАМОК)
            return "замок снимают с двери, а не мастерят";
        if (!Додумался(я, id))
            return "не додуматься";
        if (Есть(я, id) && !(id == ДанныеСамоделок.ОБМОТКИ && _обмоток < данные.обмоток_хватает))
            return "уже есть";
        if (id == ДанныеСамоделок.ОТМЫЧКА && я.снаряжение is null)
            return "положить некуда";
        return Не_хватает(я, с.материалов, с.часов);
    }

    private static string? Не_хватает(NPC я, double материалов, double часов)
    {
        double есть = я.stock.Взять("материалы", 0.0);
        if (есть < материалов - 1e-9)
            return $"нужно материалов {Текст.G(материалов)}, есть {Текст.G(Текст.Округлить(есть, 1))}";
        return я.time_left < часов - 1e-9 ? $"до ночи не успеть: нужно {Текст.G(часов)} ч" : null;
    }

    private static void Потратить(NPC я, double материалов)
        => я.stock["материалы"] = Math.Max(0.0, я.stock.Взять("материалы", 0.0) - материалов);

    public bool Сделать(House h, NPC я, string id)
    {
        if (Нельзя(я, id) is not null)
            return false;
        Потратить(я, данные.самоделки[id].материалов);
        if (id == ДанныеСамоделок.ОБМОТКИ)
            _обмоток = данные.обмоток_хватает;
        else if (id == ДанныеСамоделок.ОТМЫЧКА)
            я.снаряжение!.Подобрать(id);
        else
            _сделаны.Add(id);
        h.bump("самоделок");
        return true;
    }

    /// <summary>Взять волокушу с собой или оставить дома. Гружёную не оставить: столько в руки не влезет.</summary>
    public string? Волокуша(NPC я, bool с_собой, РучкиПетли ручки)
    {
        if (!Есть(ДанныеСамоделок.ВОЛОКУША) || я.ноша is not { } ноша)
            return "волокуши нет";
        if (!с_собой && !ноша.пусто)
            return "на волокуше ещё лежит";
        волокуша_с_собой = с_собой;
        ноша.прибавка = с_собой ? данные.волокуша_мест : 0.0;
        return null;
    }

    // ------------------------------------------------------------ что они дают

    /// <summary>Насколько громко герой с ношей поднимается: обмотки глушат шаг,
    /// волокуша стучит по ступеням. Обмотки от этого снашиваются.</summary>
    public int Шум(int тара)
    {
        int шум = тара + (волокуша_с_собой ? 1 : 0) - (_обмоток > 0 ? 1 : 0);
        _обмоток = Math.Max(0, _обмоток - 1);
        return Math.Max(0, шум);
    }

    /// <summary>Во сколько раз заметнее из окон: накидка прячет, гружёная волокуша — наоборот.</summary>
    public double Видно(NPC я)
        => (_сделаны.Contains(ДанныеСамоделок.НАКИДКА) ? данные.накидка_видно : 1.0) * (Тащит(я) ? данные.волокуша_видно : 1.0);

    /// <summary>След волокуши темнота не прячет: сколько видно, даже когда темно.</summary>
    public double След(NPC я) => Тащит(я) ? данные.волокуша_след : 0.0;

    private bool Тащит(NPC я) => волокуша_с_собой && я.ноша is { пусто: false };

    /// <summary>
    /// К герою вошли без спроса — банки у порога гремят. Дома герой — вор
    /// шарахнулся и ушёл (true); нет — вошёл, но вернувшийся увидит, что леска
    /// сбита. Натягивать заново. Зовётся ядром, `rng` не трогает.
    /// </summary>
    public bool Звякнули(House h, NPC кто, NPC хозяин, string герой)
    {
        if (!_сделаны.Contains(ДанныеСамоделок.БАНКИ) || хозяин.id != герой || кто.id == герой)
            return false;
        bool дома = !хозяин.нет_в_доме() && !хозяин.away;
        _сделаны.Remove(ДанныеСамоделок.БАНКИ);
        lock (_замок)
            (_сбиты, _спугнули) = (true, дома);
        h.bump("банки_звякнули");
        return дома;
    }

    /// <summary>Что с банками, чего герой ещё не знает: null — ничего, true — спугнули при нём, false — без него. По разу.</summary>
    public bool? Новое()
    {
        lock (_замок)
        {
            bool? что = _сбиты ? _спугнули : null;
            _сбиты = false;
            return что;
        }
    }

    // ------------------------------------------------------------ чужой замок

    /// <summary>Почему не снять замок с чужой двери — или null. Дверь открыта, замок цел,
    /// ещё не снят, и есть чем: любым инструментом, кроме отмычки.</summary>
    public string? Нельзя_снять(NPC я, Город г, string квартал, int дом, int номер)
    {
        string ключ = Город.Ключ(квартал, дом, номер);
        if (!Додумался(я, ДанныеСамоделок.ЗАМОК))
            return "не додуматься";
        if (!г.Открыта(квартал, дом, номер))
            return "дверь закрыта";
        if (г.Сломана(квартал, дом, номер) || г.Отжали(квартал, дом, номер))
            return "замок сорван";
        if (_сняты.Contains(ключ))
            return "замка уже нет";
        return ЧЕМ_СНИМАЮТ.Any(и => я.снаряжение?.Есть(и) == true) ? null : "нечем: нужен молоток или монтировка";
    }

    public static readonly IReadOnlyList<string> ЧЕМ_СНИМАЮТ = new[] { "молоток", "монтировка", "топор" };

    public bool Снять(NPC я, Город г, string квартал, int дом, int номер)
    {
        if (Нельзя_снять(я, г, квартал, дом, номер) is not null)
            return false;
        _сняты.Add(Город.Ключ(квартал, дом, номер));
        замков++;
        return true;
    }

    /// <summary>Врезали снятый замок в свою дверь — его больше нет.</summary>
    internal bool Врезать()
    {
        if (замков == 0)
            return false;
        замков--;
        return true;
    }

    // ------------------------------------------------------------ рецепт

    /// <summary>Где в городе лежит книга или деталь рецепта: ключ вещи — от зерна,
    /// одно на все жизни. Только там, куда войти может каждый: в незапертых квартирах;
    /// книга и деталь — в разных, если их хоть две.</summary>
    public static (string книга, string деталь)? Где(ДанныеГорода д, РецептВещи р, long зерно)
    {
        return Место(д, зерно, "рецепт_книга", р.id, р.книга_в, null) is { } книга
               && Место(д, зерно, "рецепт_деталь", р.id, р.деталь_в, книга.кв) is { } деталь
            ? (книга.ключ, деталь.ключ) : null;
    }

    /// <summary>Вещь в незапертых квартирах города — броском от зерна; <paramref name="кроме"/> —
    /// в какой квартире не надо, если есть другие.</summary>
    private static (string кв, string ключ)? Место(ДанныеГорода д, long зерно, string бросок, string id, IReadOnlyList<string> в_чём, string? кроме)
    {
        var есть = new List<(string кв, string ключ)>();
        foreach (string квартал in д.кварталы.Keys.OrderBy(x => x, StringComparer.Ordinal))
            foreach (var дом in Город.Построить(д, квартал, зерно))
                foreach (var кв in дом.квартиры.Where(кв => кв.дверь == ДверьГорода.ОТКРЫТА))
                    foreach (var комната in д.планировки[кв.план].комнаты)
                        foreach (string вещь in д.обстановка[комната.вид].Where(в_чём.Contains))
                            есть.Add((Город.Ключ(квартал, дом.номер, кв.номер), Город.Ключ(квартал, дом.номер, кв.номер, комната.id, вещь)));
        var не_там = есть.Where(м => м.кв != кроме).ToList();
        var где = не_там.Count > 0 ? не_там : есть;
        return где.Count == 0 ? null : где[(int)(Округа.Бросок(зерно, бросок, id, 0) * где.Count)];
    }

    /// <summary>Где в городе лежит инструмент (`рецепты.json`, «находки») — ключ вещи: первая
    /// из названных, какая в незапертых квартирах вообще есть. От зерна, одно на все жизни.</summary>
    public static string? Где(ДанныеГорода д, string инструмент, IReadOnlyList<string> в_чём, long зерно)
        => в_чём.Select(вещь => Место(д, зерно, "инструмент", инструмент, new[] { вещь }, null)?.ключ).FirstOrDefault(к => к is not null);

    /// <summary>Дрель и сварочный аппарат лежат в чужих домах не в каждой игре: бросок от зерна.</summary>
    public static bool Есть_в_городе(ДанныеСамоделок д, string инструмент, long зерно)
        => !д.редкость.TryGetValue(инструмент, out double шанс) || Округа.Бросок(зерно, "редкость", инструмент, 0) < шанс;

    private readonly Dictionary<string, string?> _где_инструмент = new(StringComparer.Ordinal);

    /// <summary>Какие инструменты лежат в этой вещи. Есть свой — второй ни к чему.</summary>
    public IReadOnlyList<string> Лежит_инструмент(NPC я, Город г, string ключ)
    {
        string? Тут(string id) => _где_инструмент.TryGetValue(id, out string? к) ? к
            : _где_инструмент[id] = Есть_в_городе(данные, id, _зерно) ? Где(г.данные, id, данные.находки[id], _зерно) : null;
        return данные.находки.Keys.OrderBy(x => x, StringComparer.Ordinal)
            .Where(id => Тут(id) == ключ && !_взято.Contains("инструмент:" + id) && !При_нём(я, id)).ToList();
    }

    /// <summary>Нашёл инструмент — взял с собой.</summary>
    public IReadOnlyList<string> Взять_инструмент(NPC я, Город г, string ключ)
    {
        var что = Лежит_инструмент(я, г, ключ);
        foreach (string id in что)
            if (я.снаряжение?.Подобрать(id) == true)
                _взято.Add("инструмент:" + id);
        return что;
    }

    private (string книга, string деталь)? Где(Город г, РецептВещи р) => Где(г.данные, р, _зерно);

    /// <summary>Что из рецептов лежит в этой вещи и ещё не взято: чужие, обчистив квартиру,
    /// книг и ремней не берут.</summary>
    public IReadOnlyList<(РецептВещи рецепт, bool книга)> Лежит(Город г, string ключ)
        => данные.рецепты.Values.OrderBy(р => р.id, StringComparer.Ordinal)
            .SelectMany(р => Где(г, р) is not { } где ? Enumerable.Empty<(РецептВещи, bool)>()
                : new[] { (р, где.книга == ключ, true), (р, где.деталь == ключ, false) }
                    .Where(x => x.Item2 && !_взято.Contains((x.Item3 ? "книга:" : "деталь:") + р.id)).Select(x => (x.р, x.Item3)))
            .ToList();

    /// <summary>Нашёл: книгу прочёл — рецепт знает, деталь взял с собой.</summary>
    public IReadOnlyList<(РецептВещи рецепт, bool книга)> Взять(Округа о, NPC я, Город г, string ключ)
    {
        var что = Лежит(г, ключ);
        foreach (var (р, книга) in что)
        {
            _взято.Add((книга ? "книга:" : "деталь:") + р.id);
            if (книга)
                о.Узнал(ЗНАНИЕ + р.id);
            else
                я.снаряжение?.Подобрать(р.деталь);
        }
        return что;
    }

    public static bool Знает(Округа о, РецептВещи р) => о.Знает(ЗНАНИЕ + р.id);

    /// <summary>Сколько шагов рецепта сделано.</summary>
    public int Шагов(РецептВещи р) => _рецепты.GetValueOrDefault(р.id).шагов;

    private static bool При_нём(NPC я, string id) => я.снаряжение?.Под_рукой(id) == true;

    /// <summary>Почему не взяться за следующий шаг — или null.</summary>
    public string? Нельзя(House h, NPC я, РецептВещи р)
    {
        if (Округа.У(h) is not { } о || !Знает(о, р))
            return "не знаешь как";
        if (При_нём(я, р.вещь))
            return "уже есть";
        if (!При_нём(я, р.деталь))
            return $"нужны {р.деталь}";
        if (_рецепты.TryGetValue(р.id, out var было) && было.шагов > 0 && было.день >= h.day)
            return "пусть высохнет — дальше завтра";
        var шаг = р.шаги[Шагов(р)];
        string чем = шаг.инструмент ?? р.инструмент;
        if (!При_нём(я, чем))
            return Инструменты.Нужен(чем);
        return Не_хватает(я, шаг.материалов, шаг.часов);
    }

    /// <summary>Шаг рецепта: качество — как сыграно. Испортил — часть материала пропала,
    /// шаг заново. Последний — вещь готова, деталь ушла в неё. null — нельзя.</summary>
    public ИсходШага? Шаг(House h, NPC я, РецептВещи р, double качество)
    {
        if (Нельзя(h, я, р) is not null)
            return null;
        int н = Шагов(р);
        var шаг = р.шаги[н];
        if (качество < данные.испорчено)
        {
            Потратить(я, шаг.материалов * данные.пропало);
            return ИсходШага.ИСПОРЧЕН;
        }
        Потратить(я, шаг.материалов);
        if (н + 1 < р.шаги.Count)
        {
            _рецепты[р.id] = (н + 1, h.day);
            return ИсходШага.СДЕЛАН;
        }
        _рецепты.Remove(р.id);
        я.снаряжение!.Израсходовать(р.деталь);
        я.снаряжение.Подобрать(р.вещь);
        h.bump("рецептов");
        return ИсходШага.ГОТОВО;
    }

    /// <summary>
    /// Новая жизнь: какие рецепты забылись. Бросок — от зерна, рецепта и номера жизни:
    /// сколько ни загружай, выйдет то же. Прочее знание не забывается никогда.
    /// </summary>
    public static IReadOnlyList<string> Забыть(ISet<string> знания, ДанныеСамоделок д, int смекалка, long зерно, int жизнь)
    {
        double шанс = д.забыть[Math.Clamp(смекалка, 0, д.забыть.Count - 1)];
        var забыл = знания.Where(з => з.StartsWith(ЗНАНИЕ, StringComparison.Ordinal)
                                      && Округа.Бросок(зерно, "рецепт_забыл", з, жизнь) < шанс)
                          .OrderBy(з => з, StringComparer.Ordinal).ToList();
        foreach (string з in забыл)
            знания.Remove(з);
        return забыл;
    }

    // ------------------------------------------------------------ сохранение игры

    private static JsonArray Строки(IEnumerable<string> что) => new(что.OrderBy(x => x, StringComparer.Ordinal).Select(x => (JsonNode?)x).ToArray());

    public JsonObject Сложить() => new()
    {
        ["сделаны"] = Строки(_сделаны), ["сняты"] = Строки(_сняты), ["взято"] = Строки(_взято),
        ["рецепты"] = new JsonObject(_рецепты.Select(п => KeyValuePair.Create(п.Key, (JsonNode?)new JsonArray(п.Value.шагов, п.Value.день)))),
        ["обмоток"] = _обмоток, ["замков"] = замков, ["волокуша"] = волокуша_с_собой, ["сбиты"] = _сбиты, ["спугнули"] = _спугнули,
    };

    /// <summary>Поднять; в старом сейве их нет — ничего не сделано.</summary>
    public void Разложить(JsonObject? о)
    {
        void В(ISet<string> куда, string поле)
        {
            куда.Clear();
            foreach (var x in о?[поле] as JsonArray ?? new JsonArray())
                куда.Add(x!.GetValue<string>());
        }
        В(_сделаны, "сделаны");
        В(_сняты, "сняты");
        В(_взято, "взято");
        _рецепты.Clear();
        foreach (var (к, v) in о?["рецепты"] as JsonObject ?? new JsonObject())
            _рецепты[к] = (v![0]!.GetValue<int>(), v[1]!.GetValue<int>());
        _обмоток = о?["обмоток"]?.GetValue<int>() ?? 0;
        замков = о?["замков"]?.GetValue<int>() ?? 0;
        волокуша_с_собой = о?["волокуша"]?.GetValue<bool>() ?? false;
        lock (_замок)
            (_сбиты, _спугнули) = (о?["сбиты"]?.GetValue<bool>() ?? false, о?["спугнули"]?.GetValue<bool>() ?? false);
    }
}
