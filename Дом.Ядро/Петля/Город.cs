// Город от зерна (24.12.2026, план вылазок, этап Э2; автор: «чтобы игрок ходил
// на вылазки… дома, в которые можно зайти, лут конечный»).
//
// Квартал — поход с видом «квартал» (`мир.json`), дома и квартиры в нём — чистая
// функция от данных (`data/город.json`) и зерна: `Построить`. Зерно у игры одно
// на все жизни, значит, и город тот же: где была запертая дверь, там она и будет,
// а содержимое с новой жизнью снова полное (автор, 24.12). В сохранении — только
// то, что герой изменил: какие двери сломал и что где осталось.
//
// Добыча конечная: вещь обыскали — она пуста; не влезло в тару — лежит там же.
// Считается содержимое, когда понадобилось, и бросок у него от зерна и от самой
// вещи, а не от дня: пришёл позже — там то же самое.
//
// Чужую запертую дверь ломают (автор: «только в метель и только в отчаянии» —
// в первой жизни; со второй отчаяние не нужно): `Можно_ломать`.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Дом.Ядро;

/// <summary>Дверь чужой квартиры: распахнута, на замке, за ней живут, заварена.</summary>
public enum ДверьГорода { ОТКРЫТА, ЗАМОК, ЖИВУТ, ЗАВАРЕНА }

/// <summary>Комната планировки: прямоугольник в метрах от лестницы (x) и от фасада (z).</summary>
public sealed record КомнатаПлана(string id, string вид, double x0, double z0, double x1, double z1);

/// <summary>Планировка квартиры: комнаты без щелей и середины проёмов на общих стенах.</summary>
public sealed record Планировка(string id, IReadOnlyList<КомнатаПлана> комнаты, IReadOnlyList<(double x, double z)> проёмы);

/// <summary>Вещь, которую обыскивают: имя, часы, что в ней бывает.</summary>
public sealed record ВещьГорода(string id, string имя, double часов, IReadOnlyDictionary<string, (int от, int до)> находка);

/// <summary>Почему в дом войти нельзя — или можно: видно снаружи, у самого подъезда.</summary>
public enum СостояниеДома { ВХОД, СГОРЕЛ, РУХНУЛ, ЗАВАРЕН, ЖИВУТ }

/// <summary>Квартал: что видно, когда пришёл, с какого дня туда есть зачем идти,
/// сколько домов вокруг двора и во сколько из них войти; с какого по какой день его
/// обчистят и из каких мест дома сюда заходят соседи (`Город.Разграбление.cs`).</summary>
public sealed record ДанныеКвартала(string id, string имя, string приход, int с_дня, string рано, int участков, int домов,
                                    string приход_следы, (int от, int до) пустеет, IReadOnlyList<string> ходят)
{
    /// <summary>Откуда двор виден: «дом» — знает его с самого начала, место похода — увидел по дороге туда.</summary>
    public IReadOnlyList<string> видно { get; init; } = Array.Empty<string>();
}

/// <summary>Дом у двора: номер — и по нему его зовут, и по нему он стоит.</summary>
public sealed record УчастокГорода(int номер, СостояниеДома дом);

/// <summary>Квартира дома: номер, этаж, сторона площадки (−1 слева, 1 справа),
/// планировка, дверь и кто тут жил.</summary>
/// <summary>Квартира: дверь, какой она была до героя; железная — замок тот же, а у косяка нащельник:
/// ломом её снимают с петель (F2 25.12, № 35).</summary>
public sealed record КвартираГорода(int номер, int этаж, int сторона, string план, ДверьГорода дверь, string уклад, bool железная = false);

/// <summary>Дом квартала — один подъезд, по две квартиры на этаж.</summary>
public sealed record ДомГорода(int номер, int этажей, IReadOnlyList<КвартираГорода> квартиры);

/// <summary>Что вышло из обыска вещи: сколько там было, что унёс и что лежит дальше.</summary>
public sealed record ОбыскВещи(ВещьГорода вещь, Словарь<string, double> нашёл, Словарь<string, double> унёс,
                               Словарь<string, double> осталось);

/// <summary>Данные города (`data/город.json`).</summary>
public sealed class ДанныеГорода
{
    /// <summary>Квартира снаружи внутрь: от лестницы и от фасада, метры.</summary>
    public const double ГЛУБИНА = 7.0, ШИРИНА = 6.0;

