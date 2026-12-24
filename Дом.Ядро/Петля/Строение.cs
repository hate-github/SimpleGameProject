// Школа и больница как места (заметки автора 03.12: «добавил в игру какие
// нибудь интересные здания… может заброшенную школу — там можно будет
// разбирать кабинеты на доски — и больницу тоже, но там будет риск
// заразиться»; план ночи 03.12, блок 6).
//
// По образцу промзоны (`Вектор`): поход за ворота, здание с коридором,
// комнаты за дверями — обыск (часы, находка по своей таблице, одна на жизнь:
// обшаренная комната пуста), опасные комнаты задевают заразой (`Заражение`,
// те же стадии), записка — знание в округу и в наследие. Сверх промзоны:
//
//   · **разбор** — в школе парты, шкафы и стеллажи разбирают на доски:
//     материалы и топливо, несколько раз на кабинет, каждый раз — часы
//     пилой (сценка «разбор», `Руками`); как пилил — столько и вышло;
//     что не влезло в тару, сложено у стены — заберёшь в другой раз;
//   · **срок** — что горит по летописи (`Летопись`, «школа_горит»
//     на одиннадцатый день, если загорелась), туда не пойти: пока горит —
//     не подойти, сгорело — от здания одни стены;
//   · **с какого дня** — больница до метели и первые дни работает: дальше
//     приёмного не пустят; обыскивать её можно, когда персонал ушёл.
//
// Склад у железной дороги (25.12.2026, пересмотр мини-игр, 1.1 и 6.1: сюда нулевой
// ходил за медью) — такое же здание, но вокруг него **сетка** (`Преграда`): без
// инструмента перелезают, каждый раз заново, болторезом — дыра до конца жизни; и комната
// бывает **за решёткой** (`Помещение.замок`): без инструмента туда не попасть вовсе.
//
// Всё живёт в округе героя, мимо дома; броски — от зерна мира
// (`Округа.Бросок`), мимо `h.rng`.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Дом.Ядро;

/// <summary>Разбор комнаты: что ломают (словами) и каким видом мебели это сыграть
/// (`Дом.Экран.Ломаемое.ВИДЫ`), сколько раз, часов за раз голыми руками (молотком и топором —
/// доля от них, `Дрова.Доля_часов`), что даёт раз (от и до — бросок, потом — целы ли доски).</summary>
public sealed record Распил(string что, string вид, int раз, double часов, IReadOnlyDictionary<string, (int от, int до)> даёт);

/// <summary>Комната здания: номер, что за комната, часы обыска, опасна ли,
/// что видно у двери, находка, записка и что из неё узнаёшь, разбор;
/// «после» — что сказано после обыска (в опасной — чем там тянуло);
/// «обстановка» — чем мир её обставит (парты, койки…), ядру она не нужна.</summary>
public sealed record Помещение(
    int номер,
    string имя,
    double часов,
    bool опасна,
    string дверь,
    IReadOnlyDictionary<string, (int от, int до)> находка,
    string? записка,
    string? узнаёшь,
    Распил? разбор,
    string? после,
    string обстановка)
{
    /// <summary>Что написано над дверью: нет — имя комнаты (кабинет химии).
    /// У квартир сгоревшего подъезда — номер: имя «квартира, где начался
    /// пожар» — слова героя, на двери его никто не писал.</summary>
    public string? табличка { get; init; }

    /// <summary>Чем заперта (замок из `инструменты.json`) — и что видно, когда замка больше нет.
    /// Инструмента нет — внутрь не попасть.</summary>
    public string? замок { get; init; }
    public string? открыто { get; init; }
}

/// <summary>Ограда вокруг здания: каким замком её берут (сетку — болторезом), сколько часов
/// перелезать, что за забор и что от него осталось, когда прорезал.</summary>
public sealed record Преграда(string замок, double часов, string что, string открыто);

