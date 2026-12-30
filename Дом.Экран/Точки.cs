// Точки сцен, которые ставит автор (ночь 05.12, автор: «вообще думаю, что
// лучше было сделать систему, чтобы я мог расставлять точки и фиксить все
// моменты неточные, которые тебе будет тяжело подобрать (например, гг слегка
// заходит в дверь, когда из неё выходит)»).
//
// Точки лежат в `Дом.Годот/точки.tscn`: Marker3D поверх всей локации
// (узел `_локация` — та же `локация.tscn`, только для глаза: мир берёт
// из файла одни точки). Открыл в редакторе, потянул мышью, запустил. Чем
// точка станет, решает имя:
//
//   вести_<куда>            — где встаёт ведомый в конце шага «вести»
//                             и куда смотрит (−Z точки, как у всякого гнезда);
//   вести_<куда>_через_<n>  — через что идти по дороге, по порядку n
//                             (между точками — по сетке ходьбы, по середине
//                             маршей, мимо створки своей двери — как всегда);
//   подходит_<id>           — где встаёт сосед шага «подходит» (лицом к герою);
//   за_дверью_<id>          — где стоит стучащий шага «за_дверью» (лицом — −Z точки).
//
// <куда> — из `КУДА` (то, что знает шаг «вести»), <id> — жилец из npcs.json.
// Имя с «_» в начале — не точка: заготовка, человечек для глаза, сама
// локация. Нет точки — как было. Точка дальше `ГОДИТСЯ_ВБОК` от места,
// которое игра поставила бы сама, или выше-ниже `ГОДИТСЯ_ВВЕРХ` (другой
// этаж) — не берётся, а журнал говорит, почему: локация сдвинулась или
// у героя другая квартира, и чужая точка увела бы сцену в другой подъезд.
// Точка «через» не берётся, если уводит крюком (`КРЮК`) или к ней нет пути.
//
// Разбор — без движка: мир читает сцену (`Мир.Точки.cs`), консоль сверяет
// тот же файл тем же правилом (раздел «точки сцен»).

using System.Globalization;

namespace Дом.Экран;

public static class Точки
{
    /// <summary>Файл точек в папке игры (`res://`).</summary>
    public const string ФАЙЛ = "точки.tscn";

    /// <summary>Куда ведёт шаг «вести» (`ДомУзел.Куда_вести`): к двери подъезда
    /// изнутри, на площадку у двери Аркадия, к воротам двора (дальше — поход в магазин), к своей двери изнутри.</summary>
    public static readonly string[] КУДА = { "у_выхода", "у_психа", "магазин", "своя_дверь" };

    /// <summary>Дальше от своего места по полу точка не берётся (м).</summary>
    public const float ГОДИТСЯ_ВБОК = 5f;

    /// <summary>Выше или ниже своего места точка не берётся (м): этаж — 2.6.</summary>
    public const float ГОДИТСЯ_ВВЕРХ = 1.2f;

    /// <summary>Точка, как её прочли из сцены: имя узла, место в мире и рыск
    /// в радианах — «лицом» в −Z точки, рыск 0 смотрит в −Z (как гнездо, герой
    /// и фигура соседа).</summary>
    public readonly record struct Точка(string имя, float x, float y, float z, float рыск);

    /// <summary>Что прочлось из файла, по видам.</summary>
    public sealed class Набор
    {
        public readonly Dictionary<string, Точка> конец = new(StringComparer.Ordinal);
        public readonly Dictionary<string, List<(int n, Точка т)>> через = new(StringComparer.Ordinal);
        public readonly Dictionary<string, Точка> подходит = new(StringComparer.Ordinal);
        public readonly Dictionary<string, Точка> за_дверью = new(StringComparer.Ordinal);

        public int Всего => конец.Count + через.Values.Sum(л => л.Count) + подходит.Count + за_дверью.Count;

