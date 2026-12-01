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

            // ---- 3. радио на кухне: у стены, лицом от неё ----
            string радио = File.ReadAllText(Path.Combine(годот, "Мир.Радио.cs"));
            string имя_р = таблица.StartsWith("БЛИЖ", StringComparison.Ordinal) ? "БЛИЖНЯЯ_РАДИО" : "ДАЛЬНЯЯ_РАДИО";
            var р = Regex.Match(радио, имя_р + @"\s*=\s*\(([^,]+),([^,]+),([^,]+),([^)]+)\);");
            if (!р.Success)
            {
                плохо.Add($"Мир.Радио.cs: {имя_р} не найдено");
                continue;
            }
            double Сумма(string в) => Regex.Matches(в, @"([+-]?)\s*([0-9.]+)f?")
                .Sum(т => (т.Groups[1].Value == "-" ? -1 : 1) * double.Parse(т.Groups[2].Value, CultureInfo.InvariantCulture));
            double rx = Сумма(р.Groups[1].Value), ry = Сумма(р.Groups[2].Value), rz = Сумма(р.Groups[3].Value), рыск = Сумма(р.Groups[4].Value);
            bool у_стены = коробки.Any(к =>
            {
                // 180 — лицом в −z (стена за ним по +z), −90 — лицом в −lx (стена по +lx)
                double за = рыск == 180 ? к.min.Z - rz : рыск == -90 ? к.min.X - rx : double.NaN;
                double вдоль = рыск == 180 ? rx : rz;
                double от_ = рыск == 180 ? к.min.X : к.min.Z, до_ = рыск == 180 ? к.max.X : к.max.Z;
                return за >= -0.004 && за <= 0.06 && вдоль - 0.135 >= от_ - 0.01 && вдоль + 0.135 <= до_ + 0.01
                       && ry - 0.085 >= к.min.Y && ry + 0.085 <= к.max.Y;
            });
            if (!у_стены)
                плохо.Add($"{сцена}: радио ({rx:0.###}, {ry:0.##}, {rz:0.###}, рыск {рыск}) не у стены");
        }
        if (!File.ReadAllText(Path.Combine(годот, "Мир.cs")).Contains("Радио_на_кухне(с, y, дальняя);", StringComparison.Ordinal))
            плохо.Add("радио нет на кухне: Радио_на_кухне не зовётся");
        string узел = File.ReadAllText(Path.Combine(годот, "ДомУзел.cs"));
        if (!узел.Contains("Радио_завести();", StringComparison.Ordinal) || !узел.Contains("Радио_кадр(где_он);", StringComparison.Ordinal))
            плохо.Add("радио молчит: узел не заводит его или не ведёт передачу (Радио_завести, Радио_кадр)");

        // ---- 4. что передают (`Дом.Экран.Радио`) ----
        var летопись = Дом.Ядро.Летопись.Прочитать(Пути.Данные);
        var нет = Array.Empty<string>();
        var до2 = Дом.Экран.Радио.Передача(-2, летопись.Новости(-2), нет, 13.4);
        var до3 = Дом.Экран.Радио.Передача(-3, летопись.Новости(-3), нет, 9.0);
        if (до2.Count == 0 || !до2[0].StartsWith("Говорит областное радио. Московское время — 13 часов", StringComparison.Ordinal))
            плохо.Add($"радио: передача начинается не позывным с часом — «{до2.FirstOrDefault()}»");
        if (летопись.Новости(-2) is string н2 && !до2.Any(с => н2.Contains(с.TrimEnd('.').Split(':')[^1].Trim(), StringComparison.Ordinal)))
            плохо.Add("радио: в передаче дня −2 нет новости летописи");
        if (до2.Any(с => с.StartsWith("По радио", StringComparison.Ordinal) || с.StartsWith("В новостях", StringComparison.Ordinal)))
            плохо.Add("радио: диктор говорит «по радио» о себе — пересказ летописи не снят");
        if (!до2.Any(с => с.Contains("запаситесь", StringComparison.Ordinal)) || до3.Any(с => с.Contains("запаситесь", StringComparison.Ordinal)))
            плохо.Add("радио: совет штаба — с предупреждения (−2), не раньше");
        var д1 = Дом.Экран.Радио.Передача(1, null, new[] { "встала котельная на Заречной" }, 8);
        if (!д1.Contains("Встала котельная на Заречной."))
            плохо.Add("радио: события дня метели не передаются (или без заглавной и точки)");
        if (!Дом.Экран.Радио.Передача(2, null, нет, 8).Any(с => с.Contains("не зарегистрировано", StringComparison.Ordinal)))
            плохо.Add("радио: день без событий — сводка пустая");
        var после = Дом.Экран.Радио.Передача(Дом.Экран.Радио.ЭФИР_ДО + 1, null, new[] { "x" }, 8);
        if (после.Count == 0 || после.Any(с => !с.StartsWith('(') && !с.StartsWith('«')) || после.Any(с => с.StartsWith("Говорит", StringComparison.Ordinal)))
            плохо.Add("радио: после эфира — только треск и обрывки, без позывного и сводок");
        if (до2.Concat(д1).Any(с => !с.StartsWith('(') && !".!?»".Contains(с[^1])))
            плохо.Add("радио: фраза без точки в конце");
        foreach (var (ч, ждём) in new[] { (0.5, "0 часов"), (1.2, "1 час"), (22.0, "22 часа"), (11.9, "11 часов"), (21.0, "21 час") })
            if (!Дом.Экран.Радио.Позывной(ч).Contains(ждём, StringComparison.Ordinal))
                плохо.Add($"радио: позывной в {ч} — «{Дом.Экран.Радио.Позывной(ч)}», ждём «{ждём}»");
        w($"  радио: день −2 — {до2.Count} фраз, день 1 — {д1.Count}, после эфира — {после.Count}; «{до2[Math.Min(1, до2.Count - 1)]}»");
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
