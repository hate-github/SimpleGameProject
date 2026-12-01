// Своя квартира обжита (план ночи 02.12.2026). Мир и экран, мимо дома:
//
//  1. **Календарь** (`Дом.Экран.Календарь`): пролог — конец ноября, метель
//     с первого декабря, дни идут подряд — число и день недели прибавляют
//     по одному без пропусков и повторов; ноль (переходная ночь) — первое.
//  2. **Вещи на стенах** (`Мир.Стены.cs`): картинки есть (`конвейер/
//     квартира_стены.py`), мир их вешает и ставит часы по часам героя;
//     каждая вещь висит у стены своей заготовки — за ней в пределах
//     сантиметров есть стена, закрывающая её целиком по ширине и высоте,
//     и ни в одну коробку заготовки она не вдавлена. Заготовку правит автор
//     мышью — сдвинет стену, и ковёр повиснет в воздухе: это и ловится.

using System.Globalization;
using System.Text.RegularExpressions;

namespace Дом.Консоль;

public static partial class Проверки
{
    public static List<string> Квартира_(Action<string> w)
    {
        var плохо = new List<string>();

        // ---- 1. календарь ----
        void Ждём(int день, int число, string месяц, string неделя)
        {
            var л = Дом.Экран.Календарь.На_день(день);
            if (л.число != число || л.месяц != месяц || л.день_недели != неделя)
                плохо.Add($"календарь: день {день} — {л.число} {л.месяц}, {л.день_недели}, а ждём {число} {месяц}, {неделя}");
        }
        Ждём(-2, 29, "НОЯБРЬ", "воскресенье");
        Ждём(-1, 30, "НОЯБРЬ", "понедельник");
        Ждём(0, 1, "ДЕКАБРЬ", "вторник");
        Ждём(1, 1, "ДЕКАБРЬ", "вторник");
        Ждём(30, 30, "ДЕКАБРЬ", "среда");
        Ждём(32, 1, "ЯНВАРЬ", "пятница");
        string[] неделя = { "понедельник", "вторник", "среда", "четверг", "пятница", "суббота", "воскресенье" };
        Дом.Экран.Листок? прошлый = null;
        for (int д = -5; д <= 40; д++)
        {
            if (д == 0)
                continue;
            var л = Дом.Экран.Календарь.На_день(д);
            if (прошлый is { } п)
            {
                bool подряд = л.число == п.число + 1 && л.месяц == п.месяц
                              || л.число == 1 && л.месяц != п.месяц;
                int i = Array.IndexOf(неделя, п.день_недели);
                if (!подряд || л.день_недели != неделя[(i + 1) % 7])
                    плохо.Add($"календарь: после {п.число} {п.месяц} ({п.день_недели}) — {л.число} {л.месяц} ({л.день_недели}): не подряд");
            }
            прошлый = л;
        }
        w($"  календарь: −2 → {Лист(-2)}, 1 → {Лист(1)}, 30 → {Лист(30)}");

        // ---- 2. вещи на стенах ----
        string годот = Path.Combine(Пути.Корень, "Дом.Годот");
        foreach (var файл in new[] { "ковёр.jpg", "циферблат.png" })
            if (!File.Exists(Path.Combine(годот, "модели", "квартира", файл)))
                плохо.Add($"нет модели/квартира/{файл} (python конвейер/квартира_стены.py)");
        if (!File.ReadAllText(Path.Combine(годот, "Мир.cs")).Contains("Стены_квартиры(с, y, дальняя);", StringComparison.Ordinal))
            плохо.Add("своя квартира без вещей на стенах: Стены_квартиры не зовётся");
        if (!File.ReadAllText(Path.Combine(годот, "ДомУзел.cs")).Contains("_мир.Час_квартиры(", StringComparison.Ordinal))
            плохо.Add("ходики стоят: узел не говорит миру час героя (Час_квартиры)");

        string стены = File.ReadAllText(Path.Combine(годот, "Мир.Стены.cs"));
        string ходики = File.ReadAllText(Path.Combine(годот, "Ходики.cs"));
        var от_стены = Regex.Match(ходики, @"ОТ_СТЕНЫ = ([0-9.]+)f");
        double ОТ = от_стены.Success ? double.Parse(от_стены.Groups[1].Value, CultureInfo.InvariantCulture) : double.NaN;
        double Число(string выражение) => выражение.Split('+').Sum(ч =>
        {
            ч = ч.Trim();
            return ч == "Ходики.ОТ_СТЕНЫ" ? ОТ : double.Parse(ч.TrimEnd('f'), CultureInfo.InvariantCulture);
        });
        foreach (var (таблица, сцена) in new[] { ("БЛИЖНЯЯ_СТЕНЫ", "квартира_ближняя.tscn"), ("ДАЛЬНЯЯ_СТЕНЫ", "квартира_дальняя.tscn") })
        {
            int от = стены.IndexOf(таблица + " = (", StringComparison.Ordinal);
            int до = от < 0 ? -1 : стены.IndexOf("));", от, StringComparison.Ordinal);
            if (от < 0 || до < 0)
            {
                плохо.Add($"Мир.Стены.cs: таблица {таблица} не найдена");
                continue;
            }
            var места = Regex.Matches(стены[от..(до + 2)], @"new НаСтене\(([^,]+),([^,]+),([^,]+),\s*(true|false)\)").ToList();
            var коробки = Коробки_заготовки(Path.Combine(годот, сцена));
            string[] что = { "ковёр", "часы", "календарь" };
            if (места.Count != 3 || коробки.Count < 10)
            {
                плохо.Add($"{таблица}: мест {места.Count}, коробок {коробки.Count} — не прочитано");
                continue;
            }
            for (int i = 0; i < 3; i++)
            {
                var м = места[i].Groups;
                double lx = Число(м[1].Value), y = Число(м[2].Value), z = Число(м[3].Value);
                bool вдоль_lx = м[4].Value == "true";
                // полуширина и полувысота вещи: ковёр шире в дальней
                double пш = i == 0 ? (таблица.StartsWith("ДАЛЬ", StringComparison.Ordinal) ? 1.0 : 0.9) : i == 1 ? 0.15 : 0.13;
                double пв = i == 0 ? 0.65 : 0.2;
                double глубже = i == 1 ? ОТ + 0.02 : 0.03;      // насколько вещь может отстоять от стены
                bool висит = коробки.Any(к =>
                {
                    double за = вдоль_lx ? lx - к.max.X : z - к.max.Z;      // стена позади, лицом в комнату
                    double вдоль = вдоль_lx ? z : lx;
                    double вдоль_от = вдоль_lx ? к.min.Z : к.min.X, вдоль_до = вдоль_lx ? к.max.Z : к.max.X;
                    return за >= -0.004 && за <= глубже
                           && вдоль - пш >= вдоль_от - 0.01 && вдоль + пш <= вдоль_до + 0.01
                           && y - пв >= к.min.Y - 0.01 && y + пв <= к.max.Y + 0.01;
                });
                var внутри = коробки.Where(к => lx > к.min.X + 0.002 && lx < к.max.X - 0.002
                                                && y > к.min.Y && y < к.max.Y
                                                && z > к.min.Z + 0.002 && z < к.max.Z - 0.002).Select(к => к.имя).ToList();
                if (!висит)
                    плохо.Add($"{сцена}: {что[i]} ({lx:0.###}, {y:0.##}, {z:0.###}) не у стены — позади нет стены во всю его ширину");
                if (внутри.Count > 0)
                    плохо.Add($"{сцена}: {что[i]} вдавлен в «{string.Join(", ", внутри)}»");
            }
            w($"  {сцена}: ковёр, часы и календарь — у стен ({коробки.Count} коробок)");
        }
        return плохо;
    }

