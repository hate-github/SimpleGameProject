// Лист с планом укреплений (F2 27.12.2026, № 37): тетрадный, в клетку, посередине квартира сверху карандашом,
// по бокам — у каждого места, что там сделать и зачем; красным — где. Что написано — `Дом.Экран/ПланУкреплений.cs`.
// Один и тот же лист: на нём рисуют (`ПланСценкаUI`), и он же картинкой — в руке и на полке (`Мир.План.cs`).
//
// Рисуется по очереди: сделанное лежит на своём слое и заново не чертится, каждый кадр идёт только та
// черта или слово, что под карандашом.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ЛистПланаUI : Control
{
    public static readonly Vector2 РАЗМЕР = new(1500, 1000);
    private const float К = 88f, КЛЕТКА = 25f, ПОДПИСЬ = 420f;
    private static readonly Color КАРАНДАШ = new("#3d3a35"), СЕТКА = new(0.36f, 0.5f, 0.62f, 0.26f), МЕСТО = new("#8f2a1c");

    /// <summary>Одно движение: сколько длится, как выглядит на доле и где кончик.</summary>
    private sealed record Ход(float секунд, System.Action<Control, float> рисует, System.Func<float, Vector2> кончик, bool пишет);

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
    public void Начать(IReadOnlyList<ПодписьПлана> подписи, bool дальняя, bool зеркало)
    {
        _ходы.Clear();
        _места.Clear();
        (_который, _t) = (0, 0f);
        float серединаZ = дальняя ? 0.95f : -2.5f, к_с = зеркало ? -1f : 1f;
        Vector2 Т(float x, float z) => new(РАЗМЕР.X / 2 + к_с * (x - 3.3f) * К, РАЗМЕР.Y / 2 + 12 + (z - серединаZ) * К);

        Слово("Укрепить квартиру", new Vector2(РАЗМЕР.X / 2 - 175, 46), 40, КАРАНДАШ, жирно: true);
        int n = 0;
        foreach (var (x0, z0, x1, z1) in ПланУкреплений.Стены(дальняя))
            Черта(Т(x0, z0), Т(x1, z1), КАРАНДАШ, 4.6f, ++n);
        foreach (var (x0, x1, z) in ПланУкреплений.Окна(дальняя))
            foreach (float d in new[] { -0.06f, 0.06f })
                Черта(Т(x0, z + d), Т(x1, z + d), КАРАНДАШ, 2.2f, ++n);
        // створка: распахнута в квартиру
        var (дx, дz) = ПланУкреплений.Дверь(дальняя);
        Черта(Т(дx, дz - 0.42f), Т(дx + 0.6f, дz + 0.18f), КАРАНДАШ, 3f, ++n);

        // подписи: у лестницы — с той стороны листа, где она, прочие — с другой; сверху вниз, каждая своей высоты
        var слева = подписи.Where(п => п.x < 1.5f != зеркало).ToList();
        var справа = подписи.Except(слева).ToList();
        var углы = new Dictionary<ПодписьПлана, Vector2>();
        foreach (var (ряд, x) in new[] { (слева, 34f), (справа, РАЗМЕР.X - ПОДПИСЬ - 14) })
        {
            float пусто = РАЗМЕР.Y - 150 - ряд.Sum(Высота), y = 122 + Mathf.Clamp(пусто / Mathf.Max(ряд.Count, 1) / 2, 0f, 60f);
            foreach (var п in ряд.OrderBy(п => Т(п.x, п.z).Y))
            {
                углы[п] = new Vector2(x, y);
                y += Высота(п) + Mathf.Min(пусто / Mathf.Max(ряд.Count, 1), 90f);
            }
        }
        foreach (var п in подписи)
        {
            bool лево = слева.Contains(п);
            var угол = углы[п];
            var где = Т(п.x, п.z);
            _места.Add((_ходы.Count, п.знак));
            Знак(п.знак, где, ++n);
            float y = угол.Y;
            Слово(п.место, new Vector2(угол.X, y), 33, МЕСТО, жирно: true);
            float строка_x = Mathf.Min(ПОДПИСЬ, Ширина(п.место, 33, true));
            // выноска: от слова к месту
            var от = new Vector2(лево ? угол.X + строка_x + 10 : угол.X - 8, y - 9);
            Черта(от, где + (от - где).Normalized() * 26f, new Color(МЕСТО, 0.65f), 1.8f, ++n);
            y += 32;
            foreach (var (слово, сделано) in п.что)
            {
                Слово("– " + слово, new Vector2(угол.X + 8, y), 26, КАРАНДАШ);
                if (сделано)
                    Черта(new Vector2(угол.X + 26, y - 8), new Vector2(угол.X + 14 + Ширина("– " + слово, 26, false), y - 10), КАРАНДАШ, 2.6f, ++n);
                y += 28;
            }
            foreach (string кусок in Строками(п.зачем, 24, ПОДПИСЬ - 60))
            {
                Слово(кусок, new Vector2(угол.X, y + 2), 24, new Color("#31496b"));
                y += 26;
            }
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

    private const float СКОРОСТЬ = 1350f, БУКВ_В_СЕКУНДУ = 64f, ПЕРЕНОС = 0.06f;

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

    private static float Высота(ПодписьПлана п) => 32 + 28 * п.что.Count + 26 * Строками(п.зачем, 24, ПОДПИСЬ - 60).Count();

    private static IEnumerable<string> Строками(string что, int кегль, float ширина)
    {
        string строка = "";
        foreach (string слово in что.Split(' '))
        {
            string с_ним = строка.Length == 0 ? слово : строка + " " + слово;
            if (строка.Length > 0 && Ширина(с_ним, кегль, false) > ширина)
            {
                yield return строка;
                с_ним = слово;
            }
            строка = с_ним;
        }
        yield return строка;
    }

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
