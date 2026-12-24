// Проверка: кисть героя (25.12.2026; автор: «кисть выполнена из отдельных
// частей и двигается крайне коряво… молоток держится очень странно, настоящий
// человек бы так его не держал»).
//
//  1. **Одно тело.** `модели/руки/Hand.glb` — одна сетка одним куском на
//     скелете: пять пальцев по три сустава, у каждого полукость (у большого —
//     кроме основания), манжета.
//     Каждая вершина сидит на костях целиком; левая — та же кисть зеркалом.
//  2. **Хват касается.** Прямая задача по костям самого файла: в позе
//     `Кисть.Хват(радиус)` каждый палец лежит на рукояти этого радиуса — не
//     сквозь неё и не в воздухе, — а большой заходит навстречу остальным.
//  3. **По вещи.** Рукоять каждой вещи (сечение модели у кулака) — той
//     толщины, на которую сомкнуты пальцы: `Хват.ПАЛЬЦЫ`.
//  4. **Движется плавно.** Между соседними толщинами и позами нет скачка;
//     живая рука дышит, но хвата не бросает; тянется — из покоя в касание.
//  5. **Сторожа.** Узел ставит углы теми же поворотами, что раздел; пальцы
//     и рукав — каждым кадром; старых перчаток в руке героя нет.

using System.Text.Json.Nodes;
using Дом.Экран;
using В3 = System.Numerics.Vector3;
using К4 = System.Numerics.Quaternion;

namespace Дом.Консоль;

public static partial class Проверки
{
    /// <summary>Длина последней фаланги и радиусы фаланг (м): тело пальца по замыслу конвейера.</summary>
    private static readonly (string имя, float кончик, float[] радиус)[] ПАЛЬЦЫ_КИСТИ =
    {
        ("Index", 0.0235f, new[] { 0.0106f, 0.0093f, 0.0080f }),
        ("Middle", 0.0245f, new[] { 0.0108f, 0.0095f, 0.0082f }),
        ("Ring", 0.0245f, new[] { 0.0102f, 0.0090f, 0.0078f }),
        ("Little", 0.0215f, new[] { 0.0092f, 0.0081f, 0.0070f }),
        ("Thumb", 0.0300f, new[] { 0.0139f, 0.0122f, 0.0104f }),
    };

    /// <summary>Скелет кисти из GLB: покой костей в осях модели Godot.</summary>
    private sealed class СкелетКисти
    {
        public readonly Dictionary<string, (К4 поворот, В3 место, string? отец)> кости = new(StringComparer.Ordinal);

        public static СкелетКисти? Прочитать(JsonNode j)
        {
            var с = new СкелетКисти();
            var узлы = j["nodes"]?.AsArray();
            if (узлы is null)
                return null;
            var отец = new Dictionary<int, int>();
            for (int i = 0; i < узлы.Count; i++)
                foreach (var р in узлы[i]?["children"]?.AsArray() ?? new JsonArray())
                    отец[р!.GetValue<int>()] = i;
            string Имя(int i) => узлы[i]?["name"]?.GetValue<string>() ?? $"#{i}";
            for (int i = 0; i < узлы.Count; i++)
            {
                if (узлы[i]?["mesh"] is not null)
                    continue;       // сетка зовётся так же, как кость ладони
                float Ч(string поле, int k, float иначе) => узлы[i]?[поле]?[k]?.GetValue<float>() ?? иначе;
                с.кости[Имя(i)] = (new К4(Ч("rotation", 0, 0), Ч("rotation", 1, 0), Ч("rotation", 2, 0), Ч("rotation", 3, 1)),
                                   new В3(Ч("translation", 0, 0), Ч("translation", 1, 0), Ч("translation", 2, 0)),
                                   отец.TryGetValue(i, out int о) ? Имя(о) : null);
            }
            return с;
        }