/// <summary>Числа здания из `data/мир.json`, «здания»: id (он же id похода),
/// имя, вывеска над входом, что видно, когда пришёл, место летописи (горит
/// ли) и что сказано, пока горит и когда сгорело, с какого дня обыскивать
/// и что сказано раньше, шанс задеть в опасной комнате, комнаты.</summary>
public sealed record ДанныеСтроения(string id, string имя, string вывеска, string приход,
                                    string? место, string горит, string сгорело,
                                    int с_дня, string рано, double задеть, IReadOnlyList<Помещение> комнаты)
{
    /// <summary>Пепелище («пепелище»: true) открывается, когда сгорело: до
    /// пожара там живут («рано»), пока горит — не подойти, выгорело —
    /// обыскивай (соседний подъезд). Обычное здание сгоревшим закрыто.</summary>
    public bool пепелище { get; init; }

    /// <summary>Ограда — есть не у всех: у школы и больницы ворота настежь.</summary>
    public Преграда? ограда { get; init; }

    private static IReadOnlyDictionary<string, (int, int)> Таблица(JsonElement т, string id, string что)
    {
        var таблица = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
        foreach (var п in т.EnumerateObject())
        {
            if (!Ресурсы.ВСЕ.Contains(п.Name, StringComparer.Ordinal))
                throw new InvalidDataException($"мир.json: здание «{id}», {что} «{п.Name}» — такого ресурса в доме нет");
            var пара = п.Value.EnumerateArray().Select(x => x.GetInt32()).ToList();
            if (пара.Count != 2 || пара[0] < 0 || пара[1] < пара[0])
                throw new InvalidDataException($"мир.json: здание «{id}», {что} «{п.Name}» — от и до, не меньше нуля");
            таблица[п.Name] = (пара[0], пара[1]);
        }
        return таблица;
    }

    public static ДанныеСтроения Прочитать(string id, JsonElement з)
    {
        var комнаты = new List<Помещение>();
        foreach (var к in з.GetProperty("комнаты").EnumerateArray())
        {
            Распил? разбор = null;
            if (к.TryGetProperty("разбор", out var р))
            {
                разбор = new Распил(р.GetProperty("что").GetString()!, р.GetProperty("вид").GetString()!,
                                    р.GetProperty("раз").GetInt32(), р.GetProperty("часов").GetDouble(),
                                    Таблица(р.GetProperty("даёт"), id, "разбор даёт"));
                if (разбор.раз < 1 || разбор.часов <= 0 || разбор.даёт.Count == 0
                    || разбор.даёт.Values.All(п => п.до == 0))
                    throw new InvalidDataException($"мир.json: здание «{id}» — разбор: раз от одного, часы больше нуля, что-то даёт");
            }
            комнаты.Add(new Помещение(
                к.GetProperty("номер").GetInt32(),
                к.GetProperty("имя").GetString()!,
                к.GetProperty("часов").GetDouble(),
                к.TryGetProperty("опасна", out var о) && о.GetBoolean(),
                к.GetProperty("дверь").GetString()!,
                Таблица(к.GetProperty("находка"), id, "находка"),
                к.TryGetProperty("записка", out var зп) ? зп.GetString() : null,
                к.TryGetProperty("узнаёшь", out var у) ? у.GetString() : null,
                разбор,
                к.TryGetProperty("после", out var пс) ? пс.GetString() : null,
                к.TryGetProperty("обстановка", out var об) ? об.GetString()! : "")
            {
                табличка = к.TryGetProperty("табличка", out var тб) ? тб.GetString() : null,
                замок = к.TryGetProperty("замок", out var зм) ? зм.GetString() : null,
                открыто = к.TryGetProperty("открыто", out var от) ? от.GetString() : null,
            });
        }
        if (комнаты.Count == 0 || комнаты.Select(к => к.номер).Distinct().Count() != комнаты.Count)
            throw new InvalidDataException($"мир.json: у здания «{id}» нужны комнаты с разными номерами");
        if (комнаты.Any(к => (к.записка is null) != (к.узнаёшь is null)))
            throw new InvalidDataException($"мир.json: здание «{id}» — записка в комнате вместе с тем, что из неё узнаёшь");
        if (комнаты.Any(к => (к.замок is null) != (к.открыто is null)))
            throw new InvalidDataException($"мир.json: здание «{id}» — у запертой комнаты нужно, что видно, когда открыл («открыто»)");
        if (комнаты.All(к => к.замок is not null) || комнаты.Any(к => к.номер == Строение.ОГРАДА))
            throw new InvalidDataException($"мир.json: здание «{id}» — хоть одна комната открыта, номера — не {Строение.ОГРАДА}: это ограда");
        Преграда? ограда = null;
        if (з.TryGetProperty("ограда", out var ог))
        {
            ограда = new Преграда(ог.GetProperty("замок").GetString()!, ог.GetProperty("часов").GetDouble(),
                                  ог.GetProperty("что").GetString()!, ог.GetProperty("открыто").GetString()!);
            if (ограда.часов <= 0)
                throw new InvalidDataException($"мир.json: здание «{id}» — часы через ограду больше нуля");
        }
        if (комнаты.Any(к => к.часов <= 0))
            throw new InvalidDataException($"мир.json: здание «{id}» — часы обыска больше нуля");
        double задеть = з.TryGetProperty("задеть", out var зд) ? зд.GetDouble() : 0.0;
        if (задеть is < 0 or > 1 || (комнаты.Any(к => к.опасна) && задеть <= 0))
            throw new InvalidDataException($"мир.json: здание «{id}» — «задеть» от нуля до единицы, и не ноль, если есть опасные комнаты");
        int с_дня = з.TryGetProperty("с_дня", out var сд) ? сд.GetInt32() : int.MinValue;
        string? рано = з.TryGetProperty("рано", out var рн) ? рн.GetString() : null;
        if ((с_дня != int.MinValue) != (рано is not null))
            throw new InvalidDataException($"мир.json: здание «{id}» — «с_дня» вместе с тем, что сказано раньше («рано»)");
        string? место = з.TryGetProperty("место", out var м) ? м.GetString() : null;
        string? горит = з.TryGetProperty("горит", out var г) ? г.GetString() : null;
        string? сгорело = з.TryGetProperty("сгорело", out var сг) ? сг.GetString() : null;
        if ((место is not null) != (горит is not null) || (место is not null) != (сгорело is not null))
            throw new InvalidDataException($"мир.json: здание «{id}» — «место» летописи вместе с тем, что сказано, пока горит и когда сгорело");
        bool пепелище = з.TryGetProperty("пепелище", out var пп) && пп.GetBoolean();
        if (пепелище && (место is null || рано is null))
            throw new InvalidDataException($"мир.json: здание «{id}» — пепелище без места летописи (сгореть негде) или без того, что сказано до пожара («рано»)");
        string имя = з.GetProperty("имя").GetString()!;
        return new ДанныеСтроения(id, имя,
                                  з.TryGetProperty("вывеска", out var в) ? в.GetString()! : имя.ToUpperInvariant(),
                                  з.TryGetProperty("приход", out var пр) ? пр.GetString()! : имя,
                                  место, горит ?? "", сгорело ?? "", с_дня, рано ?? "", задеть, комнаты)
        { пепелище = пепелище, ограда = ограда };
    }
}

