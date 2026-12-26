// Где герой живёт после побега через окно (слово автора 26.12: «герой выбирает
// место своего следующего проживания и сбегает туда… сколько бы игрок не кликал
// на место прошлого дома, персонаж наотрез бы отказался»).
//
// Свои углы — пустая квартира на Садовой и кабинет в школе: лежанка, печка, запас,
// мебель на дрова. Бункер и участок — то, что у героя уже есть (`Бункер`, `Участок`):
// здесь только дорога оттуда. Часы до мест — у каждого угла свои (`часы`): город один,
// а начало пути другое; к месту, которого в таблице нет, оттуда не ходят — это прежний дом.
//
// Пока герой живёт не дома, в подъезде его нет: `я.приют` — это место, даже когда он
// вышел (`Нет_дома`). Дом о нём знает ровно то же, что о ночующем в бункере.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Дом.Ядро;

/// <summary>Угол, куда можно сбежать («жильё» в мир.json); id — тот же, что у похода туда.</summary>
public sealed record ДанныеЖилья(string id, string имя, string вид, double градусов, double печь_градусов, double печь_топлива,
                                 IReadOnlyDictionary<string, double> запас, int мебели, double мебель_топлива, double мебель_часов,
                                 IReadOnlyDictionary<string, double> часы)
{
    /// <summary>Своя комната в мире — или место, что было и так: бункер, участок.</summary>
    public bool своя => вид is "квартира" or "класс";

    public static IReadOnlyList<ДанныеЖилья> Прочитать(JsonElement места, IReadOnlyList<Поход> походы)
    {
        var @out = new List<ДанныеЖилья>();
        foreach (var x in места.EnumerateArray())
        {
            Dictionary<string, double> Числа(string поле)
                => x.TryGetProperty(поле, out var о)
                    ? о.EnumerateObject().ToDictionary(п => п.Name, п => п.Value.GetDouble(), StringComparer.Ordinal)
                    : new Dictionary<string, double>(StringComparer.Ordinal);
            double Число(string блок, string поле) => x.TryGetProperty(блок, out var б) ? б.GetProperty(поле).GetDouble() : 0.0;
            var д = new ДанныеЖилья(x.GetProperty("id").GetString()!, x.GetProperty("имя").GetString()!, x.GetProperty("вид").GetString()!,
                                    x.TryGetProperty("градусов", out var г) ? г.GetDouble() : 0.0, Число("печь", "градусов"), Число("печь", "топлива"),
                                    Числа("запас"), (int)Число("мебель", "раз"), Число("мебель", "топлива"), Число("мебель", "часов"), Числа("часы"));
            if (д.вид is not ("квартира" or "класс" or "бункер" or "участок"))
                throw new InvalidDataException($"мир.json: жильё «{д.id}» — вид: квартира, класс, бункер или участок");
            if (!походы.Any(п => п.id == д.id))
                throw new InvalidDataException($"мир.json: жильё «{д.id}» — такого похода нет");
            if (д.запас.Keys.FirstOrDefault(р => !Ресурсы.ВСЕ.Contains(р, StringComparer.Ordinal)) is string лишний)
                throw new InvalidDataException($"мир.json: в запасе жилья «{д.id}» «{лишний}» — такого ресурса в доме нет");
            if (д.часы.FirstOrDefault(ч => ч.Value <= 0 || !походы.Any(п => п.id == ч.Key)) is { Key: string куда })
                throw new InvalidDataException($"мир.json: жильё «{д.id}» — дорога до «{куда}»: часы больше нуля и поход, который есть");
            if (д.своя && (д.печь_топлива <= 0 || д.мебель_часов <= 0))
                throw new InvalidDataException($"мир.json: жильё «{д.id}» — своей комнате нужны печь и мебель");
            @out.Add(д);
        }
        return @out;
    }
}

/// <summary>Новый дом героя — и сам запас своей комнаты.</summary>
public sealed class Жильё : IУбежище
{
    private readonly IReadOnlyList<ДанныеЖилья> _места;
    private readonly Словарь<string, double> _запас = Словари.Числа();
    private int _печь_день = int.MinValue;
    private int _разобрано;

    public Жильё(IReadOnlyList<ДанныеЖилья> места) => _места = места;

    /// <summary>Где живёт теперь — или null: в своей квартире.</summary>
    public ДанныеЖилья? место { get; private set; }

    /// <summary>Герой в своей комнате: греется здесь.</summary>
    public bool внутри { get; private set; }

    /// <summary>Не меньше чем где-то одно открыто всегда: пустая квартира на Садовой ничья.</summary>
    public static string? Нельзя(House h, ДанныеЖилья д)
    {
        if (Округа.У(h) is not { } о)
            return "некуда";
        return д.вид switch
        {
            "класс" => о.строения.TryGetValue(д.id, out var с) && с.Состояние(о.летопись, h.day, о.зерно) is not Здание.ЦЕЛО ? "школа сгорела" : null,
            "бункер" => о.бункер is not { открыт: true } ? "гермодверь закрыта" : null,
            "участок" => h.day < 1 ? "там ещё дежурят" : null,
            _ => null,
        };
    }

    /// <summary>Угол, где жил, сгорел (школа): оттуда уходят дальше.</summary>
    public bool Сгорело(House h) => место is { вид: "класс" } м && Нельзя(h, м) is not null;

