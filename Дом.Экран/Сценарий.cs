// Пролог по сценарию автора (заметки автора 02.12.2026: «набросал небольшой
// скрипт пролога, то как игрок должен себя вести в нём; сделай пока что
// пролог отдельной кнопкой, чтобы ничего не сломать — я его буду дорабатывать
// и постепенно присылать обновления»).
//
// Поэтому сценарий — данные, а не код: `data/сценарий_пролога.json`, список
// шагов. Прислал автор новую версию — правится файл, а не узел. Здесь —
// только разбор шагов, без движка: что сейчас ждёт сценарий, какие дела он
// добавляет в колесо у какой вещи, куда ведёт ответ, — и потому весь путь
// по сценарию проверяется из консоли (раздел «сценарий пролога»). Узел
// (`ДомУзел.Сценарий.cs`) показывает мысли и окна и сообщает о том, что
// случилось в игре: пришёл домой, купил, лёг спать.
//
// Виды шагов (ключ шага — его вид; «id» — имя для переходов):
//   день       — начало дня пролога (-2, -1) или "метель"; утро этого дня
//                переводит сценарий сюда, даже если вчерашнее не доделано
//   метка      — запомнить; «если»/«если_нет» + «то» — переход по метке
//   перейти    — переход к шагу с этим id
//   цель       — строка цели наверху экрана ("" — убрать)
//   нельзя     — {"дверь": "…", "ворота": "…"}: что пока не делается и что
//                об этом думает герой; {} — снять
//   мысль      — строка героя внизу экрана, «секунд» — пауза после неё;
//                «важно»: true — печатается по буквам, а герой стоит, пока
//                не допечатана (заметки автора 03.12)
//   весть      — строка внизу, как весть игры
//   окно       — заголовок; «текст» (строка или строки), «лицо», «ответы»:
//                [{«текст», «метка», «дальше», «мысль», «часов»}]; «голос» —
//                чей бубнёж под репликой («м», «ж», «старик», «старуха»,
//                «трубка», «нет»; без него — по лицу, в звонке — трубка)
//   звонок     — звонит телефон, на экране — кто («МАМА»); ждём, пока герой
//                возьмёт трубку, дальше окна — разговор в трубке
//   отбой      — разговор кончился: телефон от уха — в карман
//   ждать      — событие игры (ниже); с «дело» и «у» — сектор в колесе
//                у вещи «у»: «часов», «мини» («ремонт»), «сделано»
//   все        — список событий, нужны все (порядок любой)
//   часы       — прожить часы героя
//   заметка    — запись в телефон (приложение «заметки»); «тихо» — без
//                строки внизу (заметка «уже была»)
//   вычеркнуть — заметку с этим текстом: сделано
//   сообщение  — сообщение в телефон, «от» — от кого
//   по_пути    — {"событие": "мысль", …}: мысль, если это случится, пока
//                ждём другого, — один раз; {} или утро — снять
//   отношение  — кто (id соседа) и «доверие» — на сколько ближе
//   звук       — запись из `звуки/` (стук, звонок…)
//   конец      — сценарий кончился, дальше — обычная игра
//
// У «ждать дело» — «даёт»: что дело меняет в доме по-настоящему (пока одно —
// «утепление»: уровень утепления своей квартиры, `Щели.Заткнуть`).
//
// Слово пророка (`data/пророк.json`) — только частями: {слово:начало},
// {слово:конец}, заглавными — {СЛОВО:начало}, {СЛОВО:конец} (заметки
// автора 03.12: старик бубнит под нос — слышна часть слова; на заборе —
// тоже часть, не успел дописать).
//
// События: дело (сектор этого шага), сон, дома, подъезд, подвал, двор,
// у_выхода, приготовил, ячейка (осмотрел ячейку в подвале), дверь:N,
// пошёл:место, дошёл:место, вернулся:место, в:место, купил:товар,
// телефон:страница (открыта в телефоне). «a|b» — любое из.

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Дом.Экран;

public sealed class Сценарий
{
    public const string ФАЙЛ = "сценарий_пролога.json";