        private (К4 поворот, В3 место) Покой(string имя)
        {
            var (п, м, отец) = кости[имя];
            if (отец is null)
                return (п, м);
            var (оп, ом) = Покой(отец);
            return (оп * п, ом + В3.Transform(м, оп));
        }

        /// <summary>Четыре точки пальца (три сустава и кончик) в осях хвата — теми же
        /// поворотами, что `Кисть3D.Поставить`.</summary>
        public В3[] Палец(int f, in ПозаКисти поза, bool левая)
        {
            float Р(float г) => г * MathF.PI / 180f;
            float с = левая ? -1f : 1f;
            var у = поза.Палец(f);
            var (имя, кончик, _) = ПАЛЬЦЫ_КИСТИ[f];
            var (п, м) = Покой(кости[имя + "1"].отец ?? "Hand");
            var точки = new В3[4];
            for (int k = 0; k < 3; k++)
            {
                var (рп, рм, _) = кости[$"{имя}{k + 1}"];
                м += В3.Transform(рм, п);
                var к = К4.CreateFromAxisAngle(В3.UnitX, -Р(k == 0 ? у.первый : k == 1 ? у.второй : у.третий));
                if (k == 0)
                    к = К4.CreateFromAxisAngle(В3.UnitZ, -Р(у.вбок) * с) * К4.CreateFromAxisAngle(В3.UnitY, Р(у.скрутка) * с) * к;
                п = п * рп * к;
                точки[k] = м;
            }
            точки[3] = м + В3.Transform(new В3(0, кончик, 0), п);
            var т = Кисть.Посадка(поза, левая);
            for (int k = 0; k < 4; k++)
                точки[k] = т.X * точки[k].X + т.Y * точки[k].Y + т.Z * точки[k].Z + т.начало;
            return точки;
        }
    }

    /// <summary>Ближе всего к оси рукояти (+Y) на отрезке, м.</summary>
    private static double До_рукояти(В3 а, В3 б)
    {
        double л = double.MaxValue;
        for (int i = 0; i <= 12; i++)
        {
            var т = В3.Lerp(а, б, i / 12f);
            л = Math.Min(л, Math.Sqrt(т.X * т.X + т.Z * т.Z));
        }
        return л;
    }

    /// <summary>Насколько палец разжат от оси: ближайшая фаланга минус её толщина, м.</summary>
    private static double Просвет(СкелетКисти с, int f, in ПозаКисти поза, bool левая)
    {
        var т = с.Палец(f, поза, левая);
        double л = double.MaxValue;
        for (int k = 0; k < 3; k++)
            л = Math.Min(л, До_рукояти(т[k], т[k + 1]) - ПАЛЬЦЫ_КИСТИ[f].радиус[k]);
        return л;
    }

