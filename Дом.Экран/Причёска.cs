// Причёска соседки (24.12.2026). Модель человека у игры одна, мужская, и женщину
// выдавали только черты лица тушью. Теперь на голове — волосы или платок
// (`конвейер/причёски_кодом.py`), а кому что — решается здесь, без движка:
// пол и возраст — из данных жильца, прочее — от имени, без броска.

namespace Дом.Экран;

public static class Причёска
{
    /// <summary>С этого возраста на улицу — в платке, а не в шапке.</summary>
    public const int ПЛАТОК_С = 55;
    /// <summary>С этого возраста волосы седые.</summary>
    public const int СЕДЫЕ_С = 58;

    public const string ПЛАТОК = "Headscarf";
    public static readonly IReadOnlyList<string> ВОЛОСЫ = new[] { "HairBob", "HairLong", "HairBun" };

    /// <summary>Под шапку — свой файл, без темени: сквозь шапку волосы лезли клочьями.</summary>
    public const string ПОД_ШАПКОЙ = "Hat";

    /// <summary>Цвета волос и платков, sRGB: зимние, неяркие.</summary>
    public static readonly IReadOnlyList<string> ЦВЕТА = new[] { "#4a3222", "#2b211c", "#8a6236", "#6e3a22", "#b08d55" };
    public static readonly IReadOnlyList<string> ПЛАТКИ = new[] { "#8f3434", "#46658a", "#8a7a5a", "#5b7350" };
    public const string СЕДИНА = "#a9a59d";

    /// <summary>Файл и цвет — или null: мужчина, у него шапка и стрижка.</summary>
    public static (string файл, string цвет)? Для(string id, string? пол, int возраст, bool без_шапки)
    {
        if (!string.Equals(пол, "ж", StringComparison.Ordinal))
            return null;
        if (возраст >= ПЛАТОК_С && !без_шапки)
            return (ПЛАТОК, ПЛАТКИ[Выбор(id, "платок", ПЛАТКИ.Count)]);
        // старшие волосы собирают; прочие — как у кого
        string файл = возраст >= ПЛАТОК_С ? "HairBun" : ВОЛОСЫ[Выбор(id, "волосы", ВОЛОСЫ.Count)];
        return (без_шапки ? файл : файл + ПОД_ШАПКОЙ, возраст >= СЕДЫЕ_С ? СЕДИНА : ЦВЕТА[Выбор(id, "цвет", ЦВЕТА.Count)]);
    }

    /// <summary>Шапка на голове: в платке её нет, дома — тоже.</summary>
    public static bool Шапка(string? файл, bool без_шапки) => !без_шапки && файл != ПЛАТОК;

    private static int Выбор(string id, string соль, int n)
    {
        uint x = 2166136261;
        foreach (char c in соль + "|" + id)
            x = (x ^ c) * 16777619;
        x ^= x >> 15;
        return (int)(x % (uint)n);
    }
}
