// Кабинеты школы и больницы (25.12.2026): расстановка (`Дом.Экран.Кабинеты`) сверяется с комнатой и с
// самими моделями — чтобы шкаф не закрывал окно, парта не стояла в стене, а к каждой вещи можно подойти.
using System.Text.Json;
using Дом.Ядро;
using Дом.Экран;

namespace Дом.Консоль;

public static partial class Проверки
{
    public static List<string> Кабинеты_(Action<string> w)
    {
        var плохо = new List<string>();
        void Беда(string что) => плохо.Add(что);
        string годот = Path.Combine(Пути.Корень, "Дом.Годот");
        var л = Летопись.Прочитать(Пути.Данные);
        int вещей = 0, видов = 0;
        string клеток_всего = "";
        foreach (var д in new[] { "школа", "больница" }.Select(id => л.здания.GetValueOrDefault(id)).OfType<ДанныеСтроения>())
        {
            if (д.комнаты.Count > 5)
                Беда($"«{д.имя}»: кабинетов {д.комнаты.Count} — на пол ляжет больше восьми ламп, часть комнат погаснет");
            foreach (var к in д.комнаты)
            {
                string где = $"{д.id}, «{к.имя}»";
                var о = Кабинеты.Обстановка(к.обстановка);
                видов++;
                вещей += о.Count;
                if (о.Count < 5)
                {
                    Беда($"{где}: вещей {о.Count} — пустая коробка");
                    continue;
                }
                int частей = о.Count(в => в.разбирают);
                if (к.разбор is { } р ? частей < р.раз : частей > 0)
                    Беда($"{где}: разбирают {частей} вещей, а разборов {к.разбор?.раз ?? 0}");

                // модели на месте, и твёрдое — по модели, а не мимо неё
                var твёрдое = new List<(string имя, НаПолу[] угол, float y0, float y1)>();
                foreach (var в in о.Select(в => в.вещь).Concat(Кабинеты.Окна(к.номер)))
                {
                    string путь = Path.Combine(годот, "модели", в.файл + ".glb");
                    if (!File.Exists(путь))
                    {
                        Беда($"{где}: нет модели «{в.файл}.glb»");
                        continue;
                    }
                    var (мин, макс) = Рамка_модели(путь);
                    foreach (var т in в.твёрдо)
                    {
                        const float ДОПУСК = 0.07f;
                        if (т.x - т.ш / 2 < мин[0] - ДОПУСК || т.x + т.ш / 2 > макс[0] + ДОПУСК || т.y - т.в / 2 < мин[1] - ДОПУСК || т.y + т.в / 2 > макс[1] + ДОПУСК
                            || т.z - т.г / 2 < мин[2] - ДОПУСК || т.z + т.г / 2 > макс[2] + ДОПУСК)
                            Беда($"{где}: твёрдое у «{в.файл}» вылезает за модель — упрёшься в воздух");
                        твёрдое.Add((в.файл, Углы(в, т), в.y + т.y - т.в / 2, в.y + т.y + т.в / 2));
                    }
                }

                // в стенах, в окнах, друг в друге
                foreach (var т in твёрдое)
                {
                    if (т.угол.Any(у => Math.Abs(у.x) > Кабинеты.СТЕНА + 0.02f || у.z < Кабинеты.ОКНА_Z || у.z > Кабинеты.СТЕНА + 0.02f))
                        Беда($"{где}: «{т.имя}» стоит в стене");
                    if (т.y1 > Кабинеты.ОКНО_НИЗ + 0.15f && т.угол.Min(у => у.z) < Кабинеты.ОКНА_Z + 0.7f
                        && new[] { -Кабинеты.ОКНО_X, Кабинеты.ОКНО_X }.Any(x => т.угол.Max(у => у.x) > x - Кабинеты.ОКНО_Ш / 2 + 0.05f && т.угол.Min(у => у.x) < x + Кабинеты.ОКНО_Ш / 2 - 0.05f))
                        Беда($"{где}: «{т.имя}» закрывает окно");
                }
                for (int i = 0; i < твёрдое.Count; i++)
                    for (int j = i + 1; j < твёрдое.Count; j++)
                        if (твёрдое[i].y0 < твёрдое[j].y1 && твёрдое[j].y0 < твёрдое[i].y1 && !Одна_вещь(о, твёрдое[i].имя, твёрдое[j].имя, i, j)
                            && Влезли(твёрдое[i].угол, твёрдое[j].угол) > 0.04f)
                            Беда($"{где}: «{твёрдое[i].имя}» и «{твёрдое[j].имя}» стоят друг в друге");

                // от двери — к каждой вещи; и к месту, куда складывают доски
                const float ШАГ = 0.05f, ГЕРОЙ = 0.25f;
                int Н = (int)(5.8f / ШАГ) + 1;
                НаПолу Точка(int i, int j) => new(-2.9f + i * ШАГ, -2.9f + j * ШАГ);
                bool Пусто(НаПолу p) => Math.Abs(p.x) <= 2.9f - ГЕРОЙ && p.z >= -3f + ГЕРОЙ && !твёрдое.Any(т => т.y0 < 1.7f && До(т.угол, p) < ГЕРОЙ);
                var был = new bool[Н, Н];
                var очередь = new Queue<(int, int)>();
                int у_двери = Н / 2;
                if (Пусто(Точка(у_двери, Н - 1)))
                {
                    очередь.Enqueue((у_двери, Н - 1));
                    был[у_двери, Н - 1] = true;
                }
                else
                    Беда($"{где}: дверь заставлена");
                var дошёл = new List<НаПолу>();
                while (очередь.Count > 0)
                {
                    var (i, j) = очередь.Dequeue();
                    дошёл.Add(Точка(i, j));
                    foreach (var (a, b) in new[] { (i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1) })
                        if (a >= 0 && b >= 0 && a < Н && b < Н && !был[a, b] && Пусто(Точка(a, b)))
                        {
                            был[a, b] = true;
                            очередь.Enqueue((a, b));
                        }
                }
                клеток_всего += $"{(клеток_всего.Length > 0 ? ", " : "")}{дошёл.Count * ШАГ * ШАГ:0.0}";
                if (дошёл.Count * ШАГ * ШАГ < 5f)
                    Беда($"{где}: ходить можно по {дошёл.Count * ШАГ * ШАГ:0.0} м² — не развернуться");
                foreach (var т in твёрдое)
                    if (!дошёл.Any(p => До(т.угол, p) < 0.6f))
                        Беда($"{где}: к «{т.имя}» не подойти");
                if (к.разбор is not null)
                {
                    var угол = new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }
                        .Select(s => new НаПолу(Кабинеты.СКЛАД_X + s.Item1 * Кабинеты.СКЛАД_Ш, Кабинеты.СКЛАД_Z + s.Item2 * Кабинеты.СКЛАД_Г)).ToArray();
                    foreach (var т in твёрдое.Where(т => Влезли(т.угол, угол) > 0.02f))
                        Беда($"{где}: «{т.имя}» стоит там, куда складывают доски");
                }
            }
        }

