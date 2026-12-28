// Квартиры соседей внутри (28.12.2026): `data/квартиры_соседей.json`,
// `Дом.Экран.КвартирыСоседей`, `Мир.УСоседа.cs`, `ДомУзел.УСоседа.cs`.
//
//  1. Данные: чья квартира, есть ли такая модель и такая часть, набор вещей
//     в файле — тот же, что в конвейере.
//  2. Обстановка: вещь на чём-то стоит (луч вниз по треугольникам модели под ней),
//     настенная — на стене, ничто не вросло в стену и друг в друга.
//  3. Ходьба: от порога телом 0.3 м — к стулу и в каждую комнату, где дверь
//     не прикрыта; хозяин до своего стула идёт не сквозь мебель.
//  4. Кто зовёт: до метели никто; без воды и без огня никто; раз в день.
//  5. Узел и мир зовут правило, а «дома» в чужой квартире — не дома.

using System.Globalization;
using System.Numerics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Дом.Экран;
using Дом.Ядро;

namespace Дом.Консоль;

public static partial class Проверки
{
    private sealed record Модель3(List<(Vector3 а, Vector3 б, Vector3 в)> грани, Vector3 мин, Vector3 макс);

    private static readonly Dictionary<string, Модель3?> _модели3 = new(StringComparer.Ordinal);

    /// <summary>Модель треугольниками в осях, в каких её ставит мир: набор — как есть,
    /// прочая — серединой рамки на нуле, низом на полу.</summary>
    private static Модель3? Модель_вещи(ВещьСоседа в, string модели)
    {
        string ключ = в.что;
        if (_модели3.TryGetValue(ключ, out var есть))
            return есть;
        string путь = Path.Combine(модели, в.Набор ? "квартиры/вещи_соседей.glb" : в.Файл + ".glb");
        if (!File.Exists(путь) || Glb_части(путь) is not { данные: >= 0 } г)
            return _модели3[ключ] = null;
        var узлы = г.j["nodes"]?.AsArray() ?? new JsonArray();
        var грани = new List<(Vector3, Vector3, Vector3)>();
        void Узел(int i, Matrix4x4 над)
        {
            var у = узлы[i]!;
            static float[] Ч(JsonNode? н, params float[] иначе)
                => н is JsonArray м ? м.Select(x => (float)x!.GetValue<double>()).ToArray() : иначе;
            var сдвиг = Ч(у["translation"], 0, 0, 0);
            var пов = Ч(у["rotation"], 0, 0, 0, 1);
            var мас = Ч(у["scale"], 1, 1, 1);
            var т = Matrix4x4.CreateScale(мас[0], мас[1], мас[2])
                    * Matrix4x4.CreateFromQuaternion(new Quaternion(пов[0], пов[1], пов[2], пов[3]))
                    * Matrix4x4.CreateTranslation(сдвиг[0], сдвиг[1], сдвиг[2]) * над;
            string имя = у["name"]?.GetValue<string>() ?? "";
            bool наша = в.Часть.Length == 0
                        || (в.Набор ? имя == в.Часть : имя.Contains(в.Часть, StringComparison.OrdinalIgnoreCase));
            if (наша && у["mesh"] is { } сетка)
                foreach (var п in г.j["meshes"]![сетка.GetValue<int>()]!["primitives"]!.AsArray())
                {
                    var т_ = Доступ(п!["attributes"]!["POSITION"]!.GetValue<int>());
                    var точки = т_.Select(p => Vector3.Transform(p, т)).ToArray();
                    var номера = п["indices"] is { } н ? Номера(н.GetValue<int>()) : Enumerable.Range(0, точки.Length).ToArray();
                    for (int k = 0; k + 2 < номера.Length; k += 3)
                        грани.Add((точки[номера[k]], точки[номера[k + 1]], точки[номера[k + 2]]));
                }
            foreach (var д in у["children"]?.AsArray() ?? new JsonArray())
                Узел(д!.GetValue<int>(), т);
        }
        (int от, int шаг, int сколько, int тип) Вид_(int а_, int размер)
        {
            var а = г.j["accessors"]![а_]!;
            var вид = г.j["bufferViews"]![а["bufferView"]!.GetValue<int>()]!;
            return (г.данные + (вид["byteOffset"]?.GetValue<int>() ?? 0) + (а["byteOffset"]?.GetValue<int>() ?? 0),
                    вид["byteStride"]?.GetValue<int>() ?? размер, а["count"]!.GetValue<int>(), а["componentType"]!.GetValue<int>());
        }
        Vector3[] Доступ(int а_)
        {
            var (от, шаг, n, _) = Вид_(а_, 12);
            return Enumerable.Range(0, n).Select(i => new Vector3(BitConverter.ToSingle(г.б, от + i * шаг),
                BitConverter.ToSingle(г.б, от + i * шаг + 4), BitConverter.ToSingle(г.б, от + i * шаг + 8))).ToArray();
        }
        int[] Номера(int а_)
        {
            int тип = г.j["accessors"]![а_]!["componentType"]!.GetValue<int>(), размер = тип == 5125 ? 4 : тип == 5123 ? 2 : 1;
            var (от, шаг, n, _) = Вид_(а_, размер);
            return Enumerable.Range(0, n).Select(i => размер switch
            {
                4 => (int)BitConverter.ToUInt32(г.б, от + i * шаг),
                2 => BitConverter.ToUInt16(г.б, от + i * шаг),
                _ => г.б[от + i * шаг],
            }).ToArray();
        }
        foreach (var к in г.j["scenes"]?[0]?["nodes"]?.AsArray() ?? new JsonArray())
            Узел(к!.GetValue<int>(), Matrix4x4.Identity);
        if (грани.Count == 0)
            return _модели3[ключ] = null;
        var (мин, макс) = Рамка3(грани);
        if (!в.Набор)
        {
            var д = -new Vector3((мин.X + макс.X) / 2, мин.Y, (мин.Z + макс.Z) / 2);
            грани = грани.Select(т => (т.Item1 + д, т.Item2 + д, т.Item3 + д)).ToList();
            (мин, макс) = (мин + д, макс + д);
        }
        return _модели3[ключ] = new Модель3(грани, мин, макс);
    }

