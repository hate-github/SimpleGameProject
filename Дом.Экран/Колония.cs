// Колония (23.12.2026, истинная концовка; замысел автора): заключённых дорого
// содержать, и бизнес подключает их к виртуальной реальности — прожитое уходит
// датасетом для нейросети. Герой открыл глаза в капсуле №12: палата, коридор
// из одиннадцати таких же, пост в конце. Глаз — ИИ-агент — говорит с монитора.
//
// Здесь — слова (`data/колония.json`) и план: где какая палата, что показывает
// её экран, где герой что замечает. Комнаты — `Дом.Годот/Колония3D.cs`, ход —
// `ДомУзел.Колония.cs`. Отделка своя, здешняя: кафель, масляная краска,
// линолеум, лампы — ни чужих названий, ни чужих значков.

using System.Text.Json.Nodes;

namespace Дом.Экран;

/// <summary>Палата вдоль коридора: номер, по какую сторону (−1 слева, если идти
/// к посту), где её середина по коридору и что показывает экран.</summary>
public sealed record Палата(int номер, int сторона, float z, string экран);

public sealed class Колония
{
    public const string ФАЙЛ = "колония.json";

    public static readonly IReadOnlySet<string> ДЕЛА = new HashSet<string>(StringComparer.Ordinal)
        { "лежит", "крышка", "встать", "рука", "ходить", "экран", "глаз", "люди", "стул", "отвёл", "смотрит", "выбор",
          "лёг", "крышка_вниз", "домой", "у_двери", "наружу" };
    public static readonly IReadOnlySet<string> СОБЫТИЯ = new HashSet<string>(StringComparer.Ordinal);
    public static readonly IReadOnlySet<string> МЕТКИ = new HashSet<string>(StringComparer.Ordinal) { "правда" };
    public static readonly IReadOnlyList<string> СЦЕНЫ = new[] { "палата", "старик", "пост", "лечь", "уйти" };

    private static readonly СловаШагов СЛОВА = new(ФАЙЛ, ДЕЛА, СОБЫТИЯ, МЕТКИ);

    private readonly Dictionary<string, IReadOnlyList<ШагЗала>> _сцены = new(StringComparer.Ordinal);
    public IReadOnlyDictionary<string, string> мысли { get; }
    public string дома { get; }
    /// <summary>Продолжил жизнь после двери: первая мысль у своей постели.</summary>
    public string после_двери { get; }
    public IReadOnlyList<string> титры { get; }
    public string последняя { get; }

    public Колония(JsonObject о)
    {
        foreach (string с in СЦЕНЫ)
            _сцены[с] = СЛОВА.Шаги(о[с]!.AsArray());
        мысли = о["мысли"]!.AsObject().ToDictionary(п => п.Key, п => п.Value!.GetValue<string>(), StringComparer.Ordinal);
        дома = о["дома"]!.GetValue<string>();
        после_двери = о["после_двери"]!.GetValue<string>();
        титры = о["титры"]!.AsArray().Select(x => x!.GetValue<string>()).ToList();
        последняя = о["последняя"]!.GetValue<string>();
    }

    public static Колония Прочитать(string папка)
        => new(JsonNode.Parse(File.ReadAllText(Path.Combine(папка, ФАЙЛ)))!.AsObject());

    public IReadOnlyList<ШагЗала> Шаги(string сцена) => _сцены[сцена];

    public ХодЗала Ход(string сцена, IEnumerable<string> метки, string пол)
        => new(_сцены[сцена], new HashSet<string>(метки, StringComparer.Ordinal), пол);

    // ------------------------------------------------------------------ план

    /// <summary>Коридор — от двери палаты №12 (0) до двери поста, м; ширина и высота.</summary>
    public const float КОРИДОР = 22.8f, ШИРИНА = 2.6f, ВЫСОТА = 2.8f;
    /// <summary>Палата вдоль коридора и вглубь, м.</summary>
    public const float ПАЛАТА = 3.8f, ВГЛУБЬ = 3.4f;

    /// <summary>По дороге к посту номера убывают: одиннадцатая рядом, первая —
    /// у самого поста. Шестое место слева — глухая дверь.</summary>
    public static readonly IReadOnlyList<Палата> ПАЛАТЫ = new[]
    {
        new Палата(11, 1, Середина(0), "очередь"), new Палата(10, -1, Середина(0), "пожар"),
        new Палата(9, 1, Середина(1), "класс"), new Палата(8, -1, Середина(1), "лестница"),
        new Палата(7, 1, Середина(2), "дорога"), new Палата(6, -1, Середина(2), "пусто"),
        new Палата(5, 1, Середина(3), "лифт"), new Палата(4, -1, Середина(3), "телефон"),
        new Палата(3, 1, Середина(4), "поле"), new Палата(2, -1, Середина(4), "помехи"),
        new Палата(1, 1, Середина(5), "метель"),
    };
    public const int СТАРИК = 1, ПУСТАЯ = 6, СВОЯ = 12;

    private static float Середина(int место) => -(место + 0.5f) * ПАЛАТА;

    /// <summary>В какое окно герой заглянул: стоит напротив и смотрит туда;
    /// null — идёт мимо. <paramref name="взгляд_x"/> — куда смотрит поперёк.</summary>
    public static Палата? Заглянул(float x, float z, float взгляд_x)
        => MathF.Abs(взгляд_x) < 0.55f || MathF.Abs(x) > ШИРИНА / 2 ? null
            : ПАЛАТЫ.FirstOrDefault(п => п.сторона == MathF.Sign(взгляд_x) && MathF.Abs(z - п.z) < 1.15f);

    /// <summary>Сколько раз прожил — словами: цифр глаз не говорит.</summary>
    public static string Раз(int n)
    {
        n = Math.Max(1, n);
        if (n >= 100)
            return "столько раз, что я сбился";
        string[] до = { "", "один", "два", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять", "десять", "одиннадцать",
                        "двенадцать", "тринадцать", "четырнадцать", "пятнадцать", "шестнадцать", "семнадцать", "восемнадцать", "девятнадцать" };
        string[] десятки = { "", "", "двадцать", "тридцать", "сорок", "пятьдесят", "шестьдесят", "семьдесят", "восемьдесят", "девяносто" };
        string слово = n < 20 ? до[n] : (десятки[n / 10] + " " + до[n % 10]).Trim();
        return слово + (n % 10 is >= 2 and <= 4 && n / 10 != 1 ? " раза" : " раз");
    }

    public static string С_числом(string текст, int жизней) => текст.Replace("{раз}", Раз(жизней), StringComparison.Ordinal);
}
