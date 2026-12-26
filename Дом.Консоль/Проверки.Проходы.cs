// Проходы в квартире (замечание автора 30.11.2026: «не могу пройти в комнату
// сразу после входа — стоят стол и стул»). Заготовки квартир читаются как
// текст сцены — стены коробками, мебель гнёздами, рамки мебели — из её glb, —
// и по ним ходит круг героя (капсула r = 0.3, `Герой.cs`):
//
//  1. **Проходы.** От двери квартиры по сетке в 5 см достижима каждая
//     сторона каждого проёма — значит, достижима каждая комната.
//  2. **Створки.** У каждого проёма есть гнездо `створка*` (куда открыта
//     дверь, `Мир.Двери.cs`), и открытая створка не входит в мебель.
//  3. **Не та дверь.** Входная квартирная дверь автора (`door.glb`, с глазком)
//     в мире не ставится — ни в проёмы, ни в подъезд; только на стенде.
//
// Открытая своя входная дверь (`Дом.Экран.СвояДверь`, 90° внутрь) — твёрдая,
// как мебель, в обеих заготовках: своей бывает любая (с 09.12.2026 герой
// в двушке). Её петля — по `СвояДверь.Сторона`: та же петля в дальней ставила
// створку поперёк коридора шириной 1.1 м. И ворота своей двери
// (`СвояДверь.Ворота`) кончаются на месте, до которого от двери дошли.

using System.Text.Json;
using Дом.Ядро;

namespace Дом.Консоль;

public static partial class Проверки
{
    private const float ГЕРОЙ_R = 0.3f;

    private record struct Прямоуг(string что, float x0, float z0, float x1, float z1)
    {
        public float Даль(float x, float z)
        {
            float dx = Math.Max(Math.Max(x0 - x, 0), x - x1), dz = Math.Max(Math.Max(z0 - z, 0), z - z1);
            return MathF.Sqrt(dx * dx + dz * dz);
        }
    }

    public static List<string> Проходы_(Action<string> w)
        => Проходы_с(w, Дом.Экран.Расстановка.Прочитать(Пути.Данные));

