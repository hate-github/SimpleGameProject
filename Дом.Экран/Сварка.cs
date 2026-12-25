// Железо сваркой (25.12.2026, пересмотр мини-игр, 3.4; автор: «сварка — шов по краю,
// крепость лучшая. Варить только к металлу»).
//
// Один жест: зажал у края — дуга, ведёшь вдоль, за рукой ложится шов. Быстро — тонко, можно
// пройти ещё раз; долго на месте — прожог. Пока горит дуга, на глазах маска: всё гаснет
// в зелёном стекле, видны дуга и ванна; отпустил — маска вверх, шов остывает. Электрод
// на глазах короче; огарок герой меняет сам. Срока нет.

namespace Дом.Экран;

public sealed class Сварка : Сценка
{
    public readonly Железо вид;
    /// <summary>Середины клеток шва по порядку и куда шов идёт.</summary>
    public readonly IReadOnlyList<(float x, float y, float dx, float dy)> клетки;
    /// <summary>Длина каждой клетки вдоль шва.</summary>
    public readonly IReadOnlyList<float> длины;
    /// <summary>Чей это шов: у печи линий несколько, между ними дуга не тянется.</summary>
    public readonly IReadOnlyList<int> линия;
    /// <summary>Сколько металла легло: 1 — провар, меньше — тонко, больше — наплыв.</summary>
    public readonly double[] металл;
    /// <summary>Насколько горячо: 1 — только что, 0 — остыло.</summary>
    public readonly double[] жар;
    public readonly bool[] дыра;
    /// <summary>Брызги и капли там, где дугу зажёг не у края.</summary>
    public readonly List<(float x, float y)> капли = new();

    public bool дуга { get; private set; }
    /// <summary>Маска: 0 — поднята, 1 — на глазах.</summary>
    public double маска { get; private set; }
    /// <summary>Сколько осталось от электрода и сколько ещё меняет огарок (0 — не меняет).</summary>
    public double электрод { get; private set; } = 1;
    public double меняет { get; private set; }
    /// <summary>Кончик электрода — в поле.</summary>
    public float x { get; private set; } = 0.8f;
    public float y { get; private set; } = 0.5f;

    public const float ШАГ = 0.045f;
    /// <summary>На сколько от края электрод сам ложится на шов.</summary>
    public const float К_ШВУ = 0.055f;
    /// <summary>Сколько секунд на клетку; во сколько клеток металла — прожог; с чего клетка держит.</summary>
    public const double НА_КЛЕТКУ = 0.25, ПРОЖОГ = 2.7, ДЕРЖИТ = 0.6, НАПЛЫВ = 1.8;
    public const double ЭЛЕКТРОД = 7.0, СМЕНИТЬ = 0.9, ОСТЫТЬ = 2.4, ПАУЗА = 0.9;
    public const double ЦЕНА_ДЫРЫ = 0.7, ЦЕНА_НАПЛЫВА = 0.35, ЦЕНА_КАПЛИ = 0.02;
    private const double МАСКА_ВНИЗ = 0.10, МАСКА_ВВЕРХ = 0.35;

    private double _был, _ждёт;
    private int _похвалил;
    private bool _капнул;

    public Сварка(string слово, Железо вид, int зерно, double лёгкость) : base(слово, БЕЗ_СРОКА, зерно, лёгкость)
    {
        this.вид = вид;
        var к = new List<(float, float, float, float)>();
        var чья = new List<int>();
        var дл_ = new List<float>();
        var линии = Пути(вид);
        for (int л = 0; л < линии.Count; л++)
        for (int i = 0; i + 1 < линии[л].Count; i++)
        {
            var п = линии[л];
            float дл = Расст(п[i].x, п[i].y, п[i + 1].x, п[i + 1].y), dx = (п[i + 1].x - п[i].x) / дл, dy = (п[i + 1].y - п[i].y) / дл;
            int n = Math.Max(1, (int)MathF.Round(дл / ШАГ));
            for (int j = 0; j < n; j++)
            {
                к.Add((п[i].x + dx * дл * (j + 0.5f) / n, п[i].y + dy * дл * (j + 0.5f) / n, dx, dy));
                чья.Add(л);
                дл_.Add(дл / n);
            }
        }
        (клетки, линия, длины) = (к, чья, дл_);
        (металл, жар, дыра) = (new double[к.Count], new double[к.Count], new bool[к.Count]);
    }

