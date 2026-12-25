// Провод от вещи в руке (25.12.2026, автор: «провод проваливается сквозь землю»). Прежде — семь
// палок по прямой за край кадра, и у двери они уходили сквозь пол. Теперь провод выходит из вещи
// туда, куда смотрит её хвост, падает на пол своей тяжестью и лежит на нём до края кадра;
// пола в кадре нет (стена, печь) — свисает за нижний край.

using System.Numerics;

namespace Дом.Экран;

public static class Провод
{
    /// <summary>Точек в проводе: до пола и по полу.</summary>
    public const int ТОЧЕК = 30, ДО_ПОЛА = 17;

    /// <summary>
    /// Точки провода в осях доски: из <paramref name="от"/> по <paramref name="хвостом"/>, радиус
    /// <paramref name="r"/>; <paramref name="пол"/> — высота пола по Y доски или null.
    /// </summary>
    public static void Линией(Vector3 от, Vector3 хвостом, float r, float? пол, Span<Vector3> точки)
    {
        var к = хвостом.LengthSquared() > 1e-8f ? Vector3.Normalize(хвостом) : -Vector3.UnitY;
        if (пол is not { } п)
        {
            var низ = new Vector3(от.X + 0.22f, -1.35f, от.Z + 0.10f);
            for (int i = 0; i < точки.Length; i++)
                точки[i] = Кривая(от, от + к * 0.17f, new Vector3(от.X + 0.24f, -0.55f, от.Z + 0.14f), низ, i / (точки.Length - 1f));
            return;
        }
        float лежит = п + r;
        var вдоль = Vector3.Normalize(new Vector3(0.93f, 0f, 0.36f));
        // место касания едет за рукой вполсилы: провод волочится, а не ездит с нею целиком
        float высоко = MathF.Max(0f, от.Y - лежит);
        var лёг = new Vector3(от.X * 0.75f + 0.26f + 0.10f * высоко, лежит, MathF.Max(0.26f, от.Z * 0.7f + 0.12f));
        var изгиб = от + к * MathF.Min(0.17f, 0.05f + 0.35f * высоко);
        for (int i = 0; i < точки.Length; i++)
        {
            Vector3 т;
            if (i < ДО_ПОЛА)
                т = Кривая(от, изгиб, лёг - вдоль * (0.10f + 0.16f * высоко), лёг, i / (ДО_ПОЛА - 1f));
            else
            {
                float s = (i - ДО_ПОЛА + 1f) / (точки.Length - ДО_ПОЛА);
                т = лёг + вдоль * (1.5f * s) + new Vector3(-вдоль.Z, 0, вдоль.X) * (0.06f * MathF.Sin(s * 9f) * MathF.Min(1f, s * 4f));
            }
            // сам хвост вещи может быть и ниже — а провод сквозь пол не идёт
            точки[i] = i == 0 ? т : т with { Y = MathF.Max(т.Y, лежит) };
        }
    }

    private static Vector3 Кривая(Vector3 а, Vector3 б, Vector3 в, Vector3 г, float т)
    {
        float с = 1f - т;
        return а * (с * с * с) + б * (3f * с * с * т) + в * (3f * с * т * т) + г * (т * т * т);
    }
}