    /// <summary>Проходы при этой расстановке автора (`data/расстановка.json`):
    /// гнёзда, которые автор сдвинул, стоят, где он их поставил, — раздел
    /// «расстановка» зовёт это и со своими подменами.</summary>
    private static List<string> Проходы_с(Action<string> w, Дом.Экран.Расстановка расстановка)
    {
        var плохо = new List<string>();
        string папка = Path.Combine(Пути.Корень, "Дом.Годот");
        // вход — дверь с площадки: ближняя у z −4.85, дальняя у −3.25 (`Мир`, двери площадки)
        foreach (var (файл, вход_z) in new[] { ("квартира_ближняя.tscn", -4.85f), ("квартира_дальняя.tscn", -3.25f) })
        {
            var (стены, полы, проёмы, гнёзда_сцены) = Заготовка_текстом(File.ReadAllText(Path.Combine(папка, файл)));
            bool дальняя = файл == "квартира_дальняя.tscn";
            var гнёзда = По_автору(гнёзда_сцены, расстановка, дальняя);
            var мебель = Мебель_заготовки(гнёзда, Path.Combine(папка, "модели", "мебель"), расстановка, дальняя);
            // открытая своя створка с ручками — коробкой в осях заготовки: середина
            // стены шахты — lx −0.1 (лицо со стороны квартиры — 0), «поперёк» правила
            // к площадке — к −lx, «вдоль» — в Z со знаком стороны
            var (знак, внутрь) = Дом.Экран.СвояДверь.Сторона(дальняя);
            var углы = Дом.Экран.СвояДверь.Углы(1f).ToList();
            float Lx(float поперёк) => -Дом.Экран.СвояДверь.СТЕНА / 2f - поперёк;
            float Z(float вдоль) => вход_z + знак * вдоль;
            var створка = new Прямоуг("своя створка",
                углы.Min(у => Lx(у.поперёк)), углы.Min(у => Z(у.вдоль)), углы.Max(у => Lx(у.поперёк)), углы.Max(у => Z(у.вдоль)));
            // распахнутые до своей стены двери комнат — тоже твёрдые
            var распахнуты = проёмы.Select(п => (п, г: гнёзда.Where(г => г.имя.StartsWith("створка", StringComparison.Ordinal)
                                                                         && Длина(г.x - п.цx, г.z - п.цz) < 1.0f)
                                                             .OrderBy(г => Длина(г.x - п.цx, г.z - п.цz)).FirstOrDefault()))
                .Where(х => х.г.имя is not null).Select(х => (х.п, л: Лист_двери(х.п, (х.г.x, х.г.z), стены)))
                .Where(х => х.л.распахнута)
                .Select(х => new Прямоуг("створка " + х.п.имя, MathF.Min(х.л.x, х.л.x + х.л.dx * х.л.длина) - 0.02f,
                                         MathF.Min(х.л.z, х.л.z + х.л.dz * х.л.длина) - 0.02f,
                                         MathF.Max(х.л.x, х.л.x + х.л.dx * х.л.длина) + 0.02f,
                                         MathF.Max(х.л.z, х.л.z + х.л.dz * х.л.длина) + 0.02f)).ToList();
            if (распахнуты.Count != 1)
                плохо.Add($"{файл}: распахнутых до своей стены дверей {распахнуты.Count}, а должна быть одна " +
                          "(в двушке — кладовка, в однушке — прихожая)");
            // за распахнутой дверью ничего не висит (25.12: створка кладовки прошла сквозь ходики)
            foreach (var (что, x, z) in На_стенах(дальняя))
                foreach (var р in распахнуты.Where(р => р.Даль(x, z) < 0.13f))
                    плохо.Add($"{файл}: {что} ({x:0.00}, {z:0.00}) — за открытой дверью «{р.что}»");
            var твёрдое = стены.Concat(мебель).Concat(распахнуты).Append(створка).ToList();

            // ---- 1. проходы ----
            const float Ш = 0.05f;
            float X0 = 0.3f, X1 = полы.Max(п => п.x1), Z0 = полы.Min(п => п.z0), Z1 = полы.Max(п => п.z1);
            int nx = (int)((X1 - X0) / Ш) + 1, nz = (int)((Z1 - Z0) / Ш) + 1;
            bool Свободно(int i, int k)
            {
                float x = X0 + i * Ш, z = Z0 + k * Ш;
                return полы.Any(п => п.Даль(x, z) == 0) && твёрдое.All(т => т.Даль(x, z) > ГЕРОЙ_R);
            }
            var был = new bool[nx, nz];
            var очередь = new Queue<(int, int)>();
            (int, int) Клетка(float x, float z) => ((int)MathF.Round((x - X0) / Ш), (int)MathF.Round((z - Z0) / Ш));
            var старт = Клетка(0.35f, вход_z);
            if (!Свободно(старт.Item1, старт.Item2))
                плохо.Add($"{файл}: у самой двери квартиры не встать — " +
                          string.Join(", ", твёрдое.Where(т => т.Даль(0.35f, вход_z) <= ГЕРОЙ_R).Select(т => т.что)));
            else
            {
                был[старт.Item1, старт.Item2] = true;
                очередь.Enqueue(старт);
            }
            while (очередь.Count > 0)
            {
                var (i, k) = очередь.Dequeue();
                foreach (var (di, dk) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int a = i + di, b = k + dk;
                    if (a < 0 || b < 0 || a >= nx || b >= nz || был[a, b] || !Свободно(a, b))
                        continue;
                    был[a, b] = true;
                    очередь.Enqueue((a, b));
                }
            }
            bool Дошли(float x, float z)
            {
                // ближайшая клетка в 10 см вокруг точки
                var (ci, ck) = Клетка(x, z);
                for (int i = ci - 2; i <= ci + 2; i++)
                    for (int k = ck - 2; k <= ck + 2; k++)
                        if (i >= 0 && k >= 0 && i < nx && k < nz && был[i, k])
                            return true;
                return false;
            }
            foreach (var п in проёмы)
                foreach (float s in new[] { -1f, 1f })
                {
                    float x = п.цx + (п.вдоль_x ? 0 : s * 0.45f), z = п.цz + (п.вдоль_x ? s * 0.45f : 0);
                    if (!Дошли(x, z))
                        плохо.Add($"{файл}: от двери не пройти к проёму {п.имя} (сторона {x:0.00}, {z:0.00}) — " +
                                  "загораживает: " + string.Join(", ", мебель.Where(м => м.Даль(x, z) < 1.0f).Select(м => м.что).DefaultIfEmpty("стены")));
                }
            // в санузел мало войти — встать надо к каждой вещи (автор 25.12: «в ванной я не могу
            // пройти»): сколько не дотянуть от ближайшего места, где герой помещается
            foreach (string вещь in new[] { "ванна", "унитаз", "умывальник" })
            {
                var м = мебель.FirstOrDefault(м => м.что == вещь);
                if (м.что is null)
                {
                    плохо.Add($"{файл}: в санузле нет вещи «{вещь}»");
                    continue;
                }
                float даль = float.MaxValue;
                for (int i = 0; i < nx; i++)
                    for (int k = 0; k < nz; k++)
                        if (был[i, k])
                            даль = MathF.Min(даль, м.Даль(X0 + i * Ш, Z0 + k * Ш) - ГЕРОЙ_R);
                if (даль > Дом.Экран.Санузел.Дотянуться(вещь))
                    плохо.Add($"{файл}: к вещи «{вещь}» не подойти — ближе {даль:0.00} м от неё не встать");
            }
            плохо.AddRange(Печь_у_окна(файл, гнёзда, мебель, стены));
            // створка твёрдая на деле: есть клетки, свободные от стен и мебели,
            // которые закрывает только она (иначе её забыли в списке твёрдого,
            // и всё про открытую дверь выше идёт вхолостую)
            int под_створкой = 0;
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    float x = X0 + i * Ш, z = Z0 + k * Ш;
                    if (!Свободно(i, k) && полы.Any(п => п.Даль(x, z) == 0)
                        && стены.Concat(мебель).Concat(распахнуты).All(т => т.Даль(x, z) > ГЕРОЙ_R))
                        под_створкой++;
                }
            if (под_створкой == 0)
                плохо.Add($"{файл}: открытая своя створка ничего не закрывает — её нет среди твёрдого, проходы мерены без неё");
            // ворота своей двери ведут на место, куда от двери дошли
            float ворота_x = -Дом.Экран.СвояДверь.СТЕНА / 2f + внутрь, ворота_z = вход_z + знак * Дом.Экран.СвояДверь.ПРОХОД_ВДОЛЬ;
            if (!Дошли(ворота_x, ворота_z))
                плохо.Add($"{файл}: ворота своей двери кончаются в ({ворота_x:0.00}, {ворота_z:0.00}), а туда от двери не дойти");
            w($"  {файл}: проёмов {проёмы.Count}, мебели {мебель.Count}, клеток пройдено {был.Cast<bool>().Count(б => б)}, " +
              $"створка ({створка.x0:0.00}…{створка.x1:0.00}, {створка.z0:0.00}…{створка.z1:0.00}) закрывает {под_створкой} клеток");

            // ---- 2. створки ----
            var створки = гнёзда.Where(г => г.имя.StartsWith("створка", StringComparison.Ordinal)).ToList();
            foreach (var п in проёмы)
            {
                var г = створки.Where(г => Длина(г.x - п.цx, г.z - п.цz) < 1.0f)
                               .OrderBy(г => Длина(г.x - п.цx, г.z - п.цz)).FirstOrDefault();
                if (г.имя is null)
                {
                    плохо.Add($"{файл}: у проёма {п.имя} нет гнезда створки — дверь откроется наугад");
                    continue;
                }
                var лист = Лист_двери(п, (г.x, г.z), стены);
                if (!лист.у_стены)
                    плохо.Add($"{файл}: открытая створка проёма {п.имя} торчит в комнату — ни одна стена её не держит");
                float px = лист.x, pz = лист.z, dx = лист.dx, dz = лист.dz, длина = лист.длина;
                for (float t = 0.05f; t <= длина; t += 0.05f)
                    foreach (var м in мебель)
                        if (м.Даль(px + dx * t, pz + dz * t) < 0.02f)
                        {
                            плохо.Add($"{файл}: открытая створка проёма {п.имя} входит в «{м.что}»");
                            t = длина + 1;
                            break;
                        }
            }
        }

