// Рука с вещью не уходит в пол (26.12.2026, замечания автора № 12, 14, 22): в сценке, где виден
// пол, — дверь, мебель, кирпич, пень — курсор можно увести хоть под нижний край, а вещь ложится на пол
// и дальше не идёт. Правило одно на все сценки: где у вещи и у кулака самый низ и на сколько их поднять.

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Дом.Экран;

public static class НадПолом
{
    /// <summary>Просвет между вещью и полом: лежит, а не врезалась.</summary>
    public const float ЗАПАС = 0.006f;

    /// <summary>Кулак на рукояти: от середины хвата до мизинца и до большого, толщина его и запястья, м.</summary>
    public const float ВДОЛЬ = 0.030f, КУЛАК_R = 0.047f, ЗАПЯСТЬЕ_R = 0.028f;

    private static readonly Vector3[] СТОРОНЫ = Стороны();

    private static Vector3[] Стороны()
    {
        var все = new List<Vector3>();
        for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
                for (int z = -2; z <= 2; z++)
                    if (Math.Max(Math.Abs(x), Math.Max(Math.Abs(y), Math.Abs(z))) == 2)
                        все.Add(Vector3.Normalize(new Vector3(x, y, z)));
        return все.ToArray();
    }

    /// <summary>Крайние точки модели (в её осях): самая дальняя в каждую сторону. По ним низ вещи
    /// виден в любом повороте, а рамка дала бы пустой угол — наклонная дрель висела бы над полом.</summary>
    public static Vector3[] Края(IReadOnlyList<Vector3> точки)
    {
        var край = new HashSet<Vector3>();
        foreach (var с in СТОРОНЫ)
        {
            float дальше = float.MinValue;
            var где = Vector3.Zero;
            foreach (var т in точки)
                if (Vector3.Dot(т, с) is var d && d > дальше)
                    (дальше, где) = (d, т);
            if (дальше > float.MinValue)
                край.Add(где);
        }
        var всё = new Vector3[край.Count];
        край.CopyTo(всё);
        return всё;
    }

    /// <summary>Самый низ вещи, поставленной на доску.</summary>
    public static float Низ(Vector3[] края, in ВещиНаДоске.Место м)
    {
        float низ = float.MaxValue;
        foreach (var к in края)
            низ = MathF.Min(низ, м.Точка(к).Y);
        return низ;
    }

    /// <summary>Самый низ кулака: два шара вдоль рукояти и срез запястья.</summary>
    public static float Низ(in КистьНаДоске к)
    {
        float мера = к.где.Y.Length();
        return MathF.Min(
            MathF.Min(к.где.Точка(new Vector3(0, ВДОЛЬ, 0)).Y, к.где.Точка(new Vector3(0, -ВДОЛЬ, 0)).Y) - КУЛАК_R * мера,
            к.запястье.Y - ЗАПЯСТЬЕ_R * мера);
    }

    /// <summary>На сколько поднять, чтобы лежало на полу, а не под ним; выше пола — ноль.</summary>
    public static float Поднять(float низ, float пол) => MathF.Max(0f, пол + ЗАПАС - низ);
}
