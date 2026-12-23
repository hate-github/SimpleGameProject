// След сапога (23.12.2026): отпечатки на снегу и мокрые шаги в подъезде были
// прямоугольными плашками — двор выглядел усыпанным дощечками. Форма подошвы —
// здесь, без движка; картинку из неё печёт `Мир.Следы.cs`.

namespace Дом.Экран;

public static class Подошва
{
    /// <summary>Размер следа, м.</summary>
    public const float ШИРИНА = 0.12f, ДЛИНА = 0.31f;
    /// <summary>Где кончается каблук и начинается подошва, доля длины от пятки.</summary>
    public const float КАБЛУК = 0.27f, ПОДЪЁМ = 0.36f;

    /// <summary>
    /// Насколько снег продавлен в точке, 0–1. <paramref name="u"/> — поперёк,
    /// 0 слева, 1 справа; <paramref name="v"/> — вдоль, 0 у пятки, 1 у носка.
    /// Левая нога — зеркало правой: большой палец у середины хода.
    /// </summary>
    public static float Сила(float u, float v, bool левая)
    {
        if (u is < 0 or > 1 || v is < 0 or > 1)
            return 0;
        float x = (левая ? u : 1 - u) * 2 - 1;              // +1 — внутренний край
        float центр = v > КАБЛУК ? 0.16f * MathF.Sin((v - КАБЛУК) / (1 - КАБЛУК) * MathF.PI * 0.75f) : 0f;
        float полуширина;
        if (v < КАБЛУК)                                       // каблук: круглый сзади, ровный спереди
            полуширина = 0.62f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Max(0, 0.13f - v) / 0.13f, 2)));
        else if (v < ПОДЪЁМ)                                  // подъём снега почти не касается
            return MathF.Abs(x - центр) < 0.4f ? 0.22f : 0f;
        else
        {
            float t = (v - ПОДЪЁМ) / (1 - ПОДЪЁМ);            // подошва: шире у пальцев, круглый носок
            полуширина = (0.56f + 0.26f * MathF.Sin(MathF.Min(1, t / 0.55f) * MathF.PI / 2))
                         * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Max(0, t - 0.55f) / 0.45f, 2.4f)));
        }
        if (MathF.Abs(x - центр) > полуширина)
            return 0;
        // рубчик поперёк: канавка продавлена слабее
        return (v * ДЛИНА / 0.036f) % 1f < 0.34f ? 0.5f : 1f;
    }

    /// <summary>Сколько метров тропинки на одной картинке и сколько на ней следов.</summary>
    public const float ТРОПА_ДЛИНА = 1.6f, ТРОПА_ШИРИНА = 1.3f;
    public const int ТРОПА_СЛЕДОВ = 28;

    /// <summary>Колея: ёлочка протектора и две канавки. <paramref name="u"/> — поперёк,
    /// <paramref name="v"/> — вдоль, доля картинки; вдоль сходится сама с собой.</summary>
    public static float Колея(float u, float v)
    {
        float x = MathF.Abs(u * 2 - 1);
        if (x > 0.92f)
            return 0;
        float шаг = v * 24 + x * 1.4f;                        // 24 шашки на картинку, скошены к краю
        return x is > 0.28f and < 0.4f ? 0.35f : шаг - MathF.Floor(шаг) < 0.62f ? 0.9f : 0.45f;
    }

    /// <summary>
    /// Натоптанная тропинка: следы внахлёст туда и обратно, к середине гуще;
    /// под ними снег примят. Вдоль (<c>[,y]</c>) картинка сходится сама с собой.
    /// </summary>
    public static float[,] Тропа(int ш, int в)
    {
        var густо = new float[ш, в];
        var кость = new Random(2312);
        float мх = ТРОПА_ШИРИНА / ш, му = ТРОПА_ДЛИНА / в;
        for (int y = 0; y < в; y++)
            for (int x = 0; x < ш; x++)
            {
                // примято посередине; край ходит волной — по целому числу волн на картинку
                float a = MathF.Tau * y / в, край = 0.62f + 0.1f * MathF.Sin(2 * a + 1) + 0.07f * MathF.Sin(5 * a);
                float d = MathF.Abs((x + 0.5f) / ш * 2 - 1) / край;
                густо[x, y] = 0.3f * Math.Clamp((1 - d) / 0.45f, 0, 1);
            }
        for (int i = 0; i < ТРОПА_СЛЕДОВ; i++)
        {
            float cx = 0.42f * (float)(кость.NextDouble() + кость.NextDouble() - 1), cy = ТРОПА_ДЛИНА * (i + (float)кость.NextDouble()) / ТРОПА_СЛЕДОВ;
            float угол = (float)(кость.NextDouble() - 0.5) * 0.7f + (кость.Next(2) == 0 ? 0 : MathF.PI), тон = 0.6f + 0.4f * (float)кость.NextDouble();
            bool левая = i % 2 == 0;
            float c = MathF.Cos(угол), s = MathF.Sin(угол);
            int r = (int)(ДЛИНА / му * 0.65f) + 1, rx = (int)(ДЛИНА / мх * 0.65f) + 1, ix = (int)((cx + ТРОПА_ШИРИНА / 2) / мх), iy = (int)(cy / му);
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -rx; dx <= rx; dx++)
                {
                    int px = ix + dx, py = ((iy + dy) % в + в) % в;
                    if (px < 0 || px >= ш)
                        continue;
                    float lx = dx * мх, ly = dy * му;
                    float с = Сила((lx * c + ly * s) / ШИРИНА + 0.5f, (-lx * s + ly * c) / ДЛИНА + 0.5f, левая) * тон;
                    густо[px, py] = MathF.Max(густо[px, py], с);
                }
        }
        return густо;
    }
}
