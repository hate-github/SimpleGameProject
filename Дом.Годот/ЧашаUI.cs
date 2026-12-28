// Меню над чашей зала (25.12.2026, замечание автора № 54): имя, сколько уровней горит, что
// прибавит следующий, сколько на него нужно углей и сколько их есть. Что написано —
// `Дом.Экран.МенюЧаши`; здесь — рисунок: та же обугленная корка, что под словами глаза, с краем
// цвета самого огня, а вместо чисел «сколько из скольких» — угольки: горящие и пустые.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ЧашаUI : Control
{
    private static readonly Color ТУСКЛО = new("#a89a80"), СВЕТЛО = new("#f0dfbd"), ПУСТО = new("#4a3a30"), ДНО = new("#17100d");

    private readonly ПлашкаUI _плашка = new() { Плотно = 0.90f };
    private readonly Рисунок _рисунок;
    private МенюЧаши? _меню;
    private string _клавиша = "";
    private Color _цвет = new("#ffb040");
    private Vector2 _где;
    private float _видно, _t, _вспышка;
    private int _был = -1;
    private string _чья = "";

    public ЧашаUI()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _рисунок = new Рисунок(this) { MouseFilter = MouseFilterEnum.Ignore };
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_плашка);
        AddChild(_рисунок);
    }

    /// <summary>
    /// Прогреть в темноте: первое наведение собирало шейдер корки и рисовало буквы трёх кеглей —
    /// три кадра по 25–50 мс (F2 № 31). По меню в кадр, почти прозрачным: движок рисует всё,
    /// чья плотность больше 0.007. Прогрето — false.
    /// </summary>
    public bool Прогреть(IReadOnlyList<МенюЧаши> все, string клавиша)
    {
        if (_грели_при != Мера)
            (_грели_при, _прогрето, Греть) = (Мера, 0, true);       // окно другого размера — буквы других кеглей
        if (_прогрето >= все.Count * 2)
        {
            if (Греть)
                (_меню, _чья, _видно, Греть) = (null, "", 0f, false);
            return false;
        }
        // каждое — два кадра: нарисовать и показать
        (_меню, _клавиша, _чья) = (все[_прогрето++ / 2], клавиша, "");
        Поставить(_меню, Size / 2, 0.012f, 0f, сразу: true);
        return true;
    }

    private int _прогрето;
    private float _грели_при;

    /// <summary>Меню ещё не рисовались ни разу.</summary>
    public bool Греть { get; private set; } = true;

    /// <summary>Кадр. Меню — null: чаши под прицелом нет, гаснет то, что было. <paramref name="над"/> —
    /// куда на экране приходится край чаши; <paramref name="клавиша"/> — чем бросить, пусто — нечем.</summary>
    public void Кадр(МенюЧаши? меню, Vector2 над, Color цвет, string клавиша, float dt)
    {
        _t += dt;
        if (меню is not null)
        {
            if (!string.Equals(_чья, меню.имя, StringComparison.Ordinal))
            {
                _чья = меню.имя;
                _был = меню.уровень;
                _видно = 0f;
                _где = над;
            }
            if (меню.уровень > _был)
                _вспышка = 1f;                      // уровень прибавился на глазах
            _был = меню.уровень;
            (_меню, _клавиша, _цвет) = (меню, клавиша, цвет);
            _где = _где.Lerp(над, 1f - Mathf.Exp(-dt * 14f));
        }
        _видно = Mathf.MoveToward(_видно, меню is null ? 0f : 1f, dt * 6f);
        _вспышка = Mathf.MoveToward(_вспышка, 0f, dt * 1.1f);
        if (_меню is not { } м || _видно <= 0f)
        {
            _плашка.Visible = _рисунок.Visible = false;
            return;
        }
        Поставить(м, _где, _видно, dt, сразу: false);
    }

    private void Поставить(МенюЧаши м, Vector2 где, float видно, float dt, bool сразу)
    {
        float мера = Мера;
        var размер = new Vector2(ШИРИНА, Высота(м)) * мера;
        // над чашей; не влезло — ниже, но в кадре
        var угол = new Vector2(Mathf.Clamp(где.X - размер.X / 2, 20 * мера, Size.X - размер.X - 20 * мера),
                               Mathf.Clamp(где.Y - размер.Y - 18 * мера + (1f - видно) * 26f * мера, 20 * мера, Size.Y - размер.Y - 20 * мера));
        var лист = new Rect2(угол, размер);
        _плашка.Вид(new ПлашкаСлов(6f, 0.55f, м.хватает ? 4.2f : 2.4f, 0f, 0f, 0f, 0f, м.хватает ? 0.85f : 0.45f, _цвет.R, _цвет.G, _цвет.B));
        _плашка.Обнять(лист, мера, видно, dt);
        _рисунок.Visible = true;
        _рисунок.Modulate = new Color(1, 1, 1, видно);
        // меню ходит за чашей — двигается сам лист, а буквы на нём прежние
        _рисунок.Position = угол.Round();
        _рисунок.Size = размер;
        if (сразу || МенюЧаши.Пора(_лист, м, _клавиша, мера, _t, _вспышка > 0f))
        {
            _лист = new(м, _клавиша, мера, _t);
            _рисунок.QueueRedraw();
        }
    }

    private МенюЧаши.Лист? _лист;               // что сейчас нарисовано
    private float Мера => Mathf.Max(Size.Y / 1080f, 0.62f);

    private const float ШИРИНА = 470f, ПОЛЕ = 30f, СТРОКА = 34f;

    private static float Высота(МенюЧаши м)
        => 116f + (м.полна ? СТРОКА : СТРОКА * м.даст.Count) + (м.ещё is null ? 0f : СТРОКА) + (м.полна ? 34f : м.хватает ? 92f : 56f);

    private sealed partial class Рисунок : Control
    {
        private readonly ЧашаUI _чей;
        public Рисунок(ЧашаUI чей) => _чей = чей;
        public override void _Draw() => _чей.Рисовать(this);
    }

    private readonly Vector2[] _стрелка = new Vector2[3];
    private readonly Color[] _цвета = new Color[1];

    private void Рисовать(Control л)
    {
        if (_меню is not { } м)
            return;
        float k = Мера;
        var (о, буквы, слова) = (Vector2.Zero, Стиль.Буквы, ThemeDB.FallbackFont);
        float лево = о.X + ПОЛЕ * k, право = о.X + (ШИРИНА - ПОЛЕ) * k, y = о.Y + 48 * k;

        void Слово(string что, float x, float низ, int кегль, Color цвет, Font шрифт, bool справа = false)
        {
            int к = Mathf.RoundToInt(кегль * k);
            float ш = справа ? шрифт.GetStringSize(что, HorizontalAlignment.Left, -1, к).X : 0f;
            var где = new Vector2(x - ш, низ);
            л.DrawStringOutline(шрифт, где, что, HorizontalAlignment.Left, -1, к, Mathf.RoundToInt(5 * k), new Color(0, 0, 0, 0.85f));
            л.DrawString(шрифт, где, что, HorizontalAlignment.Left, -1, к, цвет);
        }

        Слово(м.имя, лево, y, 36, СВЕТЛО.Lerp(Colors.White, _вспышка), буквы);
        // уровни: сколько горит, следующий — ждёт
        y += 30 * k;
        for (int i = 0; i < м.предел; i++)
            Уголёк(л, new Vector2(лево + (13 + i * 34) * k, y), 12 * k, i < м.уровень ? 1f : 0f,
                   i == м.уровень && м.хватает ? 0.5f + 0.5f * Mathf.Sin(_t * 4f) : i == м.уровень - 1 ? _вспышка : 0f, i);

        y += 44 * k;
        if (м.полна)
        {
            Слово(м.что, лево, y, 22, СВЕТЛО, слова);
            y += СТРОКА * k;
        }
        foreach (var п in м.даст)
        {
            Слово(п.что, лево, y, 22, СВЕТЛО, слова);
            int к = Mathf.RoundToInt(24 * k);
            float ш = слова.GetStringSize(п.станет, HorizontalAlignment.Left, -1, к).X;
            Слово(п.станет, право, y, 24, _цвет.Lerp(Colors.White, 0.35f), слова, справа: true);
            // стрелка — рисунком
            float х = право - ш - 16 * k, в = y - 8 * k;
            _стрелка[0] = new Vector2(х, в);
            _стрелка[1] = new Vector2(х - 11 * k, в - 6 * k);
            _стрелка[2] = new Vector2(х - 11 * k, в + 6 * k);
            _цвета[0] = _цвет;
            л.DrawPrimitive(_стрелка, _цвета, System.Array.Empty<Vector2>());
            Слово(п.было, х - 20 * k, y, 22, ТУСКЛО, слова, справа: true);
            y += СТРОКА * k;
        }
        if (м.ещё is { } ещё)
        {
            Слово(ещё, лево, y, 22, _цвет.Lerp(Colors.White, 0.35f), слова);
            y += СТРОКА * k;
        }
        if (м.полна)
        {
            Слово(м.Сколько, лево, y - 2 * k, 22, _цвет.Lerp(Colors.White, 0.2f), слова);
            return;
        }
        // цена: столько угольков, сколько нужно; есть — горят
        y -= 12 * k;
        Трещина(л, new Vector2(лево, y), new Vector2(право, y), k);
        y += 30 * k;
        for (int i = 0; i < м.цена; i++)
            Уголёк(л, new Vector2(лево + (10 + i * 27) * k, y - 7 * k), 9.5f * k, i < м.горит ? 1f : 0f, 0f, i + 7);
        Слово(м.Сколько, право, y, 22, м.хватает ? СВЕТЛО : ТУСКЛО, слова, справа: true);
        if (_клавиша.Length > 0)
            Слово(_клавиша, лево, y + 38 * k, 22, СВЕТЛО, слова);
    }

    private static ImageTexture? _угольки;

    /// <summary>Лист угольков — раз на игру (`Дом.Экран.УзорУгольков`).</summary>
    private static ImageTexture Угольки() => _угольки ??= ImageTexture.CreateFromImage(Image.CreateFromData(
        (УзорУгольков.ВИДОВ + 1) * УзорУгольков.КЛЕТКА, УзорУгольков.КЛЕТКА, false, Image.Format.La8, УзорУгольков.Лист()));

    /// <summary>Уголёк: горит — с отсветом и светлой серединой, пустой — ямка с ободком. Только картинкой:
    /// круг и многоугольник заводят в видеокарте по буферу, а меню рисуется двенадцать раз в секунду.</summary>
    private void Уголёк(Control л, Vector2 где, float r, float горит, float миг, int зерно)
    {
        void Клетка(int вид, float пол, Color цвет)
            => л.DrawTextureRectRegion(Угольки(), new Rect2(где - Vector2.One * пол, Vector2.One * пол * 2),
                                       new Rect2(вид * УзорУгольков.КЛЕТКА, 0, УзорУгольков.КЛЕТКА, УзорУгольков.КЛЕТКА), цвет);
        void Обломок(float во, Color цвет) => Клетка(зерно % УзорУгольков.ВИДОВ, r * УзорУгольков.ПОЛЕ * во, цвет);

        float дышит = 0.85f + 0.15f * Mathf.Sin(_t * 2.6f + зерно * 1.7f);
        float сила = Mathf.Max(горит, миг * 0.8f);
        if (сила > 0f)
            Клетка(УзорУгольков.ОТСВЕТ, r * УзорУгольков.ПОЛЕ_ОТСВЕТА, _цвет with { A = сила * дышит });
        Обломок(1.16f, new Color(0, 0, 0, 0.9f));
        Обломок(1f, ПУСТО.Lerp(_цвет.Darkened(0.35f), сила));
        Обломок(горит > 0f ? 0.72f : 0.70f, ДНО.Lerp(_цвет.Lerp(new Color("#fff3c8"), 0.25f + 0.35f * дышит), сила));
        if (горит > 0f)
            Обломок(0.34f, new Color("#fff6da") with { A = 0.85f * дышит });
    }

    /// <summary>Черта между «что даст» и «сколько»: ломаная, тлеет к середине. Звеньями: линия — четыре
    /// точки без буфера, а ломаная целиком — с буфером.</summary>
    private void Трещина(Control л, Vector2 а, Vector2 б, float k)
    {
        const int ЗВЕНЬЕВ = 9;
        Vector2 Точка(int i) => а.Lerp(б, i / (float)ЗВЕНЬЕВ) + new Vector2(0, (i % 2 == 0 ? -1 : 1) * (1.2f + 1.6f * Mathf.PosMod(i * 0.618f, 1f)) * k);
        for (int i = 0; i < ЗВЕНЬЕВ; i++)
            л.DrawLine(Точка(i), Точка(i + 1), _цвет with { A = 0.16f + 0.62f * Mathf.Sin((i + 0.5f) / ЗВЕНЬЕВ * Mathf.Pi) }, 2f * k);
    }
}
