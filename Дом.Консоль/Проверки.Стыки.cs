// Стыки стен своей квартиры (25.12.2026, автор по меткам в Blender: «происходит стык стен
// и из-за этого есть зазор», «там нет угла… происходит повторная коллизия со стенами другой
// квартиры»). Заготовки и оболочки `локация.tscn` — в одних осях, поэтому их видно вместе:
//
//  1. ступенька — две стены продолжают одна другую, а лица разошлись меньше чем на 3 см:
//     это не выступ, а промах, и рисованный вид обводит его чёрным;
//  2. чужая стена — стена одной заготовки (или оболочки соседа) стоит в комнате другой.
//     Файл дома такое вырезает по воздуху комнат, но в толще перегородок и в косяках
//     остаётся вторая стена.

using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Дом.Ядро;

namespace Дом.Консоль;

public static partial class Проверки
{
    private static List<string> Стыки_стен()
    {
        var беды = new List<string>();
        var и = CultureInfo.InvariantCulture;
        string годот = Path.Combine(Пути.Корень, "Дом.Годот");
        var заготовки = new[] { "ближняя", "дальняя" }
            .ToDictionary(з => з, з => Коробки_заготовки(Path.Combine(годот, $"квартира_{з}.tscn")));
        static bool Стена((string имя, Vector3 min, Vector3 max) к)
            => (к.имя.StartsWith("стена", StringComparison.Ordinal) || к.имя.StartsWith("обои", StringComparison.Ordinal))
               && к.min.Y < 0.3f && к.max.Y - к.min.Y > 1f;
        static bool Пол((string имя, Vector3 min, Vector3 max) к)
            => к.имя.StartsWith("пол", StringComparison.Ordinal) && к.max.Y < 0.3f;

        // ---- 1. ступеньки ----
        foreach (var (з, коробки) in заготовки)
        {
            var стены = коробки.Where(Стена).ToList();
            if (стены.Count < 8)
                беды.Add($"{з}: стен прочитано {стены.Count}");
            foreach (var (а, б) in стены.SelectMany(а => стены.Select(б => (а, б))))
            {
                // б продолжает а вдоль Z — сверяем лица по X; вдоль X — лица по Z
                foreach (bool вдоль_z in new[] { true, false })
                {
                    float Д(Vector3 v) => вдоль_z ? v.Z : v.X;
                    float П(Vector3 v) => вдоль_z ? v.X : v.Z;
                    if (MathF.Abs(Д(а.max) - Д(б.min)) > 0.005f
                        || MathF.Min(П(а.max), П(б.max)) - MathF.Max(П(а.min), П(б.min)) < -0.001f)
                        continue;
                    foreach (var (лицо_а, лицо_б) in new[] { (П(а.min), П(б.min)), (П(а.max), П(б.max)) })
                        if (MathF.Abs(лицо_а - лицо_б) is > 0.002f and < 0.03f)
                            беды.Add($"{з}: «{а.имя}» и «{б.имя}» — ступенька {(MathF.Abs(лицо_а - лицо_б) * 100).ToString("0.0", и)} см");
                }
            }
        }

        // ---- 2. чужая стена в комнате ----
        void Не_в_комнате(string чья, string з, (string имя, Vector3 min, Vector3 max) с)
        {
            var свои = заготовки[з].Where(Стена).ToList();
            foreach (var п in заготовки[з].Where(Пол))
                for (float x = MathF.Max(п.min.X, с.min.X) + 0.01f; x < MathF.Min(п.max.X, с.max.X) - 0.005f; x += 0.02f)
                    for (float z = MathF.Max(п.min.Z, с.min.Z) + 0.01f; z < MathF.Min(п.max.Z, с.max.Z) - 0.005f; z += 0.02f)
                        if (!свои.Any(к => x > к.min.X && x < к.max.X && z > к.min.Z && z < к.max.Z))
                        {
                            беды.Add($"{чья} «{с.имя}» стоит в комнате: {з}, {x.ToString("0.00", и)}, {z.ToString("0.00", и)}");
                            return;
                        }
        }
        foreach (var (з, другая) in new[] { ("ближняя", "дальняя"), ("дальняя", "ближняя") })
            foreach (var с in заготовки[другая].Where(Стена))
                Не_в_комнате(другая, з, с);
        // оболочки: та же стена у обеих квартир пары — на всех этажах и сторонах
        string дом = File.ReadAllText(Path.Combine(годот, "локация.tscn"));
        var чья_коробка = Regex.Matches(дом, "\\[node name=\"([^\"]+)\" type=\"MeshInstance3D\" parent=\"квартира(\\d+)\"")
            .ToDictionary(м => м.Groups[1].Value, м => int.Parse(м.Groups[2].Value, и));
        int оболочек = 0;
        foreach (var к in Коробки_заготовки(Path.Combine(годот, "локация.tscn")))
        {
            if (!чья_коробка.TryGetValue(к.имя, out int кв)
                || !(к.имя.StartsWith("стена_сосед", StringComparison.Ordinal) || к.имя.StartsWith("стена_зад_коридора", StringComparison.Ordinal)))
                continue;
            оболочек++;
            float ax = MathF.Abs(к.min.X) - 1.65f, bx = MathF.Abs(к.max.X) - 1.65f;
            bool дальняя = (кв - 1) % 4 % 2 == 1;
            Не_в_комнате($"кв. {кв}", дальняя ? "ближняя" : "дальняя",
                         (к.имя, new Vector3(MathF.Min(ax, bx), 0, к.min.Z), new Vector3(MathF.Max(ax, bx), 2.6f, к.max.Z)));
        }
        if (оболочек != 30)
            беды.Add($"общих стен в локации прочитано {оболочек}, а должно быть 30");
        return беды;
    }
}