    public static List<string> Кисть_(Action<string> w)
    {
        var плохо = new List<string>();
        string годот = Path.Combine(Пути.Корень, "Дом.Годот"), руки_п = Path.Combine(годот, "модели", "руки");
        var скелеты = new Dictionary<bool, СкелетКисти>();
        int вершин = 0;

        // ---- 1. одно тело ----
        foreach (var (левая, файл) in new[] { (false, "Hand.glb"), (true, "HandL.glb") })
        {
            string путь = Path.Combine(руки_п, файл);
            if (!File.Exists(путь) || Glb_части(путь) is not { } г || СкелетКисти.Прочитать(г.j) is not { } с)
            {
                плохо.Add($"кисть: нет `модели/руки/{файл}` или он не читается — рука героя пуста");
                continue;
            }
            var кости = ПАЛЬЦЫ_КИСТИ.SelectMany(п => new[] { "1", "2", "3", "1h", "2h", "3h" }.Select(к => п.имя + к)).Where(к => к != "Thumb1h").Append("Hand").Append("Cuff").Append("Cuffh").ToList();
            var нет = кости.Where(к => !с.кости.ContainsKey(к)).ToList();
            if (нет.Count > 0)
            {
                плохо.Add($"кисть: в `{файл}` нет костей {string.Join(", ", нет)} — пальцы не согнутся");
                continue;
            }
            скелеты[левая] = с;
            var части = Сетки_glb(г.j, null).SelectMany(м => м["primitives"]?.AsArray() ?? new JsonArray()).ToList();
            if (части.Count != 1)
                плохо.Add($"кисть: `{файл}` из {части.Count} сеток — снова отдельные части");
            float[] Числа(int а, int по)
            {
                var д = г.j["accessors"]![а]!;
                var вид = г.j["bufferViews"]![д["bufferView"]!.GetValue<int>()]!;
                int тип = д["componentType"]!.GetValue<int>(), байт = тип is 5126 or 5125 ? 4 : тип is 5123 ? 2 : 1;
                int шаг = вид["byteStride"]?.GetValue<int>() ?? по * байт, n = д["count"]!.GetValue<int>();
                int от = г.данные + (вид["byteOffset"]?.GetValue<int>() ?? 0) + (д["byteOffset"]?.GetValue<int>() ?? 0);
                var о = new float[n * по];
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < по; k++)
                    {
                        int где = от + i * шаг + k * байт;
                        о[i * по + k] = тип switch
                        {
                            5126 => BitConverter.ToSingle(г.б, где),
                            5125 => BitConverter.ToUInt32(г.б, где),
                            5123 => BitConverter.ToUInt16(г.б, где),
                            _ => г.б[где],
                        };
                    }
                return о;
            }
            foreach (var ч in части.Take(1))
            {
                if (ч?["attributes"] is not { } атр || атр["WEIGHTS_0"] is null || атр["JOINTS_0"] is null || ч["indices"] is null)
                {
                    плохо.Add($"кисть: сетка `{файл}` не сидит на костях — согнуть нечего");
                    continue;
                }
                var мест = Числа(атр["POSITION"]!.GetValue<int>(), 3);
                var веса = Числа(атр["WEIGHTS_0"]!.GetValue<int>(), 4);
                var суставы = Числа(атр["JOINTS_0"]!.GetValue<int>(), 4);
                var углы = Числа(ч["indices"]!.GetValue<int>(), 1);
                вершин = мест.Length / 3;
                int мимо = Enumerable.Range(0, вершин).Count(i => Math.Abs(веса[i * 4] + веса[i * 4 + 1] + веса[i * 4 + 2] + веса[i * 4 + 3] - 1) > 0.02);
                if (мимо > 0)
                    плохо.Add($"кисть: у {мимо} вершин `{файл}` веса не в сумме 1 — кожа рвётся на сгибе");
                var жив = new HashSet<int>(Enumerable.Range(0, вершин * 4).Where(i => веса[i] > 0.3f).Select(i => (int)суставы[i]));
                var имена = г.j["skins"]![0]!["joints"]!.AsArray().Select(н => г.j["nodes"]![н!.GetValue<int>()]!["name"]!.GetValue<string>()).ToList();
                foreach (var к in кости.Where(к => имена.IndexOf(к) is var i && (i < 0 || !жив.Contains(i))))
                    плохо.Add($"кисть: кость «{к}» в `{файл}` ничего не двигает");
                // одним куском: сшить вершины по месту и посчитать связные части
                var дом = new Dictionary<(int, int, int), int>();
                var отец = Enumerable.Range(0, вершин).ToArray();
                int Корень(int i) { while (отец[i] != i) i = отец[i] = отец[отец[i]]; return i; }
                for (int i = 0; i < вершин; i++)
                {
                    var ключ = ((int)Math.Round(мест[i * 3] * 1e5), (int)Math.Round(мест[i * 3 + 1] * 1e5), (int)Math.Round(мест[i * 3 + 2] * 1e5));
                    if (!дом.TryAdd(ключ, i))
                        отец[Корень(i)] = Корень(дом[ключ]);
                }
                for (int t = 0; t + 2 < углы.Length; t += 3)
                {
                    отец[Корень((int)углы[t])] = Корень((int)углы[t + 1]);
                    отец[Корень((int)углы[t + 1])] = Корень((int)углы[t + 2]);
                }
                // второй кусок — донышко манжеты: без него в перчатку, растаявшую у запястья, видно насквозь
                var куски = Enumerable.Range(0, вершин).GroupBy(Корень).OrderByDescending(к => к.Count()).ToList();
                if (куски.Count != 2 || куски[1].Any(i => Math.Abs(мест[i * 3 + 2] - 0.0132f) > 0.0005f))
                    плохо.Add($"кисть: `{файл}` из {куски.Count} кусков, а не из тела и донышка — видно, что рука собрана из частей");
                // по второй развёртке рука тает в мини-играх: 0 — запястье, 1 — конец манжеты
                if (атр["TEXCOORD_1"] is not { } тает)
                    плохо.Add($"кисть: у `{файл}` нет второй развёртки — в мини-играх рука кончается обрубком");
                else if (Числа(тает.GetValue<int>(), 2) is var т2 && Enumerable.Range(0, вершин).Any(i => Math.Abs(т2[i * 2] - мест[i * 3 + 2] / 0.044f) > 0.01f))
                    плохо.Add($"кисть: `{файл}` тает не к концу манжеты");
            }
        }
        if (!File.Exists(Path.Combine(руки_п, "Sleeve.glb")) || Glb_части(Path.Combine(руки_п, "Sleeve.glb")) is not { } гр || Рамка_glb(гр, null) is not { } рр)
            плохо.Add("кисть: нет рукава `модели/руки/Sleeve.glb` — рука голая до локтя");
        else if (Math.Abs(рр.мин[1]) > 0.004 || Math.Abs(рр.макс[1] - Хват.РУКАВ_ДЛИНА) > 0.004)
            плохо.Add($"кисть: рукав по +Y {рр.мин[1]:0.000}…{рр.макс[1]:0.000}, а ждут 0…{Хват.РУКАВ_ДЛИНА} — рука не доходит до края кадра");