    /// <summary>Середина двери с площадки — от фасада.</summary>
    public const double ВХОД_Z = 1.0;

    public required IReadOnlyDictionary<string, ДанныеКвартала> кварталы { get; init; }
    public required int этажей { get; init; }
    public required IReadOnlyDictionary<ДверьГорода, int> двери { get; init; }
    /// <summary>Какая доля запертых и жилых квартир — за железной дверью.</summary>
    public required double железных { get; init; }
    public required IReadOnlyDictionary<string, int> уклады { get; init; }
    public required IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> множители { get; init; }
    public required IReadOnlyDictionary<string, ВещьГорода> вещи { get; init; }
    public required IReadOnlyDictionary<string, Планировка> планировки { get; init; }
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> обстановка { get; init; }

    public required ДанныеРазграбления разграбление { get; init; }

    /// <summary>Что видно у подъезда, в который не войти.</summary>
    public required IReadOnlyDictionary<СостояниеДома, string> закрыты { get; init; }

    private static Exception Беда(string что) => new InvalidDataException("город.json: " + что);

    /// <summary>Прочитать; файла нет — города нет (null).</summary>
    public static ДанныеГорода? Прочитать(string каталог)
    {
        string путь = Path.Combine(каталог, "город.json");
        if (!File.Exists(путь))
            return null;
        using var док = JsonDocument.Parse(File.ReadAllText(путь));
        return Разобрать(док.RootElement);
    }