        /// <summary>Точки «через» шага «вести» к <paramref name="куда"/> — по номеру.</summary>
        public IReadOnlyList<Точка> Через(string куда)
            => через.TryGetValue(куда, out var л) ? л.OrderBy(п => п.n).Select(п => п.т).ToList() : Array.Empty<Точка>();

        public Точка? Конец(string куда) => конец.TryGetValue(куда, out var т) ? т : null;
        public Точка? Подходит(string id) => подходит.TryGetValue(id, out var т) ? т : null;
        public Точка? За_дверью(string id) => за_дверью.TryGetValue(id, out var т) ? т : null;

        /// <summary>Одной строкой — для журнала и консоли.</summary>
        public override string ToString()
        {
            var ч = new List<string>();
            foreach (var к in КУДА)
            {
                int через_ = Через(к).Count;
                if (конец.ContainsKey(к) || через_ > 0)
                    ч.Add($"вести {к}{(конец.ContainsKey(к) ? "" : " (конец свой)")}{(через_ > 0 ? $", через {через_}" : "")}");
            }
            ч.AddRange(подходит.Keys.OrderBy(к => к, StringComparer.Ordinal).Select(к => $"подходит {к}"));
            ч.AddRange(за_дверью.Keys.OrderBy(к => к, StringComparer.Ordinal).Select(к => $"за дверью {к}"));
            return ч.Count == 0 ? "ни одной" : string.Join("; ", ч);
        }
    }

    /// <summary>
    /// Разобрать точки по именам. Непонятное имя, неизвестное «куда» или жилец,
    /// повтор — в <paramref name="ошибки"/> (словами для автора) и мимо набора:
    /// игра с такой точкой идёт, как без неё. Имя с «_» в начале — не точка.
    /// </summary>
    public static Набор Разобрать(IEnumerable<Точка> точки, ICollection<string> жильцы, List<string> ошибки)
    {
        var н = new Набор();
        foreach (var т in точки)
        {
            string и = т.имя;
            if (и.Length == 0 || и[0] == '_')
                continue;
            if (и.StartsWith("вести_", StringComparison.Ordinal))
            {
                string хвост = и["вести_".Length..];
                int ч = хвост.IndexOf("_через_", StringComparison.Ordinal);
                string куда = ч < 0 ? хвост : хвост[..ч];
                if (!КУДА.Contains(куда, StringComparer.Ordinal))
                {
                    ошибки.Add($"«{и}»: вести можно {string.Join(", ", КУДА)} — «{куда}» шаг «вести» не знает");
                    continue;
                }
                if (ч < 0)
                {
                    if (!н.конец.TryAdd(куда, т))
                        ошибки.Add($"«{и}»: вторая такая точка — берётся первая");
                    continue;
                }
                string номер = хвост[(ч + "_через_".Length)..];
                if (!int.TryParse(номер, NumberStyles.None, CultureInfo.InvariantCulture, out int n) || n < 1)
                {
                    ошибки.Add($"«{и}»: после «_через_» — номер по порядку (1, 2, 3…), а не «{номер}»");
                    continue;
                }
                if (!н.через.TryGetValue(куда, out var л))
                    н.через[куда] = л = new List<(int, Точка)>();
                if (л.Any(п => п.n == n))
                {
                    ошибки.Add($"«{и}»: номер {n} уже есть — берётся первая");
                    continue;
                }
                л.Add((n, т));
            }
            else if (Жилец(и, "подходит_", жильцы, ошибки) is { } кто)
            {
                if (!н.подходит.TryAdd(кто, т))
                    ошибки.Add($"«{и}»: вторая такая точка — берётся первая");
            }
            else if (Жилец(и, "за_дверью_", жильцы, ошибки) is { } стучит)
            {
                if (!н.за_дверью.TryAdd(стучит, т))
                    ошибки.Add($"«{и}»: вторая такая точка — берётся первая");
            }
            else if (!и.StartsWith("подходит_", StringComparison.Ordinal) && !и.StartsWith("за_дверью_", StringComparison.Ordinal))
                ошибки.Add($"«{и}»: не знаю такой точки — вести_<куда>, вести_<куда>_через_<n>, подходит_<id>, "
                           + "за_дверью_<id>; заготовка — с «_» в начале");
        }
        return н;
    }

