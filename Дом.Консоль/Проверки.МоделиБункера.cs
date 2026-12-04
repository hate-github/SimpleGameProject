// Модели бункера (04.12.2026; автор: «приступай к созданию моделек»,
// `референсы/модели_нужны.txt`, п. 16; `конвейер/бункер_кодом.py`,
// `Мир.Бункер.cs`, таблица `МОДЕЛИ_БУНКЕРА`).
//
//  1. **Файлы.** Шесть моделей в `модели/бункер/` и конвейер; у каждой
//     вынесены картинки (импорт Godot) — иначе вместо текстур серое; у узлов
//     нет ни поворота, ни сдвига: рамка ниже читается по сетке.
//  2. **Рамка каждой модели.** Низ на нуле, размер в метрах; у гермодвери
//     петли справа (+X — туда она и открывается), штурвал спереди (+Z,
//     в тамбур), сзади ничего не торчит — плита ложится на стену; у бака кран
//     и у агрегата рукоятка — спереди.
//  3. **Таблица мест** — так, как ставит `Мир.Мебель_в_мир` (середина и низ
//     рамки видимых сеток на точку, поворот вокруг Y): каждая вещь в зале,
//     а не в стене, не в другой, стоящее не на полу стоит на чём-то, лицом
//     в зал (кроме бочки и ящиков), проход от гермодвери к стеллажу свободен,
//     у нар, где просыпаются, — пусто; место дела (`Предмет.Вокруг`) лежит
//     на своей вещи: целишься в нары — попадаешь в нары.
//  4. **Стеллаж и короб.** На высоте каждой полки мира у модели — доска во всю
//     ширину выкладки и под рядом консервов; напорный короб агрегата
//     упирается снизу в короб мира под потолком, а не в голый бетон.
//  5. **Узел.** Модель — по таблице, нет файла — коробкой; гермодверь —
//     моделью внутрь тела со сдвигом в полвысоты плиты, плита — на лице стены
//     тамбура; тор-штурвал — только без модели; консервы — на высоте полок.

using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Дом.Консоль;

public static partial class Проверки
{
    private static readonly string[] МОДЕЛИ_БУНКЕРА_ФАЙЛЫ = { "BlastDoor", "Bunk", "Rack", "Crate", "Tank", "FilterUnit" };

    /// <summary>Место дела → вещи, на которых оно должно лежать.</summary>
    private static readonly (string предмет, string[] вещи)[] ДЕЛА_БУНКЕРА =
    {
        ("нары_бункера", new[] { "Bunk" }),
        ("запас_бункера", new[] { "Rack", "Tank" }),
        ("печь_бункера", new[] { "stove" }),
        ("вентиляция_бункера", new[] { "FilterUnit" }),
    };