    public static ДанныеГорода Разобрать(JsonElement к)
    {
        static IEnumerable<JsonProperty> Поля(JsonElement о) => о.EnumerateObject().Where(п => !п.Name.StartsWith('_'));
        static void Ресурс(string р, string где)
        {
            if (!Припасы.Знает(р))
                throw Беда($"{где}: «{р}» — такого ресурса в доме нет");
        }
        static (int от, int до) Дни(JsonElement о, string поле)
            => о.GetProperty(поле).EnumerateArray().Select(v => v.GetInt32()).ToList() is [var от, var до] && от >= 1 && до >= от
                ? (от, до) : throw Беда($"«{поле}» — от и до, не меньше единицы");
        static double Доля(JsonElement о, string поле)
            => о.GetProperty(поле).GetDouble() is >= 0 and <= 1 and var v ? v : throw Беда($"«{поле}» — доля, от нуля до единицы");
        var кварталы = new SortedDictionary<string, ДанныеКвартала>(StringComparer.Ordinal);
        foreach (var x in Поля(к.GetProperty("кварталы")))
        {
            кварталы[x.Name] = new ДанныеКвартала(x.Name, x.Value.GetProperty("имя").GetString()!, x.Value.GetProperty("приход").GetString()!,
                x.Value.GetProperty("с_дня").GetInt32(), x.Value.GetProperty("рано").GetString()!,
                x.Value.GetProperty("участков").GetInt32(), x.Value.GetProperty("домов").GetInt32(),
                x.Value.GetProperty("приход_следы").GetString()!, Дни(x.Value, "пустеет"),
                x.Value.GetProperty("ходят").EnumerateArray().Select(v => v.GetString()!).ToList())
            {
                видно = x.Value.GetProperty("видно").EnumerateArray().Select(v => v.GetString()!).ToList(),
            };
            if (кварталы[x.Name].видно.Count == 0)
                throw Беда($"квартал «{x.Name}» ниоткуда не видно — туда не попасть");
            if (кварталы[x.Name].пустеет.от <= кварталы[x.Name].с_дня)
                throw Беда($"квартал «{x.Name}» пустеет раньше, чем туда можно прийти");
            foreach (string м in кварталы[x.Name].ходят.Where(м => !Улица.МЕСТА.Any(о => о.имя == м)))
                throw Беда($"квартал «{x.Name}»: места «{м}» у дома нет");
            if (кварталы[x.Name].домов < 1 || кварталы[x.Name].участков < кварталы[x.Name].домов)
                throw Беда($"квартал «{x.Name}» — войти хотя бы в один дом, а домов у двора не меньше, чем в которые входят");
        }
        var закрыты = new SortedDictionary<СостояниеДома, string>();
        foreach (var x in Поля(к.GetProperty("закрыты")))
            закрыты[Enum.Parse<СостояниеДома>(x.Name.ToUpperInvariant())] = x.Value.GetString() is { Length: > 0 } с ? с
                : throw Беда($"закрыты: у «{x.Name}» нет слов");
        if (закрыты.Count != Enum.GetValues<СостояниеДома>().Length - 1 || закрыты.ContainsKey(СостояниеДома.ВХОД))
            throw Беда("«закрыты» — слова на каждую причину и только на причину");
        var дом = к.GetProperty("дом");
        int этажей = дом.GetProperty("этажей").GetInt32();
        var двери = new SortedDictionary<ДверьГорода, int>();
        foreach (var x in Поля(дом.GetProperty("двери")))
            двери[Enum.Parse<ДверьГорода>(x.Name.ToUpperInvariant())] = x.Value.GetInt32();
        if (этажей < 1 || двери.Values.Sum() != этажей * 2)
            throw Беда("«двери» — на каждую квартиру дома ровно одна");
        if (двери.GetValueOrDefault(ДверьГорода.ОТКРЫТА) < 1)
            throw Беда("в доме должна быть хоть одна открытая квартира — иначе идти незачем");
        var множители = new SortedDictionary<string, IReadOnlyDictionary<string, double>>(StringComparer.Ordinal);
        foreach (var x in Поля(к.GetProperty("уклады")))
        {
            var м = new SortedDictionary<string, double>(StringComparer.Ordinal);
            foreach (var р in Поля(x.Value))
            {
                Ресурс(р.Name, $"уклад «{x.Name}»");
                м[р.Name] = р.Value.GetDouble();
            }
            множители[x.Name] = м;
        }
        var уклады = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var x in Поля(дом.GetProperty("уклады")))
            уклады[x.Name] = множители.ContainsKey(x.Name) && x.Value.GetInt32() > 0 ? x.Value.GetInt32()
                : throw Беда($"дом: уклада «{x.Name}» нет в «уклады» или вес не больше нуля");
        var вещи = new SortedDictionary<string, ВещьГорода>(StringComparer.Ordinal);
        foreach (var x in Поля(к.GetProperty("вещи")))
        {
            var т = new SortedDictionary<string, (int, int)>(StringComparer.Ordinal);
            foreach (var р in Поля(x.Value.GetProperty("находка")))
            {
                Ресурс(р.Name, $"вещь «{x.Name}»");
                var п = р.Value.EnumerateArray().Select(v => v.GetInt32()).ToList();
                // «от» ниже нуля — чаще пусто: у [-1, 1] что-то лежит в одном случае из трёх
                if (п.Count != 2 || п[1] < 1 || п[1] < п[0])
                    throw Беда($"вещь «{x.Name}», «{р.Name}» — от и до, до — не меньше единицы");
                т[р.Name] = (п[0], п[1]);
            }
            double часов = x.Value.GetProperty("часов").GetDouble();
            if (часов <= 0)
                throw Беда($"вещь «{x.Name}» — часы больше нуля");
            вещи[x.Name] = new ВещьГорода(x.Name, x.Value.GetProperty("имя").GetString()!, часов, т);
        }
        var обстановка = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var x in Поля(к.GetProperty("обстановка")))
            обстановка[x.Name] = x.Value.EnumerateArray().Select(v => v.GetString()!).ToList();
        foreach (var id in вещи.Keys.Where(id => !обстановка.Values.Any(о => о.Contains(id, StringComparer.Ordinal))))
            throw Беда($"вещь «{id}» не стоит ни в одной комнате");
        var планировки = new SortedDictionary<string, Планировка>(StringComparer.Ordinal);
        foreach (var x in Поля(к.GetProperty("планировки")))
        {
            var комнаты = x.Value.GetProperty("комнаты").EnumerateArray().Select(о =>
            {
                var г = о.GetProperty("где").EnumerateArray().Select(v => v.GetDouble()).ToList();
                return new КомнатаПлана(о.GetProperty("id").GetString()!, о.GetProperty("вид").GetString()!, г[0], г[1], г[2], г[3]);
            }).ToList();
            foreach (var о in комнаты.Where(о => !обстановка.ContainsKey(о.вид)))
                throw Беда($"планировка «{x.Name}»: комнаты вида «{о.вид}» нет в «обстановка»");
            if (комнаты.Select(о => о.id).Distinct(StringComparer.Ordinal).Count() != комнаты.Count)
                throw Беда($"планировка «{x.Name}»: комнаты с одним именем");
            планировки[x.Name] = new Планировка(x.Name, комнаты, x.Value.GetProperty("проёмы").EnumerateArray().Select(о =>
            {
                var г = о.EnumerateArray().Select(v => v.GetDouble()).ToList();
                return (г[0], г[1]);
            }).ToList());
        }
        if (планировки.Count == 0)
            throw Беда("планировок нет");
        var раз = к.GetProperty("разграбление");
        var прогнали = раз.GetProperty("прогнали").EnumerateArray().Select(v => v.GetString()!).ToList();
        var наводки = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var x in Поля(раз.GetProperty("наводки")))
            наводки[x.Name] = множители.ContainsKey(x.Name) && x.Value.GetString() is { } н && н.Contains("{кв}", StringComparison.Ordinal) ? н
                : throw Беда($"наводка «{x.Name}» — о жильцах из «уклады» и с номером «{{кв}}»");
        if (прогнали.Count == 0)
            throw Беда("«прогнали» — хоть одна фраза");
        var чужие = Поля(раз.GetProperty("чужие_говорят")).ToDictionary(x => x.Name,
            x => (IReadOnlyList<string>)x.Value.EnumerateArray().Select(с => с.GetString() ?? "").ToList(), StringComparer.Ordinal);
        if (!чужие.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(ДанныеРазграбления.ПОВОДЫ))
            throw Беда("«чужие_говорят» — поводы: " + string.Join(", ", ДанныеРазграбления.ПОВОДЫ));
        if (чужие.Values.Select(с => с.Count).Distinct().ToList() is not [> 0] || чужие.Values.Any(с => с.Any(string.IsNullOrWhiteSpace)))
            throw Беда("«чужие_говорят» — у каждого повода поровну фраз, и пустых нет");
        var разграбление = new ДанныеРазграбления(раз.GetProperty("замок_дольше").GetInt32(), Доля(раз, "остаётся"), Дни(раз, "после_взлома"), Дни(раз, "растащат"),
            Дни(раз, "жильцы_до"), Доля(раз, "сосед_шанс"), Дни(раз, "сосед_комнат"), Доля(раз, "прогонят"), Доля(раз, "откроют"), прогнали, наводки)
        {
            чужие_говорят = чужие,
            гонят = Поля(раз.GetProperty("гонят")).ToDictionary(x => x.Name, x => x.Value.GetString() is { Length: > 0 } слова ? слова
                                                                      : throw Беда($"«гонят»: у «{x.Name}» нет слов"), StringComparer.Ordinal),
        };
        return new ДанныеГорода
        {
            кварталы = кварталы, этажей = этажей, двери = двери, железных = Доля(дом, "железных"), уклады = уклады, множители = множители,
            вещи = вещи, планировки = планировки, обстановка = обстановка, закрыты = закрыты, разграбление = разграбление,
        };
    }
}

