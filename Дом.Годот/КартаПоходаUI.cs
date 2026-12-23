// Карта вместо полоски дороги (правка автора 23.12.2026). Лист — печатный план
// района, старый и сложенный вчетверо (`карта/лист.png`, рисует
// `конвейер/карта_кодом.py`; 24.12: «антуражней, под стать игре»); поверх — рука
// героя: подписи мест, о которых он знает, путь красным карандашом по улицам,
// пройденное — гуще, и канцелярская кнопка идёт по нему. Что где лежит —
// `Дом.Экран.КартаПохода`; доля дороги — у шкалы дела (`ДелоUI.доля`), сама шкала
// под картой не видна.

using Godot;
using Дом.Экран;
using Точка = Дом.Экран.КартаПохода.Точка;

namespace Дом.Годот;

public partial class КартаПоходаUI : Control
{
    private const string ПАПКА = "res://карта/";
    private static readonly Color ТУШЬ = new("#2b2620"), КРАСНЫЙ = new("#a3271d"), РУЧКА = new("#22284a");
    private static readonly Dictionary<string, Texture2D?> _листы = new(System.StringComparer.Ordinal);

    private static Texture2D? Лист(string имя)
    {
        if (!_листы.TryGetValue(имя, out var т))
            _листы[имя] = т = ResourceLoader.Exists(ПАПКА + имя + ".png") ? GD.Load<Texture2D>(ПАПКА + имя + ".png") : null;
        return т;
    }

    private IReadOnlyList<Точка> _путь = System.Array.Empty<Точка>();
    private IReadOnlyList<(Точка от, Точка до, double доля)> _штрихи = System.Array.Empty<(Точка, Точка, double)>();
    private IReadOnlyList<(КартаПохода.Место место, КартаПохода.Знание знание)> _места = System.Array.Empty<(КартаПохода.Место, КартаПохода.Знание)>();
    private string _слово = "", _внизу = "";
    private double _от, _до, _доля, _качка;

    /// <summary>Куда идём (id похода) — для проб.</summary>
    public string куда { get; private set; } = "";

    /// <summary>Сколько пути от дома пройдено — для проб.</summary>
    public double где => _от + (_до - _от) * _доля;

    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    /// <summary>Развернуть: путь к месту <paramref name="id"/>, метка идёт от доли
    /// <paramref name="от"/> до <paramref name="до"/> (домой — от единицы к нулю).</summary>
    public void Показать(string id, string слово, string внизу, double от, double до,
                         IReadOnlyList<(КартаПохода.Место, КартаПохода.Знание)> места)
    {
        куда = id;
        _путь = КартаПохода.Путь(id);
        if (_путь.Count < 2)
            return;
        _штрихи = КартаПохода.Пунктир(_путь);
        _места = места;
        (_слово, _внизу, _от, _до, _доля) = (слово, внизу, от, до, 0);
        Visible = true;
        QueueRedraw();
    }

    public void Убрать()
    {
        Visible = false;
        куда = "";
    }

    /// <summary>Доля дороги — каждым кадром, пока она идёт.</summary>
    public void Идёт(double доля, double delta)
    {
        _доля = доля;
        _качка += delta;
        QueueRedraw();
    }

    // лист: посередине экрана, с полями; единица листа — _м точек
    private float _м;
    private Vector2 _угол;

    private Vector2 Т(Точка т) => _угол + new Vector2(т.x, т.y) * _м;

    /// <summary>Точек листа-картинки на единицу карты (`К` конвейера).</summary>
    private const float ТОЧЕК = 12f;

    /// <summary>Подпись рукой: картинка серединой в точке; нет файла — шрифтом.</summary>
    private void Слово(string имя, string запасное, Точка где)
    {
        if (Лист(имя) is { } т)
        {
            var р = т.GetSize() / ТОЧЕК * _м;
            DrawTextureRect(т, new Rect2(Т(где) - р / 2, р), false);
            return;
        }
        int к = Mathf.Max(8, Mathf.RoundToInt(3.4f * _м));
        DrawString(ThemeDB.FallbackFont, Т(где) - new Vector2(20 * _м, -1.2f * _м), запасное, HorizontalAlignment.Center, 40 * _м, к, ТУШЬ);
    }

    /// <summary>Обведено от руки: полтора оборота, второй мимо первого.</summary>
    private void Обвести(Точка где, float ш, float в, Color цвет, float толщина, int зерно)
    {
        var т = new Vector2[52];
        for (int i = 0; i < т.Length; i++)
        {
            float у = зерно * 1.3f + i * 0.18f, д = 1f + 0.06f * Mathf.Sin(у * 2.3f + зерно) + 0.05f * i / т.Length;
            т[i] = Т(где) + new Vector2(Mathf.Cos(у) * ш * д, Mathf.Sin(у) * в * д) * _м;
        }
        DrawPolyline(т, цвет, толщина * _м, true);
    }