    /// <summary>О каких углах герой знает: бункер — когда нашёл вход, участок — когда был или слышал о нём.</summary>
    public IReadOnlyList<ДанныеЖилья> Куда(House h)
        => Округа.У(h) is not { } о ? Array.Empty<ДанныеЖилья>()
         : _места.Where(д => д.вид switch
             {
                 "бункер" => о.бункер is not null && о.Знает("бункер_вход"),
                 "участок" => о.участок is not null && о.Знает("участок"),
                 _ => true,
             }).ToList();

    /// <summary>Поселился: что лежит в чужом углу — его. Назад, домой, он не пойдёт.</summary>
    public void Поселиться(NPC я, string id)
    {
        место = _места.First(д => д.id == id);
        _запас.Очистить();
        foreach (var (р, сколько) in место.запас.OrderBy(п => п.Key, StringComparer.Ordinal))
            _запас[р] = сколько;
        (_печь_день, _разобрано) = (int.MinValue, 0);
        Нет_дома(я);
    }

    /// <summary>Вошёл к себе.</summary>
    public void Вошёл(NPC я)
    {
        if (место is not { своя: true })
            return;
        внутри = true;
        я.приют = this;
    }

    public void Вышел() => внутри = false;

    /// <summary>В подъезде героя больше нет, где бы он ни был: приют — чужой угол, бункер или участок.</summary>
    public void Нет_дома(NPC я)
    {
        if (место is not null)
            я.приют ??= this;
    }

    // ------------------------------------------------------------ своя комната

    public double? Температура(House h, NPC кто)
        => внутри && место is { } м ? м.градусов + (Печь_топится(h.day) ? м.печь_градусов : 0.0) : null;

    public string Где => "новое место";
    public bool Доступно => внутри;
    public double В_запасе(string ресурс) => _запас.Взять(ресурс, 0.0);
    public IReadOnlyList<string> запас_что => _запас.Ключи;
    public void Изъять(string ресурс, double сколько) => _запас[ресурс] = Math.Max(0.0, В_запасе(ресурс) - сколько);
    public void Добавить(string ресурс, double сколько) => _запас[ресурс] = В_запасе(ресурс) + сколько;
    public bool Печь_топится(int день) => _печь_день == день;
    public double топлива_на_день => место?.печь_топлива ?? 0.0;

    public string? Затопить(House h)
    {
        if (!внутри)
            return "печка не здесь";
        if (Печь_топится(h.day))
            return "печка уже топится";
        if (В_запасе(Убежище.ТОПЛИВО) < топлива_на_день - 1e-9)
            return "топить нечем";
        Изъять(Убежище.ТОПЛИВО, топлива_на_день);
        _печь_день = h.day;
        return null;
    }

    /// <summary>Сколько мебели здесь ещё не сожжено.</summary>
    public int мебели_осталось => Math.Max(0, (место?.мебели ?? 0) - _разобрано);

    public Сделано Разобрать_мебель(NPC я)
    {
        if (!внутри || мебели_осталось <= 0)
            return new Сделано(false, 0, "жечь здесь больше нечего");
        _разобрано++;
        Добавить(Убежище.ТОПЛИВО, место!.мебель_топлива);
        return new Сделано(true, место.мебель_часов,
                           $"{Род.Глагол(я.sex, "разломал")} мебель на дрова — топлива +{Текст.G(место.мебель_топлива)}");
    }

    /// <summary>Выложить из ноши всё. Что выложено.</summary>
    public Словарь<string, double> Выложить(NPC я)
    {
        var было = Словари.Числа();
        if (!внутри || я.ноша is not { пусто: false } ноша)
            return было;
        foreach (var р in ноша.ресурсы.ToList())
        {
            было[р] = ноша.Сколько(р);
            Добавить(р, было[р]);
        }
        ноша.Обнулить();
        return было;
    }

    /// <summary>Взять с собой: сколько влезло в тару.</summary>
    public double Взять(NPC я, string ресурс, double сколько, РучкиПетли ручки)
    {
        if (!внутри)
            return 0.0;
        я.ноша ??= new Ноша();
        var тара = я.ноша.тара ?? Тара.ПАКЕТ;
        сколько = Math.Min(сколько, Math.Min(В_запасе(ресурс), я.ноша.свободно(тара, ручки)));
        if (сколько <= 0.0)
            return 0.0;
        var взять = Словари.Числа();
        взять[ресурс] = сколько;
        я.ноша.Положить(тара, взять, ручки);
        Изъять(ресурс, сколько);
        return сколько;
    }

    // ------------------------------------------------------------ сохранение игры

    public JsonObject? Сложить()
        => место is null ? null : new JsonObject
        {
            ["где"] = место.id, ["внутри"] = внутри, ["печь_день"] = _печь_день, ["разобрано"] = _разобрано,
            ["запас"] = Карман.Числа_в(_запас.Ключи.Select(к => new KeyValuePair<string, double>(к, _запас[к]))),
        };

    public void Разложить(JsonObject? о, NPC я)
    {
        _запас.Очистить();
        (место, внутри, _печь_день, _разобрано) = (null, false, int.MinValue, 0);
        if (ReferenceEquals(я.приют, this))
            я.приют = null;
        if (о is null)
            return;
        место = _места.First(д => д.id == о["где"]!.GetValue<string>());
        _печь_день = о["печь_день"]!.GetValue<int>();
        _разобрано = о["разобрано"]!.GetValue<int>();
        foreach (var (к, v) in о["запас"]!.AsObject())
            _запас[к] = v!.GetValue<double>();
        if (о["внутри"]!.GetValue<bool>())
            Вошёл(я);
        Нет_дома(я);
    }
}