/// <summary>Город этой жизни: что построено от зерна и что в нём сделал герой.</summary>
public sealed partial class Город
{
    /// <summary>Каким замком заперты квартиры (`инструменты.json`, «замки»).</summary>
    public const string ЗАМОК = "дверной";

    public ДанныеГорода данные { get; }
    private readonly long _зерно;
    private readonly Dictionary<string, IReadOnlyList<ДомГорода>> _построено = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _сломаны = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, int> _попыток = new(StringComparer.Ordinal);
    // обысканная вещь → что в ней теперь лежит: оставленное и положенное героем (№ 32 27.12)
    private readonly SortedDictionary<string, Вместилище> _обысканы = new(StringComparer.Ordinal);

    public Город(ДанныеГорода д, long зерно)
    {
        данные = д;
        _зерно = зерно;
    }

    public static string Ключ(string квартал, int дом, int квартира) => $"{квартал}/{дом}/{квартира}";
    public static string Ключ(string квартал, int дом, int квартира, string комната, string вещь)
        => $"{Ключ(квартал, дом, квартира)}/{комната}/{вещь}";

    /// <summary>Дома у двора: в первый — тот, что напротив входа во двор, — войти можно
    /// всегда, прочие — от зерна; причины у закрытых идут по кругу, пока не кончатся.</summary>
    public static IReadOnlyList<УчастокГорода> Участки(ДанныеГорода д, string квартал, long зерно)
    {
        var кв = д.кварталы[квартал];
        var по_жребию = Enumerable.Range(2, кв.участков - 1).OrderBy(н => Округа.Бросок(зерно, $"город_участок_{н}", квартал, 0)).ToList();
        var входят = по_жребию.Take(кв.домов - 1).Append(1).ToHashSet();
        var причины = д.закрыты.Keys.OrderBy(п => Округа.Бросок(зерно, $"город_причина_{п}", квартал, 0)).ToList();
        int i = 0;
        return Enumerable.Range(1, кв.участков)
            .Select(н => new УчастокГорода(н, входят.Contains(н) ? СостояниеДома.ВХОД : причины[i++ % причины.Count])).ToList();
    }

