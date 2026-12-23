// Карта вместо полоски дороги (правка автора 23.12.2026). Лист от руки: улицы,
// железка, река, дома штрихом; места, о которых герой знает; путь — пунктиром
// по улицам, пройденное — чернилами погуще, и метка идёт по нему. Что где лежит —
// `Дом.Экран.КартаПохода`; доля дороги — у шкалы дела (`ДелоUI.доля`), сама шкала
// под картой не видна.

using Godot;
using Дом.Экран;
using Точка = Дом.Экран.КартаПохода.Точка;

namespace Дом.Годот;

public partial class КартаПоходаUI : Control
{
    private static readonly Color БУМАГА = new("#d9cba6"), СГИБ = new("#b7a67c"), ТУШЬ = new("#2b2620"),
                                  УЛИЦА = new("#efe6cb"), ДОМА = new("#b9a981"), ВОДА = new("#8fa3a3"), КРАСНЫЙ = new("#a3271d");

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

    private void Линия(IReadOnlyList<Точка> л, Color цвет, float толщина)
    {
        var т = new Vector2[л.Count];
        for (int i = 0; i < т.Length; i++)
            т[i] = Т(л[i]);
        DrawPolyline(т, цвет, толщина * _м, true);
        foreach (var у in т[1..^1])
            DrawCircle(у, толщина * _м / 2, цвет);
    }

    private void Слово(string текст, Vector2 где, float кегль, Color цвет, float поворот = 0)
    {
        int к = Mathf.Max(8, Mathf.RoundToInt(кегль * _м));
        DrawSetTransform(где, поворот);
        DrawString(ThemeDB.FallbackFont, Vector2.Zero, текст, HorizontalAlignment.Left, -1, к, цвет);
        DrawSetTransform(Vector2.Zero);
    }