        if (скелеты.TryGetValue(false, out var пр))
        {
            // ---- 2. хват касается рукояти ----
            foreach (float r in new[] { 0.006f, 0.010f, 0.014f, 0.016f, 0.018f, 0.020f, 0.022f, 0.025f, 0.028f, 0.032f, 0.036f, 0.050f, 0.070f })
            {
                var п = Кисть.Хват(r);
                for (int f = 0; f < 4; f++)
                {
                    double до = Просвет(пр, f, п, false) - r;
                    if (до is < -0.0045 or > 0.0045)
                        плохо.Add($"кисть: на рукояти в {r * 1000:0} мм {ПАЛЬЦЫ_КИСТИ[f].имя} " + (до < 0 ? "уходит в неё" : "висит над ней") + $" на {Math.Abs(до) * 1000:0.0} мм");
                }
                // большой — навстречу: по другую сторону рукояти, чем основания пальцев, и не в рукояти
                var б = пр.Палец(4, п, false);
                double больш = Просвет(пр, 4, п, false) - r;
                // на тонкой он лежит поверх сомкнутых пальцев — отсюда просвет
                // (в самом толстом кости не хватает: он лежит на боку банки и входит в неё на толщину кожи)
                if (больш < (r < 0.06f ? -0.006 : -0.009) || больш > (r < 0.012f ? 0.019 : 0.012))
                    плохо.Add($"кисть: на рукояти в {r * 1000:0} мм большой палец " + (больш < 0 ? "внутри неё" : "отставлен") + $" ({больш * 1000:0.0} мм)");
                // толстую он обхватывает сбоку: до пальцев не достаёт; банку — со стороны запястья
                if (r < 0.04f && б[3].Z > (r < 0.02f ? -r * 0.2f : r * 0.9f))
                    плохо.Add($"кисть: на рукояти в {r * 1000:0} мм большой не обхватывает её — кончик с той же стороны, что ладонь ({б[3].Z * 1000:0} мм)");
                // кулак по длине рукояти: указательный — у большого (+Y), мизинец — ниже
                var ряд = Enumerable.Range(0, 4).Select(f => пр.Палец(f, п, false)[1].Y).ToList();
                if (!(ряд[0] > ряд[1] && ряд[1] > ряд[2] && ряд[2] > ряд[3]) || ряд[0] - ряд[3] is < 0.04f or > 0.09f)
                    плохо.Add($"кисть: пальцы на рукояти в {r * 1000:0} мм не рядом друг под другом ({string.Join(", ", ряд.Select(y => $"{y:0.000}"))})");
            }
            // спуск: указательный выпрямлен вперёд, остальные держат
            var (ук, ср) = (пр.Палец(0, Кисть.СПУСК, false), пр.Палец(1, Кисть.СПУСК, false));
            if (-(ук[3].Z) < -ср[3].Z + 0.015f)
                плохо.Add("кисть: указательный на спуске сжат с остальными, а не лежит на скобе");
            // ---- левая — зеркало ----
            if (скелеты.TryGetValue(true, out var лв))
                foreach (var п in new[] { Кисть.Хват(0.014f), Кисть.ЩЕПОТЬ, Кисть.ГОРСТЬ })
                    for (int f = 0; f < 5; f++)
                    {
                        var (а, б) = (пр.Палец(f, п, false), лв.Палец(f, п, true));
                        if (Enumerable.Range(0, 4).Any(k => (а[k] - б[k] with { X = -б[k].X }).Length() > 0.0015f))
                        {
                            плохо.Add($"кисть: левая — не зеркало правой ({ПАЛЬЦЫ_КИСТИ[f].имя})");
                            break;
                        }
                    }

            // ---- 3. пальцы по толщине вещи ----
            string код = Path.Combine(годот, "модели", "в_руках", "код");
            foreach (string а in new[] { "Hammer", "Axe", "Club", "Crowbar", "Knife", "Lockpick" })
            {
                string путь = Path.Combine(код, а + ".glb");
                if (!File.Exists(путь) || Glb_части(путь) is not { } г)
                    continue;
                double y0 = Хват.Героя(а).правая_y;
                var около = Вершины_сечения(г, y0 - 0.025, y0 + 0.025);
                if (около is not var (шx, шz))
                {
                    плохо.Add($"кисть: у «{а}» в кулаке ничего нет — рукоять не там");
                    continue;
                }
                double просвет = Enumerable.Range(0, 4).Select(f => Просвет(пр, f, Хват.Пальцы(а), false)).Average();
                double тоньше = Math.Min(шx, шz) / 2, толще = Math.Max(шx, шz) / 2;
                if (просвет < тоньше - 0.004 || просвет > толще + 0.004)
                    плохо.Add($"кисть: на «{а}» пальцы сомкнуты на {просвет * 1000:0.0} мм от середины, а рукоять — {тоньше * 1000:0.0}…{толще * 1000:0.0}");
            }
            foreach (string а in Хват.ГЕРОЯ.Keys.Concat(Хват.ТАРА.Keys).Where(а => !Хват.ПАЛЬЦЫ.ContainsKey(а)))
                плохо.Add($"кисть: как лежат пальцы на «{а}», не сказано (`Хват.ПАЛЬЦЫ`)");
        }