    /// <summary>Виды шагов — закрытый список: неизвестный вид — ошибка файла,
    /// а не молча пропущенный шаг.</summary>
    public static readonly IReadOnlyList<string> ВИДЫ = new[]
    {
        "день", "метка", "если", "если_нет", "перейти", "цель", "нельзя", "по_пути",
        "мысль", "весть", "окно", "ждать", "все", "часы", "заметка", "вычеркнуть", "сообщение",
        "отношение", "звук", "звонок", "отбой", "конец",
    };

    /// <summary>Шаги, которые сценарий проходит сам, без движка.</summary>
    private static readonly HashSet<string> САМ = new(StringComparer.Ordinal)
        { "день", "метка", "если", "если_нет", "перейти", "цель", "нельзя", "по_пути" };

    /// <summary>События без хвоста и события с хвостом (до двоеточия).</summary>
    public static readonly IReadOnlySet<string> СОБЫТИЯ = new HashSet<string>(StringComparer.Ordinal)
        { "дело", "сон", "дома", "подъезд", "подвал", "двор", "у_выхода", "приготовил", "ячейка" };

    public static readonly IReadOnlySet<string> СОБЫТИЯ_С_ХВОСТОМ = new HashSet<string>(StringComparer.Ordinal)
        { "дверь", "пошёл", "дошёл", "вернулся", "в", "купил", "телефон" };

    /// <summary>Вещи, у которых бывает сектор «ждать дело» («у»): ключ —
    /// `Ключ_предмета` от имени узла мира (раздел «сценарий пролога» сверяет,
    /// что каждую ставит мир); плюс «дверь:N» и «сосед:id». Опечатка в «у»
    /// оставила бы шаг без сектора — и пролог встал бы навсегда.</summary>
    public static readonly IReadOnlySet<string> ВЕЩИ = new HashSet<string>(StringComparer.Ordinal)
    {
        "стол", "стул", "табурет", "шкаф", "тумба", "печь", "полка", "окно", "матрас",
        "холодильник", "прилавок", "своя_дверь", "выход", "ячейка",
    };

    /// <summary>Что дело шага «ждать дело» меняет в доме по-настоящему
    /// (поле «даёт»): «утепление» — уровень утепления своей квартиры.</summary>
    public static readonly IReadOnlySet<string> ДАЁТ = new HashSet<string>(StringComparer.Ordinal) { "утепление" };

    /// <summary>Подстановки слова пророка — закрытый список.</summary>
    public static readonly IReadOnlyList<string> ПОДСТАНОВКИ = new[]
        { "{слово:начало}", "{слово:конец}", "{СЛОВО:начало}", "{СЛОВО:конец}" };

    private static readonly Regex ПОДСТАНОВКА = new(@"\{[^{}]*\}");

    private readonly List<JsonObject> _шаги;
    private readonly Dictionary<string, int> _где = new(StringComparer.Ordinal);
    private readonly HashSet<string> _метки = new(StringComparer.Ordinal);
    private readonly HashSet<string> _было = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _нельзя = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _по_пути = new(StringComparer.Ordinal);
    private readonly Queue<string> _мысли_по_пути = new();

    /// <summary>Номер текущего шага.</summary>
    public int номер { get; private set; }

    /// <summary>Строка цели — последняя заданная.</summary>
    public string цель { get; private set; } = "";

    public bool кончен => номер >= _шаги.Count;

    public int шагов => _шаги.Count;

    /// <summary>Сценарий из файла; <paramref name="слово"/> — слово пророка:
    /// его части встают на место подстановок (в копию шагов — файл
    /// не меняется).</summary>
    public Сценарий(JsonObject корень, string слово)
    {
        var ошибки = Ошибки(корень);
        if (ошибки.Count > 0)
            throw new InvalidDataException($"{ФАЙЛ}: " + string.Join("; ", ошибки.Take(5)));
        if (слово.Trim().Length == 0)
            throw new InvalidDataException($"{ФАЙЛ}: слово пророка пустое — подставлять нечего");
        var шаги = (JsonArray)корень["шаги"]!.DeepClone();
        Подставить_в(шаги, слово);
        _шаги = шаги.Select(ш => (JsonObject)ш!).ToList();
        for (int i = 0; i < _шаги.Count; i++)
            if (Строка(_шаги[i], "id") is { Length: > 0 } id)
                _где[id] = i;
    }