    public override void _Draw()
    {
        if (_путь.Count < 2)
            return;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.03f, 0.03f, 0.035f, 0.94f));
        _м = Mathf.Min(Size.X * 0.92f / КартаПохода.ШИРИНА, Size.Y * 0.84f / КартаПохода.ВЫСОТА);
        var лист = new Vector2(КартаПохода.ШИРИНА, КартаПохода.ВЫСОТА) * _м;
        _угол = new Vector2((Size.X - лист.X) / 2, (Size.Y - лист.Y) * 0.4f);
        DrawRect(new Rect2(_угол + Vector2.One * _м, лист), new Color(0, 0, 0, 0.5f));
        DrawRect(new Rect2(_угол, лист), БУМАГА);
        // сложенный вчетверо лист: сгибы, потёртый край
        foreach (float x in new[] { 0.25f, 0.5f, 0.75f })
            DrawLine(_угол + new Vector2(лист.X * x, 0), _угол + new Vector2(лист.X * x, лист.Y), СГИБ, 0.35f * _м, true);
        DrawLine(_угол + new Vector2(0, лист.Y / 2), _угол + new Vector2(лист.X, лист.Y / 2), СГИБ, 0.35f * _м, true);

        // дома вдоль улиц — штрихом, без броска: место решает номер
        Кварталы();
        Линия(КартаПохода.РЕКА, ВОДА, 5f);
        foreach (var (_, линия) in КартаПохода.УЛИЦЫ)
            Линия(линия, ТУШЬ, 3.0f);
        foreach (var (_, линия) in КартаПохода.УЛИЦЫ)
            Линия(линия, УЛИЦА, 2.3f);
        Железка();
        Слово("ул. Заречная", Т(new(100, 75.5f)), 3.0f, ТУШЬ, 0.02f);
        Слово("ул. Садовая", Т(new(56.6f, 40)), 3.0f, ТУШЬ, -1.52f);

        // места: чего герой не знает, того на листе нет
        foreach (var (м, знание) in _места)
        {
            if (знание == КартаПохода.Знание.НЕТ)
                continue;
            if (КартаПохода.Круг(знание) is > 0 and var круг)
            {
                for (int i = 0; i < 26; i += 2)
                    DrawArc(Т(м.где), круг * _м, i * Mathf.Tau / 26, (i + 1.1f) * Mathf.Tau / 26, 6, КРАСНЫЙ, 0.45f * _м, true);
                Слово("?", Т(м.где + new Точка(-1.6f, 2.6f)), 8f, КРАСНЫЙ);
                Слово("бункер — где-то тут", Т(м.где + new Точка(-13, -круг - 1.5f)), 3.2f, ТУШЬ);
                continue;
            }
            Дом_на_листе(Т(м.где), м.id == куда ? КРАСНЫЙ : ТУШЬ, 1.5f);
            Слово(м.подпись, Т(м.где + м.подпись_где), 3.4f, ТУШЬ);
        }
        // свой дом — крупнее и подписан
        Дом_на_листе(Т(КартаПохода.ДОМ), КРАСНЫЙ, 2.2f);
        Слово("дом", Т(КартаПохода.ДОМ + new Точка(-3.2f, -4.2f)), 3.8f, ТУШЬ);

        // путь: впереди — бледно, пройденное — густо, метка — где он сейчас
        double сейчас = где;
        foreach (var (от, до, доля) in _штрихи)
        {
            bool прошёл = _до >= _от ? доля <= сейчас : доля >= сейчас;
            DrawLine(Т(от), Т(до), прошёл ? КРАСНЫЙ : new Color(КРАСНЫЙ, 0.42f), (прошёл ? 1.0f : 0.7f) * _м, true);
        }
        var метка = Т(КартаПохода.На(_путь, сейчас));
        float скок = Mathf.Abs(Mathf.Sin((float)_качка * 6f)) * 0.8f * _м;
        DrawCircle(метка, 1.2f * _м, new Color(0, 0, 0, 0.25f));
        DrawCircle(метка - new Vector2(0, 3.4f * _м + скок), 1.7f * _м, ТУШЬ);
        DrawColoredPolygon(new[] { метка - new Vector2(1.4f * _м, 2.6f * _м + скок), метка - new Vector2(-1.4f * _м, 2.6f * _м + скок), метка - new Vector2(0, скок) }, ТУШЬ);
        DrawCircle(метка - new Vector2(0, 3.4f * _м + скок), 0.7f * _м, БУМАГА);

        Посередине(_слово, _угол.Y + лист.Y + 5.2f * _м, 4.0f, new Color("#e8e2d0"));
        Посередине(_внизу, _угол.Y + лист.Y + 9.8f * _м, 3.0f, new Color("#a9a290"));
    }

    private void Посередине(string текст, float y, float кегль, Color цвет)
    {
        if (текст.Length == 0)
            return;
        int к = Mathf.Max(10, Mathf.RoundToInt(кегль * _м));
        DrawString(ThemeDB.FallbackFont, new Vector2(0, y), текст, HorizontalAlignment.Center, Size.X, к, цвет);
    }

    private void Дом_на_листе(Vector2 где, Color цвет, float размер)
    {
        float р = размер * _м;
        DrawRect(new Rect2(где - new Vector2(р, р * 0.8f), new Vector2(р * 2, р * 1.6f)), цвет);
        DrawRect(new Rect2(где - new Vector2(р, р * 0.8f) * 0.55f, new Vector2(р * 2, р * 1.6f) * 0.55f), БУМАГА);
    }

    private void Кварталы()
    {
        foreach (var (_, л) in КартаПохода.УЛИЦЫ)
            for (int i = 0; i + 1 < л.Count; i++)
            {
                var ход = л[i + 1] - л[i];
                int n = (int)(ход.Длина / 8f);
                var вбок = new Точка(-ход.y, ход.x) * (1f / ход.Длина);
                for (int к = 0; к < n; к++)
                    foreach (int сторона in new[] { -1, 1 })
                    {
                        int номер = i * 31 + к * 7 + (сторона > 0 ? 3 : 0);
                        if (номер % 4 == 1)
                            continue;
                        var т = л[i] + ход * ((к + 0.5f) / n) + вбок * (сторона * (4.6f + номер % 3));
                        if (т.x < 4 || т.y < 4 || т.x > КартаПохода.ШИРИНА - 4 || т.y > КартаПохода.ВЫСОТА - 4)
                            continue;
                        DrawSetTransform(Т(т), Mathf.Atan2(ход.y, ход.x));
                        DrawRect(new Rect2(-2.6f * _м, -1.1f * _м, (4f + номер % 3) * _м, 2.2f * _м), ДОМА);
                        DrawSetTransform(Vector2.Zero);
                    }
            }
    }

    private void Железка()
    {
        var л = КартаПохода.ЖЕЛЕЗКА;
        Линия(л, ТУШЬ, 0.5f);
        float всего = КартаПохода.Длина(л);
        for (float s = 1; s < всего; s += 2.4f)
        {
            var (а, б) = (КартаПохода.На(л, (s - 0.2f) / всего), КартаПохода.На(л, (s + 0.2f) / всего));
            var ход = б - а;
            var вбок = new Точка(-ход.y, ход.x) * (1.4f / MathF.Max(1e-4f, ход.Длина));
            DrawLine(Т(а + вбок), Т(а - вбок), ТУШЬ, 0.4f * _м, true);
        }
    }
}
