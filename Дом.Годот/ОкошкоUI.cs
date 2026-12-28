// Окошко, в котором лежат вещи (27.12.2026, замечание автора № 4): полка с досками, холодильник,
// пакет, сумка, рюкзак — нарисованы тушью, как всё в игре, а карман вне времени — дыра, по краю
// которой бежит холодный свет. Внутри — ячейки (`ВещицаUI`), сверху имя, снизу засечки: сколько
// занято и сколько влезет. Что лежит, решает `Дом.Экран.Окошки`.

using Godot;
using Дом.Экран;
using Дом.Ядро;

namespace Дом.Годот;

public partial class ОкошкоUI : Control
{
    /// <summary>Чем нарисовано.</summary>
    public enum Вид { ПОЛКА, ХОЛОДИЛЬНИК, ПАКЕТ, СУМКА, РЮКЗАК, КАРМАН, ПРИ_СЕБЕ }

    private static readonly Color ТУШЬ = new("#0b0a09");
    private static readonly Color ХОЛОД = new("#a9c2ff");

    public Лежит где { get; private set; }
    public Вид вид { get; private set; }

    /// <summary>Можно ли бросить сюда эту ячейку, и что сделать, если бросили.</summary>
    public System.Func<ВещицаUI, bool> Примет { get; set; } = _ => false;
    public System.Action<ВещицаUI> Бросили { get; set; } = _ => { };

    private readonly ScrollContainer _лист;
    private readonly РядамиUI _ряды;
    private string _имя = "", _занято = "";
    private (int клеток, float закрашено) _засечки;
    private bool _над;                              // над окошком несут то, что сюда ляжет
    private float _t;

    public ОкошкоUI() : this(Лежит.ТАРА) { }

    public ОкошкоUI(Лежит где)
    {
        this.где = где;
        MouseFilter = MouseFilterEnum.Pass;
        _лист = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            MouseFilter = MouseFilterEnum.Pass,
        };
        AddChild(_лист);
        _ряды = new РядамиUI { MouseFilter = MouseFilterEnum.Pass, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _лист.AddChild(_ряды);
        Resized += Уложить;
        MouseExited += () => Над(false);
    }

    /// <summary>Показать: чем нарисовано, как зовётся, сколько занято (пусто — места не считают) и что внутри.</summary>
    public void Показать(Вид вид, string имя, string занято, (int, float) засечки, IReadOnlyList<ВещицаUI> ячейки)
    {
        (this.вид, _имя, _занято, _засечки) = (вид, имя, занято, засечки);
        _ряды.Доски = вид is Вид.ПОЛКА ? new Color("#5a3d24") : вид is Вид.ХОЛОДИЛЬНИК ? new Color("#7f8b8a") : null;
        foreach (var у in _ряды.GetChildren())
        {
            _ряды.RemoveChild(у);
            у.QueueFree();
        }
        foreach (var я in ячейки)
            _ряды.AddChild(я);
        SetProcess(вид == Вид.КАРМАН);
        Уложить();
    }

    /// <summary>Поля: где внутри рисунка лежат ячейки.</summary>
    private Rect2 Нутро()
    {
        float ш = Size.X, в = Size.Y;
        return вид switch
        {
            Вид.РЮКЗАК => new Rect2(36, 142, ш - 72, в - 142 - 44),
            Вид.СУМКА => new Rect2(34, 128, ш - 68, в - 128 - 44),
            Вид.ПАКЕТ => new Rect2(32, 122, ш - 64, в - 122 - 44),
            Вид.КАРМАН => new Rect2(44, 78, ш - 88, в - 78 - 62),
            Вид.ПРИ_СЕБЕ => new Rect2(14, 32, ш - 28, в - 40),
            _ => new Rect2(26, 52, ш - 52, в - 52 - 46),
        };
    }

    private void Уложить()
    {
        var н = Нутро();
        _лист.Position = н.Position;
        _лист.Size = н.Size;
        _ряды.Ширина = н.Size.X - 8;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        // карман переливается — пятнадцать раз в секунду; прочие стоят: им хватает раза в пятую долю, чтобы
        // догнать счёт вещей (навели, бросили — перерисуют сразу)
        int было = (int)(_t * (вид == Вид.КАРМАН ? 15f : 5f));
        _t += (float)delta;
        if ((int)(_t * (вид == Вид.КАРМАН ? 15f : 5f)) != было)
            QueueRedraw();
    }

