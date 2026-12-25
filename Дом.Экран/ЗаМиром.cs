// За миром (23.12.2026, черновик сюжета автора): прямо от ворот, пока не кончится
// снег, — и жёлтый коридор, где ещё «не сделано». Там на гвозде ключ с биркой
// «12» от ячейки в подвале: в руках его не вынести, а в кармане — можно.
//
// Здесь — слова (`data/за_миром.json`), мерка поля и сам коридор: какие стены
// где стоят. Коридор бесконечный и не хранится: клетка считается от своего
// номера, поэтому вернулся — и всё на месте. Комнаты — `Поле3D`, `Коридор3D`
// и `ДомУзел.ЗаМиром.cs`. Дом в это время спит на вопросе, часы стоят.

using System.Text.Json.Nodes;

namespace Дом.Экран;

public sealed class ЗаМиром
{
    public const string ФАЙЛ = "за_миром.json";

    public static readonly IReadOnlySet<string> ДЕЛА = new HashSet<string>(StringComparer.Ordinal)
        { "свет", "глазки", "гаснет", "потолок", "бежать", "темно", "окно", "кивок", "чернота" };
    public static readonly IReadOnlySet<string> СОБЫТИЯ = new HashSet<string>(StringComparer.Ordinal) { "добежал", "двор" };
    public static readonly IReadOnlySet<string> МЕТКИ = new HashSet<string>(StringComparer.Ordinal)
        { "был", "провалился", "ключ", "слышал" };

    /// <summary>Сцены файла: шаги по порядку.</summary>
    public static readonly IReadOnlyList<string> СЦЕНЫ = new[] { "коридор", "эй", "ключ_в_руку", "замерло" };

    private static readonly СловаШагов СЛОВА = new(ФАЙЛ, ДЕЛА, СОБЫТИЯ, МЕТКИ);

    private readonly Dictionary<string, IReadOnlyList<ШагЗала>> _сцены = new(StringComparer.Ordinal);

    /// <summary>Мысли по дороге через поле: с какой доли пути — какая.</summary>
    public IReadOnlyList<(double доля, string мысль)> поле { get; }
    public IReadOnlyDictionary<string, string> ворота { get; }
    public IReadOnlyDictionary<string, string> мысли { get; }
    public IReadOnlyDictionary<string, string> дома { get; }
    public IReadOnlyDictionary<string, string> заметки { get; }
    public IReadOnlyDictionary<string, string> замерло { get; }

    public ЗаМиром(JsonObject о)
    {
        foreach (string с in СЦЕНЫ)
            _сцены[с] = СЛОВА.Шаги(о[с]!.AsArray());
        поле = о["поле"]!.AsArray().Select(x => (x!["доля"]!.GetValue<double>(), x["мысль"]!.GetValue<string>())).ToList();
        IReadOnlyDictionary<string, string> Слова(string к)
            => о[к]!.AsObject().ToDictionary(п => п.Key, п => п.Value!.GetValue<string>(), StringComparer.Ordinal);
        (ворота, мысли, дома, заметки, замерло) = (Слова("ворота"), Слова("мысли"), Слова("дома"), Слова("заметки"), Слова("замерло_мысли"));
    }

    public static ЗаМиром Прочитать(string папка)
        => new(JsonNode.Parse(File.ReadAllText(Path.Combine(папка, ФАЙЛ)))!.AsObject());

    public IReadOnlyList<ШагЗала> Шаги(string сцена) => _сцены[сцена];

    public ХодЗала Ход(string сцена, IEnumerable<string> метки, string пол)
        => new(_сцены[сцена], new HashSet<string>(метки, StringComparer.Ordinal), пол);

    // ---------------------------------------------------------------- ворота

    /// <summary>Приходит ли в голову идти прямо: только в метель — до неё там
    /// город — и только тому, кто уже умирал.</summary>
    public static bool Можно_прямо(int жизней, bool метель) => метель && жизней > 0;

    public string Строка(IReadOnlySet<string> знания) => ворота[знания.Contains(Сюжет.СТЕНА) ? "снилось" : "строка"];

    // ------------------------------------------------------------------ поле

    /// <summary>Столько прямо, пока не кончится снег, м: шагом — чуть больше минуты.</summary>
    public const float ДАЛЕКО = 180f;
    /// <summary>Повернул и прошёл назад столько — вышел к воротам.</summary>
    public const float НАЗАД = 7f;

    /// <summary>Каким поле видно и слышно на этой доле пути: туман, ветер (дБ),
    /// снег (доля хлопьев).</summary>
    public static (float туман, float ветер, float снег) В_поле(float доля)
    {
        доля = Math.Clamp(доля, 0f, 1f);
        return (0.035f + 0.42f * доля * доля, -15f + 17f * доля, 0.45f + 0.55f * доля);
    }