/// <summary>Чем кончился обыск комнаты.</summary>
public sealed record ОбыскКомнаты(
    Помещение комната,
    Словарь<string, double> нашёл,
    Словарь<string, double> унёс,
    bool задело,
    bool обшарена,
    string? записка,
    string? узнал);

/// <summary>Чем кончился раз разбора (или «забрать сложенное»): что
/// напилил, что влезло в тару, что сложено у стены, сколько раз ещё можно.</summary>
public sealed record РазборКомнаты(
    Помещение комната,
    Словарь<string, double> нашёл,
    Словарь<string, double> унёс,
    Словарь<string, double> у_стены,
    int осталось);

public sealed class Строение
{
    public ДанныеСтроения данные { get; }
    private readonly long _зерно;
    private readonly SortedSet<int> _обшарены = new();
    private readonly SortedDictionary<int, int> _разобрано = new();
    private readonly SortedDictionary<int, Словарь<string, double>> _у_стены = new();
    private readonly SortedSet<int> _открыты = new();
    private readonly Dictionary<int, int> _попыток = new();

    /// <summary>Номер ограды там, где спрашивают про замок: комнаты нумеруют с единицы.</summary>
    public const int ОГРАДА = 0;

    public Строение(ДанныеСтроения д, long зерно)
    {
        данные = д;
        _зерно = зерно;
    }

