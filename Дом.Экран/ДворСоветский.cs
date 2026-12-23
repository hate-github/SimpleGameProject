// Советский двор (23.12.2026; автор: «для остального мира должен быть сеттинг
// пост советского пространства») — правила без движка: какой высоты снег у вала
// вокруг двора (`ВалСнега`), где у дальнего дома окна, балконы и какие из окон
// горят (`Панелька`), какие вещи двора зовутся как (`ДворВещи`). Ставит всё это
// `Мир.ДворСоветский.cs` и `Мир.События.cs`.

using Дом.Ядро;

namespace Дом.Экран;

/// <summary>
/// Вал вокруг двора. В сцене он — коробки «снег_вал…», и твёрдость по-прежнему
/// их; видно же снег, который намело: над каждой коробкой покатый горб, рядом
/// стоящие сливаются. Высота — функция места, без броска.
/// </summary>
public static class ВалСнега
{
    /// <summary>На столько метров горб сходит в землю от середины коробки к краю
    /// и дальше; начинается внутри коробки, чтобы о твёрдое не упирались посреди пустого.</summary>
    public const double ВНУТРЬ = 0.5, НАРУЖУ = 1.1;

    /// <summary>Коробка: середина, полуразмеры и верх над землёй.</summary>
    public readonly record struct Горб(double x, double z, double hx, double hz, double верх);

    /// <summary>Высота одного горба в точке.</summary>
    public static double Один(Горб г, double x, double z)
    {
        double dx = Math.Max(0, Math.Abs(x - г.x) - (г.hx - ВНУТРЬ)), dz = Math.Max(0, Math.Abs(z - г.z) - (г.hz - ВНУТРЬ));
        double t = 1 - Math.Sqrt(dx * dx + dz * dz) / (ВНУТРЬ + НАРУЖУ);
        return t <= 0 ? 0 : г.верх * t * t * (3 - 2 * t);
    }

    /// <summary>Рябь на гребне: снег не плита.</summary>
    public static double Рябь(double x, double z)
        => 1 + 0.10 * Math.Sin(1.7 * x + 0.6 * z) + 0.07 * Math.Sin(3.9 * z - 1.1 * x) + 0.04 * Math.Sin(6.3 * x + 4.7 * z);

    /// <summary>Высота вала: самый высокий из горбов, с рябью.</summary>
    public static double Высота(IEnumerable<Горб> горбы, double x, double z)
    {
        double h = 0;
        foreach (var г in горбы)
            h = Math.Max(h, Один(г, x, z));
        return h * Рябь(x, z);
    }

    /// <summary>Тропинка от подъезда к проезду видна, пока её не занесло: до метели —
    /// целиком, с ростом сугробов гаснет, к третьему дню метели её нет.</summary>
    public static double Тропинка(double рост_сугробов) => Math.Clamp(1 - (рост_сугробов - 0.35) / 0.6, 0, 1);
}

/// <summary>Дальний дом: окна по этажам и сторонам, балконы, огни.</summary>
public static class Панелька
{
    /// <summary>Вид стены: шаг панели, размер окна, низ окна над полом, через сколько
    /// панелей балкон (0 — нет), окна в торцах, доля горящих.</summary>
    public readonly record struct Вид(string имя, double шаг, double ширина, double высота, double низ,
                                      int балкон, bool торцы, double горит);

    public static readonly Вид ПАНЕЛЬ = new("панель", 3.2, 1.5, 1.4, 0.9, 3, false, 0.45);
    public static readonly Вид ШКОЛА = new("школа", 3.0, 2.3, 1.7, 0.7, 0, true, 0.12);
    public static readonly Вид КОТЕЛЬНАЯ = new("котельная", 3.2, 1.5, 1.9, 0.6, 0, true, 0.35);

    public static Вид Какой(string место) => место switch
    {
        "школа" => ШКОЛА,
        "котельная" => КОТЕЛЬНАЯ,
        _ => ПАНЕЛЬ,
    };

    /// <summary>Сторона дома: 0 — перед (+Z), 1 — зад (−Z), 2 и 3 — торцы (+X, −X);
    /// `u` — от середины стороны, `v` — низ окна от земли; `тон` — чем светит:
    /// 0 — лампа, 1 — люстра потеплее, 2 — телевизор.</summary>
    public readonly record struct Окно(int сторона, double u, double v, int этаж, bool горит, int тон);
    public readonly record struct Балкон(int сторона, double u, int этаж);

    /// <summary>Панелей вдоль стороны.</summary>
    public static int Панелей(Вид в, double длина) => Math.Max(1, (int)Math.Floor(длина / в.шаг + 1e-6));

    public static (List<Окно> окна, List<Балкон> балконы) План(string место, double ширина, double высота, double глубина, double этаж)
    {
        var в = Какой(место);
        var окна = new List<Окно>();
        var балконы = new List<Балкон>();
        // своё зерно от имени: string.GetHashCode в .NET меняется от запуска к запуску
        int зерно = 17;
        foreach (char c in место)
            зерно = unchecked(зерно * 31 + c);
        var кость = new Random(зерно);
        int этажей = Math.Max(1, (int)(высота / этаж));
        for (int с = 0; с < 4; с++)
        {
            if (с >= 2 && !в.торцы)
                continue;                                  // глухой торец, как у всякой панельки
            double длина = с < 2 ? ширина : глубина;
            int n = Панелей(в, длина);
            for (int э = 0; э < этажей; э++)
                for (int i = 0; i < n; i++)
                {
                    double u = (i - (n - 1) / 2.0) * в.шаг;
                    bool горит = кость.NextDouble() < в.горит;
                    double т = кость.NextDouble();
                    окна.Add(new Окно(с, u, э * этаж + в.низ, э, горит, т < 0.62 ? 0 : т < 0.85 ? 1 : 2));
                    if (в.балкон > 0 && э > 0 && i % в.балкон == 1)
                        балконы.Add(new Балкон(с, u, э));
                }
        }
        return (окна, балконы);
    }
}

/// <summary>Вещи двора: ключ — начало гнезда «двор_…» и имя под прицелом. Что герой
/// о них думает — `data/голос.json`, повод «двор_…». Заборы, трубы и столбы —
/// декорация: о них он не говорит.</summary>
public static class ДворВещи
{
    public static readonly IReadOnlyDictionary<string, string> ИМЕНА = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["ракета"] = "ракета", ["песочница"] = "песочница с грибком", ["ковровыбивалка"] = "ковровыбивалка",
        ["верёвки"] = "бельевые верёвки", ["покрышки"] = "клумба из покрышек", ["мусорка"] = "мусорные баки",
        ["голубятня"] = "голубятня",
    };

    public static string Повод(string вещь) => "двор_" + вещь;
}
