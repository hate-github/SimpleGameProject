// Пустырь за котельной — где искать убежище (правка автора 23.12.2026: «при
// знании, что бункер существует, начать поиски этого самого бункера — будет
// локация вокруг бункера, и его надо будет найти (помни, что его заметает).
// Если персонаж уже был в бункере, то он точно знает, куда нужно идти»).
// Правило без движка: что где стоит, в каком из шести мест вход, сколько снега.
//
// Поле 84 × 64 м, пришедший — у южного края, лицом на север (−Z). Вход и две
// бетонные будки вентиляции — в одном месте из `ВХОДЫ`, по зерну жизни. Снег
// растёт с каждым днём метели: будки торчат всё ниже, а как летопись скажет
// «замело» (`мир.json`, «бункер_замело») — не видно ничего.

namespace Дом.Экран;

public static class Пустырь
{
    public const float ШИРИНА = 84f, ГЛУБИНА = 64f;

    /// <summary>Где встаёт пришедший — у прохода между гаражами.</summary>
    public const float ПРИШЁЛ_Z = 27f;

    /// <summary>Место входа: середина оголовка и куда смотрит дверь (рыск, градусы).</summary>
    public readonly record struct Вход(float x, float z, float рыск);

    public static readonly Вход[] ВХОДЫ =
    {
        new(-24, -21, 25), new(-9, -17, -30), new(8, -23, 10), new(29, -10, -60), new(-19, -3, 70), new(15, 6, 160),
    };

    /// <summary>Будки вентиляции — от входа, в его осях (z вперёд от двери).</summary>
    public static readonly (float x, float z)[] БУДКИ = { (4.6f, -3.4f), (-3.6f, -5.6f) };

    /// <summary>Полразмера вещей убежища в плане — чтобы ни на что не встали.</summary>
    public const float РАДИУС_ВХОДА = 1.9f, РАДИУС_БУДКИ = 1.05f;

    private const string СВОИ = "res://модели/пустырь/", СКЛАД = "res://модели/склад/", ДВОР = "res://модели/двор/", ЗАВОД = "res://модели/завод/";

