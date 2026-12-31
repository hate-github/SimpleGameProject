// Лист с планом укреплений (F2 27.12.2026, № 37): тетрадный, в клетку, посередине квартира сверху карандашом,
// вокруг — стикеры: у каждого места, что там сделать и зачем; красным — где. Что написано и куда что клеить —
// `Дом.Экран/ПланУкреплений.cs`. Чертит карандашом, а слова на стикерах готовы заранее (F2 01.01.2027, № 37).
// Один и тот же лист: на нём рисуют (`ПланСценкаUI`), и он же картинкой — в руке и на полке (`Мир.План.cs`).
//
// Рисуется по очереди: сделанное лежит на своём слое и заново не чертится, каждый кадр идёт только та
// черта или слово, что под карандашом.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ЛистПланаUI : Control
{
    public static readonly Vector2 РАЗМЕР = new(ПланУкреплений.ЛИСТ_Ш, ПланУкреплений.ЛИСТ_В);
    private const float К = ПланУкреплений.МЕТР, КЛЕТКА = 25f;
    private static readonly Color КАРАНДАШ = new("#3d3a35"), СЕТКА = new(0.36f, 0.5f, 0.62f, 0.26f), МЕСТО = new("#8f2a1c");
    private static readonly Color[] СТИКЕР = { new("#ecd98c"), new("#e6cf7f"), new("#efe0a0") };

    /// <summary>Одно движение: сколько длится, как выглядит на доле и где кончик.</summary>
    private sealed record Ход(float секунд, System.Action<Control, float> рисует, System.Func<float, Vector2> кончик, bool пишет, bool клеит = false);

    /// <summary>Стикер прижат к листу: слышно бумагу.</summary>
    public event System.Action? Приклеен;

    private readonly List<Ход> _ходы = new();
    private readonly Control _готовое, _живое;
    private readonly List<(int ход, ЗнакПлана место)> _места = new();   // с какого движения начинается чья подпись
    private int _который;
    private float _t;

    public ЛистПланаUI()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = CustomMinimumSize = РАЗМЕР;
        _готовое = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _живое = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _готовое.Draw += () =>
        {
            for (int i = 0; i < _который; i++)
                _ходы[i].рисует(_готовое, 1f);
        };
        _живое.Draw += () =>
        {
            if (_который < _ходы.Count)
                _ходы[_который].рисует(_живое, Mathf.Clamp(_t / _ходы[_который].секунд, 0f, 1f));
        };
        AddChild(_готовое);
        AddChild(_живое);
    }

    /// <summary>Нарисовано всё.</summary>
    public bool Готов => _который >= _ходы.Count;

    /// <summary>Касается ли карандаш бумаги — и где его кончик.</summary>
    public bool Пишет => !Готов && _ходы[_который].пишет;
    public Vector2 Кончик => Готов ? _покой : _ходы[_который].кончик(Mathf.Clamp(_t / _ходы[_который].секунд, 0f, 1f));
    private Vector2 _покой;

    /// <summary>Чью подпись ведёт карандаш; null — ещё чертит саму квартиру.</summary>
    public ЗнакПлана? Место
    {
        get
        {
            ЗнакПлана? место = null;
            foreach (var (ход, чьё) in _места)
                if (ход <= _который)
                    место = чьё;
            return место;
        }
    }

    /// <summary>Начать лист заново: что на нём будет. <paramref name="зеркало"/> — квартира слева от лестницы.</summary>
    public void Начать(IReadOnlyList<ПодписьПлана> подписи, bool зеркало)
    {
        _ходы.Clear();
        _места.Clear();
        (_который, _t) = (0, 0f);
        Vector2 Т(float x, float z)
        {
            var (lx, ly) = ПланУкреплений.На_листе(x, z, зеркало);
            return new Vector2(lx, ly);
        }

        Слово("Укрепить квартиру", new Vector2(РАЗМЕР.X / 2 - 175, 44), 40, КАРАНДАШ, жирно: true);
        int n = 0;
        foreach (var (x0, z0, x1, z1) in ПланУкреплений.СТЕНЫ)
            Черта(Т(x0, z0), Т(x1, z1), КАРАНДАШ, 4.6f, ++n);
        foreach (var (x0, x1, z) in ПланУкреплений.ОКНА)
            foreach (float d in new[] { -0.06f, 0.06f })
                Черта(Т(x0, z + d), Т(x1, z + d), КАРАНДАШ, 2.2f, ++n);
        // створка: распахнута в квартиру
        var (дx, дz) = ПланУкреплений.ДВЕРЬ;
        Черта(Т(дx + 0.5f, дz), Т(дx + 0.32f, дz + 0.92f), КАРАНДАШ, 3f, ++n);

        // у каждого места: обвёл красным, приклеил стикер, провёл от него черту к месту
        var углы = ПланУкреплений.Наклейки(подписи, зеркало);
        for (int i = 0; i < подписи.Count; i++)
        {
            var п = подписи[i];
            var где = Т(п.x, п.z);
            var стикер = new Rect2(углы[i].x, углы[i].y, ПланУкреплений.СТИКЕР_Ш, ПланУкреплений.Высота(п));
            _места.Add((_ходы.Count, п.знак));
            Знак(п.знак, где, ++n);
            Стикер(п, стикер, i);
            var от = new Vector2(Mathf.Clamp(где.X, стикер.Position.X + 16, стикер.End.X - 16), Mathf.Clamp(где.Y, стикер.Position.Y + 8, стикер.End.Y - 8));
            if (от.DistanceTo(где) > 44)
                Черта(от, где + (от - где).Normalized() * 34f, new Color(МЕСТО, 0.65f), 2f, ++n);
        }
        _покой = new Vector2(РАЗМЕР.X * 0.86f, РАЗМЕР.Y * 0.93f);
        QueueRedraw();
        _готовое.QueueRedraw();
        _живое.QueueRedraw();
    }

    /// <summary>Лист целиком — без ожидания.</summary>
    public void Дорисовать()
    {
        _который = _ходы.Count;
        _готовое.QueueRedraw();
        _живое.QueueRedraw();
    }

    /// <summary>Карандаш идёт дальше.</summary>
    public void Дальше(float dt)
    {
        if (Готов)
            return;
        _t += dt;
        bool сменил = false;
        while (!Готов && _t >= _ходы[_который].секунд)
        {
            if (_ходы[_который].клеит)
                Приклеен?.Invoke();
            _t -= _ходы[_который++].секунд;
            сменил = true;
        }
        if (сменил)
            _готовое.QueueRedraw();
        _живое.QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(new Vector2(10, 12), РАЗМЕР), new Color(0, 0, 0, 0.45f));
        DrawRect(new Rect2(Vector2.Zero, РАЗМЕР), Стиль.БУМАГА);
        for (float x = КЛЕТКА; x < РАЗМЕР.X; x += КЛЕТКА)
            DrawLine(new Vector2(x, 0), new Vector2(x, РАЗМЕР.Y), СЕТКА, 1.2f);
        for (float y = КЛЕТКА; y < РАЗМЕР.Y; y += КЛЕТКА)
            DrawLine(new Vector2(0, y), new Vector2(РАЗМЕР.X, y), СЕТКА, 1.2f);
        // сгибы: лист складывали вчетверо
        foreach (var (а, б) in new[] { (new Vector2(РАЗМЕР.X / 2, 0), new Vector2(РАЗМЕР.X / 2, РАЗМЕР.Y)), (new Vector2(0, РАЗМЕР.Y / 2), new Vector2(РАЗМЕР.X, РАЗМЕР.Y / 2)) })
        {
            DrawLine(а, б, new Color(0.35f, 0.3f, 0.22f, 0.20f), 3f);
            DrawLine(а + new Vector2(2, 2), б + new Vector2(2, 2), new Color(1, 1, 1, 0.35f), 2f);
        }
    }

    // ---------- движения ----------

    private const float СКОРОСТЬ = 1050f, БУКВ_В_СЕКУНДУ = 26f, ПЕРЕНОС = 0.08f, НАКЛЕИТЬ = 0.75f;

    private void Перенести(Vector2 до)
    {
        var от = _ходы.Count == 0 ? new Vector2(РАЗМЕР.X * 0.6f, РАЗМЕР.Y * 0.8f) : _ходы[^1].кончик(1f);
        _ходы.Add(new Ход(ПЕРЕНОС + от.DistanceTo(до) / 6000f, (_, _) => { }, д => от.Lerp(до, Mathf.SmoothStep(0f, 1f, д)), false));
    }

    /// <summary>Черта от руки: чуть гуляет и нажимает неровно.</summary>
    private void Черта(Vector2 а, Vector2 б, Color цвет, float толщина, int зерно)
        => Линией(new[] { а, б }, цвет, толщина, зерно);

    private void Линией(IReadOnlyList<Vector2> углы, Color цвет, float толщина, int зерно)
    {
        var точки = new List<Vector2>();
        for (int у = 1; у < углы.Count; у++)
        {
            var (а, б) = (углы[у - 1], углы[у]);
            int звеньев = Mathf.Max(2, (int)(а.DistanceTo(б) / 26f));
            var поперёк = (б - а).Orthogonal().Normalized();
            for (int i = у == 1 ? 0 : 1; i <= звеньев; i++)
            {
                float д = i / (float)звеньев;
                точки.Add(а.Lerp(б, д) + поперёк * (1.7f * Mathf.Sin(д * 5f + зерно * 1.9f) + 0.8f * Mathf.Sin(д * 17f + зерно)));
            }
        }
        float длина = 0f;
        for (int i = 1; i < точки.Count; i++)
            длина += точки[i - 1].DistanceTo(точки[i]);
        Перенести(точки[0]);
        Vector2 На(float д)
        {
            float ещё = длина * д;
            for (int i = 1; i < точки.Count; i++)
            {
                float кусок = точки[i - 1].DistanceTo(точки[i]);
                if (ещё <= кусок)
                    return точки[i - 1].Lerp(точки[i], кусок < 1e-3f ? 1f : ещё / кусок);
                ещё -= кусок;
            }
            return точки[^1];
        }
        _ходы.Add(new Ход(Mathf.Max(0.05f, длина / СКОРОСТЬ), (л, д) =>
        {
            float прошло = 0f, до = длина * д;
            for (int i = 1; i < точки.Count && прошло < до; i++)
            {
                float кусок = точки[i - 1].DistanceTo(точки[i]);
                var конец = прошло + кусок <= до ? точки[i] : точки[i - 1].Lerp(точки[i], (до - прошло) / кусок);
                float нажим = 0.82f + 0.18f * Mathf.Sin(i * 1.3f + зерно);
                л.DrawLine(точки[i - 1], конец, new Color(цвет, цвет.A * нажим), толщина * нажим, true);
                прошло += кусок;
            }
        }, На, true));
    }

    private static float Ширина(string что, int кегль, bool жирно)
        => Стиль.Почерк(жирно).GetStringSize(что, HorizontalAlignment.Left, -1, кегль).X;

    private void Слово(string что, Vector2 где, int кегль, Color цвет, bool жирно = false)
    {
        var шрифт = Стиль.Почерк(жирно);
        float ширина = Ширина(что, кегль, жирно);
        Перенести(где);
        _ходы.Add(new Ход(что.Length / БУКВ_В_СЕКУНДУ, (л, д) => л.DrawString(шрифт, где, д >= 1f ? что : что[..(int)(что.Length * д)],
                          HorizontalAlignment.Left, -1, кегль, цвет),
                          д => где + new Vector2(ширина * д, -кегль * (0.12f + 0.16f * Mathf.Abs(Mathf.Sin(д * что.Length * 2.2f)))), true));
    }

    /// <summary>Стикер: рука несёт его от края листа, кладёт чуть криво и прижимает. Слова на нём уже есть; сделанное вычеркнуто.</summary>
    private void Стикер(ПодписьПлана п, Rect2 где, int номер)
    {
        float криво = 0.022f * Mathf.Sin(номер * 2.7f + 1f);
        var середина = где.GetCenter();
        // от ближнего края листа: сверху — сверху, сбоку — сбоку
        var откуда = середина + new Vector2(середина.X < РАЗМЕР.X * 0.3f ? -520 : середина.X > РАЗМЕР.X * 0.7f ? 520 : 0,
                                            середина.Y > РАЗМЕР.Y * 0.6f ? 460 : середина.Y < РАЗМЕР.Y * 0.2f ? -300 : 0);
        Vector2 На(float д) => откуда.Lerp(середина, Mathf.SmoothStep(0f, 1f, Mathf.Clamp(д / 0.72f, 0f, 1f)));
        var за_угол = new Vector2(где.Size.X * 0.36f, где.Size.Y * 0.30f);      // держит за нижний угол
        _ходы.Add(new Ход(0.16f, (_, _) => { }, д => (_ходы_конец(номер) ?? откуда).Lerp(откуда + за_угол, д), false));
        _ходы.Add(new Ход(НАКЛЕИТЬ, (л, д) =>
        {
            float лёг = Mathf.Clamp((д - 0.72f) / 0.28f, 0f, 1f), мера = 1f + 0.06f * (1f - лёг);
            л.DrawSetTransform(На(д), криво + 0.10f * (1f - Mathf.Clamp(д / 0.72f, 0f, 1f)), Vector2.One * мера);
            Нарисовать(л, п, где.Size, номер, лёг);
            л.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }, д => На(д) + за_угол, false, клеит: true));
    }

    private Vector2? _ходы_конец(int номер) => _ходы.Count < 2 ? null : _ходы[^2].кончик(1f);

    private static void Нарисовать(Control л, ПодписьПлана п, Vector2 размер, int номер, float лёг)
    {
        var угол = -размер / 2;
        float над = 10f - 7f * лёг;
        л.DrawRect(new Rect2(угол + new Vector2(над * 0.6f, над), размер), new Color(0, 0, 0, 0.30f));
        var бумага = СТИКЕР[номер % СТИКЕР.Length];
        л.DrawRect(new Rect2(угол, размер), бумага);
        л.DrawRect(new Rect2(угол, new Vector2(размер.X, 9)), бумага.Darkened(0.10f));      // клейкая полоса
        float x = угол.X + ПланУкреплений.СТИКЕР_ПОЛЕ, y = угол.Y + ПланУкреплений.СТИКЕР_ПОЛЕ + 22;
        int шире = (int)(размер.X - 2 * ПланУкреплений.СТИКЕР_ПОЛЕ);
        л.DrawString(Стиль.Почерк(true), new Vector2(x, y), п.место, HorizontalAlignment.Left, шире, Впору(п.место, 28, true, шире), МЕСТО);
        y += ПланУкреплений.ШАПКА - 6;
        foreach (var (слово, сделано) in п.что)
        {
            string что = "– " + слово;
            int кегль = Впору(что, 22, false, шире);
            л.DrawString(Стиль.Почерк(false), new Vector2(x + 4, y), что, HorizontalAlignment.Left, шире, кегль, КАРАНДАШ);
            if (сделано)
                л.DrawLine(new Vector2(x + 14, y - 7), new Vector2(x + 8 + Ширина(что, кегль, false), y - 9), КАРАНДАШ, 2.4f, true);
            y += ПланУкреплений.СТРОКА;
        }
        y += 4;
        foreach (string строка in ПланУкреплений.Строки(п.зачем))
        {
            л.DrawString(Стиль.Почерк(false), new Vector2(x, y), строка, HorizontalAlignment.Left, шире, Впору(строка, 20, false, шире), new Color("#31496b"));
            y += ПланУкреплений.СТРОКА_ЗАЧЕМ;
        }
    }

    /// <summary>Кегль, которым слова входят в ширину стикера.</summary>
    private static int Впору(string что, int кегль, bool жирно, int шире)
        => Ширина(что, кегль, жирно) is var ш && ш > шире ? Mathf.Max(12, (int)(кегль * шире / ш)) : кегль;

    /// <summary>Место красным: у двери и окна — кружок, на стене — жирная черта, на полу — штриховка, на потолке — пунктир.</summary>
    private void Знак(ЗнакПлана знак, Vector2 где, int зерно)
    {
        const float П = 0.45f * К;
        switch (знак)
        {
            case ЗнакПлана.ДВЕРЬ or ЗнакПлана.ОКНА:
                var круг = new List<Vector2>();
                for (int i = 0; i <= 16; i++)
                    круг.Add(где + new Vector2(Mathf.Cos(i * 0.41f - 2f) * (П + i * 0.4f), Mathf.Sin(i * 0.41f - 2f) * П * 0.9f));
                Линией(круг, МЕСТО, 3f, зерно);
                break;
            case ЗнакПлана.СТЕНА_ВДОЛЬ or ЗнакПлана.СТЕНА_ПОПЕРЁК:
                var вдоль = знак == ЗнакПлана.СТЕНА_ВДОЛЬ ? new Vector2(0, П) : new Vector2(П, 0);
                Линией(new[] { где - вдоль, где + вдоль, где - вдоль * 0.9f }, МЕСТО, 6f, зерно);
                break;
            case ЗнакПлана.ПОЛ:
                for (int i = -2; i <= 2; i++)
                    Черта(где + new Vector2(-П * 0.7f, i * 13 + 8), где + new Vector2(П * 0.7f, i * 13 - 8), МЕСТО, 2.4f, зерно + i);
                break;
            default:
                var у = new[] { new Vector2(-П, -П) * 0.72f, new Vector2(П, -П) * 0.72f, new Vector2(П, П) * 0.72f, new Vector2(-П, П) * 0.72f };
                for (int i = 0; i < 4; i++)
                    for (int k = 0; k < 3; k++)
                        Черта(где + у[i].Lerp(у[(i + 1) % 4], k / 3f), где + у[i].Lerp(у[(i + 1) % 4], k / 3f + 0.2f), МЕСТО, 2.6f, зерно + k);
                break;
        }
    }
}
