// Кисть соседа на вещи (25.12.2026, автор: «очень плохие анимации держания
// оружия… эта же информация касается и NPC»). Прежде вещь стояла по телу, а рука
// махала сама: пальцы прямые, рукоять — рядом с ладонью или сквозь тыльную сторону.
//
// Теперь наоборот: вещь лежит в кулаке раз и навсегда (`В_кисти`), а поворачивается
// кисть — так, чтобы вещь смотрела, куда её несут (`Несёт`); запястье при этом
// гнётся не дальше человеческого (`Не_дальше`). Клип удара машет уже кулаком
// с рукоятью. Пальцы у модели — варежкой, одной цепочкой `HandIndex1–3`.
//
// Оси кисти (кость Mixamo, снято с модели): +Y — от запястья к пальцам,
// +Z — из ладони, большой палец — +X у правой и −X у левой. Метры.
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Дом.Экран;

/// <summary>Вещь в осях кисти: её X, Y, Z и начало (м).</summary>
public readonly record struct ВКисти(Vector3 X, Vector3 Y, Vector3 Z, Vector3 где)
{
    public Vector3 Точка(Vector3 своя) => где + X * своя.X + Y * своя.Y + Z * своя.Z;
}

/// <summary>Поворот кисти: куда смотрят её оси (мир или тело — как у того, кто спросил).</summary>
public readonly record struct ОсиКисти(Vector3 X, Vector3 Y, Vector3 Z);

public static class КистьСоседа
{
    /// <summary>Середина кулака: от запястья к пальцам и поверхность ладони, м.</summary>
    public const float ДАЛЬШЕ = 0.064f, ЛАДОНЬ = 0.007f;
    /// <summary>Рукоять лежит в кулаке наискось: рабочий конец — к пальцам, градусы.</summary>
    public const float НАИСКОСЬ = 20f;
    /// <summary>Насколько гнётся запястье, градусы: неся — как у человека; наводя ствол —
    /// сколько надо: ствол важнее.</summary>
    public const float ГНЁТСЯ = 42f, ГНЁТСЯ_ЦЕЛЯСЬ = 80f;

    /// <summary>Сгиб варежки по трём суставам, градусы: кулак на рукояти и щепоть.</summary>
    public static readonly (float а, float б, float в) КУЛАК = (18f, 88f, 88f), ЩЕПОТЬ = (12f, 48f, 42f);

    /// <summary>Радиус того, за что берётся сосед, м; толщины сверяет раздел «оружие в руках».</summary>
    public static readonly IReadOnlyDictionary<string, float> РАДИУС = new Dictionary<string, float>(StringComparer.Ordinal)
    {
        ["Hammer"] = 0.0145f, ["Axe"] = 0.0170f, ["Club"] = 0.0195f, ["Crowbar"] = 0.0130f, ["BoltCutter"] = 0.0250f,
        ["Saw"] = 0.0150f, ["Drill"] = 0.0170f, ["Welder"] = 0.0110f, ["GasBottle"] = 0.0110f, ["Knife"] = 0.0100f, ["Lockpick"] = 0.0060f,
        ["Pistol"] = 0.0160f, ["Shotgun"] = 0.0190f, ["Rifle"] = 0.0190f,
        ["Bag"] = 0.0060f, ["Water"] = 0.0100f, ["Basket"] = 0.0125f,
    };

    /// <summary>На сколько ствол выше линии «запястье — костяшки», градусы: рукоять пистолета
    /// почти поперёк кулака, шейка приклада — вдоль ладони.</summary>
    public static float Ствол_выше(string ассет) => ассет == "Pistol" ? 12f : 38f;

    /// <summary>Держат ли щепотью, а не кулаком: отмычку.</summary>
    public static bool Щепотью(string ассет) => ассет == "Lockpick";

    public static (float а, float б, float в) Пальцы(string ассет) => Щепотью(ассет) ? ЩЕПОТЬ : КУЛАК;

    /// <summary>Как вещь лежит в правой кисти; <paramref name="в_деле"/> — 0, пока несут (кулак
    /// там, где вещь уравновешена), и 1 в деле (на рукояти): рукоять скользит в кулаке.</summary>
    public static ВКисти В_кисти(string ассет, float в_деле)
    {
        float r = РАДИУС.TryGetValue(ассет, out var р) ? р : 0.015f;
        var середина = new Vector3(0, ДАЛЬШЕ, ЛАДОНЬ + r);
        float кулак = Хват.Кулак_соседа(ассет, false) + (Хват.Кулак_соседа(ассет, true) - Хват.Кулак_соседа(ассет, false)) * Math.Clamp(в_деле, 0f, 1f);
        if (Хват.СТВОЛЫ.Contains(ассет))
        {
            var (s, c) = MathF.SinCos(Ствол_выше(ассет) * MathF.PI / 180f);
            // ствол — к костяшкам и чуть к большому, верх вещи — к большому, правый бок — тыл
            var вперёд = new Vector3(s, c, 0);
            var верх = new Vector3(c, -s, 0);
            return Встать(-Vector3.UnitZ, верх, -вперёд, середина, new Vector3(0, Хват.Героя(ассет).правая_y, -кулак));
        }
        if (Щепотью(ассет))
        {
            // между большим и пальцами: крючок — вперёд, от кончиков
            var вдоль = Vector3.Normalize(new Vector3(0.35f, 1f, 0.25f));
            var вбок = Vector3.Normalize(Vector3.Cross(вдоль, Vector3.UnitZ));
            return Встать(вбок, вдоль, Vector3.Cross(вбок, вдоль), new Vector3(0.012f, 0.108f, 0.038f), new Vector3(0, кулак, 0));
        }
        {
            var (s, c) = MathF.SinCos(НАИСКОСЬ * MathF.PI / 180f);
            // рукоять — к большому пальцу и чуть к костяшкам; лезвие и загиб (+X) — туда, куда бьют, у молотка боёк — в −X
            var вдоль = new Vector3(c, s, 0);
            var бьёт = new Vector3(-s, c, 0);
            // у ножа модель стоит плашмя: +X — плоскость клинка, лезвие — вбок от неё
            if (ассет == "Hammer")
                return Встать(-бьёт, вдоль, Vector3.UnitZ, середина, new Vector3(0, кулак, 0));
            return ассет == "Knife"
                ? Встать(-Vector3.UnitZ, вдоль, -бьёт, середина, new Vector3(0, кулак, 0))
                : Встать(бьёт, вдоль, -Vector3.UnitZ, середина, new Vector3(0, кулак, 0));
        }
    }

