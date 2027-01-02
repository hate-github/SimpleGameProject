// Причёска соседа (24.12.2026; мужчины — 28.12, автору: «Сделать мужчинам разные причёски?» —
// «Да, сделать»). Модель человека у игры одна, мужская, и женщину
// выдавали только черты лица тушью. Теперь на голове — волосы или платок
// (`конвейер/причёски_кодом.py`), а кому что — решается здесь, без движка:
// пол и возраст — из данных жильца, прочее — от имени, без броска. Мужчин дома узнают по
// голове, и им стрижка — списком (`ЖИЛЬЦЫ`), а безымянным — от имени, как женщинам.

namespace Дом.Экран;

public static class Причёска
{
    /// <summary>С этого возраста на улицу — в платке, а не в шапке.</summary>
    public const int ПЛАТОК_С = 55;
    /// <summary>С этого возраста волосы седые.</summary>
    public const int СЕДЫЕ_С = 58;

    /// <summary>Так начинается имя незнакомого в чужом доме (`ВстречаВГороде`).</summary>
    public const string НЕЗНАКОМЫЙ = "чужой_";

    public const string ПЛАТОК = "Headscarf";
    public static readonly IReadOnlyList<string> ВОЛОСЫ = new[] { "HairBob", "HairLong", "HairBun" };

    /// <summary>Под шапку — свой файл, без темени: сквозь шапку волосы лезли клочьями.</summary>
    public const string ПОД_ШАПКОЙ = "Hat";

    /// <summary>Цвета волос и платков, sRGB: зимние, неяркие.</summary>
    public static readonly IReadOnlyList<string> ЦВЕТА = new[] { "#4a3222", "#2b211c", "#8a6236", "#6e3a22", "#b08d55" };
    public static readonly IReadOnlyList<string> ПЛАТКИ = new[] { "#8f3434", "#46658a", "#8a7a5a", "#5b7350" };
    public const string СЕДИНА = "#a9a59d";

    /// <summary>Мужские стрижки безымянным: молодым — любые, с сорока пяти — короткие и с залысинами.</summary>
    public static readonly IReadOnlyList<string> СТРИЖКИ = new[] { "HairCrop", "HairCrew", "HairPart", "HairMessy", "HairBuzz", "HairFringe" };
    public static readonly IReadOnlyList<string> СТРИЖКИ_СТАРШИХ = new[] { "HairReceding", "HairCrop", "HairBack", "HairCrew" };

    /// <summary>Виски выбриты: под шапкой волос не видно, и файла без темени у неё нет.</summary>
    public const string ВЫБРИТЫ = "HairUndercut";

    /// <summary>Кто как стрижен. Вован — под ноль: один такой в доме; старика Аркадия не трогать — он
    /// из пролога, у окна, в своей шапке.</summary>
    public static readonly IReadOnlyDictionary<string, (string файл, string цвет)?> ЖИЛЬЦЫ =
        new Dictionary<string, (string, string)?>(StringComparer.Ordinal)
        {
            ["аркадий"] = null,
            ["игорь"] = ("HairShaggy", "#2b211c"),
            ["сергей"] = ("HairReceding", "#4a3222"),
            ["данила"] = ("HairPart", "#6b4a2b"),
            ["руслан"] = ("HairCrop", "#191310"),
            ["виктор"] = ("HairBack", СЕДИНА),
            ["костя"] = ("HairMessy", "#b08d55"),
            ["толик"] = ("HairBuzz", "#4a4038"),
            ["пётр"] = ("HairCrew", СЕДИНА),
            ["вован"] = null,
            ["кирюха"] = ("HairFringe", "#6e4a2c"),
            ["тоха"] = (ВЫБРИТЫ, "#241b16"),
        };

    /// <summary>Файл и цвет — или null: голова голая (или волосы под шапкой не видны).</summary>
    public static (string файл, string цвет)? Для(string id, string? пол, int возраст, bool без_шапки)
    {
        if (!string.Equals(пол, "ж", StringComparison.Ordinal))
            return Мужская(id, возраст) is not { } м || !без_шапки && м.файл == ВЫБРИТЫ ? null
                   : (без_шапки ? м.файл : м.файл + ПОД_ШАПКОЙ, м.цвет);
        if (возраст >= ПЛАТОК_С && !без_шапки)
            return (ПЛАТОК, ПЛАТКИ[Выбор(id, "платок", ПЛАТКИ.Count)]);
        // старшие волосы собирают; прочие — как у кого
        // пучка под шапкой не видно; жилицу узнают в лицо, а незнакомую — только по волосам
        var из = !без_шапки && id.StartsWith(НЕЗНАКОМЫЙ, StringComparison.Ordinal) ? ВОЛОСЫ.Where(в => в != "HairBun").ToList() : ВОЛОСЫ;
        string файл = возраст >= ПЛАТОК_С ? "HairBun" : из[Выбор(id, "волосы", из.Count)];
        return (без_шапки ? файл : файл + ПОД_ШАПКОЙ, возраст >= СЕДЫЕ_С ? СЕДИНА : ЦВЕТА[Выбор(id, "цвет", ЦВЕТА.Count)]);
    }

    private static (string файл, string цвет)? Мужская(string id, int возраст)
    {
        if (ЖИЛЬЦЫ.TryGetValue(id, out var своя))
            return своя;
        bool старший = возраст >= 45;
        if (старший && Выбор(id, "лысый", 6) == 0)
            return null;
        var из = старший ? СТРИЖКИ_СТАРШИХ : СТРИЖКИ;
        return (из[Выбор(id, "стрижка", из.Count)], возраст >= СЕДЫЕ_С ? СЕДИНА : ЦВЕТА[Выбор(id, "цвет", ЦВЕТА.Count)]);
    }

    /// <summary>Кто из жильцов и на улице без шапки (автор 02.01.2027: «почему все ходят в шапках?.. для разнообразия»):
    /// молодые и кому всё нипочём. Остальные — в ней.</summary>
    public static readonly IReadOnlySet<string> БЕЗ_ШАПКИ = new HashSet<string>(StringComparer.Ordinal)
        { "толик", "тоха", "костя", "данила", "руслан", "марина", "лида" };

    /// <summary>Ходит с непокрытой головой: жилец — по списку, прохожий — от имени, примерно каждый второй, а старшие реже.</summary>
    public static bool Ходит_без_шапки(string id, int возраст)
        => БЕЗ_ШАПКИ.Contains(id) || !ДОМА_СВОИ.Contains(id) && Выбор(id, "шапка", 100) < (возраст >= ПЛАТОК_С ? 25 : 52);

    private static readonly IReadOnlySet<string> ДОМА_СВОИ = new HashSet<string>(StringComparer.Ordinal)
    {
        "аркадий", "игорь", "сергей", "валя", "оксана", "марина", "данила", "лида", "тамара", "тоха", "руслан", "виктор",
        "кирюха", "костя", "толик", "нина", "пётр", "вован",
    };

    /// <summary>Шапка на голове: в платке её нет, дома — тоже.</summary>
    public static bool Шапка(string? файл, bool без_шапки) => !без_шапки && файл != ПЛАТОК;

    private static int Выбор(string id, string соль, int n) => (int)(Отпечаток(соль, id) % (uint)n);

    /// <summary>Число от имени: у похожих имён («…_4» и «…_5») — непохожее.</summary>
    public static uint Отпечаток(string соль, string id)
    {
        uint x = 2166136261;
        foreach (char c in соль + "|" + id)
            x = (x ^ c) * 16777619;
        return x ^ (x >> 15);
    }
}