    // ---------------------------------------------------------------- провал

    /// <summary>Ниже последнего пола на столько — уже не упал, а выпал из мира, м:
    /// с крыши до дна подвала меньше.</summary>
    public const float ПРОВАЛ = 30f;

    public static bool Провалился(float y, float y_пола, bool на_полу) => !на_полу && y < y_пола - ПРОВАЛ;
}

/// <summary>
/// Коридор: клетки по <see cref="ШАГ"/> метров, стены — от номера клетки.
/// Сторона: 0 — вперёд (−Z), 1 — вправо (+X), 2 — назад, 3 — влево.
/// </summary>
public static class Коридор
{
    public const float ШАГ = 6f, ШИРИНА = 2.2f, ВЫСОТА = 2.5f;

    /// <summary>Прямо от начала открыто столько клеток: первый взгляд — в даль.</summary>
    public const int ПРЯМО = 5;

    public static readonly IReadOnlyList<(int x, int z)> СТОРОНЫ = new[] { (0, -1), (1, 0), (0, 1), (-1, 0) };

    internal static uint Жребий(int x, int z, uint что)
    {
        uint h = unchecked((uint)x * 73856093u ^ (uint)z * 19349663u ^ (что + 12u) * 83492791u);
        h ^= h >> 13;
        h = unchecked(h * 0x5bd1e995u);
        h ^= h >> 15;
        h = unchecked(h * 0x27d4eb2du);
        return h ^ (h >> 14);
    }

    /// <summary>Открыт ли проход вперёд: из каждой клетки открыт хотя бы один
    /// из двух — вперёд или вправо, — поэтому тупика, откуда не уйти, нет.</summary>
    private static bool Вперёд(int x, int z)
        => x == 0 && z <= 0 && z > -ПРЯМО || Жребий(x, z, 0) % 2 == 0 || Жребий(x, z, 1) % 100 < 22;

    private static bool Вправо(int x, int z)
        => Жребий(x, z, 0) % 2 == 1 || Жребий(x, z, 2) % 100 < 22;

    public static bool Открыто(int x, int z, int сторона) => сторона switch
    {
        0 => Вперёд(x, z),
        1 => Вправо(x, z),
        2 => Вперёд(x, z + 1),
        _ => Вправо(x - 1, z),
    };

    /// <summary>Есть ли дверь на глухой стороне клетки — или на стене прохода
    /// (<paramref name="место"/>: 0 — глухая сторона, 1 и 2 — левая и правая стена).</summary>
    public static bool Дверь(int x, int z, int сторона, int место)
        => место == 0 ? !Открыто(x, z, сторона) && Жребий(x, z, 10u + (uint)сторона) % 100 < 70
                        && !(БагиМира.У(x, z) is { что: not БагМира.НЕТ } н && н.сторона == сторона)      // там недоделка
                      : Открыто(x, z, сторона) && Жребий(x, z, 20u + (uint)(сторона * 2 + место)) % 100 < 28;

    /// <summary>В какой клетке стоит точка (от начала коридора).</summary>
    public static (int x, int z) Клетка(float x, float z)
        => ((int)MathF.Round(x / ШАГ), (int)MathF.Round(z / ШАГ));

    /// <summary>Сколько клеток между двумя: по прямым, без срезов.</summary>
    public static int Шагов((int x, int z) а, (int x, int z) б) => Math.Abs(а.x - б.x) + Math.Abs(а.z - б.z);

    /// <summary>Каких клеток вокруг <paramref name="тут"/> ещё нет — в том порядке, в каком их ставят:
    /// соседние, потом те, что видно вдоль прохода, потом за поворотами; ближние — раньше.
    /// Ставят по одной за кадр, и край не успевает показаться пустым.</summary>
    public static void Очередь((int x, int z) тут, int видно, Func<(int, int), bool> стоит, List<(int x, int z)> куда)
    {
        куда.Clear();
        for (int dx = -видно; dx <= видно; dx++)
            for (int dz = -(видно - Math.Abs(dx)); dz <= видно - Math.Abs(dx); dz++)
                if (!стоит((тут.x + dx, тут.z + dz)))
                    куда.Add((тут.x + dx, тут.z + dz));
        int Место((int x, int z) к)
            => Шагов(к, тут) + (Шагов(к, тут) > 1 && к.x != тут.x && к.z != тут.z ? 100 : 0);
        куда.Sort((а, б) => Место(а) != Место(б) ? Место(а).CompareTo(Место(б)) : а.CompareTo(б));
    }

    /// <summary>Сколько клеток обойти, прежде чем найдётся ключ.</summary>
    public const int ОБОЙТИ = 5;

