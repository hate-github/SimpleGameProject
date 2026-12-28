// Каков продукт на столе: бугры, стёсанные ножом бока, сужение к хвостику (28.12.2026, F2 № 14:
// «картошка слишком круглая, можно наверное взять объект который игрок до этого чистил»).
// Клубень в чистке (`Стол3D.Клубнем`) и он же под ножом (`Стол3D.Тело`) — по одним правилам.

namespace Дом.Экран;

public static class ФормаПродукта
{
    /// <summary>Какой из начищенных клубней кладут под нож: первый, что лёг на тарелку.</summary>
    public const int ПОД_НОЖ = 0;

    /// <summary>Клубень у одного конца чуть уже: во сколько раз на этой доле длины (−1…1).</summary>
    public static float Уже(int номер, float вдоль) => 1f - 0.07f * вдоль * MathF.Sin(номер * 2.3f + 1f);

    /// <summary>Бугры клубня: насколько тут толще ровного (точка единичного шара, длинная ось — Y).</summary>
    public static float Бугор(int номер, float x, float y, float z)
        => (0.05f * MathF.Sin(2.1f * x + 3.3f * y + номер * 1.9f) + 0.035f * MathF.Sin(4.2f * z - 2.7f * y + номер * 3.1f))
           * MathF.Sqrt(MathF.Max(0f, 1f - y * y));

    /// <summary>Во сколько раз бок продукта ближе к оси, чем у ровного круглого: <paramref name="место"/> —
    /// где вдоль, 0…1, <paramref name="угол"/> — с какой стороны (π/2 — верх). Картошка — та, что чистили:
    /// шесть плоских полос от ножа, бугры, сама приплюснута; свёкла — неровная.</summary>
    public static float Бок(string что, float место, float угол)
    {
        float вдоль = 1f - 2f * место, кольцо = MathF.Sqrt(MathF.Max(0f, 1f - вдоль * вдоль)), a = MathF.Cos(угол), b = MathF.Sin(угол);
        if (что.Contains("картош", StringComparison.OrdinalIgnoreCase))
        {
            float полоса = До_полосы(Полоса(угол), угол);
            float плоско = 0.88f / MathF.Sqrt(0.88f * 0.88f * a * a + b * b);
            return полоса * плоско * Уже(ПОД_НОЖ, вдоль) * (1f + Бугор(ПОД_НОЖ, a * кольцо, вдоль, b * кольцо));
        }
        if (что.Contains("свёкл", StringComparison.OrdinalIgnoreCase))
            return 0.97f + 0.03f * MathF.Sin(3f * угол + 2f) * кольцо + 0.02f * MathF.Sin(5f * угол + 6f * вдоль);
        return 1f;
    }

    /// <summary>Какая полоса от ножа смотрит в эту сторону: ближняя к оси из шести — рука снимает их не поровну.</summary>
    public static int Полоса(float угол)
    {
        int какая = 0;
        for (int k = 1; k < Чистка.ПОЛОС; k++)
            if (До_полосы(k, угол) < До_полосы(какая, угол))
                какая = k;
        return какая;
    }

    // на сколько радиусов от оси плоскость этой полосы под таким углом; смотрит от неё — далеко
    private static readonly float[] ГЛУБИНА = { 0.90f, 0.84f, 0.89f, 0.93f, 0.85f, 0.91f }, ПОВЁРНУТА = { 0.05f, -0.08f, 0.10f, -0.04f, 0.07f, -0.06f };

    private static float До_полосы(int k, float угол)
    {
        float в_лицо = MathF.Cos(угол - MathF.Tau * k / Чистка.ПОЛОС - ПОВЁРНУТА[k]);
        return в_лицо < 0.2f ? 9f : ГЛУБИНА[k] / в_лицо;
    }

    /// <summary>Сколько на продукте плоских полос от ножа: он чищеный.</summary>
    public static int Граней(string что) => что.Contains("картош", StringComparison.OrdinalIgnoreCase) ? Чистка.ПОЛОС : 0;

    /// <summary>Во сколько раз длинный продукт тут тоньше, чем у толстого конца: морковь — к хвостику (он слева, под рукой).</summary>
    public static float Сужение(string что, float место)
        => что.Contains("морков", StringComparison.OrdinalIgnoreCase) ? 0.58f + 0.42f * MathF.Sqrt(Math.Clamp(место, 0f, 1f)) : 1f;
}