    public override void _Draw()
    {
        if (_путь.Count < 2)
            return;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.025f, 0.024f, 0.027f, 0.97f));
        _м = Mathf.Min(Size.X * 0.94f / КартаПохода.ШИРИНА, Size.Y * 0.86f / КартаПохода.ВЫСОТА);
        var лист = new Vector2(КартаПохода.ШИРИНА, КартаПохода.ВЫСОТА) * _м;
        _угол = new Vector2((Size.X - лист.X) / 2, (Size.Y - лист.Y) * 0.32f);
        if (Лист("лист") is { } план)
        {
            DrawTextureRect(план, new Rect2(_угол + Vector2.One * 1.2f * _м, лист), false, new Color(0, 0, 0, 0.55f));
            DrawTextureRect(план, new Rect2(_угол, лист), false);
        }

        // места: чего герой не знает, того на листе нет
        foreach (var (м, знание) in _места)
        {
            if (!КартаПохода.Подписано(м.id, знание, куда))
                continue;
            if (КартаПохода.Круг(знание) is > 0 and var круг)
            {
                Обвести(м.где, круг, круг * 0.85f, new Color(КРАСНЫЙ, 0.8f), 0.4f, 3);
                Слово("бункер_где", "бункер где-то тут", м.где);
                continue;
            }
            if (м.id == куда)
                Обвести(м.где, 5.6f, 3.6f, new Color(КРАСНЫЙ, 0.9f), 0.5f, м.id.Length);
            else if (м.id == "бункер")
                Обвести(м.где, 2.2f, 1.8f, РУЧКА, 0.35f, 2);
            Слово(м.id, м.подпись, м.где + м.подпись_где);
        }
        Обвести(КартаПохода.ДОМ, 4.4f, 3.0f, РУЧКА, 0.4f, 5);
        Слово("дом", "дом", КартаПохода.ДОМ + new Точка(0, -5.2f));

        // путь карандашом: впереди — бледно, пройденное — густо; нажим гуляет
        double сейчас = где;
        int н = 0;
        foreach (var (от, до, доля) in _штрихи)
        {
            bool прошёл = КартаПохода.Прошёл(доля, сейчас, _от, _до);
            float нажим = 1f + 0.22f * Mathf.Sin(н * 2.1f) + 0.12f * Mathf.Sin(н * 5.3f);
            var вбок = new Vector2(Mathf.Sin(н * 1.7f), Mathf.Cos(н++ * 2.9f)) * 0.14f * _м;
            DrawLine(Т(от) + вбок, Т(до) - вбок, прошёл ? КРАСНЫЙ : new Color(КРАСНЫЙ, 0.45f), (прошёл ? 0.95f : 0.62f) * нажим * _м, true);
        }

        // канцелярская кнопка — где он сейчас; на ходу чуть подпрыгивает
        var метка = Т(КартаПохода.На(_путь, сейчас));
        float скок = Mathf.Abs(Mathf.Sin((float)_качка * 5f)) * 0.7f * _м;
        DrawCircle(метка + new Vector2(0.8f * _м + скок * 0.6f, 0.9f * _м + скок * 0.6f), 1.8f * _м, new Color(0, 0, 0, 0.35f));
        var верх = метка - new Vector2(0, скок);
        DrawCircle(верх, 1.95f * _м, ТУШЬ);
        DrawCircle(верх, 1.62f * _м, new Color("#c23a2a"));
        DrawCircle(верх - new Vector2(0.2f, 0.25f) * _м, 0.95f * _м, new Color("#d9604a"));
        DrawCircle(верх - new Vector2(0.55f, 0.6f) * _м, 0.35f * _м, new Color("#f3d9c8"));

        Посередине(_слово, _угол.Y + лист.Y + 5.4f * _м, 4.0f, new Color("#e8e2d0"));
        Посередине(_внизу, _угол.Y + лист.Y + 9.8f * _м, 3.0f, new Color("#a9a290"));
    }

    private void Посередине(string текст, float y, float кегль, Color цвет)
    {
        if (текст.Length == 0)
            return;
        int к = Mathf.Max(10, Mathf.RoundToInt(кегль * _м));
        DrawString(ThemeDB.FallbackFont, new Vector2(0, y), текст, HorizontalAlignment.Center, Size.X, к, цвет);
    }
}