    private static ВКисти Встать(Vector3 x, Vector3 y, Vector3 z, Vector3 середина, Vector3 точка)
        => new(x, y, z, середина - x * точка.X - y * точка.Y - z * точка.Z);

    /// <summary>Как повернуть правую кисть, чтобы вещь в ней смотрела вперёд и на
    /// <paramref name="вниз"/> градусов ниже горизонта; оси тела — у спросившего.</summary>
    public static ОсиКисти Несёт(string ассет, float вниз, Vector3 вперёд, Vector3 вверх, Vector3 вправо)
    {
        var (s, c) = MathF.SinCos(вниз * MathF.PI / 180f);
        var ось = вперёд * c - вверх * s;
        var в = В_кисти(ассет, 0f);
        // рабочий конец вещи в кисти: ствол — её −Z, прочее — +Y; ладонь — к ноге
        var конец = Хват.СТВОЛЫ.Contains(ассет) ? -в.Z : в.Y;
        // ось вещи лежит в плоскости XY кисти, ладонь (+Z) — влево: одного поворота в плоскости хватает
        if (Щепотью(ассет))
            конец = Vector3.Normalize(конец with { Z = 0 });
        var ладонь = -вправо;
        var вбок = Vector3.Cross(ладонь, ось);                 // к ней кисть повёрнута на 90° от оси вещи
        // ось = X·конец.X + Y·конец.Y; вбок = −X·конец.Y + Y·конец.X
        var x = ось * конец.X - вбок * конец.Y;
        var y = ось * конец.Y + вбок * конец.X;
        return new ОсиКисти(x, y, ладонь);
    }

    /// <summary>Кисть с тем, что висит: пальцы вниз, ладонь к ноге, ручка — вдоль хода.</summary>
    public static ОсиКисти Висит(bool левая, Vector3 вперёд, Vector3 вверх, Vector3 вправо)
        => левая ? new ОсиКисти(-вперёд, -вверх, вправо) : new ОсиКисти(вперёд, -вверх, -вправо);

    /// <summary>Левая под цевьём: ладонь вверх, пальцы — под ним вперёд и к дальнему боку. Оси — вещи.
    /// У пистолета — поверх правого кулака: ладонь к нему, пальцы вперёд.</summary>
    public static (ОсиКисти оси, Vector3 запястье) Цевьё(string ассет, Vector3 точка, bool у_груди = false)
    {
        var пистолет = ассет == "Pistol";
        // целясь, левая идёт сзади-слева, вдоль ствола; у груди ствол смотрит влево, и она
        // подходит к нему поперёк, от живота
        var y = Vector3.Normalize(пистолет ? new Vector3(0.15f, -0.2f, -1f) : у_груди ? new Vector3(0.90f, -0.30f, 0.20f) : new Vector3(0.80f, 0f, -0.60f));
        var z = пистолет ? Vector3.UnitX : Vector3.UnitY;
        z = Vector3.Normalize(z - y * Vector3.Dot(z, y));
        var x = Vector3.Cross(y, z);
        float r = пистолет ? 0.045f : 0.022f;
        return (new ОсиКисти(x, y, z), точка - y * ДАЛЬШЕ - z * (ЛАДОНЬ + r));
    }

    /// <summary>Запястье не ломается: пальцы — не дальше <paramref name="предел"/> градусов от
    /// продолжения предплечья; лишний поворот кисть возвращает целиком.</summary>
    public static ОсиКисти Не_дальше(ОсиКисти о, Vector3 предплечье, float предел)
    {
        if (предплечье.LengthSquared() < 1e-9f)
            return о;
        var п = Vector3.Normalize(предплечье);
        float угол = MathF.Acos(Math.Clamp(Vector3.Dot(о.Y, п), -1f, 1f)), лишнее = угол - предел * MathF.PI / 180f;
        if (лишнее <= 0)
            return о;
        var ось = Vector3.Cross(о.Y, п);
        ось = ось.LengthSquared() < 1e-9f ? о.X : Vector3.Normalize(ось);
        var q = Quaternion.CreateFromAxisAngle(ось, лишнее);
        return new ОсиКисти(Vector3.Transform(о.X, q), Vector3.Transform(о.Y, q), Vector3.Transform(о.Z, q));
    }
}