        // у петли и стена поперёк, и своя дальше неё — открыта к поперечной, а не сквозь неё
        var обе = Дом.Экран.ДверьКомнаты.Открыта(new(0, 0, 0.8f, 0.12f, true), (-0.3f, 0.4f), new Дом.Экран.ДверьКомнаты.Стена[]
            { new(-3f, -0.06f, -0.4f, 0.06f), new(0.4f, -0.06f, 3f, 0.06f), new(-0.62f, 0.06f, -0.5f, 3f) });
        if (обе.распахнута || !обе.у_стены || обе.dz < 0.9f)
            плохо.Add("дверь комнаты: у поперечной стены створка распахнута сквозь неё");
        // кладовка двушки: стены поперёк проёма у петли нет — дверь распахнута до своей (автор 25.12)
        string двери = File.ReadAllText(Path.Combine(папка, "Мир.Двери.cs")).Replace("\r\n", "\n");
        foreach (var (строка, зачем) in new[]
                 {
                     ("var лист = Дом.Экран.ДверьКомнаты.Открыта(", "створку ставит правило, а не свой угол"),
                     ("if (лист.распахнута)", "распахнутая створка твёрдая"),
                     ("Твёрдо(створка, new Vector3(w, h, ТОЛЩИНА)", "распахнутая створка твёрдая"),
                 })
            if (!двери.Contains(строка, StringComparison.Ordinal))
                плохо.Add($"Мир.Двери.cs: {зачем} (нет «{строка}»)");