    /// <summary>Все швы дела: у двери и внахлёст — один, у печи — сколько есть (`ПечьНаДоске.Швы`).</summary>
    public static IReadOnlyList<IReadOnlyList<(float x, float y)>> Пути(Железо вид)
        => ПечьНаДоске.Печное(вид) ? ПечьНаДоске.Швы(вид) : new[] { Путь(вид) };

    /// <summary>Где идёт шов: у двери — по уголку вдоль краёв листа, внахлёст — где второй лист лёг на первый.</summary>
    public static IReadOnlyList<(float x, float y)> Путь(Железо вид)
    {
        var л = ЛистЖелеза.Где(вид);
        if (вид == Железо.НАХЛЁСТ)
        {
            var п = ЛистЖелеза.Первый(вид);
            return new[] { (л.x, п.y + п.в), (л.x, л.y), (п.x + п.ш, л.y) };
        }
        const float К = УГОЛОК_НА_ЛИСТЕ;
        return new[] { (л.x + К, л.y + л.в), (л.x + К, л.y + К), (л.x + л.ш - К, л.y + К), (л.x + л.ш - К, л.y + л.в) };
    }

    /// <summary>На столько полка уголка заходит на лист.</summary>
    public const float УГОЛОК_НА_ЛИСТЕ = 0.010f;

    public override string Подсказка => "зажми у края и веди вдоль шва";

    public override double сделано => Доля(Enumerable.Range(0, клетки.Count).Average(i => дыра[i] ? 1.0 : Math.Min(1, металл[i])));

    public override double качество
        => Доля(Enumerable.Range(0, клетки.Count).Average(Клетка) - ЦЕНА_КАПЛИ * капли.Count);

    private double Клетка(int i)
        => дыра[i] ? 1 - ЦЕНА_ДЫРЫ
         : металл[i] <= 1 ? металл[i]
         : 1 - ЦЕНА_НАПЛЫВА * Доля((металл[i] - НАПЛЫВ) / (ПРОЖОГ - НАПЛЫВ));

    /// <summary>Дуга шипит: громкость и высота; тонет в наплыве — ниже.</summary>
    public (double громкость, double высота)? Шипит
        => !дуга ? null : (1.0, 1.05 - 0.12 * Доля(металл[Клетка_у(_был)] / ПРОЖОГ));

    private int Клетка_у(double s) => Math.Clamp((int)s, 0, клетки.Count - 1);

    /// <summary>Ближнее место шва: где по счёту клеток, точка и как далеко.</summary>
    public (double s, float x, float y, float далеко) К_шву(float mx, float my)
    {
        (double s, float x, float y, float д) лучше = (0, 0, 0, float.MaxValue);
        for (int i = 0; i < клетки.Count; i++)
        {
            var к = клетки[i];
            float т = Math.Clamp((mx - к.x) * к.dx + (my - к.y) * к.dy, -ШАГ / 2, ШАГ / 2);
            float px = к.x + к.dx * т, py = к.y + к.dy * т, д = Расст(px, py, mx, my);
            if (д < лучше.д)
                лучше = (i + 0.5 + т / ШАГ, px, py, д);
        }
        return лучше;
    }