    /// <summary>По прямой до ключа — от стольких до стольких клеток, а дорогой — вдвое дальше
    /// (F2 № 32: «усложни поиск ключа, теперь, когда есть звук, его легко найти»).</summary>
    public const int КЛЮЧ_ПРЯМО_ОТ = 3, КЛЮЧ_ПРЯМО_ДО = 4, КЛЮЧ_ДОРОГОЙ_ОТ = 6, КЛЮЧ_ДОРОГОЙ_ДО = 8;

    /// <summary>Дальше стольких клеток от ключа — перевесят: до него уже не дойти. Самая длинная
    /// дорога к нему отсюда не уводит, иначе ключ пропадал бы у того, кто идёт верно.</summary>
    public const int ПЕРЕВЕСЯТ = 11;

    /// <summary>
    /// Где висит ключ: клетка, где ещё не был, за поворотом, с глухой стеной под дверь и без
    /// недоделки. Из таких — та, куда крюк длиннее: по прямой рядом, звякает за стеной, а дорога
    /// уводит в сторону. Крюка нет — ближайшая не ближе <see cref="КЛЮЧ_ПРЯМО_ОТ"/> клеток.
    /// <paramref name="сторона"/> — на какой стене.
    /// </summary>
    public static ((int x, int z) где, int сторона) Ключ((int x, int z) отсюда, IReadOnlySet<(int, int)> был)
    {
        var путь = new Dictionary<(int x, int z), int> { [отсюда] = 0 };
        var очередь = new Queue<(int x, int z)>();
        очередь.Enqueue(отсюда);
        ((int x, int z) где, int сторона)? лучший = null, запас = null;
        int крюк = 1;
        while (очередь.TryDequeue(out var к))
        {
            if (путь[к] > КЛЮЧ_ДОРОГОЙ_ДО && (лучший ?? запас) is { } нашёл)
                return нашёл;
            int прямо = Шагов(к, отсюда);
            if (прямо >= КЛЮЧ_ПРЯМО_ОТ && !был.Contains(к) && к.x != отсюда.x && к.z != отсюда.z && БагиМира.У(к.x, к.z).что == БагМира.НЕТ)
                for (int с = 0; с < 4; с++)
                    if (!Открыто(к.x, к.z, с))
                    {
                        запас ??= (к, с);
                        if (прямо <= КЛЮЧ_ПРЯМО_ДО && путь[к] >= КЛЮЧ_ДОРОГОЙ_ОТ && путь[к] - прямо > крюк)
                            (лучший, крюк) = ((к, с), путь[к] - прямо);
                        break;
                    }
            for (int с = 0; с < 4; с++)
            {
                var д = (к.x + СТОРОНЫ[с].x, к.z + СТОРОНЫ[с].z);
                if (Открыто(к.x, к.z, с) && путь.TryAdd(д, путь[к] + 1))
                    очередь.Enqueue(д);
            }
        }
        throw new InvalidOperationException("коридор кончился");     // не бывает: он бесконечен
    }

    /// <summary>Звякнул — и молчит столько, с: на звук идут, а не ведут за руку.</summary>
    public static double Молчит(int раз) => 6 + Жребий(раз, 0, 70) % 60 / 10.0;

    /// <summary>Дальше стольких метров ключа не слышно вовсе.</summary>
    public const float ЗВОН_ДАЛЬШЕ = 14f;

    /// <summary>Каким слышно звяканье: до ключа <paramref name="м"/> метров, <paramref name="видно"/> —
    /// нет ли между ними стены. Через стену — глухо и тише: рядом, а не дойти. Не слышно — null.</summary>
    public static (float дБ, bool глухо)? Звон(float м, bool видно)
        => м > ЗВОН_ДАЛЬШЕ ? null : видно ? (-9f, false) : (-13f, true);

    /// <summary>Побродить дают столько, с: дальше глаз находит сам.</summary>
    public const double БРОДИТЬ = 270;
    /// <summary>Убрал ключ в карман — глаз приходит через столько, с.</summary>
    public const double ПОСЛЕ_КЛЮЧА = 6;
    /// <summary>Шаги героя возвращаются с таким опозданием, с.</summary>
    public const double ЭХО = 1.0;
    /// <summary>Бежит от гаснущих ламп столько, с.</summary>
    public const double БЕЖИТ = 9;

    /// <summary>До какой дали ещё горят лампы, м, — через столько секунд после «гаснет».
    /// Дальние гаснут первыми, последняя — над головой — не гаснет, пока не «темно».</summary>
    public static float Горят(double секунд, bool бежит)
        => (float)Math.Max(ШАГ * 0.8, 30.0 - секунд * (бежит ? 2.6 : 3.4));
}
