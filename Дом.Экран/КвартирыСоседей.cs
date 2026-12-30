// Квартиры соседей внутри (28.12.2026; автор: «начинай с Зоиной… после Зоиной
// нужно задать все остальные квартиры в подъезде по образцу»). До этого дня за
// чужой дверью была прихожая, а дальше — ничего. Теперь сосед, которому герой
// свой, в метель зовёт зайти: герой входит, садится, пьёт чай и говорит за столом.
//
// Что где стоит — **данные**, `data/квартиры_соседей.json`: их правит автор.
// Оси — заготовок (какая у квартиры — `ПланДома.Заготовка`): lx вглубь от лестницы, z вдоль дома, y от пола; рыск — градусы,
// 0 — лицом к +z, 90 — вглубь. Стены, кухня и санузел — у всех заготовки, а своё —
// мебель, обои, вещи. Обои и пол, если не названы, — те же, что в прихожей за
// дверью (`Прихожие.Какая`): дверь открыл — и вошёл в ту же квартиру.
//
// Что видно — то, что в комнате стоит. Припасы хозяина не показываются ни числом,
// ни банками: правило чужой комнаты действует и для гостя.
//
// Зовёт только в метель и не чаще раза в день: чай — это его вода и его тепло.
// Всё здесь — слой игры: дом (ядро) о гостях не знает.

using System.Text.Json;
using Дом.Ядро;

namespace Дом.Экран;

/// <summary>Вещь в чужой квартире. <c>что</c> — «папка/модель» или «папка/модель:часть»
/// из `Дом.Годот/модели`, либо «соседи/имя» — часть `вещи_соседей.glb`
/// (`конвейер/квартиры_вещи_кодом.py`). <c>когда</c> — при чём её видно
/// (`КвартирыСоседей.КОГДА`); пусто — всегда. <c>твёрдо</c> — null: по росту.</summary>
public sealed record ВещьСоседа(string что, float lx, float y, float z, float рыск, string когда, bool? твёрдо,
                                float масштаб = 1f, bool лежит = false)      // лежит — опрокинута на спину
{
    public bool Набор => что.StartsWith("соседи/", StringComparison.Ordinal);
    public string Часть => Набор ? что["соседи/".Length..] : что.Contains(':') ? что[(что.IndexOf(':') + 1)..] : "";
    public string Файл => что.Contains(':') ? что[..что.IndexOf(':')] : что;

    /// <summary>Держит ли тело героя: стоит на полу и не ниже порога — или так сказано в данных.</summary>
    public bool Держит(float высота) => твёрдо ?? (y < 0.05f && высота >= КвартирыСоседей.ТВЁРДОЕ_С);
}

/// <summary>Свет в квартире: «лампа» — при токе, «свеча» — без него, «печь» — пока топится.</summary>
public sealed record СветСоседа(string что, float lx, float y, float z);

/// <summary>Точка в осях заготовки.</summary>
public readonly record struct ТочкаСоседа(float lx, float z);

public sealed record КвартираСоседа(
    int кв,
    string хозяин,                                    // чья: `id` жильца
    string зовёт,                                     // «сам», «позже», «беседа», «уговор», «нет»
    int фраза,                                        // которой из общих фраз приглашает к столу (`беседа/чай/хозяин`)
    IReadOnlyDictionary<string, string> обои,         // комната → обои; нет — как в прихожей
    ТочкаСоседа вход, ТочкаСоседа вход_лицом,         // где герой, войдя, и куда смотрит
    ТочкаСоседа сел, ТочкаСоседа сел_лицом,           // стул героя и куда лицом
    ТочкаСоседа встречает,                            // где хозяин, когда герой вошёл
    ТочкаСоседа хозяин_сел, ТочкаСоседа хозяин_лицом, // стул хозяина
    ТочкаСоседа убит, float убит_рыск,                // где лежит, если убили дома: свободный пол
    IReadOnlyList<ТочкаСоседа> путь,                  // как хозяин идёт к стулу (без концов)
    IReadOnlyList<СветСоседа> свет,
    IReadOnlyList<string> закрыты,                    // какие двери прикрыты: имя створки заготовки
    IReadOnlyList<string> в_холод,                    // и какие ещё — когда в квартире холодно
    bool заклеены,                                    // окна заклеены полосами бумаги
    IReadOnlyList<ВещьСоседа> вещи,
    bool дорожка,                                     // лежит ли в прихожей ковровая дорожка
    IReadOnlyDictionary<string, ТочкаСоседа> створки) // куда распахнуты двери комнат, если не как в заготовке
{
    /// <summary>Двушка (чётные) или однушка — то же правило, что у мира.</summary>
    public bool дальняя => (кв - 1) % 4 % 2 == 1;
}