    // ------------------------------------------------------------ перетащить

    private void Над(bool да)
    {
        if (_над == да)
            return;
        _над = да;
        QueueRedraw();
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        bool да = data.AsGodotObject() is ВещицаUI в && Примет(в);
        Над(да);
        return да;
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        Над(false);
        if (data.AsGodotObject() is ВещицаUI в)
            Бросили(в);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd)
            Над(false);
    }

    // ------------------------------------------------------------ рисунок

    public override void _Draw()
    {
        if (Size.X < 40 || Size.Y < 40)
            return;
        switch (вид)
        {
            case Вид.РЮКЗАК: Рюкзак(); break;
            case Вид.СУМКА: Сумка(); break;
            case Вид.ПАКЕТ: Пакет(); break;
            case Вид.КАРМАН: Карман_(); break;
            case Вид.ПРИ_СЕБЕ: При_себе(); break;
            default: Полка(); break;
        }
    }

    private void Имя(Vector2 где, int кегль, Color цвет, HorizontalAlignment как = HorizontalAlignment.Center, float ширина = -1)
    {
        var ф = Стиль.Буквы;
        DrawString(ф, где, _имя, как, ширина < 0 ? Size.X : ширина, кегль, цвет);
    }

    /// <summary>Засечки и «3,5 из 8» — внизу окошка.</summary>
    private void Засечки(float y, Color цвет, Color пусто)
    {
        if (_засечки.клеток <= 0)
            return;
        const float КЛЕТКА = 13, ЧЕРЕЗ = 5;
        var ф = Стиль.Буквы;
        float слова = ф.GetStringSize(_занято, HorizontalAlignment.Left, -1, 17).X;
        float x = (Size.X - _засечки.клеток * (КЛЕТКА + ЧЕРЕЗ) - 10 - слова) / 2;
        for (int i = 0; i < _засечки.клеток; i++, x += КЛЕТКА + ЧЕРЕЗ)
        {
            // клетка от руки: чуть косая, у каждой по-своему
            float к = (Рвань(i * 1.7f) - 0.5f) * 3;
            var т = new[] { new Vector2(x + к, y), new Vector2(x + КЛЕТКА + к * 0.4f, y + 1), new Vector2(x + КЛЕТКА - к, y + КЛЕТКА), new Vector2(x - к * 0.5f, y + КЛЕТКА - 1) };
            this.Фигура(т, пусто);
            float доля = Mathf.Clamp(_засечки.закрашено - i, 0f, 1f);
            if (доля > 0.02f)
                this.Фигура(new[] { т[0].Lerp(т[3], 1 - доля), т[1].Lerp(т[2], 1 - доля), т[2], т[3] }, цвет);
            this.Ломаная(new[] { т[0], т[1], т[2], т[3], т[0] }, вид == Вид.КАРМАН ? ХОЛОД with { A = 0.55f } : ТУШЬ, 1.6f);
        }
        DrawString(ф, new Vector2(x + 10, y + КЛЕТКА), _занято, HorizontalAlignment.Left, -1, 17, цвет);
    }

    private static float Рвань(float t) => КрайТуши.Рвань(t, 11);

    /// <summary>Ломаную — чуть живой рукой, скруглённую по углам.</summary>
    private static Vector2[] Рукой(IReadOnlyList<(float x, float y, float скругл)> углы, float дрожь = 1.6f, int зерно = 3)
    {
        var т = new List<Vector2>();
        int n = углы.Count;
        for (int i = 0; i < n; i++)
        {
            var (x, y, r) = углы[i];
            var тут = new Vector2(x, y);
            var до = new Vector2(углы[(i + n - 1) % n].x, углы[(i + n - 1) % n].y);
            var после = new Vector2(углы[(i + 1) % n].x, углы[(i + 1) % n].y);
            var a = тут + (до - тут).Normalized() * r;
            var b = тут + (после - тут).Normalized() * r;
            int шагов = r < 8 ? 1 : 7;             // малый угол — одной точкой: на семи дрожь завязала бы узел
            for (int k = 0; k < шагов; k++)
            {
                float s = шагов == 1 ? 0.5f : k / (float)(шагов - 1);
                т.Add(шагов == 1 ? тут : a.Lerp(тут, s).Lerp(тут.Lerp(b, s), s));
            }
            // прямая — с узлами: на них рука и дрожит
            var конец = после + (тут - после).Normalized() * углы[(i + 1) % n].скругл;
            float длина = (конец - b).Length();
            for (float d = 46; d < длина - 20; d += 46)
                т.Add(b.Lerp(конец, d / длина));
        }
        for (int i = 0; i < т.Count; i++)
            т[i] += new Vector2(КрайТуши.Рвань(i * 0.83f, зерно) - 0.5f, КрайТуши.Рвань(i * 0.71f, зерно + 9) - 0.5f) * 2 * дрожь;
        return т.ToArray();
    }

    private void Обвести(Vector2[] т, float толщина, Color? цвет = null)
        => this.Ломаная(т.Append(т[0]).ToArray(), цвет ?? ТУШЬ, толщина);

    /// <summary>Штриховка наискось в прямоугольнике, что внутри рисунка: тень тушью.</summary>
    private void Штрихи(Rect2 р, float через, float длина, float прозрачно = 0.34f)
    {
        for (float d = 0; d < р.Size.X + р.Size.Y; d += через)
        {
            var a = new Vector2(р.Position.X + Mathf.Min(d, р.Size.X), р.Position.Y + Mathf.Max(0, d - р.Size.X));
            float есть = Mathf.Min(длина * (0.6f + 0.7f * Рвань(d * 0.09f)), Mathf.Min(a.X - р.Position.X, р.End.Y - a.Y));
            if (есть > 4)
                DrawLine(a, a + new Vector2(-есть, есть), ТУШЬ with { A = прозрачно }, 1.7f, true);
        }
    }

    private void Рюкзак()
    {
        float ш = Size.X, в = Size.Y;
        Color брезент = new("#6d7148"), тёмный = new("#50552f"), кожа = new("#7a4c2a");
        // петля
        this.Дуга(new Vector2(ш / 2, 30), 26, Mathf.Pi, Mathf.Tau, 18, ТУШЬ, 13);
        this.Дуга(new Vector2(ш / 2, 30), 26, Mathf.Pi, Mathf.Tau, 18, кожа, 6);
        // боковые карманы
        foreach (bool лево in new[] { true, false })
        {
            float x = лево ? 2 : ш - 38;
            var б = Рукой(new[] { (x, в * 0.50f, 14f), (x + 36, в * 0.50f, 14f), (x + 36, в - 34, 14f), (x, в - 34, 14f) }, 1.4f, лево ? 5 : 8);
            this.Фигура(б, тёмный);
            Обвести(б, 5);
            DrawLine(new Vector2(x + 3, в * 0.50f + 26), new Vector2(x + 33, в * 0.50f + 26), ТУШЬ, 3, true);
        }
        var тело = Рукой(new[] { (22f, 34f, 58f), (ш - 22, 34f, 58f), (ш - 16, в - 6, 30f), (16f, в - 6, 30f) });
        this.Фигура(тело, брезент);
        // тёмное нутро под вещами
        var н = Нутро().Grow(6);
        this.Фигура(Рукой(new[] { (н.Position.X, н.Position.Y, 12f), (н.End.X, н.Position.Y, 12f), (н.End.X, н.End.Y, 16f), (н.Position.X, н.End.Y, 16f) }, 1.2f, 21), тёмный.Darkened(0.35f));
        Штрихи(new Rect2(ш - 74, в - 96, 56, 84), 7, 26);
        Обвести(тело, _над ? 8 : 6, _над ? Стиль.КРАСНОЕ : null);
        // клапан
        var клапан = Рукой(new[] { (18f, 30f, 44f), (ш - 18, 30f, 44f), (ш - 26, 106f, 22f), (ш * 0.5f, 116f, 90f), (26f, 106f, 22f) }, 1.4f, 13);
        this.Фигура(клапан, new Color("#7c8052"));
        for (float x = 60; x < ш - 60; x += 9)
            DrawLine(new Vector2(x + 8, 88), new Vector2(x, 96 + 5 * Рвань(x * 0.05f)), ТУШЬ with { A = 0.3f }, 1.6f, true);
        Обвести(клапан, 5);
        // ремни с пряжками
        foreach (float x in new[] { ш * 0.21f, ш * 0.79f })
        {
            var р = Рукой(new[] { (x - 10, 74f, 3f), (x + 10, 74f, 3f), (x + 9, 132f, 6f), (x - 9, 132f, 6f) }, 0.8f, 17);
            this.Фигура(р, кожа);
            Обвести(р, 3.4f);
            DrawRect(new Rect2(x - 14, 98, 28, 17), new Color("#c9b98a"), false, 4);
            DrawRect(new Rect2(x - 16, 96, 32, 21), ТУШЬ, false, 1.6f);
        }
        Имя(new Vector2(0, 76), 30, Стиль.СВЕТЛО);
        Засечки(в - 31, new Color("#e6ddc3"), new Color(0, 0, 0, 0.35f));
    }

    private void Сумка()
    {
        float ш = Size.X, в = Size.Y;
        Color кожа = new("#6e4428"), тёмная = new("#3d2415");
        // ручки
        foreach (var (сдвиг, цвет) in new[] { (7f, тёмная), (0f, new Color("#8a5a35")) })
        {
            this.Дуга(new Vector2(ш / 2 + сдвиг, 92), 84, Mathf.Pi * 1.03f, Mathf.Pi * 1.97f, 34, ТУШЬ, 17);
            this.Дуга(new Vector2(ш / 2 + сдвиг, 92), 84, Mathf.Pi * 1.03f, Mathf.Pi * 1.97f, 34, цвет, 9);
        }
        var тело = Рукой(new[] { (26f, 70f, 26f), (ш - 26, 70f, 26f), (ш - 6, в - 8, 34f), (6f, в - 8, 34f) });
        this.Фигура(тело, кожа);
        var н = Нутро().Grow(6);
        this.Фигура(Рукой(new[] { (н.Position.X, н.Position.Y, 10f), (н.End.X, н.Position.Y, 10f), (н.End.X, н.End.Y, 14f), (н.Position.X, н.End.Y, 14f) }, 1.2f, 21), тёмная.Darkened(0.25f));
        Штрихи(new Rect2(ш - 78, в - 92, 60, 80), 7, 26);
        Обвести(тело, _над ? 8 : 6, _над ? Стиль.КРАСНОЕ : null);
        // верх с молнией
        var верх = Рукой(new[] { (18f, 66f, 20f), (ш - 18, 66f, 20f), (ш - 15, 118f, 8f), (15f, 118f, 8f) }, 1.2f, 13);
        this.Фигура(верх, new Color("#80512f"));
        Обвести(верх, 5);
        for (float x = 40; x < ш - 40; x += 10)
            DrawLine(new Vector2(x, 111), new Vector2(x + 5, 111), new Color("#d9c08c"), 2.2f, true);
        // уголки
        foreach (var (x, k) in new[] { (12f, 1f), (ш - 12, -1f) })
        {
            var у = new[] { new Vector2(x, в - 74), new Vector2(x + k * 46, в - 12), new Vector2(x + k * 8, в - 14) };
            this.Фигура(у, тёмная);
            Обвести(у, 3);
        }
        Имя(new Vector2(0, 98), 28, Стиль.СВЕТЛО);
        Засечки(в - 32, new Color("#e6ddc3"), new Color(0, 0, 0, 0.35f));
    }

    private void Пакет()
    {
        float ш = Size.X, в = Size.Y;
        Color плёнка = new("#d8d3c0"), тень = new("#a9a794");
        // «майка»: две ручки, между ними вырез
        var тело = Рукой(new[]
        {
            (ш * 0.13f, 4f, 10f), (ш * 0.27f, 4f, 10f), (ш * 0.30f, 70f, 34f), (ш * 0.70f, 70f, 34f), (ш * 0.73f, 4f, 10f), (ш * 0.87f, 4f, 10f),
            (ш * 0.93f, 84f, 26f), (ш - 10, в * 0.6f, 60f), (ш - 24, в - 6, 26f), (24f, в - 6, 26f), (10f, в * 0.6f, 60f), (ш * 0.07f, 84f, 26f),
        }, 2.2f);
        this.Фигура(тело, плёнка);
        // складки
        foreach (var (x0, x1, y0, y1) in new[] { (0.17f, 0.12f, 20f, 160f), (0.23f, 0.27f, 26f, 110f), (0.83f, 0.88f, 20f, 160f), (0.77f, 0.74f, 26f, 104f) })
            DrawLine(new Vector2(ш * x0, y0), new Vector2(ш * x1, y1), ТУШЬ with { A = 0.45f }, 2.2f, true);
        var н = Нутро().Grow(6);
        this.Фигура(Рукой(new[] { (н.Position.X, н.Position.Y, 10f), (н.End.X, н.Position.Y, 10f), (н.End.X, н.End.Y, 14f), (н.Position.X, н.End.Y, 14f) }, 2.0f, 21), тень.Darkened(0.42f));
        Обвести(тело, _над ? 8 : 6, _над ? Стиль.КРАСНОЕ : null);
        // печать на пакете — как на рыночных: полоса и слово
        DrawLine(new Vector2(ш * 0.32f, 112), new Vector2(ш * 0.68f, 110), new Color("#a83a28"), 3.5f, true);
        Имя(new Vector2(0, 104), 28, new Color("#a83a28"));
        Засечки(в - 31, new Color("#26221d"), new Color(1, 1, 1, 0.45f));
    }

    private void Полка()
    {
        float ш = Size.X, в = Size.Y;
        bool холод = вид == Вид.ХОЛОДИЛЬНИК;
        Color рама = холод ? new Color("#dcdacb") : new Color("#7a5230"), нутро = холод ? new Color("#aebab8") : new Color("#2c1f14");
        float r = холод ? 34 : 5;
        var т = Рукой(new[] { (4f, 6f, r), (ш - 4, 6f, r), (ш - 5, в - 6, r), (5f, в - 6, r) }, холод ? 0.8f : 1.8f);
        this.Фигура(т, рама);
        if (!холод)
            for (float y = 14; y < в; y += 9)       // волокно по дереву
                DrawLine(new Vector2(8, y), new Vector2(18 + 4 * Рвань(y), y + 1), ТУШЬ with { A = 0.35f }, 1.3f, true);
        var н = Нутро().Grow(6);
        this.Фигура(Рукой(new[] { (н.Position.X, н.Position.Y, r * 0.5f), (н.End.X, н.Position.Y, r * 0.5f), (н.End.X, н.End.Y, r * 0.5f), (н.Position.X, н.End.Y, r * 0.5f) }, 1.0f, 21), нутро);
        Обвести(т, _над ? 8 : 6, _над ? Стиль.КРАСНОЕ : null);
        Имя(new Vector2(0, 39), 26, холод ? Стиль.ЧЕРНИЛА : Стиль.СВЕТЛО);
        Засечки(в - 32, холод ? new Color("#26221d") : new Color("#e6ddc3"), холод ? new Color(1, 1, 1, 0.45f) : new Color(0, 0, 0, 0.35f));
    }

    /// <summary>Дыра: край рваный и живой, вдоль него — холодный свет; внутри идут кольца, медленно:
    /// время там почти стоит.</summary>
    private void Карман_()
    {
        float ш = Size.X, в = Size.Y;
        var с = new Vector2(ш / 2, в / 2 + 6);
        Vector2[] Кольцо(float доля, float зерно, float ход, float рвань)
        {
            var т = new Vector2[72];
            for (int i = 0; i < т.Length; i++)
            {
                float a = i / 72f * Mathf.Tau;
                // между кругом и прямоугольником: ячейкам нужны углы
                float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
                float к = Mathf.Pow(Mathf.Pow(Mathf.Abs(cx), 4.6f) + Mathf.Pow(Mathf.Abs(cy), 4.6f), -1 / 4.6f);
                float д = 1 + рвань * (Mathf.Sin(a * 5 + ход * 0.7f + зерно) * 0.5f + Mathf.Sin(a * 11 - ход * 0.4f + зерно * 2) * 0.35f
                                       + (Рвань(i * 1.31f + зерно) - 0.5f) * 0.8f);
                т[i] = с + new Vector2(cx * к * (ш / 2 - 16) * доля * д, cy * к * (в / 2 - 14) * доля * д);
            }
            return т;
        }
        var край = Кольцо(1f, 2, _t, 0.022f);
        this.Фигура(край, new Color("#080a14"));
        for (int i = 0; i < 4; i++)                 // идут внутрь и гаснут
        {
            float д = Mathf.PosMod(i / 4f - _t * 0.018f, 1f);
            Обвести(Кольцо(0.35f + 0.62f * д, i * 3, _t, 0.02f), 1.3f, ХОЛОД with { A = 0.20f * д });
        }
        Обвести(край, 9, ТУШЬ);
        Обвести(Кольцо(0.985f, 2, _t, 0.022f), _над ? 5f : 2.4f, _над ? Colors.White : ХОЛОД with { A = 0.85f });
        Имя(new Vector2(0, 56), 26, ХОЛОД.Lerp(Colors.White, 0.35f));
        Засечки(в - 47, ХОЛОД, new Color(ХОЛОД, 0.14f));
    }

    private void При_себе()
    {
        var т = Рукой(new[] { (4f, 4f, 3f), (Size.X - 6, 2f, 3f), (Size.X - 3, Size.Y - 5, 3f), (3f, Size.Y - 3, 3f) }, 2.6f);
        this.Фигура(т, new Color("#191613"));
        Обвести(т, _над ? 6 : 3.5f, _над ? Стиль.КРАСНОЕ : null);
        Имя(new Vector2(16, 26), 19, Стиль.ТИХО, HorizontalAlignment.Left, Size.X - 32);
        if (_ряды.GetChildCount() == 0)
            DrawString(Стиль.Буквы, new Vector2(30, 92), "пусто", HorizontalAlignment.Left, -1, 26, Стиль.ТИХО with { A = 0.45f });
    }
}