    public static Сценарий Прочитать(string папка)
        => new(JsonNode.Parse(File.ReadAllText(Path.Combine(папка, ФАЙЛ))) as JsonObject
               ?? throw new InvalidDataException($"{ФАЙЛ}: не объект"),
               Дом.Ядро.Пророк.Прочитать(папка).слово);

    /// <summary>
    /// Слово пророка двумя частями (заметки автора 03.12.2026: «слово
    /// не должно быть законченным: старик бубнит под нос — герой слышит
    /// только часть слова; на заборе тоже только часть — не успел
    /// дописать»). Начало — первая половина, конец — последняя (у нечётного
    /// середина в обеих); целым слово не бывает ни в одной: сложить его —
    /// дело игрока.
    /// </summary>
    public static (string начало, string конец) Части(string слово)
    {
        string с = слово.Trim();
        int n = (с.Length + 1) / 2;
        return (с[..n], с[^n..]);
    }

    /// <summary>Подстановки слова в строке: строчными — {слово:…}, заглавными — {СЛОВО:…}.</summary>
    public static string Подставить(string текст, string слово)
    {
        if (текст.IndexOf('{') < 0)
            return текст;
        var (н, к) = Части(слово);
        return текст.Replace("{слово:начало}", н.ToLowerInvariant(), StringComparison.Ordinal)
                    .Replace("{слово:конец}", к.ToLowerInvariant(), StringComparison.Ordinal)
                    .Replace("{СЛОВО:начало}", н.ToUpperInvariant(), StringComparison.Ordinal)
                    .Replace("{СЛОВО:конец}", к.ToUpperInvariant(), StringComparison.Ordinal);
    }

    private static void Подставить_в(JsonNode? н, string слово)
    {
        switch (н)
        {
            case JsonObject о:
                foreach (string к in о.Select(п => п.Key).ToList())
                    if (о[к] is JsonValue з && з.TryGetValue(out string? с))
                        о[к] = Подставить(с, слово);
                    else
                        Подставить_в(о[к], слово);
                break;
            case JsonArray м:
                for (int i = 0; i < м.Count; i++)
                    if (м[i] is JsonValue з && з.TryGetValue(out string? с))
                        м[i] = Подставить(с, слово);
                    else
                        Подставить_в(м[i], слово);
                break;
        }
    }

    /// <summary>Все строки узла — вглубь.</summary>
    private static IEnumerable<string> Все_строки(JsonNode? н)
        => н switch
        {
            JsonObject о => о.SelectMany(п => Все_строки(п.Value)),
            JsonArray м => м.SelectMany(Все_строки),
            JsonValue з when з.TryGetValue(out string? с) => new[] { с },
            _ => Array.Empty<string>(),
        };

    /// <summary>Все строки шагов — после подстановок (для проверки).</summary>
    public IEnumerable<string> Строки() => _шаги.SelectMany(ш => Все_строки(ш));

    /// <summary>Вид шага — первый ключ из `ВИДЫ`, что в нём есть.</summary>
    public static string Вид(JsonObject ш) => ВИДЫ.FirstOrDefault(ш.ContainsKey) ?? "";

    public static string Строка(JsonObject ш, string ключ)
        => ш[ключ] is JsonValue з && з.TryGetValue(out string? с) ? с : "";

    public static double Число(JsonObject ш, string ключ)
        => ш[ключ] is JsonValue з && з.TryGetValue(out double ч) ? ч : 0.0;

    /// <summary>Текст окна: строка или строки — одной строкой через перевод строки.</summary>
    public static string Текст(JsonObject ш)
        => ш["текст"] switch
        {
            JsonArray м => string.Join("\n", м.Select(с => с?.GetValue<string>() ?? "")),
            JsonValue з when з.TryGetValue(out string? с) => с,
            _ => "",
        };