    public Помещение? Комната_(int номер) => данные.комнаты.FirstOrDefault(к => к.номер == номер);

    /// <summary>Обшарена ли комната в этой жизни.</summary>
    public bool Обшарена(int номер) => _обшарены.Contains(номер);

    public IReadOnlyCollection<int> обшарены => _обшарены;

    /// <summary>Сколько раз комнату уже разбирали.</summary>
    public int Разобрано(int номер) => _разобрано.GetValueOrDefault(номер);

    /// <summary>Сколько раз её ещё можно разобрать; не разбирается — ноль.</summary>
    public int Осталось(int номер)
        => Комната_(номер)?.разбор is { } р ? Math.Max(0, р.раз - Разобрано(номер)) : 0;

    /// <summary>Что напилено и сложено у стены этой комнаты (не влезло в тару).</summary>
    public Словарь<string, double> У_стены(int номер)
    {
        var @out = Словари.Числа();
        if (_у_стены.TryGetValue(номер, out var к))
            foreach (var р in к.Ключи)
                @out[р] = к[р];
        return @out;
    }

    /// <summary>Чем заперто: ограда (`ОГРАДА`) или комната; нет замка — null.</summary>
    public string? Замок(int номер) => номер == ОГРАДА ? данные.ограда?.замок : Комната_(номер)?.замок;

    /// <summary>Заперто ли ещё: замок есть, и его не взяли в этой жизни.</summary>
    public bool Заперто(int номер) => Замок(номер) is not null && !_открыты.Contains(номер);

    /// <summary>Попытка взять замок: часы уже ушли делом. Шанс — мерка взлома на то, как
    /// сыграл; бросок — от зерна и счёта попыток. Взял — до конца жизни.</summary>
    public bool Открыть(House h, NPC я, int номер, Приём п, РучкиПетли ручки, double качество = 0.5)
    {
        if (!Заперто(номер))
            return true;
        int раз = _попыток[номер] = _попыток.GetValueOrDefault(номер) + 1;
        if (Округа.Бросок(_зерно, $"{данные.id}_замок{номер}_{раз}", я.id, h.day) >= МиниИгры.Шанс(Взлом.шанс(h, я, ручки, п), качество, ручки))
            return false;
        _открыты.Add(номер);
        return true;
    }

    /// <summary>Сколько часов на месте хотя бы на одно дело: через ограду — туда и назад, за решётку
    /// без инструмента не попасть.</summary>
    public double часов_меньше_всего
        => (Заперто(ОГРАДА) ? 2 * данные.ограда!.часов : 0.0) + данные.комнаты.Where(к => !Заперто(к.номер)).Min(к => к.разбор is { } р ? Math.Min(к.часов, р.часов) : к.часов);

    /// <summary>Каково здание в этот день по летописи: место не задано — цело.</summary>
    public Здание Состояние(Летопись л, int день, long зерно)
        => данные.место is string м ? л.На(день, зерно).Здание(м) : Здание.ЦЕЛО;