/// <summary>При чём показывать вещи: ток в квартире, есть ли у хозяина печь, топится ли она —
/// и что с квартирой стало (`КвартирыСоседей.Состояния.cs`).</summary>
public readonly record struct ВидКвартиры(bool ток, bool печь, bool топится)
{
    public bool холодно { get; init; }
    public bool ограблена { get; init; }
    public bool пусто { get; init; }                  // никто не живёт
    public int разобрана { get; init; }               // сколько раз приходили за досками
    public bool унесли { get; init; }                 // грабили когда-нибудь: прибрано, а ценного нет
    public int день { get; init; }                    // день метели; где не живут — день, когда не стало хозяина
    public bool власть { get; init; }                 // Толик уже обходил дом «за порядок»
    public bool болезнь { get; init; }                // в доме болеют
    public bool разбирали { get; init; }              // чью-то квартиру уже разобрали на доски
    private readonly IReadOnlyCollection<int>? _обобраны;
    public IReadOnlyCollection<int> обобраны { get => _обобраны ?? Array.Empty<int>(); init => _обобраны = value; }   // кого обнесла банда
    private readonly string? _тело;
    public string тело { get => _тело ?? ""; init => _тело = value; }     // «кровать», «пол» или пусто
}

public sealed partial class КвартирыСоседей
{
    public const string ФАЙЛ = "квартиры_соседей.json";

    /// <summary>Ниже — вещь на полу не держит: коврик, мяч, тапки.</summary>
    public const float ТВЁРДОЕ_С = 0.24f;

    /// <summary>Закрытые списки данных.</summary>
    public static readonly string[] ЗОВУТ = { "сам", "позже", "беседа", "уговор", "нет" };
    public static readonly string[] КОГДА =
        { "печь", "без_печи", "топится", "ток", "без_тока", "власть", "без_власти", "болезнь", "разбирали", "с_дня_N", "до_дня_N", "обобрали_N" };
    public static readonly string[] СВЕТ = { "лампа", "свеча", "печь" };
    public static readonly string[] КОМНАТЫ = { "зал", "спальня", "прихожая", "кухня", "кладовка" };

    /// <summary>Обои → картинка в `Дом.Годот/модели` и сколько метров в её стороне:
    /// у прихожих рисунок мельче, чем у своей квартиры.</summary>
    public static readonly IReadOnlyDictionary<string, (string файл, float метров)> ОБОИ =
        new Dictionary<string, (string, float)>(StringComparer.Ordinal)
        {
            ["цветы"] = ("квартиры/прихожая_hall_wallpaper_flowers", 0.5f),
            ["ромб"] = ("квартиры/прихожая_hall_wallpaper_lattice", 0.5f),
            ["полоса"] = ("квартиры/прихожая_hall_wallpaper_stripes", 0.6f),
            ["беж"] = ("квартиры/прихожая_hall_wallpaper_beige", 0.4f),
            ["ободраны"] = ("квартиры/прихожая_hall_wallpaper_torn", 1f),
            ["штукатурка"] = ("квартиры/прихожая_hall_plaster", 1.2f),
            ["олива"] = ("дом/отделка/room_hall", 1f),
            ["голубые"] = ("дом/отделка/room_bedroom", 1f),
            ["кирпич"] = ("дом/отделка/room_corridor", 1f),
            ["старые"] = ("дом/отделка/oboi", 1f),
            ["газеты"] = ("дом/отделка/room_storage", 1f),
            ["краска_зелёная"] = ("дом/отделка/oil_teal", 1f),
            ["краска_синяя"] = ("дом/отделка/oil_blue", 1f),
            ["краска_охра"] = ("дом/отделка/oil_ochre", 1f),
            ["краска_кухни"] = ("дом/отделка/room_kitchen", 1f),
        };