    /// <summary>Прочее на пустыре: папка, вещь и утопает ли в снегу (мелочь — да).</summary>
    public static readonly (string папка, bool тонет, ВещьФасада вещь)[] ВЕЩИ =
    {
        (СВОИ, false, new("GarageRow", -37.5f, 16, 90, (0, 1.2f, 0, 17.4f, 2.4f, 5.8f))),
        (СВОИ, false, new("GarageRow", -37.5f, -3, 90, (0, 1.2f, 0, 17.4f, 2.4f, 5.8f))),
        (СВОИ, false, new("GarageRow", -12.5f, 29, 180, (0, 1.2f, 0, 17.4f, 2.4f, 5.8f))),
        (СВОИ, false, new("GarageRow", 12.5f, 29, 180, (0, 1.2f, 0, 17.4f, 2.4f, 5.8f))),
        (СВОИ, false, new("Substation", 33, 20, -90, (0, 1.6f, 0, 2.8f, 3.2f, 2.8f))),
        (СВОИ, true, new("Manhole", -11, 7, 40, (0, 0.25f, 0, 1.2f, 0.5f, 1.2f))),
        (СВОИ, true, new("Manhole", 5, -8, 200, (0, 0.25f, 0, 1.2f, 0.5f, 1.2f))),
        (СВОИ, true, new("Manhole", 34, 3, 100, (0, 0.25f, 0, 1.2f, 0.5f, 1.2f))),
        (ДВОР, false, new("HeatPipe", 39, 3, 90, (0, 0.9f, 0, 6, 1.8f, 1))),
        (ДВОР, false, new("HeatPipe", 39, -3, 90, (0, 0.9f, 0, 6, 1.8f, 1))),
        (ДВОР, false, new("HeatPipe", 39, 9, 90, (0, 0.9f, 0, 6, 1.8f, 1))),
        (ДВОР, false, new("HeatPipe", 39, -9, 90, (0, 0.9f, 0, 6, 1.8f, 1))),
        (ДВОР, false, new("HeatPipe", 39, -15, 90, (0, 0.9f, 0, 6, 1.8f, 1))),
        (ДВОР, false, new("PowerLine", 0, -29, 0, (-26, 3, 0, 0.5f, 6, 0.5f), (26, 3, 0, 0.5f, 6, 0.5f))),
        (ДВОР, true, new("Tires", -27, 9, 15)),
        (ДВОР, true, new("car_snow", 22, 18, 35, (0, 0.8f, 0, 4.7f, 1.6f, 2.2f))),
        (ЗАВОД, true, new("CableReel", -30, -15, 20, (0, 0.6f, 0, 1.6f, 1.3f, 1.6f))),
        // второй круг (25.12): стройка, которую бросили раньше, чем начали, и куски ограды между гаражами
        (СВОИ, false, new("Slabs", 18, -28.5f, 8, (0, 0.7f, 0.35f, 6.0f, 1.5f, 2.4f))),
        (СВОИ, false, new("Slabs", -30, 23, 72, (0, 0.7f, 0.35f, 6.0f, 1.5f, 2.4f))),
        (СВОИ, false, new("WellRings", -2.5f, 9.5f, 30, (-0.67f, 0.9f, -0.07f, 1.2f, 1.85f, 1.2f), (0.95f, 0.55f, 0.35f, 1.0f, 1.1f, 1.0f))),
        (СВОИ, false, new("WellRings", 34, -20, 120, (-0.67f, 0.9f, -0.07f, 1.2f, 1.85f, 1.2f), (0.95f, 0.55f, 0.35f, 1.0f, 1.1f, 1.0f))),
        (ДВОР, false, new("FencePanel", 23.6f, 28.7f, 180, (0, 1.2f, 0, 3.0f, 2.4f, 0.4f))),
        (ДВОР, false, new("FencePanel", 26.7f, 28.9f, 176, (0, 1.2f, 0, 3.0f, 2.4f, 0.4f))),
        (ДВОР, false, new("FencePanel", 32.4f, 28.5f, 184, (0, 1.2f, 0, 3.0f, 2.4f, 0.4f))),
        (ДВОР, false, new("FencePanel", -23.5f, 28.8f, 182, (0, 1.2f, 0, 3.0f, 2.4f, 0.4f))),
        (ДВОР, false, new("FencePanel", -29.8f, 28.5f, 175, (0, 1.2f, 0, 3.0f, 2.4f, 0.4f))),
    };

    /// <summary>Верх рельса на насыпи — на нём стоят колёса.</summary>
    public const float РЕЛЬС = 2.43f;
    /// <summary>Насыпь: середина пути — столько за краем поля.</summary>
    public const float НАСЫПЬ = 5f;

    /// <summary>Что видно за краем, куда не дойти (25.12): котельная с трубой, за которой и лежит пустырь,
    /// её уголь, теплотрасса к ней, и состав, что встал на насыпи. Твёрдости нет: край поля не пускает.</summary>
    public static readonly (string папка, string файл, float x, float y, float z, float рыск)[] ДАЛЬ =
    {
        (СВОИ, "BoilerHouse", 54, 0, 0, -90), (ЗАВОД, "Stack", 52, 0, -15.5f, 0),
        (ДВОР, "HeatPipe", 45, 0, -0.85f, 0),
        (ЗАВОД, "CoalHeap", 47, 0, 12, 30), (ЗАВОД, "CoalHeap", 48.6f, 0, 14.2f, 140), (ЗАВОД, "CoalHeap", 46.4f, 0, 15.4f, 250),
        (СВОИ, "TankCar", -31, РЕЛЬС, -ГЛУБИНА / 2 - НАСЫПЬ, 0), (СКЛАД, "Boxcar", -17.0f, РЕЛЬС, -ГЛУБИНА / 2 - НАСЫПЬ, 0),
        (СКЛАД, "Boxcar", -2.2f, РЕЛЬС, -ГЛУБИНА / 2 - НАСЫПЬ, 0), (СВОИ, "TankCar", 26, РЕЛЬС, -ГЛУБИНА / 2 - НАСЫПЬ, 180),
    };