    /// <summary>Почему сюда не пойти: горит; сгорело или рухнуло — одни
    /// стены; до своего дня (больница работает).</summary>
    public string? Нельзя(Летопись л, int день, long зерно)
    {
        var с = Состояние(л, день, зерно);
        if (с == Здание.ГОРИТ)
            return данные.горит;
        if (данные.пепелище)                // только сгоревшее: до пожара там живут
            return с == Здание.СГОРЕЛО ? (день < данные.с_дня ? данные.рано : null)
                 : с == Здание.РАЗРУШЕНО ? данные.сгорело : данные.рано;
        if (с is Здание.СГОРЕЛО or Здание.РАЗРУШЕНО)
            return данные.сгорело;
        if (день < данные.с_дня)
            return данные.рано;
        return null;
    }

    /// <summary>
    /// Обыскать комнату: часы уже ушли делом. Находка — по таблице комнаты
    /// бросками от зерна, в тару (что не влезло — там и осталось, и комната
    /// всё равно обшарена). Опасная комната задевает с шансом «задеть» — и
    /// обшаренная тоже: воздух тот же. Записка — знание в округу.
    /// </summary>
    public ОбыскКомнаты Обыскать(House h, NPC я, int номер, Округа о, РучкиПетли ручки)
    {
        var к = Комната_(номер) ?? throw new ArgumentException($"комнаты {номер} в «{данные.id}» нет");
        var нашёл = Словари.Числа();
        var унёс = Словари.Числа();
        if (Заперто(номер))                 // за решёткой: ни взять, ни надышаться
            return new ОбыскКомнаты(к, нашёл, унёс, false, false, null, null);
        bool был = !_обшарены.Add(номер);
        string? узнал = null;
        if (!был)
        {
            int i = 0;
            foreach (var (что, (от, до)) in к.находка.OrderBy(п => п.Key, StringComparer.Ordinal))
            {
                double сколько = от + Math.Floor(
                    Округа.Бросок(_зерно, $"{данные.id}{номер}_{i++}", я.id, h.day) * (до - от + 1));
                if (сколько > 0)
                    нашёл[что] = сколько;
            }
            унёс = В_тару(h, я, нашёл, ручки);
            if (к.узнаёшь is string что_узнал && !о.Знает(что_узнал))
            {
                о.Узнал(что_узнал);
                узнал = что_узнал;
            }
        }
        bool задело = к.опасна
                      && Округа.Бросок(_зерно, $"{данные.id}_задело{номер}", я.id, h.day) < данные.задеть
                      && о.заражение.Задеть(я.id, h.day);
        return new ОбыскКомнаты(к, нашёл, унёс, задело, был, был ? null : к.записка, узнал);
    }

    /// <summary>
    /// Разобрать комнату ещё раз: часы ушли делом (пилой). Сколько вышло —
    /// бросок по «даёт» на раз, потом качество пилы (`качество`, 0..1;
    /// половина — ровно бросок, ноль — половина в щепу, единица — в полтора
    /// раза). Что не влезло в тару — сложено у стены. Разбирать больше
    /// нечего — ничего.
    /// </summary>
    public РазборКомнаты Разобрать(House h, NPC я, int номер, РучкиПетли ручки, double качество = 0.5)
    {
        var к = Комната_(номер) ?? throw new ArgumentException($"комнаты {номер} в «{данные.id}» нет");
        var нашёл = Словари.Числа();
        if (к.разбор is not { } р || Осталось(номер) == 0)
            return new РазборКомнаты(к, нашёл, Словари.Числа(), У_стены(номер), 0);
        int раз = Разобрано(номер);
        _разобрано[номер] = раз + 1;
        int i = 0;
        double как = 0.5 + Math.Clamp(качество, 0.0, 1.0);
        foreach (var (что, (от, до)) in р.даёт.OrderBy(п => п.Key, StringComparer.Ordinal))
        {
            double бросок = от + Math.Floor(
                Округа.Бросок(_зерно, $"{данные.id}{номер}_разбор{раз}_{i++}", я.id, h.day) * (до - от + 1));
            double сколько = Math.Floor(бросок * как);
            if (сколько > 0)
                нашёл[что] = сколько;
        }
        var унёс = В_тару(h, я, нашёл, ручки);
        Сложить_у_стены(номер, нашёл, унёс);
        return new РазборКомнаты(к, нашёл, унёс, У_стены(номер), Осталось(номер));
    }

