// Комнаты за воротами, где вещи стоят таблицей (`ВещьКомнаты`): участок
// (`Проверки.Отделение.cs`), строительный (`Проверки.Хозмаг.cs`). Общее — модель есть,
// стоит на полу или на вещи, в комнате, не в другой вещи; у стены — лицом в комнату;
// твёрдое — внутри модели; по проходам проходит тело.

using Дом.Экран;

namespace Дом.Консоль;

public static partial class Проверки
{
    private static List<double[]>? Вершины_модели(string папка, string файл)
    {
        string путь = Path.Combine(папка, файл + ".glb");
        return File.Exists(путь) && Glb_части(путь) is { } г && Вершины_glb(г, null) is { Count: > 0 } в ? в : null;
    }

    private static (double x, double z)[] Прям(double x0, double x1, double z0, double z1) => new[] { (x0, z0), (x0, z1), (x1, z1), (x1, z0) };

    /// <summary>Твёрдые следы вещей комнаты 2Ш × 2Г × В; беды расстановки — в `беда`.</summary>
    private static List<(string имя, (double x, double z)[] след)> Расставлено(
        ВещьКомнаты[] вещи, string папка, double Ш, double Г, double В,
        List<(string имя, (double x, double z)[] след)> занято, Func<ВещьКомнаты, bool> в_стене, Action<string> беда)
    {
        var твёрдое = new List<(string имя, (double x, double z)[] след)>();
        var верх = new List<(double y, (double x, double z)[] след)>();
        foreach (var в in вещи)
        {
            if (Вершины_модели(папка, в.файл) is not { } т)
            {
                беда($"нет модели {в.файл}.glb");
                continue;
            }
            double[] от = Enumerable.Range(0, 3).Select(i => т.Min(p => p[i])).ToArray(), до = Enumerable.Range(0, 3).Select(i => т.Max(p => p[i])).ToArray();
            double a = в.рыск * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            (double x, double z) М(double lx, double lz) => (в.x + lx * c + lz * s, в.z - lx * s + lz * c);
            (double x, double z)[] След(double x0, double x1, double z0, double z1) => new[] { М(x0, z0), М(x0, z1), М(x1, z1), М(x1, z0) };
            var углы = След(от[0], до[0], от[2], до[2]);
            if (в.y + до[1] > В + 0.001)
                беда($"{в.файл} выше потолка");
            if (в_стене(в))
            {
                // лицо модели — её +Z; от стены внутрь комнаты
                (double x, double z) лицом = (s, c);
                double D = Math.Abs(лицом.x) > 0.5 ? Ш : Г, вбок = Math.Abs(лицом.x) > 0.5 ? Г : Ш;
                var внутрь = углы.Select(у => у.x * лицом.x + у.z * лицом.z + D).ToArray();
                if (внутрь.Min() > 0.03 || внутрь.Min() < -0.15 || внутрь.Max() < 0.005 || внутрь.Max() > 0.35)
                    беда($"{в.файл}: в стене утонуло, висит перед ней или смотрит на улицу");
                if (углы.Any(у => Math.Abs(у.x * лицом.z - у.z * лицом.x) > вбок) || в.y + от[1] < -0.01)
                    беда($"{в.файл} вылезает из комнаты");
                continue;
            }
            if (углы.Any(у => Math.Abs(у.x) > Ш + 0.005 || Math.Abs(у.z) > Г + 0.005))
                беда($"{в.файл} вылезает из комнаты");
            if (Math.Abs(от[1]) > 0.01)
                беда($"{в.файл}: низ модели не на нуле");
            if (Math.Abs(в.y) > 0.001 && !верх.Any(п => Math.Abs(п.y - в.y) < 0.012 && углы.All(у => Заходят(п.след, Прям(у.x - 0.001, у.x + 0.001, у.z - 0.001, у.z + 0.001)) > 0)))
                беда($"{в.файл} не стоит на полу и ни на чём не лежит");
            foreach (var к in в.твёрдо)
            {
                if (к.x - к.ш / 2 < от[0] - 0.05 || к.x + к.ш / 2 > до[0] + 0.05 || к.y + к.в / 2 > до[1] + 0.05 || к.z - к.г / 2 < от[2] - 0.05 || к.z + к.г / 2 > до[2] + 0.05)
                    беда($"{в.файл}: твёрдое торчит за модель");
                var след = След(к.x - к.ш / 2, к.x + к.ш / 2, к.z - к.г / 2, к.z + к.г / 2);
                foreach (var (имя, чужой) in занято.Concat(твёрдое.Where(д => д.имя != в.файл)))
                    if (Заходят(след, чужой) > 0.01)
                        беда($"{в.файл} стоит в «{имя}»");
                твёрдое.Add((в.файл, след));
                верх.Add((в.y + к.y + к.в / 2, след));
            }
        }
        return твёрдое;
    }

    /// <summary>По каждому пути (ломаной) проходит тело: 0.3 м от середины до преграды.</summary>
    private static void Проходимо((string куда, (double x, double z)[] путь)[] пути,
                                  List<(string имя, (double x, double z)[] след)> преграды, Action<string> беда)
    {
        const double ТЕЛО = 0.3;
        foreach (var (куда, путь) in пути)
            for (int k = 0; k + 1 < путь.Length; k++)
                for (int i = 0; i <= 60; i++)
                {
                    double x = путь[k].x + (путь[k + 1].x - путь[k].x) * i / 60, z = путь[k].z + (путь[k + 1].z - путь[k].z) * i / 60;
                    var мешает = преграды.Find(п => Заходят(п.след, Прям(x - 0.005, x + 0.005, z - 0.005, z + 0.005)) > -ТЕЛО);
                    if (мешает.имя is null)
                        continue;
                    беда($"к {куда} не пройти: {мешает.имя} у ({x:0.0}, {z:0.0})");
                    k = путь.Length;
                    break;
                }
    }
}