    /// <summary>Ответы окна; нет — один «дальше».</summary>
    public static IReadOnlyList<JsonObject> Ответы(JsonObject ш)
        => ш["ответы"] is JsonArray м && м.Count > 0
            ? м.Select(о => (JsonObject)о!).ToList()
            : new[] { new JsonObject { ["текст"] = "дальше" } };

    /// <summary>Что не так в файле: неизвестный вид, переход в никуда,
    /// событие, которого игра не шлёт, окно без текста, двойной id.</summary>
    public static List<string> Ошибки(JsonObject корень)
    {
        var плохо = new List<string>();
        if (корень["шаги"] is not JsonArray шаги || шаги.Count == 0)
        {
            плохо.Add("нет шагов");
            return плохо;
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var заметки = шаги.OfType<JsonObject>().Where(з => Вид(з) == "заметка")
                          .Select(з => Строка(з, "заметка")).ToHashSet(StringComparer.Ordinal);
        for (int i = 0; i < шаги.Count; i++)
        {
            if (шаги[i] is not JsonObject ш)
            {
                плохо.Add($"шаг {i}: не объект");
                continue;
            }
            if (Строка(ш, "id") is { Length: > 0 } id && !ids.Add(id))
                плохо.Add($"шаг {i}: id «{id}» уже был");
        }
        for (int i = 0; i < шаги.Count; i++)
        {
            if (шаги[i] is not JsonObject ш)
                continue;
            string вид = Вид(ш);
            void Куда(string куда)
            {
                if (куда.Length > 0 && !ids.Contains(куда))
                    плохо.Add($"шаг {i}: переход в «{куда}» — такого id нет");
            }
            if (Строка(ш, "даёт") is { Length: > 0 } даёт
                && (!ДАЁТ.Contains(даёт) || вид != "ждать" || Строка(ш, "ждать") != "дело"))
                плохо.Add($"шаг {i}: «даёт: {даёт}» — бывает только {string.Join(", ", ДАЁТ)} и только у «ждать дело»");
            foreach (string стр in Все_строки(ш))
                foreach (Match п in ПОДСТАНОВКА.Matches(стр))
                    if (!ПОДСТАНОВКИ.Contains(п.Value))
                        плохо.Add($"шаг {i}: подстановка «{п.Value}» неизвестна (есть: {string.Join(", ", ПОДСТАНОВКИ)})");
            if (ш.ContainsKey("важно") && (вид != "мысль" || ш["важно"] is not JsonValue вж || !вж.TryGetValue(out bool _)))
                плохо.Add($"шаг {i}: «важно» — только у мысли и только true/false");
            if (ш.ContainsKey("голос") && (вид != "окно" || !Голоса.ИЗ_ШАГА.ContainsKey(Строка(ш, "голос"))))
                плохо.Add($"шаг {i}: «голос: {Строка(ш, "голос")}» — только у окна, из: {string.Join(", ", Голоса.ИЗ_ШАГА.Keys)}");
            switch (вид)
            {
                case "":
                    плохо.Add($"шаг {i}: вид не узнан ({string.Join(", ", ш.Select(п => п.Key))})");
                    break;
                case "день":
                    string день = ш["день"]?.ToString() ?? "";
                    if (день != "метель" && !(int.TryParse(день, out int д) && д < 0))
                        плохо.Add($"шаг {i}: день «{день}» — ждём отрицательный номер или «метель»");
                    break;
                case "если" or "если_нет":
                    if (Строка(ш, "то").Length == 0)
                        плохо.Add($"шаг {i}: «{вид}» без «то»");
                    Куда(Строка(ш, "то"));
                    break;
                case "перейти":
                    Куда(Строка(ш, "перейти"));
                    if (Строка(ш, "перейти").Length == 0)
                        плохо.Add($"шаг {i}: «перейти» в пустоту");
                    break;
                case "нельзя":
                    if (ш["нельзя"] is not JsonObject)
                        плохо.Add($"шаг {i}: «нельзя» — не объект");
                    break;
                case "по_пути":
                    if (ш["по_пути"] is not JsonObject пути)
                        плохо.Add($"шаг {i}: «по_пути» — не объект");
                    else
                        foreach (var (что, мысль) in пути)
                        {
                            foreach (string с in что.Split('|'))
                                if (Событие_ошибка(с) is string о)
                                    плохо.Add($"шаг {i}: по пути — {о}");
                            if (мысль is not JsonValue зм || !зм.TryGetValue(out string? тм) || тм.Length == 0)
                                плохо.Add($"шаг {i}: по пути «{что}» — мысль пустая");
                        }
                    break;
                case "вычеркнуть":
                    if (!заметки.Contains(Строка(ш, "вычеркнуть")))
                        плохо.Add($"шаг {i}: вычеркнуть «{Строка(ш, "вычеркнуть")}» — такой заметки в файле нет");
                    break;
                case "сообщение":
                    if (Строка(ш, "сообщение").Length == 0 || Строка(ш, "от").Length == 0)
                        плохо.Add($"шаг {i}: «сообщение» без текста или без «от»");
                    break;
                case "окно":
                    if (Текст(ш).Length == 0)
                        плохо.Add($"шаг {i}: окно без текста");
                    foreach (var о in Ответы(ш))
                    {
                        if (Строка(о, "текст").Length == 0)
                            плохо.Add($"шаг {i}: ответ без текста");
                        Куда(Строка(о, "дальше"));
                    }
                    break;
                case "ждать":
                    string ждём = Строка(ш, "ждать");
                    if (ждём == "дело" && (Строка(ш, "дело").Length == 0 || Строка(ш, "у").Length == 0))
                        плохо.Add($"шаг {i}: «ждать дело» без «дело» или «у»");
                    if (ждём == "дело")
                        foreach (string у in Строка(ш, "у").Split('|'))
                            if (у.Length > 0 && !ВЕЩИ.Contains(у) && !у.StartsWith("дверь:", StringComparison.Ordinal)
                                && !у.StartsWith("сосед:", StringComparison.Ordinal))
                                плохо.Add($"шаг {i}: вещи «{у}» в мире нет (есть: {string.Join(", ", ВЕЩИ)})");
                    if (Строка(ш, "мини") is { Length: > 0 } мини && мини != "ремонт")
                        плохо.Add($"шаг {i}: мини-игра «{мини}» — есть только «ремонт»");
                    foreach (string с in ждём.Split('|'))
                        if (Событие_ошибка(с) is string о)
                            плохо.Add($"шаг {i}: {о}");
                    break;
                case "все":
                    if (ш["все"] is not JsonArray все || все.Count == 0)
                        плохо.Add($"шаг {i}: «все» — пустой список");
                    else
                        foreach (var н in все)
                            foreach (string с in (н?.GetValue<string>() ?? "").Split('|'))
                                if (Событие_ошибка(с) is string о)
                                    плохо.Add($"шаг {i}: {о}");
                    break;
                case "отношение":
                    if (Строка(ш, "отношение").Length == 0 || Число(ш, "доверие") == 0.0)
                        плохо.Add($"шаг {i}: «отношение» без соседа или доверия");
                    break;
                case "мысль" or "весть" or "заметка" or "звук":
                    if (Строка(ш, вид).Length == 0)
                        плохо.Add($"шаг {i}: «{вид}» пустая");
                    break;
                case "часы":
                    if (Число(ш, "часы") <= 0)
                        плохо.Add($"шаг {i}: «часы» не больше нуля");
                    break;
                case "звонок":
                    if (Строка(ш, "звонок").Length == 0)
                        плохо.Add($"шаг {i}: «звонок» — кто звонит?");
                    break;
            }
        }
        плохо.AddRange(Звонки_ошибки(шаги));
        return плохо;
    }

    /// <summary>
    /// Звонок — до отбоя только окна и переходы: герой с телефоном у уха
    /// не ходит, не ждёт дела и не думает вслух. Отбой — только после звонка.
    /// Проверяется по порядку файла; ветки внутри разговора — переходами
    /// между окнами того же звонка.
    /// </summary>
    private static IEnumerable<string> Звонки_ошибки(JsonArray шаги)
    {
        int? звонок = null;
        for (int i = 0; i < шаги.Count; i++)
        {
            if (шаги[i] is not JsonObject ш)
                continue;
            string вид = Вид(ш);
            if (вид == "звонок")
            {
                if (звонок is int был)
                    yield return $"шаг {i}: звонок посреди звонка (шаг {был}) — сперва «отбой»";
                звонок = i;
            }
            else if (вид == "отбой")
            {
                if (звонок is null)
                    yield return $"шаг {i}: «отбой» без звонка";
                звонок = null;
            }
            else if (звонок is int был && вид is not ("окно" or "метка" or "если" or "если_нет" or "перейти"))
                yield return $"шаг {i}: «{вид}» посреди звонка (шаг {был}) — до «отбоя» только окна";
        }
        if (звонок is int последний)
            yield return $"шаг {последний}: звонок без «отбоя»";
    }

    /// <summary>Шлёт ли игра такое событие.</summary>
    private static string? Событие_ошибка(string с)
    {
        int д = с.IndexOf(':');
        if (д < 0)
            return СОБЫТИЯ.Contains(с) ? null : $"событие «{с}» игра не шлёт";
        return СОБЫТИЯ_С_ХВОСТОМ.Contains(с[..д]) && д < с.Length - 1 ? null : $"событие «{с}» игра не шлёт";
    }

    public bool Есть(string метка) => _метки.Contains(метка);

    public void Метка(string метка) => _метки.Add(метка);

    /// <summary>Что пока нельзя («дверь», «ворота») — мысль героя об этом, или null.</summary>
    public string? Нельзя(string что) => _нельзя.TryGetValue(что, out var т) ? т : null;

    /// <summary>Мысль по пути, которую пора сказать (шаг «по_пути»), или null.</summary>
    public string? Мысль_по_пути() => _мысли_по_пути.TryDequeue(out var м) ? м : null;

    /// <summary>Ждёт ли текущий шаг этого события (сна, например).</summary>
    public bool Ждёт(string что)
        => Шаг() is { } ш && Вид(ш) == "ждать" && Подходит(Строка(ш, "ждать"), что);

    /// <summary>
    /// Текущий шаг, который делает движок: свои шаги (метки, цели, переходы,
    /// начало дня) сценарий проходит сам. Кончился — null.
    /// </summary>
    public JsonObject? Шаг()
    {
        for (int n = 0; n < 10_000 && !кончен; n++)
        {
            var ш = _шаги[номер];
            string вид = Вид(ш);
            if (!САМ.Contains(вид))
                return ш;
            switch (вид)
            {
                case "метка":
                    _метки.Add(Строка(ш, "метка"));
                    break;
                case "цель":
                    цель = Строка(ш, "цель");
                    break;
                case "нельзя":
                    _нельзя.Clear();
                    foreach (var (что, мысль) in (JsonObject)ш["нельзя"]!)
                        _нельзя[что] = мысль?.GetValue<string>() ?? "";
                    break;
                case "по_пути":
                    _по_пути.Clear();
                    foreach (var (что, мысль) in (JsonObject)ш["по_пути"]!)
                        _по_пути[что] = мысль?.GetValue<string>() ?? "";
                    break;
                case "если" or "если_нет":
                    if (Есть(Строка(ш, "если").Length > 0 ? Строка(ш, "если") : Строка(ш, "если_нет")) == (вид == "если"))
                    {
                        Перейти(Строка(ш, "то"));
                        continue;
                    }
                    break;
                case "перейти":
                    Перейти(Строка(ш, "перейти"));
                    continue;
            }
            номер++;
        }
        return null;
    }

    /// <summary>Шаг сделан — к следующему.</summary>
    public void Дальше()
    {
        номер++;
        _было.Clear();
    }

    public void Перейти(string id)
    {
        номер = _где[id];
        _было.Clear();
    }

    /// <summary>Подходит ли событие к ожиданию: «a|b» — любое из.</summary>
    public static bool Подходит(string ждём, string что)
        => ждём.Split('|').Any(в => string.Equals(в, что, StringComparison.Ordinal));

    /// <summary>
    /// В игре случилось <paramref name="что"/>. Ждал этого текущий шаг —
    /// он пройден (true). Сектор шага «ждать дело» шлёт «дело:имя».
    /// </summary>
    public bool Событие(string что)
    {
        var шаг = Шаг();
        // мысль по пути — один раз, чего бы ни ждал шаг
        foreach (string ключ in _по_пути.Keys.ToList())
            if (Подходит(ключ, что))
            {
                _мысли_по_пути.Enqueue(_по_пути[ключ]);
                _по_пути.Remove(ключ);
            }
        if (шаг is not { } ш)
            return false;
        switch (Вид(ш))
        {
            case "ждать":
                string ждём = Строка(ш, "ждать");
                bool да = ждём == "дело"
                    ? что == "дело:" + Строка(ш, "дело")
                    : Подходит(ждём, что);
                if (!да)
                    return false;
                Дальше();
                return true;
            case "все":
                var надо = ((JsonArray)ш["все"]!).Select(н => н!.GetValue<string>()).ToList();
                foreach (string н in надо)
                    if (Подходит(н, что))
                        _было.Add(н);
                if (!надо.All(_было.Contains))
                    return false;
                Дальше();
                return true;
        }
        return false;
    }

    /// <summary>Сколько из нужных событий шага «все» уже было.</summary>
    public (int было, int надо) Сделано_из()
        => Шаг() is { } ш && Вид(ш) == "все" ? (_было.Count, ((JsonArray)ш["все"]!).Count) : (0, 0);

    /// <summary>
    /// Наступило утро дня <paramref name="день"/> («-1», «метель»): сценарий
    /// встаёт на начало этого дня, если ещё до него не дошёл, — несделанное
    /// вчера остаётся несделанным (лёг спать — день кончился). Назад
    /// не переводит никогда.
    /// </summary>
    public void Утро(string день)
    {
        for (int i = номер; i < _шаги.Count; i++)
            if (Вид(_шаги[i]) == "день" && _шаги[i]["день"]?.ToString() == день)
            {
                номер = i;
                _было.Clear();
                _по_пути.Clear();       // мысли по пути — того дня
                _мысли_по_пути.Clear();
                return;
            }
    }

    /// <summary>Сектор, который сценарий добавляет в колесо у вещи
    /// <paramref name="у"/> (ключ вещи — `Ключ_предмета`), или null.</summary>
    public (string дело, string что_это)? Дело(string у)
    {
        if (у.Length == 0 || Шаг() is not { } ш || Вид(ш) != "ждать" || Строка(ш, "ждать") != "дело")
            return null;
        return Подходит(Строка(ш, "у"), у) ? (Строка(ш, "дело"), Строка(ш, "что_это")) : null;
    }

    /// <summary>Ответ <paramref name="i"/> в окне текущего шага: метка, переход;
    /// что подумать и сколько часов прожить — зовущему.</summary>
    public (string? мысль, double часов) Ответить(int i)
    {
        if (Шаг() is not { } ш || Вид(ш) != "окно")
            return (null, 0.0);
        var о = Ответы(ш)[Math.Clamp(i, 0, Ответы(ш).Count - 1)];
        if (Строка(о, "метка") is { Length: > 0 } м)
            _метки.Add(м);
        if (Строка(о, "дальше") is { Length: > 0 } д)
            Перейти(д);
        else
            Дальше();
        string мысль = Строка(о, "мысль");
        return (мысль.Length > 0 ? мысль : null, Число(о, "часов"));
    }

    /// <summary>
    /// Ключ вещи по имени узла: «вещь_матрас_3» — «матрас», «дрова_стол» —
    /// «стол», «холодильник_дверца» — «холодильник», «сугроб12» — «сугроб».
    /// </summary>
    public static string Ключ_предмета(string имя)
    {
        var ч = имя.Split('_');
        string к = ч[0] is "вещь" or "дрова" && ч.Length > 1 ? ч[1] : ч[0];
        return к.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
    }
}