    /// <summary>Сухостой: куртины борщевика и бурьяна из-под снега — где, как повёрнут и какого роста. Снег
    /// прибывает — бурьян уходит под него первым. У двери, на проходе и в вещах не растёт; к входу не жмётся
    /// и не сторонится его заметно — подсказкой не служит.</summary>
    public static readonly string[] СУХОСТОЙ = { "HogweedA", "HogweedB", "WeedsA", "WeedsB" };
    public static List<(int какой, float x, float z, float рыск, float рост)> Сухостой()
    {
        var растёт = new List<(int, float, float, float, float)>();
        static double Р(int i, int соль) => (Math.Sin(i * 91.7 + соль * 173.3) * 28411.137) is var v ? v - Math.Floor(v) : 0;
        for (int к = 0; к < 34; к++)                                         // куртина — десяток метров, гуще к середине
        {
            double цx = (Р(к, 1) - 0.5) * (ШИРИНА - 10), цz = (Р(к, 2) - 0.5) * (ГЛУБИНА - 8);
            bool борщевик = Р(к, 3) < 0.4;
            for (int i = 0; i < 9; i++)
            {
                int н = к * 9 + i;
                double a = Р(н, 4) * 2 * Math.PI, д = (борщевик ? 3.0 : 4.6) * Math.Sqrt(Р(н, 5));
                float x = (float)(цx + д * Math.Cos(a)), z = (float)(цz + д * 0.7 * Math.Sin(a));
                if (Math.Abs(x) > ШИРИНА / 2 - 0.8f || Math.Abs(z) > ГЛУБИНА / 2 - 0.8f || Math.Abs(x) < 2.4f && z > 13 || !Свободно(x, z, 1.1f))
                    continue;
                bool высокий = борщевик && i % 3 == 0;
                растёт.Add(((высокий ? 0 : 2) + (Р(н, 6) < 0.5 ? 0 : 1), x, z, (float)(Р(н, 7) * 360), (float)(0.8 + 0.4 * Р(н, 8))));
            }
        }
        return растёт;
    }

    /// <summary>Не в вещи, не в дереве и не перед дверью — ни в одном из шести мест.</summary>
    private static bool Свободно(float x, float z, float r)
    {
        foreach (var (_, _, в) in ВЕЩИ)
        {
            double a = в.рыск * Math.PI / 180, dx = x - в.x, dz = z - в.z;
            double lx = dx * Math.Cos(a) - dz * Math.Sin(a), lz = dx * Math.Sin(a) + dz * Math.Cos(a);
            if (в.твёрдо.Length == 0 ? dx * dx + dz * dz < (1 + r) * (1 + r) : в.твёрдо.Any(т => Math.Abs(lx - т.x) < т.ш / 2 + r * 0.6 && Math.Abs(lz - т.z) < т.г / 2 + r * 0.6))
                return false;
        }
        if (ДЕРЕВЬЯ.Any(д => Math.Abs(д.x - x) < 0.8f && Math.Abs(д.z - z) < 0.8f))
            return false;
        foreach (var в in ВХОДЫ)
        {
            if (Math.Pow(x - в.x, 2) + Math.Pow(z - в.z, 2) < Math.Pow(РАДИУС_ВХОДА + r, 2))
                return false;
            foreach (var (бx, бz) in БУДКИ.Append((0f, 3f)))                   // будки и подход к двери
            {
                var (qx, qz) = От_входа(в, бx, бz);
                if (Math.Pow(x - qx, 2) + Math.Pow(z - qz, 2) < Math.Pow(РАДИУС_БУДКИ + r, 2))
                    return false;
            }
        }
        return true;
    }