        // ---- 3. не та дверь ----
        // door.glb автора — входная дверь квартиры с глазком: ей место только
        // в своей двери (`Мир.СвояДверь.cs`, вечер 03.12: «модель двери я тебе
        // уже дал»), не в межкомнатных проёмах и не в подъезде
        foreach (var ф in Directory.GetFiles(папка, "Мир*.cs"))
        {
            string т = File.ReadAllText(ф);
            bool ставит = т.Contains("\"door.glb\"", StringComparison.Ordinal) || т.Contains("+ \"door.glb", StringComparison.Ordinal);
            if (ставит && (Path.GetFileName(ф) != "Мир.СвояДверь.cs"
                           || !т.Contains("СВОЯ_МОДЕЛЬ = МЕБЕЛЬ + \"door.glb\";", StringComparison.Ordinal)))
                плохо.Add($"{Path.GetFileName(ф)}: ставит в мир door.glb — входную дверь с глазком — не своей двери");
        }
        if (!File.Exists(Path.Combine(папка, "Мир.Двери.cs")))
            плохо.Add("нет Мир.Двери.cs — межкомнатных дверей и двери подъезда");
        return плохо;
    }

    /// <summary>Ковёр, ходики и календарь — где висят (`Мир.Стены.cs`).</summary>
    private static List<(string что, float x, float z)> На_стенах(bool дальняя)
    {
        string код = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "Мир.Стены.cs")).Replace("\r\n", "\n");
        int от = код.IndexOf(дальняя ? "ДАЛЬНЯЯ_СТЕНЫ = (" : "БЛИЖНЯЯ_СТЕНЫ = (", StringComparison.Ordinal);
        var места = System.Text.RegularExpressions.Regex.Matches(код[от..код.IndexOf(";", от, StringComparison.Ordinal)],
            @"new НаСтене\((-?[\d.]+)f[^,]*, [\d.]+f, (-?[\d.]+)f");
        if (места.Count != 3)
            throw new FormatException($"Мир.Стены.cs: на стене вещей {места.Count}, а было три");
        float Ч(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        return new[] { "ковёр", "ходики", "календарь" }.Select((что, i) => (что, Ч(места[i].Groups[1].Value), Ч(места[i].Groups[2].Value))).ToList();
    }

    /// <summary>Окно, в которое выйдет труба печи, — тем же правилом, что в мире. Гнездо окна: рыск 90° — в торце.</summary>
    private static Дом.Экран.ТрубаПечи.Окно? Окно_печи(List<(string имя, float x, float z, float угол)> гнёзда, float x, float z)
        => Дом.Экран.ТрубаПечи.У_печи(
            гнёзда.Where(г => г.имя.StartsWith("окно", StringComparison.Ordinal))
                  .Select(г => new Дом.Экран.ТрубаПечи.Окно(г.имя, г.x, г.z, _ширина_окна.GetValueOrDefault((г.имя, г.x, г.z), 1.2f),
                                                            MathF.Abs(MathF.Sin(г.угол * MathF.PI / 180)) > 0.5f)), x, z);

    /// <summary>Печь — у окна (автор 25.12: «ты вёл трубу через всю квартиру»): труба выходит рядом, коленом, а не под
    /// потолком; печь ни во что не входит, труба не идёт сквозь стену.</summary>
    private static IEnumerable<string> Печь_у_окна(string файл, List<(string имя, float x, float z, float угол)> гнёзда,
                                                   List<Прямоуг> мебель, List<Прямоуг> стены)
    {
        var (_, x, z, _) = гнёзда.First(г => г.имя.StartsWith("печь", StringComparison.Ordinal));
        if (Окно_печи(гнёзда, x, z) is not { } окно)
        {
            yield return $"{файл}: печи некуда вывести трубу — окон нет";
            yield break;
        }
        // в однушке у окна ей не встать: мойка, батарея, холодильник — печь в комнате, как была
        if (файл != "квартира_дальняя.tscn")
            yield break;
        if (!Дом.Экран.ТрубаПечи.Рядом(окно, x, z))
            yield return $"{файл}: печь ({x:0.00}, {z:0.00}) не у окна {окно.имя} — труба пойдёт под потолком через комнату";
        // обложенная кирпичом — шире себя: батарея под окном и соседи — мимо
        var печь = мебель.First(м => м.что == "печь");
        float кирпич = Дом.Экран.ТрубаПечи.КИРПИЧ_ПОЛОВИНА;
        var обложена = печь with { x0 = x - кирпич, x1 = x + кирпич };
        const float БАТАРЕЯ = 0.375f, ОТ_СТЕКЛА = 0.31f;              // пять секций, `Мир.Окно_мебелью`
        float батарея_z = окно.z + (окно.z > 0 ? -ОТ_СТЕКЛА : ОТ_СТЕКЛА);
        foreach (var д in мебель.Where(д => д != печь)
                     .Append(new Прямоуг("батарея", окно.x - БАТАРЕЯ, батарея_z - 0.085f, окно.x + БАТАРЕЯ, батарея_z + 0.085f)))
            if (Внахлёст(обложена, д, 0.02f))
                yield return $"{файл}: обложенная кирпичом печь входит в «{д.что}»";
        foreach (var в in мебель.Where(м => м.что == "печь"))
        {
            foreach (var д in мебель.Where(д => д != в && Внахлёст(в, д, 0.03f)))
                yield return $"{файл}: «{в.что}» у окна входит в «{д.что}»";
            foreach (var с in стены.Where(с => Внахлёст(в, с, 0.02f)))
                yield return $"{файл}: «{в.что}» у окна входит в стену «{с.что}»";
        }
        // от печи вдоль стены до выхода
        float выход = MathF.CopySign(окно.ширина / 2 - Дом.Экран.ТрубаПечи.ОТ_КРАЯ, окно.Вдоль(x, z));
        var (ax, az) = окно.вдоль_z ? (x, окно.z + выход) : (окно.x + выход, z);
        for (float t = 0; t <= 1f; t += 0.05f)
            if (стены.FirstOrDefault(с => с.Даль(x + (ax - x) * t, z + (az - z) * t) < 0.05f) is { что: not null } с)
            {
                yield return $"{файл}: труба печи до окна {окно.имя} идёт сквозь стену «{с.что}»";
                break;
            }
    }

    /// <summary>Как открыта дверь проёма — тем же правилом, что в мире (`Дом.Экран.ДверьКомнаты`).</summary>
    private static Дом.Экран.ДверьКомнаты.Лист Лист_двери(Проём п, (float x, float z) гнездо, List<Прямоуг> стены)
        => Дом.Экран.ДверьКомнаты.Открыта(new(п.цx, п.цz, п.ширина, п.стена, п.вдоль_x), гнездо,
                                          стены.Select(с => new Дом.Экран.ДверьКомнаты.Стена(с.x0, с.z0, с.x1, с.z1)).ToList());

    private static float Длина(float x, float z) => MathF.Sqrt(x * x + z * z);

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string, float, float), float> _ширина_окна = new();

    private record struct Проём(string имя, float цx, float цz, float ширина, float стена, bool вдоль_x);

    /// <summary>Стены, полы, проёмы и гнёзда заготовки — из текста сцены.</summary>
    private static (List<Прямоуг> стены, List<Прямоуг> полы, List<Проём> проёмы,
                    List<(string имя, float x, float z, float угол)> гнёзда) Заготовка_текстом(string текст)
    {
        var размеры = new Dictionary<string, float[]>(StringComparer.Ordinal);
        foreach (System.Text.RegularExpressions.Match м in System.Text.RegularExpressions.Regex.Matches(текст,
                     "id=\"(Box_\\d+)\"\\]\\r?\\nsize = Vector3\\(([^)]*)\\)"))
            размеры[м.Groups[1].Value] = Числа(м.Groups[2].Value);
        var стены = new List<Прямоуг>();
        var полы = new List<Прямоуг>();
        var проёмы = new List<Проём>();
        var гнёзда = new List<(string, float, float, float)>();
        foreach (System.Text.RegularExpressions.Match м in System.Text.RegularExpressions.Regex.Matches(текст,
                     "\\[node name=\"([^\"]+)\" type=\"(\\w+)\" parent=\"\\.\"\\]\\r?\\ntransform = Transform3D\\(([^)]*)\\)(?:\\r?\\nmesh = SubResource\\(\"(Box_\\d+)\"\\))?"))
        {
            string имя = м.Groups[1].Value;
            var т = Числа(м.Groups[3].Value);
            float x = т[9], y = т[10], z = т[11];
            if (м.Groups[2].Value == "Marker3D")
            {
                // строки базиса: первая — (cos, 0, sin) поворота вокруг Y
                if (имя.StartsWith("окно", StringComparison.Ordinal))
                    _ширина_окна[(имя, x, z)] = Длина(т[0], т[6]);           // ширина окна — масштаб гнезда по X
                гнёзда.Add((имя, x, z, MathF.Atan2(т[2], т[0]) * 180 / MathF.PI));
                continue;
            }
            if (!м.Groups[4].Success || !размеры.TryGetValue(м.Groups[4].Value, out var р))
                continue;
            var п = new Прямоуг(имя, x - р[0] / 2, z - р[2] / 2, x + р[0] / 2, z + р[2] / 2);
            float низ = y - р[1] / 2, верх = y + р[1] / 2;
            if (имя.StartsWith("пол", StringComparison.Ordinal))
                полы.Add(п);
            else if (низ >= 1.85f && верх <= 2.7f && имя.StartsWith("обои", StringComparison.Ordinal)
                     && Math.Max(р[0], р[2]) is >= 0.6f and <= 1.2f)
                проёмы.Add(new Проём(имя, x, z, Math.Max(р[0], р[2]), Math.Min(р[0], р[2]), р[0] > р[2]));
            else if (низ < 1.7f && верх > 0.05f)
                стены.Add(п);
        }
        return (стены, полы, проёмы, гнёзда);
    }

    private static float[] Числа(string s)
        => s.Split(',').Select(ч => float.Parse(ч.Trim(), System.Globalization.CultureInfo.InvariantCulture)).ToArray();

    /// <summary>Гнёзда, которые автор сдвинул (`Дом.Экран.Расстановка`), — на его
    /// место и с его рыском; прочие — как в сцене.</summary>
    private static List<(string имя, float x, float z, float угол)> По_автору(
        List<(string имя, float x, float z, float угол)> гнёзда, Дом.Экран.Расстановка р, bool дальняя)
        => гнёзда.Select(г => р.Где(дальняя, г.имя) is { } м ? (г.имя, м.lx, м.z, м.рыск) : г).ToList();

    /// <summary>Мебель по гнёздам — как ставит её `Мир`: рамка модели серединой
    /// на гнездо, поворот гнезда (у табурета +12°); печь, полка и кровать —
    /// своими размерами из `Мир.cs`. Кровать без файла автора повёрнута на 90°
    /// сверх гнезда (`Мир.Квартира`), с файлом — его рыском. В обеих заготовках — твёрдое
    /// кухни (`Кухня_мира`: холодильник, корпус плиты) там, где его ставит мир
    /// или автор; раковина без твёрдости — её здесь нет.</summary>
    private static List<Прямоуг> Мебель_заготовки(List<(string имя, float x, float z, float угол)> гнёзда, string модели,
                                                 Дом.Экран.Расстановка? расстановка = null, bool дальняя = false)
    {
        var файл = new Dictionary<string, (string glb, float доп)>(StringComparer.Ordinal)
        {
            ["стол"] = ("table", 0), ["стул"] = ("chair", 0), ["табурет"] = ("stool", 12), ["шкаф"] = ("closet", 0),
            ["тумба"] = ("nightstand", 0), ["генератор"] = ("generator", 0),
        };
        var @out = new List<Прямоуг>();
        void Добавить(string что, float x, float z, float ш, float г, float угол)
        {
            float a = угол * MathF.PI / 180, c = MathF.Abs(MathF.Cos(a)), s = MathF.Abs(MathF.Sin(a));
            float ex = (ш * c + г * s) / 2, ez = (ш * s + г * c) / 2;
            @out.Add(new Прямоуг(что, x - ex, z - ez, x + ex, z + ez));
        }
        foreach (var (имя, x, z, угол) in гнёзда)
        {
            if (файл.TryGetValue(имя, out var ф))
            {
                var (ш, г) = Рамка_glb(Path.Combine(модели, ф.glb + ".glb"));
                Добавить(имя, x, z, ш, г, угол + ф.доп);
            }
            else if (имя.StartsWith("печь", StringComparison.Ordinal))
            {
                Добавить("печь", x, z, 0.55f, 0.45f, 0);
            }
            else if (Дом.Экран.Санузел.У(имя, дальняя) is { } след)
                Добавить(имя, x, z, след.ширина, след.глубина, угол);
            else if (имя.StartsWith("полка", StringComparison.Ordinal))
                Добавить("полка", x, z, 0.45f, 2.25f, 0);
            else if (имя.StartsWith("матрас", StringComparison.Ordinal))
            {
                var (ш, г) = Рамка_glb(Path.Combine(модели, "bed.glb"));
                // как `Мир.Квартира`: без файла — поворот гнезда плюс 90° (в дальней
                // гнездо повёрнуто на 90° — кровать вдоль z), с файлом — рыск автора
                Добавить("кровать", x, z, ш, г, расстановка?.Где(дальняя, имя) is { } м ? м.рыск : угол + 90);
            }
        }
        if (расстановка is not null)
            foreach (var (ключ, к) in Кухня_мира(дальняя))
                if (к.твёрдо)
                {
                    var (lx, z, рыск) = Кухня_где(расстановка, ключ, дальняя);
                    Добавить(ключ, lx, z, к.ш, к.г, рыск);
                }
        // столик с радио (26.12, F2 № 6): стоит твёрдый в обеих заготовках
        var (сx, сz, ср) = Дом.Экран.Радио.СТОЛИК(дальняя);
        Добавить("столик", сx, сz, Дом.Экран.Радио.СТОЛ_ШИРИНА, Дом.Экран.Радио.СТОЛ_ГЛУБИНА, ср);
        return @out;
    }

    /// <summary>Ширина (X) и глубина (Z) рамки модели glb — по границам вершин.</summary>
    private static (float ш, float г) Рамка_glb(string путь)
    {
        var б = File.ReadAllBytes(путь);
        int n = BitConverter.ToInt32(б, 12);
        using var д = JsonDocument.Parse(new ReadOnlyMemory<byte>(б, 20, n));
        float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
        var доступ = д.RootElement.GetProperty("accessors");
        foreach (var меш in д.RootElement.GetProperty("meshes").EnumerateArray())
            foreach (var п in меш.GetProperty("primitives").EnumerateArray())
            {
                var а = доступ[п.GetProperty("attributes").GetProperty("POSITION").GetInt32()];
                var мин = а.GetProperty("min");
                var макс = а.GetProperty("max");
                x0 = Math.Min(x0, мин[0].GetSingle()); x1 = Math.Max(x1, макс[0].GetSingle());
                z0 = Math.Min(z0, мин[2].GetSingle()); z1 = Math.Max(z1, макс[2].GetSingle());
            }
        return (x1 - x0, z1 - z0);
    }
}
