// Фигуры для `_Draw` без буферов видеокарты (28.12.2026, F2 № 18, 19). Свои `DrawColoredPolygon`,
// `DrawCircle`, `DrawPolyline`, `DrawArc` движок кладёт в новые буферы — на каждую фигуру при каждой
// перерисовке, — а драйвер раз в несколько секунд разбирает отжившие: кадр стоял до секунды у чаши
// зала, до четверти — над открытым рюкзаком. `DrawPrimitive` (до четырёх точек) буфера не заводит:
// из таких кусочков здесь и складывается всё остальное. Вид тот же, край у линий — с тем же сглаживанием.

using Godot;

namespace Дом.Годот;

internal static class Фигуры
{
    private static readonly Vector2[] _три = new Vector2[3], _четыре = new Vector2[4];
    private static readonly Color[] _цвет = new Color[1], _цвета = new Color[4];
    private static readonly Vector2[] _без_картинки = [];

    /// <summary>Край линии сходит на нет за столько точек — как у сглаженных линий движка.</summary>
    private const float ПЕРО = 1.25f;

    /// <summary>Многоугольник одной краской, любой: и вогнутый.</summary>
    public static void Фигура(this CanvasItem л, Vector2[] точки, Color цвет)
    {
        if (точки.Length < 3)
            return;
        if (точки.Length == 3)
        {
            Треугольник(л, точки[0], точки[1], точки[2], цвет);
            return;
        }
        int[] номера = Geometry2D.TriangulatePolygon(точки);
        for (int i = 0; i + 2 < номера.Length; i += 3)
            Треугольник(л, точки[номера[i]], точки[номера[i + 1]], точки[номера[i + 2]], цвет);
    }

    /// <summary>Круг одной краской; <paramref name="сглажен"/> — с мягким краем.</summary>
    public static void Круг(this CanvasItem л, Vector2 где, float r, Color цвет, bool сглажен = false)
    {
        if (r <= 0f)
            return;
        int звеньев = Mathf.Clamp(Mathf.CeilToInt(r * 0.7f) * 2, 12, 64);
        Vector2 На(int i) => где + Vector2.FromAngle(Mathf.Tau * i / звеньев) * r;
        for (int i = 0; i < звеньев; i += 2)
            Четыре(л, где, На(i), На(i + 1), На(i + 2), цвет);
        if (сглажен)
            for (int i = 0; i < звеньев; i++)
                Кайма(л, На(i), На(i + 1), где, цвет);
    }

    /// <summary>Дуга толщиной <paramref name="толщина"/>; край мягкий.</summary>
    public static void Дуга(this CanvasItem л, Vector2 где, float r, float от, float до, int точек, Color цвет, float толщина)
    {
        float t = толщина / 2f;
        int звеньев = Mathf.Max(1, точек - 1);
        for (int i = 0; i < звеньев; i++)
        {
            var (а, б) = (Vector2.FromAngle(Mathf.Lerp(от, до, i / (float)звеньев)), Vector2.FromAngle(Mathf.Lerp(от, до, (i + 1) / (float)звеньев)));
            Полоса(л, где + а * r, где + б * r, а * t, б * t, цвет);
        }
    }

    /// <summary>Ломаная; первая точка равна последней — замкнута. На изломе звенья сходятся углом.</summary>
    public static void Ломаная(this CanvasItem л, IReadOnlyList<Vector2> точки, Color цвет, float толщина)
    {
        int n = точки.Count;
        if (n < 2)
            return;
        bool кольцо = n > 3 && точки[0].IsEqualApprox(точки[n - 1]);
        Vector2 Вбок(int i)
        {
            Vector2? до = i > 0 ? точки[i] - точки[i - 1] : кольцо ? точки[0] - точки[n - 2] : null;
            Vector2? после = i < n - 1 ? точки[i + 1] - точки[i] : кольцо ? точки[1] - точки[0] : null;
            var а = (до ?? после!.Value).Normalized().Orthogonal();
            var б = (после ?? до!.Value).Normalized().Orthogonal();
            var угол = (а + б).Normalized();
            float к = угол.Dot(а);
            // острый излом далеко не выносить: угол срезан
            return (к < 0.35f ? а : угол / к) * (толщина / 2f);
        }
        var было = Вбок(0);
        for (int i = 0; i + 1 < n; i++)
        {
            var стало = Вбок(i + 1);
            Полоса(л, точки[i], точки[i + 1], было, стало, цвет);
            было = стало;
        }
    }

    // звено линии: середина и два мягких края
    private static void Полоса(CanvasItem л, Vector2 а, Vector2 б, Vector2 ша, Vector2 шб, Color цвет)
    {
        Четыре(л, а - ша, а + ша, б + шб, б - шб, цвет);
        var (на, нб) = (ша.Normalized() * ПЕРО, шб.Normalized() * ПЕРО);
        Край(л, а + ша, б + шб, б + шб + нб, а + ша + на, цвет);
        Край(л, а - ша, б - шб, б - шб - нб, а - ша - на, цвет);
    }

    private static void Кайма(CanvasItem л, Vector2 а, Vector2 б, Vector2 середина, Color цвет)
        => Край(л, а, б, б + (б - середина).Normalized() * ПЕРО, а + (а - середина).Normalized() * ПЕРО, цвет);

    private static void Край(CanvasItem л, Vector2 а, Vector2 б, Vector2 вне_б, Vector2 вне_а, Color цвет)
    {
        (_четыре[0], _четыре[1], _четыре[2], _четыре[3]) = (а, б, вне_б, вне_а);
        _цвета[0] = _цвета[1] = цвет;
        _цвета[2] = _цвета[3] = цвет with { A = 0f };
        л.DrawPrimitive(_четыре, _цвета, _без_картинки);
    }

    private static void Треугольник(CanvasItem л, Vector2 а, Vector2 б, Vector2 в, Color цвет)
    {
        (_три[0], _три[1], _три[2], _цвет[0]) = (а, б, в, цвет);
        л.DrawPrimitive(_три, _цвет, _без_картинки);
    }

    private static void Четыре(CanvasItem л, Vector2 а, Vector2 б, Vector2 в, Vector2 г, Color цвет)
    {
        (_четыре[0], _четыре[1], _четыре[2], _четыре[3], _цвет[0]) = (а, б, в, г, цвет);
        л.DrawPrimitive(_четыре, _цвет, _без_картинки);
    }
}