    private static (Vector3 мин, Vector3 макс) Рамка3(List<(Vector3, Vector3, Vector3)> грани)
    {
        var мин = new Vector3(float.MaxValue);
        var макс = new Vector3(float.MinValue);
        foreach (var (а, б, в) in грани)
        {
            мин = Vector3.Min(мин, Vector3.Min(а, Vector3.Min(б, в)));
            макс = Vector3.Max(макс, Vector3.Max(а, Vector3.Max(б, в)));
        }
        return (мин, макс);
    }

    // местная точка вещи → оси заготовки (правая сторона дома: рыск как есть) и назад
    private static Vector3 Из_вещи(ВещьСоседа в, Vector3 м)
    {
        float a = в.рыск * MathF.PI / 180, c = MathF.Cos(a), s = MathF.Sin(a);
        м *= в.масштаб;
        return new Vector3(в.lx + м.X * c + м.Z * s, в.y + м.Y, в.z - м.X * s + м.Z * c);
    }

    private static Vector3 В_вещь(ВещьСоседа в, float lx, float y, float z)
    {
        float a = -в.рыск * MathF.PI / 180, c = MathF.Cos(a), s = MathF.Sin(a);
        float x = lx - в.lx, z_ = z - в.z;
        return new Vector3(x * c + z_ * s, y - в.y, -x * s + z_ * c) / в.масштаб;
    }

    /// <summary>След вещи на полу — рамка с поворотом.</summary>
    private static Прямоуг След_вещи(ВещьСоседа в, Модель3 м)
    {
        var углы = new[] { (м.мин.X, м.мин.Z), (м.мин.X, м.макс.Z), (м.макс.X, м.мин.Z), (м.макс.X, м.макс.Z) }
            .Select(у => Из_вещи(в, new Vector3(у.Item1, 0, у.Item2))).ToArray();
        return new Прямоуг(в.что, углы.Min(у => у.X), углы.Min(у => у.Z), углы.Max(у => у.X), углы.Max(у => у.Z));
    }