    /// <summary>id жильца из имени «начало_id»; не жилец — ошибка и null.</summary>
    private static string? Жилец(string имя, string начало, ICollection<string> жильцы, List<string> ошибки)
    {
        if (!имя.StartsWith(начало, StringComparison.Ordinal))
            return null;
        string id = имя[начало.Length..];
        if (жильцы.Contains(id))
            return id;
        ошибки.Add($"«{имя}»: «{id}» — не жилец (id из npcs.json: аркадий, сергей…)");
        return null;
    }

    /// <summary>Годится ли точка вместо места, которое игра поставила бы сама:
    /// не дальше `ГОДИТСЯ_ВБОК` по полу и `ГОДИТСЯ_ВВЕРХ` по высоте. Нет — null,
    /// иначе слова для журнала, почему нет.</summary>
    public static string? Не_годится(Точка т, float x, float y, float z)
    {
        float вбок = MathF.Sqrt((т.x - x) * (т.x - x) + (т.z - z) * (т.z - z));
        if (вбок > ГОДИТСЯ_ВБОК)
            return string.Create(CultureInfo.InvariantCulture,
                $"в {вбок:0.0} м от своего места (не дальше {ГОДИТСЯ_ВБОК:0.#}) — локация сдвинулась или квартира не та");
        if (MathF.Abs(т.y - y) > ГОДИТСЯ_ВВЕРХ)
            return string.Create(CultureInfo.InvariantCulture,
                $"{(т.y > y ? "выше" : "ниже")} своего места на {MathF.Abs(т.y - y):0.0} м (не дальше {ГОДИТСЯ_ВВЕРХ:0.#}) — другой этаж");
        return null;
    }

    /// <summary>Насколько точка «через» может удлинить дорогу по прямым (м):
    /// от прежней точки к ней и от неё к цели против прямой от прежней к цели.
    /// Лестница между этажами даёт два-три метра; точка в чужом подъезде — десятки.</summary>
    public const float КРЮК = 8f;

    /// <summary>Уводит ли точка «через» крюком (стёрлась локация, чужой этаж):
    /// да — слова для журнала, нет — null.</summary>
    public static string? Крюк(float x0, float y0, float z0, Точка т, float x1, float y1, float z1)
    {
        static float Д(float ax, float ay, float az, float bx, float by, float bz)
            => MathF.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by) + (az - bz) * (az - bz));
        float лишних = Д(x0, y0, z0, т.x, т.y, т.z) + Д(т.x, т.y, т.z, x1, y1, z1) - Д(x0, y0, z0, x1, y1, z1);
        return лишних > КРЮК
            ? string.Create(CultureInfo.InvariantCulture,
                $"уводит крюком — дорога через неё длиннее на {лишних:0.0} м по прямым (не больше {КРЮК:0.#})")
            : null;
    }

    /// <summary>Куда смотрит точка — по полу: рыск 0 — в −Z.</summary>
    public static (float x, float z) Вперёд(Точка т) => (-MathF.Sin(т.рыск), -MathF.Cos(т.рыск));

    /// <summary>Рыск из оси Z точки (столбец базиса): у поворота вокруг Y на θ
    /// ось Z — (sin θ, 0, cos θ), и рыск выходит θ.</summary>
    public static float Рыск(float ось_z_x, float ось_z_z) => MathF.Atan2(ось_z_x, ось_z_z);

    /// <summary>Строка журнала о том, где встанет без точки — чтобы автор видел
    /// числа, если захочет поставить свою.</summary>
    public static string Без_точки(string имя, float x, float y, float z)
        => string.Create(CultureInfo.InvariantCulture,
                         $"точки «{имя}» нет — по-старому ({x:0.00}, {y:0.00}, {z:0.00})");
}