        // ---- 4. плавно ----
        float Скачок(in ПозаКисти а, in ПозаКисти б)
        {
            float м = 0;
            for (int f = 0; f < 5; f++)
            {
                var (p, q) = (а.Палец(f), б.Палец(f));
                м = MathF.Max(м, MathF.Max(MathF.Max(MathF.Abs(p.первый - q.первый), MathF.Abs(p.второй - q.второй)),
                                           MathF.Max(MathF.Abs(p.третий - q.третий), MathF.Max(MathF.Abs(p.вбок - q.вбок), MathF.Abs(p.скрутка - q.скрутка)))));
            }
            return м;
        }
        for (float r = 0.005f; r < 0.038f; r += 0.0005f)
            if (Скачок(Кисть.Хват(r), Кисть.Хват(r + 0.0005f)) > 5f)
                плохо.Add($"кисть: между рукоятью в {r * 1000:0.0} и {r * 1000 + 0.5:0.0} мм палец прыгает на {Скачок(Кисть.Хват(r), Кисть.Хват(r + 0.0005f)):0}°");
        var держит = Кисть.Хват(0.0145f);
        float дальше = 0, рывок = 0;
        for (float t = 0; t < 14f; t += 1 / 60f)
        {
            var ж = Кисть.Живая(держит, t);
            дальше = MathF.Max(дальше, Скачок(ж, держит));
            рывок = MathF.Max(рывок, Скачок(ж, Кисть.Живая(держит, t + 1 / 60f)));
            if (ж.x != держит.x || ж.y != держит.y || ж.z != держит.z || ж.большой != держит.большой)
            {
                плохо.Add("кисть: живая рука двигает хват — вещь ползает в кулаке");
                break;
            }
        }
        if (дальше is < 2f or > 14f)
            плохо.Add($"кисть: пальцы на рукояти ходят на {дальше:0.0}° — " + (дальше < 2f ? "рука деревянная" : "рука её роняет"));
        if (рывок > 2.5f)
            плохо.Add($"кисть: пальцы дёргаются — {рывок:0.0}° за кадр");
        for (int i = 0; i < 100; i++)
            if (Скачок(Кисть.Тянется(i / 100f), Кисть.Тянется((i + 1) / 100f)) > 4f)
            {
                плохо.Add($"кисть: рука тянется рывком на доле {i / 100f:0.00}");
                break;
            }
        if (Скачок(Кисть.Тянется(0f), Кисть.ПОКОЙ) > 0.01f || Скачок(Кисть.Тянется(0.6f), Кисть.ЛАДОНЬ) > 0.01f)
            плохо.Add("кисть: рука к вещи не раскрывается");