    /// <summary>Есть ли под точкой поверхность вещи на высоте y ± допуск.</summary>
    private static bool Держит_точку(ВещьСоседа в, Модель3 м, float lx, float y, float z, float допуск)
    {
        var т = В_вещь(в, lx, y, z);
        if (т.X < м.мин.X || т.X > м.макс.X || т.Z < м.мин.Z || т.Z > м.макс.Z)
            return false;
        foreach (var (а, б, в_) in м.грани)
        {
            float д = (б.Z - в_.Z) * (а.X - в_.X) + (в_.X - б.X) * (а.Z - в_.Z);
            if (MathF.Abs(д) < 1e-9f)
                continue;
            float k = ((б.Z - в_.Z) * (т.X - в_.X) + (в_.X - б.X) * (т.Z - в_.Z)) / д;
            float n = ((в_.Z - а.Z) * (т.X - в_.X) + (а.X - в_.X) * (т.Z - в_.Z)) / д;
            if (k < 0 || n < 0 || k + n > 1)
                continue;
            float h = k * а.Y + n * б.Y + (1 - k - n) * в_.Y;
            if (MathF.Abs(h - т.Y) <= допуск / в.масштаб)
                return true;
        }
        return false;
    }

    /// <summary>Висят на стене: точка вещи — на ней, спиной.</summary>
    private static readonly HashSet<string> НАСТЕННЫЕ = new(StringComparer.Ordinal)
    {
        "вешалка_голая", "вешалка_женская", "вешалка_мужская", "вешалка_мокрая", "вешалка_семьи", "вешалка_старушки",
        "ковёр_стенной", "часы_стенные", "шкафчик", "шкафчик_пустой", "полка_ценники", "рисунок_на_стене",
        "список_на_стене", "тетрадка_на_гвозде", "травы", "углём_на_стене", "тюль", "шторы",
    };

    /// <summary>Тянутся от стены к стене или над полом: не стоят ни на чём.</summary>
    private static readonly HashSet<string> НА_ВЕРЁВКЕ = new(StringComparer.Ordinal)
        { "бельё_на_верёвке", "бинты_на_верёвке", "труба_печи" };

    /// <summary>Исходник или скрипт с переводами строк LF.</summary>
    private static string Исходник_(string путь) => File.Exists(путь) ? File.ReadAllText(путь).Replace("\r\n", "\n") : "";