        // ---- мир ставит по этой таблице ----
        string мир = File.ReadAllText(Path.Combine(годот, "Мир.Кабинеты.cs")), строения = File.ReadAllText(Path.Combine(годот, "Мир.Строения.cs"));
        foreach (var (где, что, зачем) in new[]
        {
            (строения, "Кабинет_обставить(вид, центр, части);", "мир не ставит вещи по таблице"),
            (строения, "Кабинет_окна(номер, центр,", "у кабинета нет рам и света из окон"),
            (строения, "Штабель(центр + new Vector3(1.9f, 0, 2.35f))", "доски складывают не туда, где проверено пустое место"),
            (строения, "Окно(xi - 1.4f, 1.65f + э * СТР_ЭТАЖ,", "окна не там, где рамы"),
            (мир, "ShadowCasterMask = СЛОЙ_ТЕНИ_КАБИНЕТА", "свет окон заслоняет стена — в кабинете ни пятна на полу"),
            (мир, "if (разбирают)\n                части.Add(узел);", "разобранное не убирают"),
        })
            if (!где.Replace("\r\n", "\n").Contains(что, StringComparison.Ordinal))
                Беда($"узел: {зачем}");
        w($"  кабинетов {видов}, вещей {вещей}; пола под ногами, м²: {клеток_всего}");
        return плохо;
    }

    private readonly record struct НаПолу(float x, float z);

    /// <summary>Два ящика одной вещи (раздача с полкой) друг друга задевают по замыслу.</summary>
    private static bool Одна_вещь(List<(ВещьСклада вещь, bool)> о, string а, string б, int i, int j)
    {
        if (а != б)
            return false;
        int n = 0;
        foreach (var (в, _) in о)
        {
            if (i >= n && j >= n && i < n + в.твёрдо.Length && j < n + в.твёрдо.Length)
                return true;
            n += в.твёрдо.Length;
        }
        return false;
    }

    /// <summary>Углы ящика на полу кабинета: рыск — вокруг Y, как у движка.</summary>
    private static НаПолу[] Углы(ВещьСклада в, (float x, float y, float z, float ш, float в, float г) т)
    {
        float a = в.рыск * MathF.PI / 180, c = MathF.Cos(a), s = MathF.Sin(a);
        return new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }.Select(у =>
        {
            float x = т.x + у.Item1 * т.ш / 2, z = т.z + у.Item2 * т.г / 2;
            return new НаПолу(в.x + x * c + z * s, в.z - x * s + z * c);
        }).ToArray();
    }

    /// <summary>На сколько вошли друг в друга два прямоугольника (разделяющая ось); врозь — меньше нуля.</summary>
    private static float Влезли(НаПолу[] а, НаПолу[] б)
    {
        float меньше = float.MaxValue;
        foreach (var п in new[] { а, б })
            for (int i = 0; i < 2; i++)
            {
                float nx = п[i + 1].x - п[i].x, nz = п[i + 1].z - п[i].z, d = MathF.Sqrt(nx * nx + nz * nz);
                (nx, nz) = (nx / d, nz / d);
                var A = а.Select(p => p.x * nx + p.z * nz).ToArray();
                var B = б.Select(p => p.x * nx + p.z * nz).ToArray();
                меньше = MathF.Min(меньше, MathF.Min(A.Max(), B.Max()) - MathF.Max(A.Min(), B.Min()));
            }
        return меньше;
    }

    /// <summary>От точки до прямоугольника (внутри — ноль).</summary>
    private static float До(НаПолу[] п, НаПолу т)
    {
        float ux = п[1].x - п[0].x, uz = п[1].z - п[0].z, vx = п[3].x - п[0].x, vz = п[3].z - п[0].z;
        float U = MathF.Sqrt(ux * ux + uz * uz), V = MathF.Sqrt(vx * vx + vz * vz), dx = т.x - п[0].x, dz = т.z - п[0].z;
        float u = (dx * ux + dz * uz) / U, v = (dx * vx + dz * vz) / V;
        float a = MathF.Max(0, MathF.Max(-u, u - U)), b = MathF.Max(0, MathF.Max(-v, v - V));
        return MathF.Sqrt(a * a + b * b);
    }

    /// <summary>Рамка модели по GLB: крайние точки сеток (узлы у наших моделей — без сдвига).</summary>
    private static (float[] мин, float[] макс) Рамка_модели(string путь)
    {
        var б = File.ReadAllBytes(путь);
        using var ж = JsonDocument.Parse(б.AsMemory(20, BitConverter.ToInt32(б, 12)));
        var мин = new[] { float.MaxValue, float.MaxValue, float.MaxValue };
        var макс = new[] { float.MinValue, float.MinValue, float.MinValue };
        var доступ = ж.RootElement.GetProperty("accessors");
        foreach (var м in ж.RootElement.GetProperty("meshes").EnumerateArray())
            foreach (var п in м.GetProperty("primitives").EnumerateArray())
            {
                var а = доступ[п.GetProperty("attributes").GetProperty("POSITION").GetInt32()];
                for (int i = 0; i < 3; i++)
                {
                    мин[i] = MathF.Min(мин[i], а.GetProperty("min")[i].GetSingle());
                    макс[i] = MathF.Max(макс[i], а.GetProperty("max")[i].GetSingle());
                }
            }
        return (мин, макс);
    }
}