        // ---- 5. сторожа ----
        string Код(string ф) => File.ReadAllText(Path.Combine(годот, ф)).Replace("\r\n", "\n");
        string узел = Код("Кисть3D.cs"), руки = Код("Руки3D.cs"), рука = Код("РукаГероя.cs"), герой = Код("Герой.cs");
        foreach (var (где, строка, беда) in new (string, string, string)[]
        {
            (узел, "                var к = new Quaternion(Vector3.Right, -Mathf.DegToRad(сгиб));", "сгиб не туда — пальцы гнутся к тылу"),
            (узел, "                    к = new Quaternion(Vector3.Back, -Mathf.DegToRad(у.вбок) * с) * new Quaternion(Vector3.Up, Mathf.DegToRad(у.скрутка) * с) * к;", "развод и скрутка не те, что считает раздел"),
            (узел, "                _скелет.SetBonePoseRotation(_кость[i], р * к);", "кости не гнутся"),
            (узел, "        var м = Кисть.Посадка(п, левая);", "кисть встаёт не по `Кисть.Посадка` — рукоять мимо кулака"),
            (узел, "                _скелет.SetBonePoseRotation(_полукость[i], р * Quaternion.Identity.Slerp(к, 0.5f));", "полукость не гнётся — палец на сгибе сплющен"),
            (руки, "        if (_обвязка is not null)\n        {\n            Пальцы((float)delta);\n            Рукава();", "пальцы и рукав не движутся каждым кадром"),
            (руки, "        кисть.Локоть(_поза.Transform.Basis.Inverse() * (локоть - от));", "манжета не идёт за рукавом — запястье торчит обрубком"),
            (рука, "Кисть.Тянется(", "рука тянется к вещи деревянной"),
            (рука, "Кисть.КУЛАК", "в дверь стучат не кулаком"),
        })
            if (!где.Contains(строка, StringComparison.Ordinal))
                плохо.Add($"кисть: {беда}");
        foreach (var (имя, текст) in new[] { ("Руки3D", руки), ("РукаГероя", рука), ("Герой", герой) })
            if (текст.Contains("\"Glove", StringComparison.Ordinal))
                плохо.Add($"кисть: в `{имя}.cs` прежняя перчатка из частей");