    public IReadOnlyList<УчастокГорода> Участки(string квартал) => Участки(данные, квартал, _зерно);

    /// <summary>Дома квартала, в которые входят, — от данных и зерна, и больше ни от чего.</summary>
    public static IReadOnlyList<ДомГорода> Построить(ДанныеГорода д, string квартал, long зерно)
    {
        double Б(string повод) => Округа.Бросок(зерно, "город_" + повод, квартал, 0);
        var дома = new List<ДомГорода>();
        var планы = д.планировки.Keys.ToList();
        foreach (int н in Участки(д, квартал, зерно).Where(у => у.дом == СостояниеДома.ВХОД).Select(у => у.номер))
        {
            int всего = д.этажей * 2;
            // дверей каждого рода — сколько сказано, а какая где — перетасовкой
            var двери = д.двери.SelectMany(п => Enumerable.Repeat(п.Key, п.Value))
                         .Select((дверь, i) => (дверь, б: Б($"дверь_{н}_{i}"))).OrderBy(п => п.б).Select(п => п.дверь).ToList();
            // планировки идут по кругу со случайного места: рядом две одинаковые не стоят
            int с = (int)(Б($"план_{н}") * планы.Count);
            int шаг = 1 + (int)(Б($"шаг_{н}") * Math.Max(1, планы.Count - 1));
            while (планы.Count > 1 && НОД(шаг, планы.Count) != 1)
                шаг++;
            var квартиры = new List<КвартираГорода>();
            for (int i = 0; i < всего; i++)
            {
                double вес = Б($"уклад_{н}_{i}") * д.уклады.Values.Sum();
                string уклад = д.уклады.Keys.Last();
                foreach (var (кто, в) in д.уклады)
                {
                    if (вес < в)
                    {
                        уклад = кто;
                        break;
                    }
                    вес -= в;
                }
                квартиры.Add(new КвартираГорода(i + 1, i / 2 + 1, i % 2 == 0 ? -1 : 1, планы[(с + i * шаг) % планы.Count], двери[i], уклад,
                    двери[i] is ДверьГорода.ЗАМОК or ДверьГорода.ЖИВУТ && Б($"железо_{н}_{i}") < д.железных));
            }
            дома.Add(new ДомГорода(н, д.этажей, квартиры));
        }
        return дома;
    }

    private static int НОД(int а, int б) => б == 0 ? а : НОД(б, а % б);

    public IReadOnlyList<ДомГорода> Дома(string квартал)
        => _построено.TryGetValue(квартал, out var д) ? д : _построено[квартал] = Построить(данные, квартал, _зерно);

    public КвартираГорода? Квартира(string квартал, int дом, int номер)
        => данные.кварталы.ContainsKey(квартал) ? Дома(квартал).FirstOrDefault(x => x.номер == дом)?.квартиры.FirstOrDefault(x => x.номер == номер) : null;

    /// <summary>Почему в квартал ещё незачем: до своего дня там живут.</summary>
    public string? Нельзя(string квартал, int день)
        => данные.кварталы.TryGetValue(квартал, out var к) && день < к.с_дня ? к.рано : null;

    /// <summary>Можно ли войти: распахнута — или замок сломал герой либо отжали до него.</summary>
    public bool Открыта(string квартал, int дом, int номер) => Дверь(квартал, дом, номер) == ДверьГорода.ОТКРЫТА;

    /// <summary>Сломал ли замок герой — в этой жизни.</summary>
    public bool Сломана(string квартал, int дом, int номер) => _сломаны.Contains(Ключ(квартал, дом, номер));

