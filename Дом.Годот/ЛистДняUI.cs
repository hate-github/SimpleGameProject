// Итог дня на экране (24.12.2026): слева отрывной календарь — вчерашний листок
// отрывается и падает, под ним сегодняшний; справа тетрадный лист в клетку:
// еда, вода и топливо клетками по дням, под ними — что ещё сменилось на полке,
// что с телом и что заметили соседи, внизу — мысль утра. Что на листе —
// `Дом.Экран.ЛистДня`; стоит он в окне `ПоходUI` вместо заголовка и текста.
// Тем же листом — утро метели и конец жизни (26.12, замечания автора № 60 и 75):
// там вместо клеток слова и счёт (`ЛистДня.слова`), а конец жизни — в `ПереходUI`.
//
// Нарисовано раз, а дальше только движется: бумага, каждая строка, каждый листок и жестянка — свой слой.
// Прежде всё это рисовалось заново каждый кадр четыре секунды подряд, и кадр шёл 24 мс вместо 10
// (27.12.2026, F2 вечером № 58). Строки считает один проход `Страница`: слой рисует из него свою,
// а тем же проходом без рисования меряется высота.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ЛистДняUI : Control
{
    private const float ШИРИНА = 860, ЛИСТ_X = 262, ПОЛЕ = 46, КЛЕТКА = 17;
    private const float ПАДАЕТ = 0.7f, СТРОКА_ЧЕРЕЗ = 0.12f;
    private static readonly Color СЕТКА = new(0.36f, 0.5f, 0.62f, 0.22f);
    private static readonly Color КАРАНДАШ = new("#4b463d");
    private static readonly Vector2 ЛИСТОК = new(206, 262);

    private readonly string _заголовок;
    private readonly ЛистДня _л;
    private readonly Листок _вчера, _сегодня;
    private readonly float _высота, ОТОРВАТЬ;
    private float _t, _y;
    private int _строка, _чья;                  // какая строка идёт и чью рисует слой
    private bool _порвал;
    private Control? _холст;                    // слой, на котором рисуют; null — только меряют
    private readonly List<(Control слой, int строка)> _строки = new();
    private Control _листок = null!;
    private Vector2 _место;

    public ЛистДняUI() : this("", new ЛистДня(1, System.Array.Empty<НаПолке>(), null, 0, System.Array.Empty<string>(),
        System.Array.Empty<(string, bool)>()), Календарь.На_день(1), Календарь.На_день(2)) { }

    /// <summary><paramref name="оторвать"/> — через сколько секунд отходит верхний листок;
    /// бесконечность — не отходит: день смерти последний.</summary>
    public ЛистДняUI(string заголовок, ЛистДня л, Листок вчера, Листок сегодня, float оторвать = 0.75f)
    {
        ОТОРВАТЬ = оторвать;
        (_заголовок, _л, _вчера, _сегодня) = (заголовок, л, вчера, сегодня);
        Name = "лист_дня";
        MouseFilter = MouseFilterEnum.Ignore;
        Страница();
        _высота = Mathf.Max(_y + 26, 400);
        CustomMinimumSize = new Vector2(ШИРИНА, _высота + 10);

        _место = new Vector2(20, 24);
        Слой(Бумага);
        for (int n = 0, всего = _строка; n <= всего; n++)
        {
            int чья = n;
            _строки.Add((Слой(() => { _чья = чья; Страница(); }), чья));
        }
        if (_л.тепло is not null)
            _строки.Add((Слой(Тепло), 1));
        var под = Слой(() => Лист_календаря(_сегодня));
        (под.Position, под.Rotation) = (_место, НАКЛОН);
        _листок = Слой(() => Лист_календаря(_вчера));
        var жесть = Слой(Жестянка);
        (жесть.Position, жесть.Rotation) = (_место, НАКЛОН);
        Поставить();
    }

    private const float НАКЛОН = -0.035f;

    private Control Слой(System.Action рисует)
    {
        var слой = new Control { MouseFilter = MouseFilterEnum.Ignore };
        слой.Draw += () =>
        {
            _холст = слой;
            рисует();
            _холст = null;
        };
        AddChild(слой);
        return слой;
    }

    /// <summary>Где что в этот миг: строки проступают по очереди, верхний листок отходит углом и падает.</summary>
    private void Поставить()
    {
        foreach (var (слой, строка) in _строки)
            слой.Modulate = new Color(1, 1, 1, Видно(строка));
        float п = Mathf.Clamp((_t - ОТОРВАТЬ) / ПАДАЕТ, 0f, 1f);
        _листок.Visible = п < 1f;
        float рывок = Mathf.Clamp(п / 0.25f, 0f, 1f), вниз = Mathf.Max(0f, п - 0.25f) / 0.75f;
        _листок.Position = _место + new Vector2(-26 * вниз, 14 * рывок + 260 * вниз * вниз);
        _листок.Rotation = НАКЛОН + 0.10f * рывок + 0.35f * вниз;
        _листок.Modulate = new Color(1, 1, 1, 1f - вниз * вниз);
    }

    public override void _Process(double delta)
    {
        if (_t > 4f + (float.IsFinite(ОТОРВАТЬ) ? ОТОРВАТЬ : 0f))
            return;
        _t += (float)delta;
        if (!_порвал && _t > ОТОРВАТЬ)
        {
            _порвал = true;
            var звук = new AudioStreamPlayer { Stream = Звуки.Взять("листок"), VolumeDb = -9f, Bus = Шины.ШАГИ };
            AddChild(звук);
            звук.Play();
        }
        Поставить();
    }

    private void Бумага()
    {
        var лист = new Rect2(ЛИСТ_X, 4, ШИРИНА - ЛИСТ_X - 4, _высота);
        _холст!.DrawRect(new Rect2(лист.Position + new Vector2(7, 8), лист.Size), new Color(0, 0, 0, 0.5f));
        _холст!.DrawColoredPolygon(Рваный(лист), Стиль.БУМАГА);
        for (float x = лист.Position.X + КЛЕТКА; x < лист.End.X - 2; x += КЛЕТКА)
            _холст!.DrawLine(new Vector2(x, лист.Position.Y + 2), new Vector2(x, лист.End.Y - 5), СЕТКА, 1);
        for (float y = лист.Position.Y + КЛЕТКА; y < лист.End.Y - 5; y += КЛЕТКА)
            _холст!.DrawLine(new Vector2(лист.Position.X + 5, y), new Vector2(лист.End.X - 2, y), СЕТКА, 1);
        _холст!.DrawLine(new Vector2(лист.Position.X + 34, лист.Position.Y + 2), new Vector2(лист.Position.X + 34, лист.End.Y - 5),
                 new Color(Стиль.КРАСНОЕ, 0.45f), 1.5f);
    }

    private void Тепло()
    {
        double тепло = _л.тепло!.Value;
        float y = _место.Y + ЛИСТОК.Y + 40;
        По_центру($"{Дом.Ядро.Текст.Знак(тепло, 0)}°", Стиль.Буквы, 62, 14, y + 52, ЛИСТОК.X + 10, Градус(тепло));
        double d = тепло - _л.тепло_было;
        string как = System.Math.Abs(d) < 1.0 ? "дома, как вчера"
            : $"дома; вчера было {Дом.Ядро.Текст.Знак(_л.тепло_было, 0)}°";
        По_центру(как, ThemeDB.FallbackFont, 15, 14, y + 76, ЛИСТОК.X + 10, new Color(Стиль.СВЕТЛО, 0.8f));
    }

    /// <summary>Жестянка, на которой висит отрывной блок.</summary>
    private void Жестянка()
    {
        _холст!.DrawRect(new Rect2(-4, -10, ЛИСТОК.X + 8, 20), new Color("#5b4a34"));
        _холст.DrawRect(new Rect2(-4, -10, ЛИСТОК.X + 8, 4), new Color("#87704d"));
        foreach (float x in new[] { 22f, ЛИСТОК.X - 22 })
            _холст.DrawCircle(new Vector2(x, 1), 4, new Color("#1d1812"));
    }

    private static Color Градус(double т) => т < 5 ? new Color("#9cc4dd") : т < 14 ? new Color("#c9d3d0") : new Color("#e8b77a");

    /// <summary>Нижний край листа оторван неровно — всегда одинаково.</summary>
    private static Vector2[] Рваный(Rect2 р)
    {
        var т = new System.Collections.Generic.List<Vector2> { р.Position, new(р.End.X, р.Position.Y + 2) };
        int n = 0;
        for (float x = р.End.X; x > р.Position.X; x -= 13, n++)
            т.Add(new Vector2(x, р.End.Y - 1 - (n * 7 % 5)));
        т.Add(new Vector2(р.Position.X, р.End.Y - 3));
        return т.ToArray();
    }

    private void Лист_календаря(Листок л)
    {
        _холст!.DrawRect(new Rect2(5, 6, ЛИСТОК.X, ЛИСТОК.Y), new Color(0, 0, 0, 0.45f));
        _холст.DrawRect(new Rect2(Vector2.Zero, ЛИСТОК), new Color("#efe8d4"));
        _холст.DrawRect(new Rect2(8, 14, ЛИСТОК.X - 16, ЛИСТОК.Y - 22), new Color(Стиль.ЧЕРНИЛА, 0.35f), false, 1.5f);
        var цвет = л.день_недели is "суббота" or "воскресенье" ? Стиль.КРАСНОЕ : Стиль.ЧЕРНИЛА;
        По_центру(л.месяц, Стиль.Буквы, 30, 0, 52, ЛИСТОК.X, цвет);
        По_центру($"{л.число}", Стиль.Буквы, 150, 0, 188, ЛИСТОК.X, цвет);
        По_центру(л.день_недели, Стиль.Буквы, 23, 0, 232, ЛИСТОК.X, цвет);
    }

    // ---------- страница: один проход и меряет, и рисует ----------

    /// <summary>Строка <paramref name="n"/> проступает своей очередью.</summary>
    private float Видно(int n) => Mathf.Clamp((_t - 0.15f - n * СТРОКА_ЧЕРЕЗ) / 0.25f, 0f, 1f);

    /// <summary>Рисует ли сейчас слой именно эту строку.</summary>
    private bool Рисую => _холст is not null && _чья == _строка;

    private void Страница()
    {
        float x = ЛИСТ_X + ПОЛЕ, право = ШИРИНА - 26;
        _строка = 0;
        _y = 52;
        Слово(_заголовок, Стиль.Буквы, 38, x, Стиль.ЧЕРНИЛА);
        _y += 14;
        foreach (string с in _л.слова)
        {
            _строка++;
            _y += 12;
            Абзац(с, 20, x, право, Стиль.ЧЕРНИЛА);
        }
        foreach (var (что, сколько) in _л.счёт)
        {
            _строка++;
            _y += 42;
            Слово(что, Стиль.Буквы, 23, x, КАРАНДАШ);
            Слово(сколько, Стиль.Буквы, 31, x + 250, Стиль.ЧЕРНИЛА);
        }
        if (_л.приписки.Count > 0)
            _y += 16;
        foreach (string с in _л.приписки)
        {
            _строка++;
            _y += 7;
            Абзац(с, 16, x, право, КАРАНДАШ);
        }
        foreach (var р in _л.полка)
            if (р.дней is double дней)
                Днями(р, дней, x, право);
        bool отступ = true;
        foreach (var р in _л.полка)
            if (р.дней is null)
            {
                if (отступ)
                    _y += 4;
                отступ = false;
                _строка++;
                _y += 27;
                Слово(р.что, Стиль.Буквы, 19, x, КАРАНДАШ);
                Слово(Сколько(р.есть), Стиль.Буквы, 21, x + 176, Стиль.ЧЕРНИЛА);
                Сдвиг(р.сдвиг, x + 236);
            }
        if (_л.тело.Count > 0)
        {
            _строка++;
            _y += 40;
            float где = x;
            foreach (var (слово, хуже) in _л.тело)
            {
                float ш = Стиль.Буквы.GetStringSize(слово, HorizontalAlignment.Left, -1, 21).X;
                if (где > x && где + ш > право)
                {
                    где = x;
                    _y += 30;
                }
                Слово(слово, Стиль.Буквы, 21, где, хуже ? Стиль.КРАСНОЕ : new Color("#4d6a35"));
                где += ш + 24;
            }
        }
        foreach (string с in _л.заметили)
        {
            _строка++;
            _y += 14;
            if (Рисую)
                Глаз(new Vector2(x + 9, _y + 11));
            Абзац(с, 16, x + 28, право, Стиль.ЧЕРНИЛА);
        }
        if (_л.мысль.Length > 0)
        {
            _строка++;
            _y += 20;
            Абзац(_л.мысль, 17, x, право, new Color("#5d3a30"));
        }
    }

    /// <summary>Еда, вода, топливо: сколько есть, что убыло и семь клеток — дни.</summary>
    private void Днями(НаПолке р, double дней, float x, float право)
    {
        _строка++;
        _y += 44;
        bool мало = дней < ЛистДня.МАЛО;
        Слово(р.что, Стиль.Буквы, 26, x, Стиль.ЧЕРНИЛА);
        Слово(Сколько(р.есть), Стиль.Буквы, 29, x + 142, мало ? Стиль.КРАСНОЕ : Стиль.ЧЕРНИЛА);
        Сдвиг(р.сдвиг, x + 204);
        if (!Рисую)
            return;
        float кл = 22, от = право - ЛистДня.КЛЕТОК * (кл + 5);
        var цвет = мало ? Стиль.КРАСНОЕ : КАРАНДАШ;
        for (int n = 0; n < ЛистДня.КЛЕТОК; n++)
        {
            var к = new Rect2(от + n * (кл + 5), _y - 20, кл, кл);
            // закрашено карандашом: штрихи наискось, а не заливка
            float полна = (float)ЛистДня.Клетка(дней, n) * кл;
            for (float ш = 3; ш < полна + кл; ш += 4)
            {
                float x1 = Mathf.Min(ш, полна), x0 = Mathf.Max(0, ш - кл);
                if (x1 > x0)
                    _холст!.DrawLine(к.Position + new Vector2(x0, Mathf.Min(кл, ш - x0)), к.Position + new Vector2(x1, ш - x1), цвет, 2.2f, true);
            }
            _холст!.DrawRect(к, new Color(цвет, 0.75f), false, 1.6f);
        }
    }

    private static string Сколько(double n) => Дом.Ядро.Текст.Ф(System.Math.Round(n, 1), 1).Replace(".0", "", System.StringComparison.Ordinal);

    private void Сдвиг(double d, float x)
    {
        if (System.Math.Abs(d) >= 0.05)
            Слово(Дом.Ядро.Текст.Знак(d, 1).Replace(".0", "", System.StringComparison.Ordinal), Стиль.Буквы, 19, x,
                  d < 0 ? Стиль.КРАСНОЕ : new Color("#4d6a35"));
    }

    private void Слово(string что, Font шрифт, int кегль, float x, Color цвет)
    {
        if (Рисую)
            _холст!.DrawString(шрифт, new Vector2(x, _y), что, HorizontalAlignment.Left, -1, кегль, цвет);
    }

    private void Абзац(string что, int кегль, float x, float право, Color цвет)
    {
        var ш = ThemeDB.FallbackFont;
        if (Рисую)
            _холст!.DrawMultilineString(ш, new Vector2(x, _y + ш.GetAscent(кегль)), что, HorizontalAlignment.Left, право - x, кегль, -1, цвет);
        _y += ш.GetMultilineStringSize(что, HorizontalAlignment.Left, право - x, кегль).Y;
    }

    private void По_центру(string что, Font шрифт, int кегль, float x, float y, float ширина, Color цвет)
        => _холст!.DrawString(шрифт, new Vector2(x, y), что, HorizontalAlignment.Center, ширина, кегль, цвет);

    /// <summary>Глаз на полях: это видели или слышали другие.</summary>
    private void Глаз(Vector2 где)
    {
        var т = new Vector2[17];
        for (int i = 0; i < т.Length; i++)
        {
            float a = Mathf.Tau * i / 16;
            т[i] = где + new Vector2(10 * Mathf.Cos(a), 5.5f * Mathf.Sin(a) * Mathf.Abs(Mathf.Sin(a)));
        }
        var ц = КАРАНДАШ;
        _холст!.DrawPolyline(т, ц, 1.6f, true);
        _холст!.DrawCircle(где, 2.8f, ц);
    }
}
