// Ограда зданий похода (23.12.2026): школа, больница и соседний подъезд стояли
// за голой плитой, а за калиткой мир кончался — земля обрывалась, дальше небо.
// Здесь — плиты с ромбами (`FencePanel`, как во дворе и на заводе), створки
// калитки и улица напротив. Без движка; строит `Мир.Ограда.cs`.
//
// Оси — здания: x вправо, если смотреть с улицы на фасад, z — к улице.

namespace Дом.Экран;

public static class Ограда
{
    /// <summary>Ширина плиты модели; полпроёма калитки; от середины забора до плиты.</summary>
    public const float ПЛИТА = 3.0f, ПРОЁМ = 1.0f, ОТ_ЗАБОРА = 0.16f;
    /// <summary>Створка (`GateLeaf`): петля модели и вылет от петли.</summary>
    public const float ПЕТЛЯ = -0.70f, СТВОРКА = 1.33f;
    /// <summary>Невидимая граница: за калиткой улица только на вид — уходят по [E]. Стоит
    /// в проёме так, чтобы упёршийся герой был ещё перед областью калитки
    /// (<see cref="ОБЛАСТЬ"/> от забора): изнутри области луч её не видит, и «домой» пропадало.</summary>
    public static readonly float ГРАНИЦА = -0.2f, ОБЛАСТЬ = 0.4f;

    public readonly record struct Плита(float x, float z, float рыск, float ширина);

    /// <summary>Ряд плит от точки до точки без щелей: плиты чуть сжаты, а не внахлёст.</summary>
    private static IEnumerable<float> Ряд(float от, float до, out float ширина)
    {
        int n = Math.Max(1, (int)Math.Ceiling((до - от) / ПЛИТА - 0.02f));
        float ш = ширина = (до - от) / n;
        return Enumerable.Range(0, n).Select(i => от + (i + 0.5f) * ш);
    }

    /// <summary>Плиты лицом во двор: полуширина двора, задний и передний забор.</summary>
    public static List<Плита> Плиты(float дш, float зад, float перёд)
    {
        var п = new List<Плита>();
        foreach (float x in Ряд(ПРОЁМ, дш, out float ш))
        {
            п.Add(new(x, перёд - ОТ_ЗАБОРА, 180f, ш));
            п.Add(new(-x, перёд - ОТ_ЗАБОРА, 180f, ш));
        }
        foreach (float z in Ряд(зад, перёд, out float г))
        {
            п.Add(new(-дш + ОТ_ЗАБОРА, z, 90f, г));
            п.Add(new(дш - ОТ_ЗАБОРА, z, -90f, г));
        }
        foreach (float x in Ряд(-дш, дш, out float з))
            п.Add(new(x, зад + ОТ_ЗАБОРА, 0f, з));
        return п;
    }

    /// <summary>Распахнутые створки: нуль модели и рыск; петля — у края проёма.</summary>
    public static readonly (float x, float z, float рыск)[] СТВОРКИ = { Створка(1.1f, 78f), Створка(-1.1f, 104f) };

    private static (float x, float z, float рыск) Створка(float петля_x, float рыск)
    {
        double у = рыск * Math.PI / 180;
        return (петля_x - ПЕТЛЯ * (float)Math.Cos(у), -0.34f + ПЕТЛЯ * (float)Math.Sin(у), рыск);
    }

    public sealed record ДомНапротив(float x, float z, float ш, float в, float г, float рыск);

    /// <summary>Дома через дорогу — от переднего забора: первый против калитки, за ним город.</summary>
    public static ДомНапротив[] Напротив(string здание) => здание switch
    {
        "школа" => new ДомНапротив[] { new(-9, 27, 36, 14, 12, 0), new(27, 38, 24, 25.2f, 14, -8), new(-46, 34, 30, 14, 12, 90) },
        "больница" => new ДомНапротив[] { new(8, 29, 30, 25.2f, 13, 0), new(-28, 25, 36, 14, 12, 5), new(48, 30, 30, 14, 12, 90) },
        _ => new ДомНапротив[] { new(5, 26, 36, 14, 12, 180), new(-34, 30, 30, 14, 12, 90), new(40, 32, 30, 14, 12, 90) },
    };

    /// <summary>Фонари вдоль дороги — от переднего забора.</summary>
    public static readonly (float x, float z)[] ФОНАРИ = { (2.6f, 5.5f), (-13f, 5.5f), (18f, 5.5f) };
}