    /// <summary>Полы — те же, что у прихожих.</summary>
    public static readonly IReadOnlyDictionary<string, (string файл, float метров)> ПОЛЫ =
        new Dictionary<string, (string, float)>(StringComparer.Ordinal)
        {
            ["линолеум"] = ("квартиры/прихожая_hall_linoleum", 0.8f),
            ["паркет"] = ("квартиры/прихожая_hall_parquet", 0.6f),
            ["доски"] = ("квартиры/прихожая_hall_floorboards", 0.8f),
            ["бетон"] = ("квартиры/прихожая_hall_concrete", 1.0f),
        };

    private readonly Dictionary<int, КвартираСоседа> _квартиры = new();

    /// <summary>С какого доверия зовёт тот, кто зовёт «позже».</summary>
    public double Позже { get; private set; } = 6.0;

    public IEnumerable<КвартираСоседа> Все => _квартиры.Values.OrderBy(к => к.кв);
    public КвартираСоседа? У(int кв) => _квартиры.GetValueOrDefault(кв);

    /// <summary>Чья это квартира по данным; null — такой квартиры ещё нет.</summary>
    public КвартираСоседа? Чья(string id) => _квартиры.Values.FirstOrDefault(к => к.хозяин == id);

    /// <summary>Модель дверцами на +x, а не на +z: левая сторона дома — зеркало правой, и такую
    /// там надо развернуть, иначе она встанет лицом к стене.</summary>
    public static readonly string[] ЛИЦОМ_ПО_X = { "мебель/closet" };

    /// <summary>Поворот вещи в мире: <paramref name="с"/> — сторона дома, 1 или −1.</summary>
    public static float Рыск_в_мире(ВещьСоседа в, float с)
        => с * в.рыск + (с < 0 && ЛИЦОМ_ПО_X.Contains(в.что) ? 180f : 0f);

    public static bool Видно(ВещьСоседа в, ВидКвартиры вид) => Видно(в.когда, вид);

    /// <summary>Условия — словами через пробел, и держаться должны все.</summary>
    public static bool Видно(string когда, ВидКвартиры вид)
        => когда.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(слово => Слово(слово, вид) ?? true);

    /// <summary>Одно условие; null — такого нет.</summary>
    private static bool? Слово(string слово, ВидКвартиры вид) => слово switch
    {
        "печь" => вид.печь,
        "без_печи" => !вид.печь,
        "топится" => вид.печь && вид.топится,
        "ток" => вид.ток,
        "без_тока" => !вид.ток,
        "власть" => вид.власть,
        "без_власти" => !вид.власть,
        "болезнь" => вид.болезнь,
        "разбирали" => вид.разбирали,
        _ => Число(слово, "с_дня_") is int с ? вид.день >= с
           : Число(слово, "до_дня_") is int до ? вид.день < до
           : Число(слово, "обобрали_") is int кв ? вид.обобраны.Contains(кв) : null,
    };

    private static int? Число(string слово, string начало)
        => слово.StartsWith(начало, StringComparison.Ordinal) && int.TryParse(слово[начало.Length..], out int n) && n > 0 ? n : null;

    /// <summary>Горит ли этот свет.</summary>
    public static bool Горит(СветСоседа с, ВидКвартиры вид) => с.что switch
    {
        "лампа" => вид.ток && !вид.пусто,
        "свеча" => !вид.ток && !вид.пусто,
        _ => вид.печь && вид.топится,
    };