    /// <summary>
    /// Станет ли герой ломать чужую дверь. До метели — никогда; в первой жизни —
    /// только в отчаянии (`NPC.desperation`, ручка «город_отчаяние»); со второй —
    /// в любой день метели.
    /// </summary>
    public static bool Можно_ломать(House h, NPC я, int прожито, РучкиПетли ручки)
        => h.day >= 1 && (прожито > 0 || я.desperation() >= ручки["город_отчаяние"]);

    /// <summary>Сколько часов на попытку этим приёмом.</summary>
    public static double Часов_ломать(House h, Приём п) => h.B["кладовая_вскрытие_часы"] * п.часы;

    /// <summary>
    /// Попытка у замка: часы уже ушли делом. Шанс — мерка взлома дома
    /// (`Взлом.шанс`), помноженная на то, как сыграл (`качество`, половина — как
    /// обычно). Бросок — от зерна, двери и счёта попыток. Удалось — дверь
    /// открыта до конца жизни.
    /// </summary>
    public bool Ломать(House h, NPC я, string квартал, int дом, int номер, Приём п, РучкиПетли ручки, double качество = 0.5)
    {
        string к = Ключ(квартал, дом, номер);
        if (_сломаны.Contains(к))
            return true;
        if (Дверь(квартал, дом, номер) != ДверьГорода.ЗАМОК)
            return false;
        int раз = _попыток[к] = _попыток.GetValueOrDefault(к) + 1;
        double шанс = Util.Clamp(Взлом.шанс(h, я, ручки, п) * (0.5 + Math.Clamp(качество, 0.0, 1.0)), 0.05, 0.95);
        if (Округа.Бросок(_зерно, $"город_замок_{к}_{раз}", я.id, h.day) >= шанс)
            return false;
        _сломаны.Add(к);
        _когда[к] = h.day;
        return true;
    }

    /// <summary>Что лежит в вещи нетронутой квартиры — от зерна и от того, кто жил.</summary>
    private Словарь<string, double> Лежало(КвартираГорода кв, string ключ, ВещьГорода вещь)
    {
        var @out = Словари.Числа();
        foreach (var (что, (от, до)) in вещь.находка)
        {
            double сколько = от + Math.Floor(Округа.Бросок(_зерно, $"город_{ключ}_{что}", "вещь", 0) * (до - от + 1));
            сколько = Math.Round(сколько * данные.множители[кв.уклад].GetValueOrDefault(что, 1.0), MidpointRounding.AwayFromZero);
            if (сколько > 0)
                @out[что] = сколько;
        }
        return @out;
    }

    /// <summary>Обыскана ли вещь; что в ней осталось — `Осталось`.</summary>
    public bool Обыскана(string ключ) => _обысканы.ContainsKey(ключ);

    /// <summary>Что лежит в обысканной вещи: не унёс или положил; не обыскивал — пусто: он не знает.</summary>
    public Словарь<string, double> Осталось(string ключ)
        => _обысканы.TryGetValue(ключ, out var о) && _день < День_растащат(ключ) ? о.Числа() : Словари.Числа();

    /// <summary>Лежит ли в обысканной вещи хоть что-нибудь — и инструмент тоже.</summary>
    public bool Лежит(string ключ) => _обысканы.TryGetValue(ключ, out var о) && !о.пусто && _день < День_растащат(ключ);

    /// <summary>
    /// Раскрыть вещь — её окошко (№ 32 27.12): что лежало, что герой оставил и что положил сам. Часы, если её
    /// ещё не обыскивали, уже ушли делом. <c>было</c> — с чем застал: пусто — и чужие всё вынесли, тоже пусто.
    /// В закрытой квартире — null.
    /// </summary>
    public (Вместилище в, Словарь<string, double> было)? Раскрыть(House h, string квартал, int дом, int номер, string комната,
                                                                  string вещь, РучкиПетли ручки)
    {
        if (!Открыта(квартал, дом, номер) || Квартира(квартал, дом, номер) is not { } кв
            || !данные.вещи.TryGetValue(вещь, out var в)
            || данные.планировки[кв.план].комнаты.FirstOrDefault(к => к.id == комната) is not { } где
            || !данные.обстановка[где.вид].Contains(вещь, StringComparer.Ordinal))
            return null;
        string ключ = Ключ(квартал, дом, номер, комната, вещь);
        if (!_обысканы.TryGetValue(ключ, out var шкаф))
        {
            _обысканы[ключ] = шкаф = new Вместилище(в.имя, ручки["шкаф_мест"], "магазин", h.day);
            if (!Унесли(ключ))
                шкаф.Добавить(Лежало(кв, ключ, в));
        }
        else if (_день >= День_растащат(ключ))
            шкаф.Опустошить();
        шкаф.Тронул(h.day);
        return (шкаф, шкаф.Числа());
    }

