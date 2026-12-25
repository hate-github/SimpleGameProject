// Верёвка волока (25.12.2026, автор: «верёвка выглядит нереалистично»). Прежде — две палки углом.
// Теперь одна линия: от груза к кулаку, из кулака — свободный хвост. Не натянута — провисает и ложится
// на пол, лишнее уходит вбок волной; натянута — прямая. Оси доски «на полу»: Z — от пола к глазу.

using System.Numerics;

namespace Дом.Экран;

public static class Верёвка
{
    /// <summary>Точек всего и сколько из них — от груза до кулака; остальные — хвост.</summary>
    public const int ТОЧЕК = 28, ДО_КУЛАКА = 14;

    /// <summary>
    /// Линия верёвки: от узла <paramref name="узел"/> к кулаку <paramref name="кулак"/>; <paramref name="лишку"/> —
    /// на сколько верёвка длиннее, чем до него (доска); <paramref name="дрожь"/> — натянутая перед срывом дрожит.
    /// Хвост длиной <paramref name="хвост"/> падает из кулака по <paramref name="хвостом"/> и лежит на полу.
    /// </summary>
    public static void Линией(Vector3 узел, Vector3 кулак, float лишку, float r, float дрожь, Vector3 хвостом, float хвост, Span<Vector3> точки)
    {
        var путь = кулак - узел;
        float длина = MathF.Max(1e-4f, путь.Length());
        // стрела дуги: у пологой длиннее хорды на 8/3·s²/l
        float стрела = MathF.Sqrt(MathF.Max(0f, лишку) * длина * 0.375f);
        var вбок = new Vector3(-путь.Y, путь.X, 0f);
        вбок = вбок.LengthSquared() > 1e-8f ? Vector3.Normalize(вбок) : Vector3.UnitY;
        for (int i = 0; i < ДО_КУЛАКА; i++)
        {
            float s = i / (ДО_КУЛАКА - 1f), дуга = 4f * s * (1f - s);
            var т = узел + путь * s;
            float ниже = т.Z - стрела * дуга, лежит = MathF.Max(0f, r - ниже);
            // что не поместилось над полом — ложится на него вбок
            т += вбок * (лежит * 1.1f * MathF.Sin(s * MathF.PI * 2f) - 0.25f * стрела * дуга + дрожь * дуга * MathF.Sin(s * 19f));
            точки[i] = т with { Z = MathF.Max(r, ниже) };
        }
        var к = хвостом.LengthSquared() > 1e-8f ? Vector3.Normalize(хвостом) : -Vector3.UnitX;
        var по_полу = new Vector3(к.X, к.Y, 0f);
        по_полу = по_полу.LengthSquared() > 1e-6f ? Vector3.Normalize(по_полу) : -Vector3.UnitX;
        int n = точки.Length - ДО_КУЛАКА;
        float высоко = MathF.Max(0f, кулак.Z - r), падает = MathF.Min(хвост * 0.85f, высоко * 1.25f);
        высоко = MathF.Min(высоко, хвост * 0.85f);                // короче, чем до пола, — висит
        for (int i = 1; i <= n; i++)
        {
            float s = хвост * i / n;
            var в = new Vector3(-по_полу.Y, по_полу.X, 0f);
            // сперва — куда смотрит кулак, потом отвесно, потом лёжа — ленивой волной
            float f = падает > 1e-4f ? Math.Clamp(s / падает, 0f, 1f) : 1f, лёжа = MathF.Max(0f, s - падает);
            var т = кулак + по_полу * (высоко * 0.55f * (1f - (1f - f) * (1f - f)) + лёжа * 0.86f)
                    + в * (0.10f * хвост * MathF.Sin(лёжа / MathF.Max(1e-4f, хвост) * 7.5f));
            точки[ДО_КУЛАКА + i - 1] = т with { Z = MathF.Max(r, кулак.Z - высоко * f * f) };
        }
    }

    /// <summary>Петля вокруг трубы или воротника: замкнутое кольцо радиуса <paramref name="R"/> поперёк <paramref name="ось"/>.</summary>
    public static void Петлёй(Vector3 где, Vector3 ось, float R, float наклон, Span<Vector3> точки)
    {
        var а = Vector3.Normalize(ось);
        var u = Vector3.Normalize(Vector3.Cross(а, MathF.Abs(а.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX));
        var v = Vector3.Cross(а, u);
        for (int i = 0; i < точки.Length; i++)
        {
            float t = i / (точки.Length - 1f) * MathF.Tau;
            точки[i] = где + (u * MathF.Cos(t) + v * MathF.Sin(t)) * R + а * (наклон * MathF.Sin(t));
        }
    }
}