/// <summary>Ячейки рядами; у полки под каждым рядом — доска, у холодильника — решётка.</summary>
public partial class РядамиUI : Control
{
    public const float ЧЕРЕЗ = 8f;
    private float _ширина = 300;

    public Color? Доски { get; set; }

    public float Ширина
    {
        get => _ширина;
        set
        {
            _ширина = value;
            Уложить();
        }
    }

    private void Уложить()
    {
        int столбцов = Mathf.Max(1, (int)((_ширина + ЧЕРЕЗ) / (ВещицаUI.ШИРИНА + ЧЕРЕЗ)));
        float слева = (_ширина - столбцов * ВещицаUI.ШИРИНА - (столбцов - 1) * ЧЕРЕЗ) / 2, ряд = ВещицаUI.ВЫСОТА + ЧЕРЕЗ + (Доски is null ? 0 : 6);
        int i = 0;
        foreach (var у in GetChildren().OfType<ВещицаUI>())
        {
            у.Поставить(new Vector2(слева + i % столбцов * (ВещицаUI.ШИРИНА + ЧЕРЕЗ), 4 + i / столбцов * ряд), i);
            i++;
        }
        CustomMinimumSize = new Vector2(0, Mathf.CeilToInt(i / (float)столбцов) * ряд);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Доски is not { } цвет)
            return;
        float ряд = ВещицаUI.ВЫСОТА + ЧЕРЕЗ + 6;
        for (float y = ряд - 6; y < Mathf.Max(Size.Y, CustomMinimumSize.Y); y += ряд)
        {
            DrawRect(new Rect2(0, y, Size.X, 7), цвет);
            DrawLine(new Vector2(0, y + 8), new Vector2(Size.X, y + 8), new Color("#0b0a09"), 2.4f);
            DrawLine(new Vector2(0, y), new Vector2(Size.X, y), new Color("#0b0a09") with { A = 0.6f }, 1.4f);
        }
    }
}