    public static List<string> МоделиБункера_(Action<string> w)
    {
        var плохо = new List<string>();
        string годот = Path.Combine(Пути.Корень, "Дом.Годот");
        string папка = Path.Combine(годот, "модели", "бункер");
        string мебель = Path.Combine(годот, "модели", "мебель");
        string конвейер = Path.Combine(Пути.Корень, "конвейер", "бункер_кодом.py");
        string мир = File.ReadAllText(Path.Combine(годот, "Мир.Бункер.cs")).Replace("\r\n", "\n");

        // ---- 1. файлы ----
        if (!File.Exists(конвейер))
            плохо.Add("модели бункера: нет конвейера конвейер/бункер_кодом.py");
        var рамки = new Dictionary<string, (double[] мин, double[] макс)>(StringComparer.Ordinal);
        int картинок = 0;
        foreach (string ф in МОДЕЛИ_БУНКЕРА_ФАЙЛЫ)
        {
            string путь = Path.Combine(папка, ф + ".glb");
            if (!File.Exists(путь))
            {
                плохо.Add($"модели бункера: нет модели модели/бункер/{ф}.glb");
                continue;
            }
            if (Glb_части(путь) is not { } г || Рамка_glb(г, null) is not { } р)
            {
                плохо.Add($"модели бункера: {ф}.glb — не GLB или без сетки");
                continue;
            }
            рамки[ф] = р;
            foreach (var у in г.j["nodes"]?.AsArray() ?? new JsonArray())
                if (у?["rotation"] is not null || у?["translation"] is not null
                    || у?["scale"] is not null || у?["matrix"] is not null)
                    плохо.Add($"модели бункера: у узла «{у!["name"]}» в {ф}.glb поворот или сдвиг — рамка по сетке не та, что в игре");
            foreach (var к in г.j["images"]?.AsArray() ?? new JsonArray())
            {
                string имя = к?["name"]?.GetValue<string>() ?? "";
                картинок++;
                if (!File.Exists(Path.Combine(папка, $"{ф}_{имя}.jpg")))
                    плохо.Add($"модели бункера: картинка «{имя}» у {ф}.glb не вынесена (нет {ф}_{имя}.jpg — импорт Godot)");
            }
        }

        // ---- 2. рамка каждой модели (оси Godot: Y вверх, лицо — +Z) ----
        double Размер(string ф, int k) => рамки[ф].макс[k] - рамки[ф].мин[k];
        static bool Между(double v, double от, double до) => v >= от && v <= до;
        foreach (var (ф, р) in рамки)
            if (Math.Abs(р.мин[1]) > 0.005)
                плохо.Add($"модели бункера: {ф} — низ на {р.мин[1]:0.000}, а не на полу");
        if (рамки.TryGetValue("BlastDoor", out var д))
        {
            if (!Между(Размер("BlastDoor", 1), 1.85, 1.95))
                плохо.Add($"модели бункера: гермодверь высотой {Размер("BlastDoor", 1):0.00} — проём 1.9");
            if (Math.Abs(д.мин[0] + 0.6) > 0.012)
                плохо.Add($"модели бункера: левый край гермодвери на {д.мин[0]:0.000} — плита 1.2 серединой в нуле");
            if (!Между(д.макс[0], 0.62, 0.75))
                плохо.Add($"модели бункера: справа у гермодвери {д.макс[0]:0.000} — петли не справа (+X), а открывается она туда");
            if (д.мин[2] < -0.085)
                плохо.Add($"модели бункера: гермодверь торчит назад до {д.мин[2]:0.000} — сзади стена (штурвал задом наперёд?)");
            if (д.макс[2] < 0.14)
                плохо.Add($"модели бункера: штурвал гермодвери не спереди (+Z до {д.макс[2]:0.000}) — из тамбура его не видно");
        }
        if (рамки.ContainsKey("Bunk") && (!Между(Размер("Bunk", 0), 1.9, 2.1) || !Между(Размер("Bunk", 2), 0.8, 1.0)
                                          || !Между(Размер("Bunk", 1), 1.5, 1.8)))
            плохо.Add("модели бункера: нары не 2 × 0.9 и не в два яруса по высоте");
        if (рамки.ContainsKey("Crate") && !Между(Размер("Crate", 1), 0.3, 0.45))
            плохо.Add($"модели бункера: ящик высотой {Размер("Crate", 1):0.00}");
        if (рамки.TryGetValue("Tank", out var бак) && бак.макс[2] + бак.мин[2] < 0.05)
            плохо.Add("модели бункера: кран бака не спереди — смотрит в стену");
        if (рамки.TryGetValue("FilterUnit", out var агр) && агр.макс[2] + агр.мин[2] < 0.03)
            плохо.Add("модели бункера: рукоятка агрегата не спереди — смотрит в стену");

        // ---- размеры зала, стена тамбура и короб — из мира ----
        var имена = new Dictionary<string, double>(StringComparer.Ordinal);
        var шг = Regex.Match(мир, @"БУН_Ш = ([\d.]+)f, БУН_Г = ([\d.]+)f, БУН_В = ([\d.]+)f, ТАМБУР_Г = ([\d.]+)f");
        if (!шг.Success)
            плохо.Add("модели бункера: размеров зала (БУН_Ш, БУН_Г, БУН_В, ТАМБУР_Г) в Мир.Бункер.cs не нашлось");
        else
        {
            double Ч(int g) => double.Parse(шг.Groups[g].Value, CultureInfo.InvariantCulture);
            имена["БУН_Ш"] = Ч(1);
            имена["БУН_Г"] = Ч(2);
            имена["БУН_В"] = Ч(3);
            имена["ТАМБУР_Г"] = Ч(4);
            имена["ш"] = Ч(1) / 2;
            имена["г"] = Ч(2) / 2;
            имена["т"] = Ч(4);
        }
        double полш = имена.GetValueOrDefault("ш"), полг = имена.GetValueOrDefault("г"), выс = имена.GetValueOrDefault("БУН_В");
        double[]? Тройка(string s) => s.Split(',') is { Length: 3 } ч
                                      && ч.Select(x => Сумма(x, имена)).ToArray() is var в && в.All(v => v is not null)
            ? в.Select(v => v!.Value).ToArray() : null;
        // стена между залом и тамбуром — серединой на г: лицом в зал на г − полтолщины
        var перед = Regex.Match(мир, @"Коробка\(бетон, new Vector3\(ш - 0\.6f, БУН_В, ([\d.]+)f\), О\(-\(ш \+ 0\.6f\) / 2, БУН_В / 2, г\)\);");
        double толщина = перед.Success ? double.Parse(перед.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        double передняя = полг - толщина / 2;
        if (!перед.Success)
            плохо.Add("модели бункера: стены между залом и тамбуром в Мир.Бункер.cs не нашлось");
        // короб — меш прямо перед местом дела вентиляции; числа берутся какие есть
        var короб_м = Regex.Match(мир, @"Меш\(металл, new Vector3\(([^)]*)\), О\(([^()]*)\)\);\n\s*ВентиляцияБункера = ");
        double[]? короб_р = короб_м.Success ? Тройка(короб_м.Groups[1].Value) : null;
        double[]? короб_ц = короб_м.Success ? Тройка(короб_м.Groups[2].Value) : null;
        if (короб_р is null || короб_ц is null)
            плохо.Add("модели бункера: короба вентиляции под потолком в Мир.Бункер.cs не нашлось");

        // ---- 3. таблица мест ----
        var строка = new Regex(@"\(""(\w+)"", (null|""\w+""), (true|false), (-?[\d.]+)f, (-?[\d.]+)f, (-?[\d.]+)f, (-?[\d.]+)f\)");
        int начало = мир.IndexOf("МОДЕЛИ_БУНКЕРА =", StringComparison.Ordinal);
        int конец = начало < 0 ? -1 : мир.IndexOf("};", начало, StringComparison.Ordinal);
        var места = new List<Место_бункера>();
        if (начало < 0 || конец < 0)
            плохо.Add("модели бункера: таблицы МОДЕЛИ_БУНКЕРА в Мир.Бункер.cs нет");
        else
        {
            string блок = мир[начало..конец];
            int строк = Regex.Matches(блок, @"^\s*\(""", RegexOptions.Multiline).Count;
            var найдено = строка.Matches(блок);
            if (найдено.Count != строк || строк == 0)
                плохо.Add($"модели бункера: строк в таблице {строк}, а разобрано {найдено.Count} — разбор не узнаёт запись");
            foreach (Match м in найдено)
            {
                string ф = м.Groups[1].Value;
                string? часть = м.Groups[2].Value == "null" ? null : м.Groups[2].Value.Trim('"');
                bool из_мебели = м.Groups[3].Value == "true";
                double Ч(int g) => double.Parse(м.Groups[g].Value, CultureInfo.InvariantCulture);
                if (из_мебели == МОДЕЛИ_БУНКЕРА_ФАЙЛЫ.Contains(ф))
                    плохо.Add($"модели бункера: «{ф}» в таблице {(из_мебели ? "из мебели" : "из бункера")}, а лежит не там");
                string путь = Path.Combine(из_мебели ? мебель : папка, ф + ".glb");
                if (!File.Exists(путь) || Glb_части(путь) is not { } г || Рамка_glb(г, часть) is not { } рамка)
                {
                    плохо.Add($"модели бункера: в таблице «{ф}»{(часть is null ? "" : $" (часть {часть})")}, а такой модели нет");
                    continue;
                }
                места.Add(new Место_бункера(ф, путь, часть, рамка, Ч(4), Ч(5), Ч(6), Ч(7)));
            }
        }
        const double ДОПУСК = 0.005;
        for (int i = 0; i < места.Count; i++)
        {
            var м = места[i];
            var (x0, x1, z0, z1) = м.След();
            if (x0 < -полш + ДОПУСК || x1 > полш - ДОПУСК || z0 < -полг + ДОПУСК || z1 > передняя - ДОПУСК)
                плохо.Add($"модели бункера: «{м.файл}» ({м.x:0.##}; {м.z:0.##}) уходит в стену: x {x0:0.000}…{x1:0.000}, z {z0:0.000}…{z1:0.000}");
            if (м.y + м.Выс > выс + 0.3)
                плохо.Add($"модели бункера: «{м.файл}» выше перекрытия ({м.y + м.Выс:0.00})");
            if (м.файл is not ("barrel" or "Crate"))
            {
                double а = м.лицом * Math.PI / 180, дл = Math.Sqrt(м.x * м.x + м.z * м.z);
                if (дл > 0.01 && (Math.Sin(а) * -м.x + Math.Cos(а) * -м.z) / дл < 0.5)
                    плохо.Add($"модели бункера: «{м.файл}» ({м.x:0.##}; {м.z:0.##}) лицом {м.лицом:0}° — не в зал");
            }
            // проход от гермодвери к стеллажу: полоса метр шириной посередине
            if (x0 < 0.5 && x1 > -0.5 && z1 > -2.1 && z0 < передняя)
                плохо.Add($"модели бункера: «{м.файл}» стоит в проходе от гермодвери");
            if (м.y > 0.001)
            {
                bool стоит = false;
                for (int k = 0; k < места.Count; k++)
                {
                    if (k == i || Math.Abs(места[k].y + места[k].Выс - м.y) > 0.01)
                        continue;
                    var (а0, а1, б0, б1) = места[k].След();
                    стоит |= а0 < x1 && а1 > x0 && б0 < z1 && б1 > z0;
                }
                if (!стоит)
                    плохо.Add($"модели бункера: «{м.файл}» на высоте {м.y:0.000} ни на чём не стоит");
            }
            for (int k = i + 1; k < места.Count; k++)
            {
                var н = места[k];
                var (а0, а1, б0, б1) = н.След();
                double пх = Math.Min(x1, а1) - Math.Max(x0, а0);
                double пз = Math.Min(z1, б1) - Math.Max(z0, б0);
                double пу = Math.Min(м.y + м.Выс, н.y + н.Выс) - Math.Max(м.y, н.y);
                if (пх > 0.01 && пз > 0.01 && пу > 0.01)
                    плохо.Add($"модели бункера: «{м.файл}» ({м.x:0.##}; {м.z:0.##}) и «{н.файл}» ({н.x:0.##}; {н.z:0.##}) стоят друг в друге");
            }
        }
        // где просыпаются — у нар, и там пусто (капсула героя 0.3)
        var у_нар = Regex.Match(мир, @"У_нар_бункера => БУНКЕР \+ new Vector3\(([^)]*)\);");
        if (у_нар.Success && Тройка(у_нар.Groups[1].Value) is { } сон)
        {
            foreach (var м in места)
            {
                var (x0, x1, z0, z1) = м.След();
                if (x0 - 0.35 < сон[0] && x1 + 0.35 > сон[0] && z0 - 0.35 < сон[2] && z1 + 0.35 > сон[2])
                    плохо.Add($"модели бункера: проснуться у нар ({сон[0]:0.##}; {сон[2]:0.##}) — а там «{м.файл}»");
            }
            if (места.FirstOrDefault(т => т.файл == "Bunk") is { } нары
                && Math.Sqrt(Math.Pow(нары.x - сон[0], 2) + Math.Pow(нары.z - сон[2], 2)) > 2.2)
                плохо.Add("модели бункера: проснуться — далеко от нар");
        }
        else
            плохо.Add("модели бункера: где просыпаются (У_нар_бункера) в Мир.Бункер.cs не нашлось");
        // места дел лежат на своих вещах
        var дело = new Regex(@"Предмет\.Вокруг\(this, new Aabb\(О\(([^)]*)\), new Vector3\(([^)]*)\)\),\s*[\d.]+f,\s*""(\w+)""\)");
        var дела = new Dictionary<string, (double[] мин, double[] размер)>(StringComparer.Ordinal);
        foreach (Match м in дело.Matches(мир))
            if (Тройка(м.Groups[1].Value) is { } мин && Тройка(м.Groups[2].Value) is { } размер)
                дела[м.Groups[3].Value] = (мин, размер);
        foreach (var (предмет, вещи) in ДЕЛА_БУНКЕРА)
        {
            if (!дела.TryGetValue(предмет, out var о))
            {
                плохо.Add($"модели бункера: места дела «{предмет}» в Мир.Бункер.cs не нашлось");
                continue;
            }
            foreach (string вещь in вещи)
            {
                if (места.FirstOrDefault(т => т.файл == вещь) is not { } м)
                    continue;
                var (x0, x1, z0, z1) = м.След();
                double пх = Math.Min(x1, о.мин[0] + о.размер[0]) - Math.Max(x0, о.мин[0]);
                double пз = Math.Min(z1, о.мин[2] + о.размер[2]) - Math.Max(z0, о.мин[2]);
                double доля = пх > 0 && пз > 0 ? пх * пз / ((x1 - x0) * (z1 - z0)) : 0;
                if (доля < 0.6)
                    плохо.Add($"модели бункера: место дела «{предмет}» лежит на «{вещь}» долей {доля:0.00} — целишься в вещь, а дела нет");
            }
        }

        // ---- 4. стеллаж и короб ----
        var числа = new Regex(@"-?\d+(?:\.\d+)?");
        double[] Числа(string s) => числа.Matches(s).Select(ч => double.Parse(ч.Value, CultureInfo.InvariantCulture)).ToArray();
        double[] полки_конвейера = File.Exists(конвейер)
            && Regex.Match(File.ReadAllText(конвейер), @"(?m)^ПОЛКИ = \(([^)]*)\)") is { Success: true } пк
            ? Числа(пк.Groups[1].Value) : Array.Empty<double>();
        double[] полки_мира = Regex.Match(мир, @"ПОЛКИ_СТЕЛЛАЖА = \{([^}]*)\}") is { Success: true } пм
            ? Числа(пм.Groups[1].Value) : Array.Empty<double>();
        if (полки_мира.Length < 3 || полки_конвейера.Length < полки_мира.Length)
            плохо.Add($"модели бункера: полок в мире {полки_мира.Length}, в конвейере {полки_конвейера.Length}");
        else
            for (int i = 0; i < полки_мира.Length; i++)
                if (Math.Abs(полки_мира[i] - полки_конвейера[i]) > 0.001)
                    плохо.Add($"модели бункера: полка {i + 1} в мире на {полки_мира[i]:0.00}, а в конвейере — на {полки_конвейера[i]:0.00}");
        // консервы: ряд по X от −1.0 через 0.5, на −г + 0.71 по Z (сторож узла держит строку)
        if (места.FirstOrDefault(т => т.файл == "Rack") is { } ст)
        {
            if (Math.Abs(ст.лицом) > 0.01)
                плохо.Add($"модели бункера: стеллаж повёрнут ({ст.лицом:0}°), а консервы лежат вдоль X");
            var вершины = Glb_части(ст.путь) is { } г ? Вершины_glb(г, null) : new List<double[]>();
            double цx = (ст.рамка.мин[0] + ст.рамка.макс[0]) / 2, цz = (ст.рамка.мин[2] + ст.рамка.макс[2]) / 2;
            double ряд_z = -полг + 0.71 - ст.z;           // в осях модели, от середины рамки
            foreach (double полка in полки_мира)
            {
                var доска = вершины.Where(в => Math.Abs(в[1] - полка) < 0.002).ToList();
                bool под_рядом = доска.Any(в => в[2] - цz <= ряд_z - 0.05) && доска.Any(в => в[2] - цz >= ряд_z + 0.05)
                                 && доска.Any(в => в[0] - цx <= -1.25) && доска.Any(в => в[0] - цx >= 1.25);
                if (!под_рядом)
                    плохо.Add($"модели бункера: у стеллажа на высоте {полка:0.00} нет доски под рядом консервов (z {ряд_z:0.00}, x ±1.25) — висят в воздухе");
            }
        }
        if (места.FirstOrDefault(т => т.файл == "FilterUnit") is { } аг && короб_р is not null && короб_ц is not null)
        {
            double низ = короб_ц[1] - короб_р[1] / 2;
            double верх = аг.y + аг.Выс;
            if (!Между(верх, низ - 0.005, низ + 0.03))
                плохо.Add($"модели бункера: агрегат кончается на {верх:0.000}, а короб под потолком начинается на {низ:0.000}");
            var торец = (Glb_части(аг.путь) is { } г ? Вершины_glb(г, null) : new List<double[]>())
                .Where(в => в[1] >= аг.рамка.макс[1] - 0.07).ToList();
            if (торец.Count == 0)
                плохо.Add("модели бункера: у агрегата нет верха короба");
            foreach (var в in торец)
            {
                var (x, z) = аг.В_мир(в);
                if (x < короб_ц[0] - короб_р[0] / 2 - ДОПУСК || x > короб_ц[0] + короб_р[0] / 2 + ДОПУСК
                    || z < короб_ц[2] - короб_р[2] / 2 - ДОПУСК || z > короб_ц[2] + короб_р[2] / 2 + ДОПУСК)
                {
                    плохо.Add($"модели бункера: короб агрегата наверху в ({x:0.000}; {z:0.000}) — мимо короба под потолком " +
                              $"(x {короб_ц[0] - короб_р[0] / 2:0.00}…{короб_ц[0] + короб_р[0] / 2:0.00}, z {короб_ц[2] - короб_р[2] / 2:0.00}…{короб_ц[2] + короб_р[2] / 2:0.00})");
                    break;
                }
            }
        }

        // ---- 5. узел ----
        foreach (string надо in new[]
                 {
                     "if (Мебель_в_мир(м.файл, м.часть, О(м.x, м.y, м.z), м.лицом, папка: м.мебель ? null : БУНКЕР_МОДЕЛИ) is not null)\n                моделью.Add(м.файл);",
                     "if (!Модель_в_тело(_гермодверь, БУНКЕР_МОДЕЛИ + \"BlastDoor.glb\", new Vector3(0, -0.95f, 0)))\n            _гермодверь.AddChild(new MeshInstance3D",
                     "_гермодверь = Коробка(краска, new Vector3(1.2f, 1.9f, 0.16f), _гермодверь_закрыта);",
                     "_гермодверь_закрыта = О(0, 0.95f, г + 0.28f);",
                     "if (!моделью.Contains(\"Bunk\"))",
                     "if (!моделью.Contains(\"Rack\"))",
                     "if (!моделью.Contains(\"Tank\"))",
                     "if (!моделью.Contains(\"stove\"))",
                     "if (!моделью.Contains(\"FilterUnit\"))",
                     "Выкладка(i + ряд, О(-1.0f + i * 0.5f, ПОЛКИ_СТЕЛЛАЖА[ряд], -г + 0.71f), 0.46f, консервы: true);",
                     "            if (н is MeshInstance3D ящик)\n                ящик.Visible = false;",
                 })
            if (!мир.Contains(надо, StringComparison.Ordinal))
                плохо.Add($"модели бункера: в Мир.Бункер.cs нет «{надо.Split('\n')[0].Trim()}»");
        // плита гермодвери (серединой на г + 0.28, полтолщины 0.08) задом — на лице стены тамбура
        if (перед.Success && Math.Abs(полг + 0.28 - 0.08 - (полг + толщина / 2)) > 0.001)
            плохо.Add($"модели бункера: зад плиты гермодвери на {полг + 0.2:0.00}, а стена тамбура кончается на {полг + толщина / 2:0.00}");

        w($"  модели бункера: моделей {рамки.Count} из {МОДЕЛИ_БУНКЕРА_ФАЙЛЫ.Length}, картинок {картинок}, "
          + $"мест в таблице {места.Count}, мест дел {дела.Count}, полки "
          + string.Join(" / ", полки_мира.Select(п => п.ToString("0.00", CultureInfo.InvariantCulture))));
        return плохо;
    }

    /// <summary>Вещь зала по таблице: где стоит и как повёрнута; рамка — в осях модели.</summary>
    private sealed record Место_бункера(string файл, string путь, string? часть,
                                       (double[] мин, double[] макс) рамка, double x, double y, double z, double лицом)
    {
        public double Выс => рамка.макс[1] - рамка.мин[1];

        /// <summary>Точка модели (оси Godot) → пол зала, как `Мир.Мебель_в_мир`:
        /// середина рамки на (x, z), поворот на «лицом» вокруг Y.</summary>
        public (double x, double z) В_мир(double[] в)
        {
            double lx = в[0] - (рамка.мин[0] + рамка.макс[0]) / 2, lz = в[2] - (рамка.мин[2] + рамка.макс[2]) / 2;
            double а = лицом * Math.PI / 180;
            return (x + lx * Math.Cos(а) + lz * Math.Sin(а), z - lx * Math.Sin(а) + lz * Math.Cos(а));
        }

        /// <summary>След на полу — рамка повёрнутой рамки.</summary>
        public (double x0, double x1, double z0, double z1) След()
        {
            double sx = рамка.макс[0] - рамка.мин[0], sz = рамка.макс[2] - рамка.мин[2];
            double а = лицом * Math.PI / 180, c = Math.Abs(Math.Cos(а)), s = Math.Abs(Math.Sin(а));
            double hx = c * sx / 2 + s * sz / 2, hz = s * sx / 2 + c * sz / 2;
            return (x - hx, x + hx, z - hz, z + hz);
        }
    }

    /// <summary>GLB, разобранный на JSON и начало двоичной части (или null).</summary>
    private static (JsonNode j, byte[] б, int данные)? Glb_части(string путь)
    {
        var б = File.ReadAllBytes(путь);
        if (б.Length < 20 || BitConverter.ToUInt32(б, 0) != 0x46546C67)   // «glTF»
            return null;
        int n = (int)BitConverter.ToUInt32(б, 12);
        if (JsonNode.Parse(System.Text.Encoding.UTF8.GetString(б, 20, n)) is not { } j)
            return null;
        int бин = 20 + n;
        int данные = бин + 8 <= б.Length && BitConverter.ToUInt32(б, бин + 4) == 0x004E4942 ? бин + 8 : -1;   // «BIN»
        return (j, б, данные);
    }

    /// <summary>Сетки узлов, чьё имя содержит <paramref name="часть"/> (null — все),
    /// как их показывает `Мир.Мебель_в_мир`.</summary>
    private static IEnumerable<JsonNode> Сетки_glb(JsonNode j, string? часть)
    {
        foreach (var у in j["nodes"]?.AsArray() ?? new JsonArray())
        {
            if (у?["mesh"] is not { } сетка)
                continue;
            string имя = у["name"]?.GetValue<string>() ?? "";
            if (часть is not null && !имя.Contains(часть, StringComparison.OrdinalIgnoreCase))
                continue;
            if (j["meshes"]?[сетка.GetValue<int>()] is { } м)
                yield return м;
        }
    }

    /// <summary>Рамка сеток по их POSITION (min/max доступа) — без поворотов узлов:
    /// их у моделей бункера нет, и раздел это сверяет.</summary>
    private static (double[] мин, double[] макс)? Рамка_glb((JsonNode j, byte[] б, int данные) г, string? часть)
    {
        double[] мин = { double.MaxValue, double.MaxValue, double.MaxValue };
        double[] макс = { double.MinValue, double.MinValue, double.MinValue };
        bool есть = false;
        foreach (var м in Сетки_glb(г.j, часть))
            foreach (var п in м["primitives"]?.AsArray() ?? new JsonArray())
            {
                var а = г.j["accessors"]![п!["attributes"]!["POSITION"]!.GetValue<int>()]!;
                for (int k = 0; k < 3; k++)
                {
                    мин[k] = Math.Min(мин[k], а["min"]![k]!.GetValue<double>());
                    макс[k] = Math.Max(макс[k], а["max"]![k]!.GetValue<double>());
                }
                есть = true;
            }
        return есть ? (мин, макс) : null;
    }

    /// <summary>Все вершины сеток (оси Godot, метры).</summary>
    private static List<double[]> Вершины_glb((JsonNode j, byte[] б, int данные) г, string? часть)
    {
        var вершины = new List<double[]>();
        if (г.данные < 0)
            return вершины;
        foreach (var м in Сетки_glb(г.j, часть))
            foreach (var п in м["primitives"]?.AsArray() ?? new JsonArray())
            {
                var а = г.j["accessors"]![п!["attributes"]!["POSITION"]!.GetValue<int>()]!;
                var вид = г.j["bufferViews"]![а["bufferView"]!.GetValue<int>()]!;
                int шаг = вид["byteStride"]?.GetValue<int>() ?? 12;
                int от = г.данные + (вид["byteOffset"]?.GetValue<int>() ?? 0) + (а["byteOffset"]?.GetValue<int>() ?? 0);
                int сколько = а["count"]!.GetValue<int>();
                for (int i = 0; i < сколько; i++)
                    вершины.Add(new double[]
                    {
                        BitConverter.ToSingle(г.б, от + i * шаг),
                        BitConverter.ToSingle(г.б, от + i * шаг + 4),
                        BitConverter.ToSingle(г.б, от + i * шаг + 8),
                    });
            }
        return вершины;
    }

    /// <summary>Сумма вида «-ш + 0.1f» или «БУН_В - 0.2f» по известным именам; иначе null.</summary>
    private static double? Сумма(string выражение, IReadOnlyDictionary<string, double> имена)
    {
        if (выражение.IndexOfAny(new[] { '*', '/', '(', ')' }) >= 0)
            return null;
        double итог = 0;
        int знак = 1;
        bool член = false;
        foreach (Match т in Regex.Matches(выражение, @"[+-]|\d+(?:\.\d+)?f?|[\p{L}_][\p{L}\d_]*|\S"))
        {
            string с = т.Value;
            if (с == "+")
                continue;
            if (с == "-")
            {
                знак = -знак;
                continue;
            }
            double? v = char.IsDigit(с[0])
                ? double.Parse(с.TrimEnd('f'), CultureInfo.InvariantCulture)
                : имена.TryGetValue(с, out var и) ? и : (double?)null;
            if (v is null)
                return null;
            итог += знак * v.Value;
            знак = 1;
            член = true;
        }
        return член ? итог : null;
    }
}