    /// <summary>
    /// Обыскать вещь и сразу сложить в тару всё, что влезет, — или забрать из неё оставленное.
    /// Что не влезло, лежит там же. Так обыскивает счёт вылазок; игрок выбирает сам (`Раскрыть`).
    /// </summary>
    public ОбыскВещи? Обыскать(House h, NPC я, string квартал, int дом, int номер, string комната, string вещь, РучкиПетли ручки)
    {
        if (Раскрыть(h, квартал, дом, номер, комната, вещь, ручки) is not var (шкаф, было))
            return null;
        string ключ = Ключ(квартал, дом, номер, комната, вещь);
        var унёс = Строение.В_тару(h, я, было, ручки);
        foreach (var р in унёс.Ключи)
            шкаф.Вынуть(р, унёс[р]);
        return new ОбыскВещи(данные.вещи[вещь], было, унёс, Осталось(ключ));
    }

    /// <summary>Сколько в квартире вещей, которые обыскивают.</summary>
    public int Вещей(string квартал, int дом, int номер)
        => Квартира(квартал, дом, номер) is { } кв ? данные.планировки[кв.план].комнаты.Sum(к => данные.обстановка[к.вид].Count(данные.вещи.ContainsKey)) : 0;

    /// <summary>Сколько вещей квартиры герой обыскал.</summary>
    public int Обыскано(string квартал, int дом, int номер)
        => _обысканы.Keys.Count(к => к.StartsWith(Ключ(квартал, дом, номер) + "/", StringComparison.Ordinal));

    // ------------------------------------------------------------ сохранение игры

    public JsonObject Сложить()
    {
        var обысканы = new JsonObject();
        foreach (var (к, о) in _обысканы)
            обысканы[к] = о.Сложить();
        return new JsonObject
        {
            ["сломаны"] = new JsonArray(_сломаны.Select(к => (JsonNode?)к).ToArray()),
            ["попыток"] = new JsonObject(_попыток.Select(п => KeyValuePair.Create(п.Key, (JsonNode?)п.Value))),
            ["обысканы"] = обысканы,
            ["когда"] = new JsonObject(_когда.Select(п => KeyValuePair.Create(п.Key, (JsonNode?)п.Value))),
            ["соседи"] = new JsonObject(_соседи.Select(п => KeyValuePair.Create(п.Key, (JsonNode?)new JsonArray(п.Value.день, п.Value.кто)))),
        };
    }

    /// <summary>В сейве до города его нет — город нетронут.</summary>
    public void Разложить(JsonObject? о)
    {
        _сломаны.Clear();
        _попыток.Clear();
        _обысканы.Clear();
        _когда.Clear();
        _соседи.Clear();
        _соседи_видно.Clear();
        _день = 0;
        foreach (var (к, день) in о?["когда"]?.AsObject() ?? new JsonObject())
            _когда[к] = день!.GetValue<int>();
        foreach (var (к, п) in о?["соседи"]?.AsObject() ?? new JsonObject())
            _соседи[к] = (п![0]!.GetValue<int>(), п[1]!.GetValue<string>());
        foreach (var x in о?["сломаны"]?.AsArray() ?? new JsonArray())
            _сломаны.Add(x!.GetValue<string>());
        foreach (var (к, раз) in о?["попыток"]?.AsObject() ?? new JsonObject())
            _попыток[к] = раз!.GetValue<int>();
        foreach (var (к, куча) in о?["обысканы"]?.AsObject() ?? new JsonObject())
        {
            if (куча?["вещи"] is not null)
            {
                _обысканы[к] = Вместилище.Из(куча.AsObject());
                continue;
            }
            // до 27.12 — одни числа
            var шкаф = new Вместилище(данные.вещи.GetValueOrDefault(к[(к.LastIndexOf('/') + 1)..])?.имя ?? "", 12, "магазин", 0);
            foreach (var (р, v) in куча?.AsObject() ?? new JsonObject())
                шкаф.Добавить(р, v!.GetValue<double>());
            _обысканы[к] = шкаф;
        }
    }
}
