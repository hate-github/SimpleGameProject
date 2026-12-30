// Стыки стен своей квартиры (25.12.2026, автор по меткам в Blender: «происходит стык стен
// и из-за этого есть зазор», «там нет угла… происходит повторная коллизия со стенами другой
// квартиры»). Восемь заготовок дома по чертежу 1-464 (`конвейер/дом_в_игру.py`):
//
//  1. ступенька — две стены продолжают одна другую, а лица разошлись меньше чем на 3 см:
//     это не выступ, а промах, и рисованный вид обводит его чёрным;
//  2. чужая стена — коробки четырёх квартир этажа в осях дома: общая стена у каждой своей половиной,
//     и ни одна коробка не входит в чужую.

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
        var заготовки = new[] { "боковая", "трёшка", "боковая_кладовка", "двушка" }.SelectMany(т => new[] { т, т + "_первый" })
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

        // ---- 2. чужая стена в комнате и общая — у обеих ----
        // квартиры одного этажа в осях дома: общая стена — двумя половинами, и ни одна коробка не входит в другую
        foreach (int этаж in new[] { 1, 3 })
        {
            var все = new List<(int кв, string имя, Vector3 min, Vector3 max)>();
            for (int кв = этаж * 4 - 3; кв <= этаж * 4; кв++)
            {
                float с = (кв - 1) % 4 < 2 ? -1f : 1f, от = Дом.Экран.ПланДома.ПОЛКЛЕТКИ + Дом.Экран.ПланДома.СТЕНА_ЛЕСТНИЦЫ;
                foreach (var к in заготовки[Path.GetFileNameWithoutExtension(Дом.Экран.ПланДома.Заготовка(кв))["квартира_".Length..]])
                {
                    float a = с * (к.min.X + от), b = с * (к.max.X + от);
                    все.Add((кв, к.имя, new Vector3(MathF.Min(a, b), к.min.Y, к.min.Z), new Vector3(MathF.Max(a, b), к.max.Y, к.max.Z)));
                }
            }
            foreach (var (а, б) in все.SelectMany((а, i) => все.Skip(i + 1).Where(б => б.кв != а.кв).Select(б => (а, б))))
                if (MathF.Min(а.max.X, б.max.X) - MathF.Max(а.min.X, б.min.X) > 0.002f && MathF.Min(а.max.Y, б.max.Y) - MathF.Max(а.min.Y, б.min.Y) > 0.002f
                    && MathF.Min(а.max.Z, б.max.Z) - MathF.Max(а.min.Z, б.min.Z) > 0.002f)
                    беды.Add($"кв. {а.кв} «{а.имя}» входит в кв. {б.кв} «{б.имя}»");
        }
        return беды;
    }
}