    /// <summary>Какой вид у квартиры сейчас: ток — тот же, что в её окне со двора.</summary>
    public static ВидКвартиры Вид(House h, NPC хозяин)
        => Перемены(h, h.where(хозяин).apt, h.day, new(h.powered(хозяин), хозяин.shelter.Взять("буржуйка", 0.0) > 0, хозяин.burning)
        {
            холодно = h.flat_temp(h.where(хозяин), хозяин.burning, h.powered(хозяин)) < ХОЛОДНО_С,
            ограблена = Ограблена(h, h.where(хозяин).apt, живут: true),
        });

    /// <summary>
    /// Зовёт ли хозяин зайти. До метели — никто (автор). В метель — в свою квартиру
    /// и не чаще раза в день (<paramref name="уже"/>); нет воды на чай или нечем её
    /// согреть — не зовёт. «сам» — как только герой ему свой; «позже» — когда доверие
    /// ещё выше; «беседа» — Галина сажает к себе и знакомого: ей нужны не гости,
    /// а разговор; «уговор» — Игорь: свой, с кем в этой жизни уже ходил на вылазку
    /// (<paramref name="ходили"/>): за таким столом говорят о ней. Больной не зовёт никого.
    /// </summary>
    public bool Зовёт(House h, NPC я, NPC с, bool метель, bool уже, double вода, bool ходили = false)
    {
        if (!метель || уже || Чья(с.id) is not { } к || с.apt != к.кв || !с.здесь() || !string.IsNullOrEmpty(с.living_with))
            return false;
        if (с.stock.Взять(Убежище.ВОДА, 0.0) < вода || !Согреет(h, с))
            return false;
        if (Округа.У(h)?.заражение.Стадия(с.id) is Стадия.БОЛЕН or Стадия.ТЯЖЕЛО)
            return false;
        string о = Беседы.Отношение(я, с);
        return к.зовёт switch
        {
            "сам" => о == "свой",
            "позже" => о == "свой" && с.trust.Взять(я.id, 3.0) >= Позже,
            "беседа" => о is "свой" or "знакомый",
            "уговор" => о == "свой" && ходили,
            _ => false,
        };
    }

    /// <summary>Пометка округи: с этим соседом герой ходил вдвоём в этой жизни.</summary>
    public static string Ходили(string id, int жизнь) => $"ходили:{id}:{жизнь}";

    /// <summary>Есть чем вскипятить: печь топится или её есть чем растопить, или ток.</summary>
    public static bool Согреет(House h, NPC с)
        => с.burning || h.powered(с)
           || с.shelter.Взять("буржуйка", 0.0) > 0 && с.stock.Взять("топливо", 0.0) >= 1;

    /// <summary>Прочитать данные; нет файла — квартир нет. Сломанный — исключение со словами.</summary>
    public static КвартирыСоседей Прочитать(string папка)
    {
        string путь = Path.Combine(папка, ФАЙЛ);
        return File.Exists(путь) ? Разобрать(File.ReadAllText(путь)) : new КвартирыСоседей();
    }

    public static КвартирыСоседей Разобрать(string json)
    {
        using var д = JsonDocument.Parse(json);
        var корень = д.RootElement;
        var все = new КвартирыСоседей();
        if (корень.TryGetProperty("позже_доверие", out var п))
            все.Позже = п.GetDouble();
        foreach (var э in корень.GetProperty("квартиры").EnumerateArray())
        {
            var к = Квартира(э);
            if (!все._квартиры.TryAdd(к.кв, к))
                throw new FormatException($"квартиры соседей: кв.{к.кв} записана дважды");
        }
        return все;
    }