    /// <summary>Забрать сложенное у стены — сколько влезет в тару; часов
    /// не стоит (всё уже наломано).</summary>
    public РазборКомнаты Забрать(House h, NPC я, int номер, РучкиПетли ручки)
    {
        var к = Комната_(номер) ?? throw new ArgumentException($"комнаты {номер} в «{данные.id}» нет");
        var было = У_стены(номер);
        var унёс = В_тару(h, я, было, ручки);
        _у_стены.Remove(номер);
        Сложить_у_стены(номер, было, унёс);
        return new РазборКомнаты(к, Словари.Числа(), унёс, У_стены(номер), Осталось(номер));
    }

    private void Сложить_у_стены(int номер, Словарь<string, double> было, Словарь<string, double> унёс)
    {
        foreach (var р in было.Ключи.OrderBy(x => x, StringComparer.Ordinal))
        {
            double лишнее = было[р] - унёс.Взять(р, 0.0);
            if (лишнее <= 1e-9)
                continue;
            if (!_у_стены.TryGetValue(номер, out var куча))
                _у_стены[номер] = куча = Словари.Числа();
            куча[р] = куча.Взять(р, 0.0) + лишнее;
        }
    }

    internal static Словарь<string, double> В_тару(House h, NPC я, Словарь<string, double> нашёл, РучкиПетли ручки)
    {
        if (нашёл.Ключи.Count == 0)
            return Словари.Числа();
        я.ноша ??= new Ноша();
        var унёс = я.ноша.Положить(я.ноша.тара ?? Тара.РЮКЗАК, нашёл, ручки);
        foreach (var р in унёс.Ключи)
            h.stats["принесено_" + р] = h.stats.Взять("принесено_" + р, 0.0) + унёс[р];
        return унёс;
    }

    // ------------------------------------------------------------ сохранение игры

    public JsonObject Сложить()
    {
        var у_стены = new JsonObject();
        foreach (var (номер, куча) in _у_стены)
            у_стены[номер.ToString(System.Globalization.CultureInfo.InvariantCulture)] =
                Карман.Числа_в(куча.Ключи.Select(к => new KeyValuePair<string, double>(к, куча[к])));
        return new JsonObject
        {
            ["обшарены"] = new JsonArray(_обшарены.Select(н => (JsonNode?)н).ToArray()),
            ["разобрано"] = new JsonObject(_разобрано.Select(п =>
                KeyValuePair.Create(п.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), (JsonNode?)п.Value))),
            ["у_стены"] = у_стены,
            ["открыты"] = new JsonArray(_открыты.Select(н => (JsonNode?)н).ToArray()),
        };
    }

    public void Разложить(JsonObject о)
    {
        _обшарены.Clear();
        _разобрано.Clear();
        _у_стены.Clear();
        _открыты.Clear();                   // запертого раньше не было: в старой записи — всё на замке
        foreach (var x in о["открыты"]?.AsArray() ?? new JsonArray())
            _открыты.Add(x!.GetValue<int>());
        foreach (var x in о["обшарены"]?.AsArray() ?? new JsonArray())
            _обшарены.Add(x!.GetValue<int>());
        if (о["разобрано"] is JsonObject р)
            foreach (var (номер, раз) in р)
                _разобрано[int.Parse(номер, System.Globalization.CultureInfo.InvariantCulture)] = раз!.GetValue<int>();
        if (о["у_стены"] is JsonObject у)
            foreach (var (номер, куча) in у)
            {
                var числа = Словари.Числа();
                foreach (var (ресурс, v) in куча?.AsObject() ?? new JsonObject())
                    if (v!.GetValue<double>() > 1e-9)
                        числа[ресурс] = v.GetValue<double>();
                if (числа.Ключи.Count > 0)
                    _у_стены[int.Parse(номер, System.Globalization.CultureInfo.InvariantCulture)] = числа;
            }
    }
}