    protected override void Шаг(double dt, Ввод в)
    {
        for (int i = 0; i < жар.Length; i++)
            жар[i] *= Math.Exp(-dt / ОСТЫТЬ);
        var ш = К_шву(в.x, в.y);
        bool у_шва = ш.далеко <= К_ШВУ * Math.Min(1.5, лёгкость);
        (x, y) = у_шва ? (ш.x, ш.y) : (в.x, в.y);
        bool горела = дуга;
        дуга = false;
        if (меняет > 0)
        {
            меняет = Math.Max(0, меняет - dt / СМЕНИТЬ);
            if (меняет <= 0)
                электрод = 1;
        }
        else if (в.зажата && у_шва)
        {
            дуга = true;
            if (!горела)
            {
                _был = ш.s;
                Звук("дуга зажглась");
            }
            Лить(_был, ш.s, dt);
            _был = ш.s;
            электрод -= dt / ЭЛЕКТРОД;
            if (электрод <= 0.12)
            {
                (меняет, дуга) = (1, false);
                Звук("огарок");
            }
        }
        else if (в.зажата && !_капнул && !Готов && ЛистЖелеза.Где(вид).Внутри(в.x, в.y))
        {
            _капнул = true;                         // по голому листу — капля, а не шов
            капли.Add((в.x, в.y));
            Отозваться("мимо шва", в.x, в.y, Вышло.НЕ_ВЫШЛО);
            Звук("дуга зажглась");
        }
        if (!в.зажата)
            _капнул = false;
        double к = дуга ? 1 : 0;
        маска = к > маска ? Math.Min(к, маска + dt / МАСКА_ВНИЗ) : Math.Max(к, маска - dt / МАСКА_ВВЕРХ);
        if (Готов && !в.зажата)
        {
            if ((_ждёт += dt) >= ПАУЗА)
                Кончить();
        }
        else
            _ждёт = 0;
    }

    private bool Готов => Enumerable.Range(0, клетки.Count).All(i => дыра[i] || металл[i] >= ДЕРЖИТ);

    /// <summary>Металл за кадр — поровну на пройденное: дрожь кадра шов не рвёт.</summary>
    private void Лить(double от, double до, double dt)
    {
        // рывок через угол или на другой край — не шов: льёт там, где электрод
        if (Math.Abs(до - от) > 6 || линия[Клетка_у(от)] != линия[Клетка_у(до)])
            от = до;
        int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(до - от) * 4));
        for (int k = 0; k < n; k++)
        {
            double s = от + (до - от) * (k + 0.5) / n - 0.5;
            int i = (int)Math.Floor(s);
            double доля = s - i;
            int чей = линия[Клетка_у(s + 0.5)];         // на краю линии не капать на соседнюю
            if (i >= 0 && линия[i] == чей)
                Капнуть(i, (1 - доля) * dt / n / НА_КЛЕТКУ);
            if (i + 1 < клетки.Count && линия[i + 1] == чей)
                Капнуть(i + 1, доля * dt / n / НА_КЛЕТКУ);
        }
    }

    private void Капнуть(int i, double сколько)
    {
        if (i < 0 || i >= клетки.Count || сколько <= 0)
            return;
        жар[i] = 1;
        if (дыра[i])
            return;
        bool держала = металл[i] >= ДЕРЖИТ;
        металл[i] += сколько;
        if (металл[i] >= ПРОЖОГ * Math.Min(1.4, лёгкость))
        {
            дыра[i] = true;
            Отозваться("прожёг", клетки[i].x, клетки[i].y, Вышло.НЕ_ВЫШЛО);
            Звук("прожёг");
        }
        else if (!держала && металл[i] >= ДЕРЖИТ && Подвела())
        {
            // рука новичка дрогнула: капнуло рядом со швом, брызги — на руку
            капли.Add((клетки[i].x - клетки[i].dy * 0.03f * Вбок(), клетки[i].y + клетки[i].dx * 0.03f * Вбок()));
            Отозваться("капнуло", клетки[i].x, клетки[i].y, Вышло.НЕ_ВЫШЛО);
        }
        else if (!держала && металл[i] >= ДЕРЖИТ && _похвалил++ % 6 == 0)
            Отозваться(_похвалил == 1 ? "схватило" : "лёг шов", клетки[i].x, клетки[i].y, Вышло.ВЫШЛО);
    }
}