    public static List<string> УСоседа_(Action<string> w)
    {
        var плохо = new List<string>();
        string годот = Path.Combine(Пути.Корень, "Дом.Годот"), модели = Path.Combine(годот, "модели");
        КвартирыСоседей все;
        try
        {
            все = КвартирыСоседей.Прочитать(Пути.Данные);
        }
        catch (Exception e)
        {
            плохо.Add($"у соседа: {e.Message}");
            return плохо;
        }
        if (!все.Все.Any())
            плохо.Add("у соседа: квартир в данных нет");

        // ---- 1. данные ----
        string набор = Path.Combine(модели, "квартиры", "вещи_соседей.glb");
        string конвейер = Исходник_(Path.Combine(Пути.Корень, "конвейер", "квартиры_вещи_кодом.py"));
        var части = File.Exists(набор) && Glb_части(набор) is { } н_
            ? (н_.j["nodes"]?.AsArray() ?? new JsonArray()).Select(у => у?["name"]?.GetValue<string>() ?? "").ToHashSet(StringComparer.Ordinal)
            : new HashSet<string>();
        var кодом = Regex.Matches(конвейер, "^@вещь\\(\"([^\"]+)\"\\)", RegexOptions.Multiline).Select(м => м.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        if (части.Count == 0 || !части.SetEquals(кодом))
            плохо.Add($"у соседа: набор вещей ({части.Count}) — не тот, что в конвейере ({кодом.Count}): "
                      + string.Join(", ", части.Union(кодом).Where(ч => !части.Contains(ч) || !кодом.Contains(ч)).Take(6)));
        foreach (string ч in НАСТЕННЫЕ.Concat(НА_ВЕРЁВКЕ).Where(ч => части.Count > 0 && !части.Contains(ч)))
            плохо.Add($"у соседа: в наборе нет «{ч}», а проверка его ждёт");
        foreach (var (имя, (файл, _)) in КвартирыСоседей.ОБОИ.Concat(КвартирыСоседей.ПОЛЫ))
            if (!File.Exists(Path.Combine(модели, файл + ".jpg")))
                плохо.Add($"у соседа: «{имя}» — нет картинки {файл}.jpg");
        foreach (var имя in Прихожие.ОБОИ.Where(о => !КвартирыСоседей.ОБОИ.ContainsKey(о)).Concat(Прихожие.ПОЛЫ.Where(п => !КвартирыСоседей.ПОЛЫ.ContainsKey(п))))
            плохо.Add($"у соседа: в прихожей «{имя}», а в квартире такого нет");

        var жизнь = new Прогон(Пути.Данные, seed: 5, days: 1, журнал: new Журнал(0, false, TextWriter.Null));
        var ближняя = Заготовка_текстом(File.ReadAllText(Path.Combine(годот, "квартира_ближняя.tscn")));
        var дальняя = Заготовка_текстом(File.ReadAllText(Path.Combine(годот, "квартира_дальняя.tscn")));
        int вещей = 0;
        foreach (var к in все.Все)
        {
            void Беда(string что) => плохо.Add($"у соседа: кв.{к.кв} — {что}");
            if (жизнь.h.people.Значения.FirstOrDefault(p => p.id == к.хозяин) is not { } хозяин || хозяин.apt != к.кв)
                Беда($"живёт в ней не «{к.хозяин}»");
            var (стены, полы, проёмы, гнёзда) = к.дальняя ? дальняя : ближняя;
            var окна = гнёзда.Where(г => г.имя.StartsWith("окно", StringComparison.Ordinal))
                .Select(г => (г.x, г.z, ш: _ширина_окна.GetValueOrDefault((г.имя, г.x, г.z)))).ToList();
            var стоят = new List<(ВещьСоседа в, Модель3 м, Прямоуг след)>();
            foreach (var в in к.вещи)
            {
                вещей++;
                if (Модель_вещи(в, модели) is not { } м)
                    Беда($"нет вещи «{в.что}»");
                else
                    стоят.Add((в, м, След_вещи(в, м)));
            }
            foreach (string з in к.закрыты.Where(з => !гнёзда.Any(г => г.имя == "створка_" + з)))
                Беда($"прикрыта дверь «{з}», а такой нет");

            // ---- 2. обстановка ----
            foreach (var (в, м, след) in стоят)
            {
                string где = FormattableString.Invariant($"«{в.что}» ({в.lx:0.00}, {в.z:0.00})");
                bool на_стене = в.Набор && НАСТЕННЫЕ.Contains(в.Часть), висит = в.Набор && НА_ВЕРЁВКЕ.Contains(в.Часть);
                if (на_стене)
                {
                    // пять сантиметров за спиной — стена (или окно: у занавески)
                    var сзади = Из_вещи(в, new Vector3(0, 0, -0.05f));
                    var у_стены = Из_вещи(в, new Vector3(0, 0, 0.02f));
                    if (!стены.Any(с => с.Даль(сзади.X, сзади.Z) == 0) || стены.Any(с => с.Даль(у_стены.X, у_стены.Z) == 0))
                        Беда($"{где} не на стене");
                }
                else if (!висит && в.y < 0.02f)
                {
                    if (!полы.Any(п => п.Даль(в.lx, в.z) == 0))
                        Беда($"{где} не на полу");
                }
                else if (!висит)
                {
                    bool на_подоконнике = MathF.Abs(в.y - 0.85f) < 0.02f
                        && окна.Any(о => MathF.Abs(в.lx - о.x) < о.ш / 2 + 0.08f && MathF.Abs(MathF.Abs(в.z - о.z) - 0.17f) < 0.09f);
                    // стоит серединой: под ней поверхность другой вещи — при том же «когда» или всегда
                    if (!на_подоконнике && !стоят.Any(д => !ReferenceEquals(д.в, в) && (д.в.когда == "" || д.в.когда == в.когда)
                            && Держит_точку(д.в, д.м, след.x0 / 2 + след.x1 / 2, в.y, след.z0 / 2 + след.z1 / 2, 0.025f)))
                        Беда($"{где} на высоте {в.y.ToString("0.000", CultureInfo.InvariantCulture)} висит в воздухе");
                }
                if (висит)
                    continue;
                // не вросла в стену: дальше трёх сантиметров — беда
                foreach (var с in стены.Where(с => Внахлёст(след, с, 0.035f)))
                    if (!(в.Набор && в.Часть is "тюль" or "шторы"))
                    {
                        Беда($"{где} входит в стену «{с.что}»");
                        break;
                    }
            }
            var твёрдые = стоят.Where(т => т.в.Держит((т.м.макс.Y - т.м.мин.Y) * т.в.масштаб)).ToList();
            for (int i = 0; i < твёрдые.Count; i++)
                for (int k = i + 1; k < твёрдые.Count; k++)
                    if (Внахлёст(твёрдые[i].след, твёрдые[k].след, 0.03f)
                        && !Врозь(твёрдые[i].в.когда, твёрдые[k].в.когда))
                        Беда($"«{твёрдые[i].в.что}» входит в «{твёрдые[k].в.что}»");

            // ---- 3. ходьба ----
            var преграды = стены.Concat(твёрдые.Select(т => т.след)).ToList();
            foreach (var п in проёмы)
            {
                var створки = гнёзда.Where(г => г.имя.StartsWith("створка_", StringComparison.Ordinal)
                                                && MathF.Abs(г.x - п.цx) < 1.2f && MathF.Abs(г.z - п.цz) < 1.2f).ToList();
                if (створки.Count == 0)
                    continue;
                var г_ = створки.MinBy(г => (г.x - п.цx) * (г.x - п.цx) + (г.z - п.цz) * (г.z - п.цz));
                if (к.закрыты.Contains(г_.имя["створка_".Length..]))
                {
                    float пол_ш = п.ширина / 2;
                    преграды.Add(п.вдоль_x ? new Прямоуг("прикрытая дверь", п.цx - пол_ш, п.цz - 0.03f, п.цx + пол_ш, п.цz + 0.03f)
                                           : new Прямоуг("прикрытая дверь", п.цx - 0.03f, п.цz - пол_ш, п.цx + 0.03f, п.цz + пол_ш));
                    continue;
                }
                var лист = Лист_двери(п, (г_.x, г_.z), стены);
                float ax = лист.x + лист.dx * лист.длина, az = лист.z + лист.dz * лист.длина;
                var створка = new Прямоуг("открытая дверь", MathF.Min(лист.x, ax) - 0.02f, MathF.Min(лист.z, az) - 0.02f,
                                          MathF.Max(лист.x, ax) + 0.02f, MathF.Max(лист.z, az) + 0.02f);
                foreach (var т in твёрдые.Where(т => Внахлёст(т.след, створка, 0.025f)))
                    Беда($"открытая дверь упёрлась в «{т.в.что}»");
                if (лист.распахнута)
                    преграды.Add(створка);
            }
            const float Ш = 0.05f, Z0 = -5.8f;
            bool Свободно(int i, int k)
            {
                float x = i * Ш, z = Z0 + k * Ш;
                return полы.Any(п => п.Даль(x, z) == 0) && преграды.All(п => п.Даль(x, z) > ГЕРОЙ_R);
            }
            var дошёл = new HashSet<(int, int)>();
            var очередь = new Queue<(int, int)>();
            var старт = ((int)MathF.Round(к.вход.lx / Ш), (int)MathF.Round((к.вход.z - Z0) / Ш));
            if (!Свободно(старт.Item1, старт.Item2))
                Беда($"у порога стоит {string.Join(", ", преграды.Where(п => п.Даль(к.вход.lx, к.вход.z) <= ГЕРОЙ_R).Select(п => п.что))}");
            else
            {
                дошёл.Add(старт);
                очередь.Enqueue(старт);
            }
            while (очередь.Count > 0)
            {
                var (i, k) = очередь.Dequeue();
                foreach (var ш in new[] { (i + 1, k), (i - 1, k), (i, k + 1), (i, k - 1) })
                    if (ш.Item1 is >= 0 and < 140 && ш.Item2 is >= 0 and < 236 && !дошёл.Contains(ш) && Свободно(ш.Item1, ш.Item2))
                    {
                        дошёл.Add(ш);
                        очередь.Enqueue(ш);
                    }
            }
            float До(float x, float z) => дошёл.Count == 0 ? 99f
                : дошёл.Min(т => MathF.Sqrt((т.Item1 * Ш - x) * (т.Item1 * Ш - x) + (Z0 + т.Item2 * Ш - z) * (Z0 + т.Item2 * Ш - z)));
            if (До(к.сел.lx, к.сел.z) > 0.75f)
                Беда(FormattableString.Invariant($"до стула не дойти: ближе {До(к.сел.lx, к.сел.z):0.00} м не подпускает мебель"));
            // за каждой незакрытой дверью можно встать; закрытая — не пускает
            foreach (var п in проёмы)
                foreach (int с in new[] { -1, 1 })
                {
                    float x = п.цx + (п.вдоль_x ? 0 : с * 0.45f), z = п.цz + (п.вдоль_x ? с * 0.45f : 0);
                    var створка = гнёзда.Where(г => г.имя.StartsWith("створка_", StringComparison.Ordinal))
                                        .OrderBy(г => (г.x - п.цx) * (г.x - п.цx) + (г.z - п.цz) * (г.z - п.цz)).FirstOrDefault();
                    bool прикрыта = к.закрыты.Any(з => "створка_" + з == створка.имя);
                    if (!прикрыта && До(x, z) > 0.3f)
                        Беда(FormattableString.Invariant($"через проём «{п.имя}» ({п.цx:0.00}, {п.цz:0.00}) не пройти"));
                }

            // стул — и у героя, и у хозяина; хозяин к своему идёт не сквозь мебель
            foreach (var (кто, где) in new[] { ("героя", к.сел), ("хозяина", к.хозяин_сел) })
                if (!стоят.Any(т => Enumerable.Range(0, 9).Any(i => Держит_точку(т.в, т.м, где.lx, 0.40f + i * 0.02f, где.z, 0.02f))))
                    Беда($"под местом {кто} нет сиденья");
            var ход = new[] { к.встречает }.Concat(к.путь).ToList();
            for (int i = 0; i + 1 < ход.Count || i == 0; i++)
            {
                var (а, б) = (ход[i], i + 1 < ход.Count ? ход[i + 1] : ход[i]);
                for (float t = 0; t <= 1f; t += 0.05f)
                {
                    float x = а.lx + (б.lx - а.lx) * t, z = а.z + (б.z - а.z) * t;
                    if (!полы.Any(п => п.Даль(x, z) == 0) || стены.Any(с => с.Даль(x, z) < 0.18f)
                        || твёрдые.Any(т => т.след.Даль(x, z) < 0.1f))
                    {
                        var чему = твёрдые.Where(т => т.след.Даль(x, z) < 0.1f).Select(т => т.в.что)
                                          .Concat(стены.Where(с => с.Даль(x, z) < 0.18f).Select(с => с.что)).FirstOrDefault();
                        Беда(FormattableString.Invariant($"хозяин к столу идёт сквозь «{чему ?? "не пол"}» ({x:0.00}, {z:0.00})"));
                        i = ход.Count;
                        break;
                    }
                }
            }

            // огонь — там, где горит
            foreach (var с in к.свет)
                if (с.что == "свеча" && !стоят.Any(т => т.в.Часть == "свеча" && MathF.Abs(т.в.lx - с.lx) < 0.05f
                        && MathF.Abs(т.в.z - с.z) < 0.05f && MathF.Abs(с.y - т.в.y - 0.142f * т.в.масштаб) < 0.02f))
                    Беда("огонёк свечи — не на свече");
                else if (с.что == "печь" && !стоят.Any(т => т.в.Часть == "буржуйка" && т.след.Даль(с.lx, с.z) < 0.35f))
                    Беда("жар печи — не у печи");
            if (к.зовёт != "нет")
            {
                foreach (var вид in new[] { new ВидКвартиры(true, false, false), new ВидКвартиры(false, true, true) })
                    if (!к.свет.Any(с => КвартирыСоседей.Горит(с, вид) && с.что != "печь"))
                        Беда($"гостя принимают в темноте ({вид})");
                if (!стоят.Any(т => т.в.Часть == "буржуйка" && т.в.когда == "печь"))
                    Беда("есть печь — а её не видно");
            }
        }

        // ---- 4. кто зовёт ----
        Кто_зовёт(плохо, все);

        // ---- 5. узел и мир ----
        string мир = Исходник_(Path.Combine(годот, "Мир.cs")), у = Исходник_(Path.Combine(годот, "ДомУзел.УСоседа.cs")),
               узел = Исходник_(Path.Combine(годот, "ДомУзел.cs")), живое = Исходник_(Path.Combine(годот, "ДомУзел.Живое.cs")),
               колесо = Исходник_(Path.Combine(годот, "ДомУзел.Колесо.cs")), мир_у = Исходник_(Path.Combine(годот, "Мир.УСоседа.cs"));
        foreach (var (где, строка, зачем) in new[]
                 {
                     (мир, "        if (УСоседа(где))\n            return false;", "в гостях герой не «дома»"),
                     (мир, "        У_соседа_забыть();", "новый мир забывает прежнюю квартиру соседа"),
                     (мир, "?? (_хозяин_у_себя is { } х && string.Equals(х.id, id, StringComparison.Ordinal) ? х : null)", "хозяин в гостях — тот, с кем говорят"),
                     (мир_у, "        Спрятать_вид_снаружи(к.кв);", "вид снаружи на это время спрятан"),
                     (у, "Квартиры_соседей().Зовёт(_партия.прогон.h, _партия.сеанс.я, с, метель: _пролог is null,", "зовёт правило, и только в метель"),
                     (у, "        _чай_пили.Add($\"{с.id}@{День_беседы}\");", "второй раз за день не зовут"),
                     (у, "            Прожить(Своих_часов(_ручки[\"чай_в_гостях_часов\"]));", "чай стоит часов"),
                     (у, "        if (в.чай || _партия is null)\n            return;", "чай — раз за визит"),
                     (узел, "        if (_поборы_ждут || _визит is not null)", "в гостях день стоит"),
                     (узел, "        if (_в_логове || _визит is not null)", "в гостях карта и карман молчат"),
                     (узел, "        У_соседа_кадр(delta);", "кадр гостей"),
                     (узел, "        Округа_.Узнал(КвартирыСоседей.Ходили(с.с_кем, _наследие.жизней));", "Игорь помнит, с кем ходил"),
                     (колесо, "        if (_визит is not null && _герой.Перед_соседом is string хозяин)", "с хозяином говорят, а не выбирают дела"),
                     (живое, "                строки.AddRange(Чай_строка(сосед));", "свой зовёт и у приоткрытой двери"),
                 })
            if (!где.Contains(строка, StringComparison.Ordinal))
                плохо.Add($"у соседа: {зачем} (нет «{строка.Trim()}»)");
        if (Regex.Matches(узел, @"\.AddRange\(Чай_строка\(с\)\);").Count != 2)
            плохо.Add("у соседа: на чай зовут не из обоих окон разговора в метель");
        // припасы хозяина: узел берёт только воду на чай, мир о них не знает вовсе
        if (Regex.IsMatch(мир_у, @"\bstock\b|\bshelter\b"))
            плохо.Add("у соседа: мир читает припасы хозяина — видно должно быть только то, что стоит");
        if (Regex.Matches(у, @"stock").Count != 2)
            плохо.Add("у соседа: узел читает припасы хозяина сверх воды на чай");
        w($"  у соседа: квартир {все.Все.Count()}, вещей {вещей}, зовут {все.Все.Count(к => к.зовёт != "нет")}");
        return плохо;
    }

    /// <summary>Двух вещей разом не бывает: одна при печи, другая без неё.</summary>
    private static bool Врозь(string а, string б)
        => (а, б) is ("печь" or "топится", "без_печи") or ("без_печи", "печь" or "топится") or ("ток", "без_тока") or ("без_тока", "ток");

    private static void Кто_зовёт(List<string> плохо, КвартирыСоседей все)
    {
        var профиль = new ПрофильГероя("Андрей");
        var прогон = new Прогон(Пути.Данные, seed: 5, days: 1, журнал: new Журнал(0, false, TextWriter.Null),
                                жильцы: npcs => Герой.Заселить(npcs, профиль, Пути.Данные));
        var h = прогон.h;
        var я = h.people[Герой.ID];
        const double ВОДЫ = 0.2;
        foreach (var к in все.Все)
        {
            if (h.people.Значения.FirstOrDefault(p => p.id == к.хозяин) is not { } с)
                continue;
            void Дать(double доверие, double вода, bool печь, double топливо)
            {
                с.trust[я.id] = доверие;
                с.hate[я.id] = 0;
                с.stock[Убежище.ВОДА] = вода;
                с.stock["топливо"] = топливо;
                с.shelter["буржуйка"] = печь ? 1.0 : 0.0;
                с.shelter["генератор"] = 0;
                с.burning = false;
            }
            bool Зовёт(bool метель = true, bool уже = false, bool ходили = true)
                => все.Зовёт(h, я, с, метель, уже, ВОДЫ, ходили);
            bool ток = h.power_on;
            h.power_on = false;
            Дать(9, 3, true, 5);
            bool ждём = к.зовёт != "нет";
            if (Зовёт() != ждём)
                плохо.Add($"у соседа: {к.хозяин} — «{к.зовёт}», а {(ждём ? "не зовёт и самого близкого" : "зовёт")}");
            if (Зовёт(метель: false))
                плохо.Add($"у соседа: {к.хозяин} зовёт до метели");
            if (Зовёт(уже: true))
                плохо.Add($"у соседа: {к.хозяин} зовёт второй раз за день");
            Дать(9, 0.1, true, 5);
            if (Зовёт())
                плохо.Add($"у соседа: {к.хозяин} зовёт на чай без воды");
            Дать(9, 3, false, 5);
            if (Зовёт())
                плохо.Add($"у соседа: {к.хозяин} зовёт на чай, а согреть нечем — печи нет");
            Дать(9, 3, true, 0);
            if (Зовёт())
                плохо.Add($"у соседа: {к.хозяин} зовёт на чай, а топить нечем");
            Дать(3.0, 3, true, 5);
            if (Зовёт())
                плохо.Add($"у соседа: {к.хозяин} зовёт чужого");
            Дать(3.5, 3, true, 5);
            if (Зовёт() != (к.зовёт == "беседа"))
                плохо.Add($"у соседа: {к.хозяин} — знакомого {(к.зовёт == "беседа" ? "не зовёт на беседу" : "зовёт, как своего")}");
            Дать(4.8, 3, true, 5);
            if (Зовёт() != к.зовёт is "сам" or "беседа" or "уговор")
                плохо.Add($"у соседа: {к.хозяин} — «{к.зовёт}», а с доверием 4.8 {(Зовёт() ? "зовёт" : "не зовёт")}");
            if (к.зовёт == "уговор" && Зовёт(ходили: false))
                плохо.Add($"у соседа: {к.хозяин} зовёт того, с кем не ходил");
            Дать(9, 3, true, 5);
            с.hate[я.id] = 50;
            if (Зовёт())
                плохо.Add($"у соседа: {к.хозяин} зовёт того, на кого зол");
            с.hate[я.id] = 0;
            с.living_with = я.id;
            Дать(9, 3, true, 5);
            с.burning = true;
            if (Зовёт())
                плохо.Add($"у соседа: {к.хозяин} зовёт к себе, а живёт у другого");
            с.living_with = "";
            h.power_on = ток;
        }
    }
}
