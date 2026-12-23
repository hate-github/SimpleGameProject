// Что за дверью колонии (23.12.2026, решение автора): окраина города. Домов
// мало, и стоят они поодиночке в поле; к центру — гуще и выше, а сам центр
// отсюда — полоса у горизонта. Здесь план, картина — `Дом.Годот/Конец3D.Окраина.cs`.

namespace Дом.Экран;

/// <summary>Дом на плане: где стоит, сколько вдоль и вглубь, метров, и куда повёрнут, градусы.</summary>
public sealed record ДомОкраины(float x, float z, float ширина, int этажей, float глубина, float рыск);

public static class Окраина
{
    public const float ЭТАЖ = 2.8f;

    /// <summary>Дорога от ворот к центру: половина ширины и куда она уводит.</summary>
    public const float ОБОЧИНА = 2.7f, УВОДИТ = 0.10f;
    public static float Дорога(float z) => -z * УВОДИТ;

    /// <summary>Дальше этого — уже центр: дома стоят сплошь.</summary>
    public const float ЦЕНТР_С = -215f, ЦЕНТР_ДО = -330f, ЦЕНТР_ШИРЕ = 190f;

    /// <summary>Те, что поодиночке.</summary>
    public static readonly IReadOnlyList<ДомОкраины> ДОМА = new[]
    {
        new ДомОкраины(-31f, -74f, 34f, 5, 11f, 24f),
        new ДомОкраины(43f, -104f, 22f, 9, 13f, -18f),
        new ДомОкраины(-66f, -146f, 40f, 9, 12f, 10f),
        new ДомОкраины(79f, -172f, 44f, 5, 12f, -8f),
    };

    /// <summary>Недострой: плиты на колоннах, до крыши не дошли.</summary>
    public static readonly ДомОкраины НЕДОСТРОЙ = new(27f, -56f, 15f, 3, 9f, -14f);

    /// <summary>Дома центра: чем ближе к концу дороги, тем выше.</summary>
    public static IReadOnlyList<(float x, float z, float ш, float в, float г)> Центр()
    {
        var из = new List<(float, float, float, float, float)>();
        var кость = new Random(1986);
        float К(float от, float до) => от + (до - от) * (float)кость.NextDouble();
        for (int ряд = 0; ряд < 4; ряд++)
        {
            float z = ЦЕНТР_С + (ЦЕНТР_ДО - ЦЕНТР_С) * ряд / 3f;
            for (float x = -ЦЕНТР_ШИРЕ; x < ЦЕНТР_ШИРЕ;)
            {
                float ш = К(9f, 26f);
                float к_центру = 1f - Math.Clamp(MathF.Abs(x - Дорога(z)) / ЦЕНТР_ШИРЕ, 0f, 1f);
                float в = К(11f, 17f) + 30f * к_центру * к_центру * К(0.5f, 1.2f) + ряд * 3f;
                // дорога доходит до первого ряда — и теряется между домами
                if (ряд > 0 || MathF.Abs(x + ш / 2 - Дорога(z)) > ш / 2 + ОБОЧИНА)
                    из.Add((x + ш / 2, z + К(-6f, 6f), ш, в, К(10f, 14f)));
                x += ш + К(1f, 13f - 8f * к_центру);
            }
        }
        return из;
    }
}