        w($"  кисть: вершин {вершин}, костей {(скелеты.TryGetValue(false, out var с0) ? с0.кости.Count : 0)}; толщин в таблице {Кисть.ХВАТЫ.Length}, "
          + $"вещей с хватом {Хват.ПАЛЬЦЫ.Count}; живая ходит на {дальше:0.0}°");
        return плохо;
    }

    /// <summary>Вершины и углы треугольников всех сеток модели.</summary>
    private static IEnumerable<(float[] мест, int[] углы)> Треугольники_glb((JsonNode j, byte[] б, int данные) г)
    {
        foreach (var м in Сетки_glb(г.j, null))
            foreach (var п in м["primitives"]?.AsArray() ?? new JsonArray())
            {
                if (п?["indices"] is not { } ин)
                    continue;
                float[] В(int а, int по)
                {
                    var д = г.j["accessors"]![а]!;
                    var вид = г.j["bufferViews"]![д["bufferView"]!.GetValue<int>()]!;
                    int тип = д["componentType"]!.GetValue<int>(), байт = тип is 5126 or 5125 ? 4 : тип is 5123 ? 2 : 1;
                    int шаг = вид["byteStride"]?.GetValue<int>() ?? по * байт, n = д["count"]!.GetValue<int>();
                    int о = г.данные + (вид["byteOffset"]?.GetValue<int>() ?? 0) + (д["byteOffset"]?.GetValue<int>() ?? 0);
                    var ч = new float[n * по];
                    for (int i = 0; i < n * по; i++)
                    {
                        int где = о + i / по * шаг + i % по * байт;
                        ч[i] = тип == 5126 ? BitConverter.ToSingle(г.б, где) : тип == 5125 ? BitConverter.ToUInt32(г.б, где) : тип == 5123 ? BitConverter.ToUInt16(г.б, где) : г.б[где];
                    }
                    return ч;
                }
                yield return (В(п["attributes"]!["POSITION"]!.GetValue<int>(), 3), Array.ConvertAll(В(ин.GetValue<int>(), 1), ч => (int)ч));
            }
    }

    /// <summary>Толщина модели по X и Z на высотах <paramref name="от"/>…<paramref name="до"/>:
    /// рёбра треугольников режутся плоскостями, так что сечение есть и там, где вершин нет.</summary>
    private static (double x, double z)? Вершины_сечения((JsonNode j, byte[] б, int данные) г, double от, double до)
    {
        double x0 = 9, x1 = -9, z0 = 9, z1 = -9;
        foreach (var (мест, углы) in Треугольники_glb(г))
            for (int t = 0; t + 2 < углы.Length; t += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = углы[t + e] * 3, b = углы[t + (e + 1) % 3] * 3;
                    for (int s = 0; s <= 4; s++)
                    {
                        double y = от + (до - от) * s / 4, ya = мест[a + 1], yb = мест[b + 1];
                        if (Math.Abs(ya - yb) < 1e-9 || (ya - y) * (yb - y) > 0)
                            continue;
                        double д = (y - ya) / (yb - ya), x = мест[a] + (мест[b] - мест[a]) * д, z = мест[a + 2] + (мест[b + 2] - мест[a + 2]) * д;
                        (x0, x1, z0, z1) = (Math.Min(x0, x), Math.Max(x1, x), Math.Min(z0, z), Math.Max(z1, z));
                    }
                }
        return x1 < x0 ? null : (x1 - x0, z1 - z0);
    }
}