    private static КвартираСоседа Квартира(JsonElement э)
    {
        int кв = э.GetProperty("кв").GetInt32();
        FormatException Беда(string что) => new($"квартиры соседей: кв.{кв} — {что}");
        string Из(string поле, string[] список, string иначе)
        {
            string з = э.TryGetProperty(поле, out var v) ? v.GetString() ?? "" : иначе;
            return список.Contains(з) ? з : throw Беда($"«{поле}»: «{з}», а бывает {string.Join(", ", список)}");
        }
        ТочкаСоседа Точка(JsonElement v) => new(v[0].GetSingle(), v[1].GetSingle());
        ТочкаСоседа Где(string поле)
            => э.TryGetProperty(поле, out var v) && v.GetArrayLength() == 2 ? Точка(v) : throw Беда($"нет точки «{поле}»");
        if (!э.TryGetProperty("убит", out var убит) || убит.GetArrayLength() != 3)
            throw Беда("нет места «убит» — [lx, z, рыск]");
        var обои = new Dictionary<string, string>(StringComparer.Ordinal);
        if (э.TryGetProperty("обои", out var о))
            foreach (var п in о.EnumerateObject())
            {
                string какие = п.Value.GetString() ?? "";
                if (!КОМНАТЫ.Contains(п.Name) || !ОБОИ.ContainsKey(какие))
                    throw Беда($"обои «{п.Name}: {какие}» — нет такой комнаты или таких обоев");
                обои[п.Name] = какие;
            }
        var свет = new List<СветСоседа>();
        foreach (var v in э.GetProperty("свет").EnumerateArray())
        {
            string что = v[0].GetString() ?? "";
            if (!СВЕТ.Contains(что))
                throw Беда($"свет «{что}», а бывает {string.Join(", ", СВЕТ)}");
            свет.Add(new СветСоседа(что, v[1].GetSingle(), v[2].GetSingle(), v[3].GetSingle()));
        }
        // вещь — строкой: [что, lx, y, z, рыск] и, если надо, {когда, твёрдо, масштаб}
        var вещи = new List<ВещьСоседа>();
        foreach (var v in э.GetProperty("вещи").EnumerateArray())
        {
            string что = v[0].GetString() ?? "";
            string когда = "";
            bool? твёрдо = null;
            float масштаб = 1f;
            if (v.GetArrayLength() > 5)
            {
                foreach (var п in v[5].EnumerateObject())
                    switch (п.Name)
                    {
                        case "когда": когда = п.Value.GetString() ?? ""; break;
                        case "твёрдо": твёрдо = п.Value.GetBoolean(); break;
                        case "масштаб": масштаб = п.Value.GetSingle(); break;
                        default: throw Беда($"у «{что}» непонятное «{п.Name}»");
                    }
            }
            if (когда.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(слово => Слово(слово, default) is null) is string чужое)
                throw Беда($"у «{что}» когда «{чужое}», а бывает {string.Join(", ", КОГДА)}");
            вещи.Add(new ВещьСоседа(что, v[1].GetSingle(), v[2].GetSingle(), v[3].GetSingle(), v[4].GetSingle(),
                                    когда, твёрдо, масштаб));
        }
        return new КвартираСоседа(кв, э.GetProperty("хозяин").GetString() ?? "", Из("зовёт", ЗОВУТ, "нет"),
            э.TryGetProperty("фраза", out var ф) ? ф.GetInt32() : 0, обои,
            Где("вход"), Где("вход_лицом"), Где("сел"), Где("сел_лицом"),
            Где("встречает"), Где("хозяин_сел"), Где("хозяин_лицом"),
            Точка(убит), убит[2].GetSingle(),
            э.TryGetProperty("путь", out var путь) ? путь.EnumerateArray().Select(Точка).ToList() : new List<ТочкаСоседа>(),
            свет,
            э.TryGetProperty("закрыты", out var з) ? з.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : new List<string>(),
            э.TryGetProperty("в_холод", out var хз) ? хз.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : new List<string>(),
            э.TryGetProperty("заклеены", out var зк) && зк.GetBoolean(),
            вещи,
            !э.TryGetProperty("дорожка", out var др) || др.GetBoolean(),
            э.TryGetProperty("створки", out var ств)
                ? ств.EnumerateObject().ToDictionary(п => п.Name, п => Точка(п.Value), StringComparer.Ordinal)
                : new Dictionary<string, ТочкаСоседа>(StringComparer.Ordinal));
    }
}