    private static string Лист(int день)
    {
        var л = Дом.Экран.Календарь.На_день(день);
        return $"{л.число} {л.месяц.ToLowerInvariant()}, {л.день_недели}";
    }

    /// <summary>Коробки заготовки квартиры: имя и границы (размер меша
    /// на масштаб узла, поворотов в заготовках нет).</summary>
    private static List<(string имя, System.Numerics.Vector3 min, System.Numerics.Vector3 max)> Коробки_заготовки(string путь)
    {
        var out_ = new List<(string, System.Numerics.Vector3, System.Numerics.Vector3)>();
        if (!File.Exists(путь))
            return out_;
        string т = File.ReadAllText(путь);
        var размеры = Regex.Matches(т, "\\[sub_resource type=\"BoxMesh\" id=\"([^\"]+)\"\\]\\s*size = Vector3\\(([^)]*)\\)")
            .ToDictionary(м => м.Groups[1].Value, м => Тройка(м.Groups[2].Value));
        foreach (Match м in Regex.Matches(т, "\\[node name=\"([^\"]+)\" type=\"MeshInstance3D\"[^\\]]*\\]\\s*(.*?)(?=\\n\\[|\\z)", RegexOptions.Singleline))
        {
            var тр = Regex.Match(м.Groups[2].Value, @"transform = Transform3D\(([^)]*)\)");
            var меш = Regex.Match(м.Groups[2].Value, "mesh = SubResource\\(\"([^\"]+)\"\\)");
            if (!тр.Success || !меш.Success || !размеры.TryGetValue(меш.Groups[1].Value, out var р))
                continue;
            var ч = тр.Groups[1].Value.Split(',').Select(x => double.Parse(x.Trim(), CultureInfo.InvariantCulture)).ToArray();
            var масштаб = new System.Numerics.Vector3((float)Math.Abs(ч[0]), (float)Math.Abs(ч[4]), (float)Math.Abs(ч[8]));
            var середина = new System.Numerics.Vector3((float)ч[9], (float)ч[10], (float)ч[11]);
            var пол = р * масштаб / 2;
            out_.Add((м.Groups[1].Value, середина - пол, середина + пол));
        }
        return out_;
    }

    private static System.Numerics.Vector3 Тройка(string s)
    {
        var ч = s.Split(',').Select(x => float.Parse(x.Trim(), CultureInfo.InvariantCulture)).ToArray();
        return new System.Numerics.Vector3(ч[0], ч[1], ч[2]);
    }
}