    /// <summary>Снег не лежит столом: длинные гребни по ветру (заструги) поверх пологих волн, м над землёй.
    /// К краю поля сходит на нет — там земля ровная.</summary>
    public static float Рельеф(float x, float z)
    {
        double вдоль = 0.88 * x + 0.47 * z, поперёк = -0.47 * x + 0.88 * z;
        double гребень = Math.Sin(1.9 * поперёк + 1.1 * Math.Sin(0.33 * вдоль) + 0.6 * Math.Sin(0.9 * вдоль + 0.4 * поперёк));
        double где = 0.5 + 0.5 * Math.Sin(0.23 * вдоль + 0.31 * поперёк + 1.4 * Math.Sin(0.11 * поперёк));
        double волна = 0.5 + 0.5 * Math.Sin(0.17 * x - 0.21 * z + Math.Sin(0.13 * z + 0.08 * x));
        double край = Math.Clamp(Math.Min(ШИРИНА / 2 - Math.Abs(x), ГЛУБИНА / 2 - Math.Abs(z)) / 4, 0, 1);
        return (float)((0.015 + 0.13 * волна + 0.13 * Math.Pow(Math.Max(0, гребень), 1.6) * где) * край);
    }

    /// <summary>Деревья: где и какой высоты.</summary>
    public static readonly (float x, float z, float высота)[] ДЕРЕВЬЯ =
    {
        (-31, -26, 5.2f), (-15, -10, 4.4f), (0, -13, 4.8f), (18, -15, 5.0f), (24, -24, 4.2f), (-5, 1, 4.6f), (25, 3, 4.3f), (-23, 15, 4.9f), (6, 16, 4.1f),
    };

    /// <summary>В каком месте вход в этой жизни дома: по зерну, одно и то же, сколько ни приходи.</summary>
    public static int Который(long зерно) => (int)((ulong)(зерно * 2654435761L + 11) % (ulong)ВХОДЫ.Length);

    /// <summary>Точка в осях входа — на поле.</summary>
    public static (float x, float z) От_входа(Вход в, float x, float z)
    {
        double a = в.рыск * Math.PI / 180;
        return (в.x + (float)(x * Math.Cos(a) + z * Math.Sin(a)), в.z + (float)(-x * Math.Sin(a) + z * Math.Cos(a)));
    }

    /// <summary>Сколько снега на пустыре, м: до метели — по щиколотку, дальше прибавляет
    /// каждый день; будка (1.35 м) на третий день ещё торчит.</summary>
    public static float Снег(int день) => день <= 0 ? 0.08f : Math.Min(0.95f, 0.2f + 0.25f * (день - 1));

    /// <summary>Сугробы: где, полразмеры и высота — одни и те же, мимо входов и дороги к ним.</summary>
    public static IEnumerable<(float x, float z, float rx, float rz, float h)> Сугробы()
    {
        for (int i = 0; i < 46; i++)
        {
            double Р(int соль) => (Math.Sin(i * 127.1 + соль * 311.7) * 43758.5453) is var v ? v - Math.Floor(v) : 0;
            float x = (float)(Р(1) * (ШИРИНА - 12) - (ШИРИНА - 12) / 2), z = (float)(Р(2) * (ГЛУБИНА - 14) - (ГЛУБИНА - 14) / 2);
            float rx = 1.6f + 2.4f * (float)Р(3), rz = 1.3f + 1.6f * (float)Р(4);
            if (Math.Abs(x) < 4 && z > 18 || ВХОДЫ.Any(в => Math.Abs(x - в.x) < rx + 6.5f && Math.Abs(z - в.z) < rz + 6.5f))
                continue;
            yield return (x, z, rx, rz, 0.35f + 0.55f * (float)Р(5));
        }
    }
}
