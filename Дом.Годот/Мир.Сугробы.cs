using Godot;
using Дом.Экран;

namespace Дом.Годот;

// Сугробы у дома, у забора школы и завал у двери (23.12.2026): вид — сетка
// по правилу `Дом.Экран.Сугроб`, твёрдость — та же сетка.
public partial class Мир
{
    /// <summary>Сугроб из гнезда: тело, полный размер, низ, у стены ли дома.</summary>
    private sealed record ТелоСугроба(StaticBody3D тело, Vector3 размер, Vector3 место, bool у_стены);

    /// <summary>Поставить сугроб в гнездо. Сетке ходьбы в нём нельзя — ни по нему,
    /// ни сквозь: в метель он вырастает, а сетка запечена один раз.</summary>
    private ТелоСугроба Сугроб_поставить(Material снег, Transform3D где)
    {
        var р = где.Basis.Scale;
        bool у_стены = Mathf.Abs(где.Origin.Z - ЗАД) < р.Z / 2 + 0.35f;
        var тело = new StaticBody3D { Position = где.Origin, Rotation = new Vector3(0, где.Basis.GetEuler().Y, 0) };
        // +Z сугроба смотрит на дом — там снег привалился к стене
        if (у_стены && тело.Basis.Z.Z < 0)
            тело.RotateY(Mathf.Pi);
        тело.AddChild(new MeshInstance3D { MaterialOverride = снег });
        тело.AddChild(new CollisionShape3D());
        AddChild(тело);
        // обход — по самому большому следу: сетка запечена один раз на жизнь
        var (шире, дальше) = Сугроб.Расползся(double.MaxValue);
        var след = Сугроб.След(у_стены).Select(т => тело.Transform * new Vector3((float)(т.u * шире) * р.X / 2, 0,
            р.Z / 2 * (float)(у_стены ? 1 - (1 - т.v) * дальше : т.v * дальше))).ToArray();
        AddChild(new NavigationObstacle3D
        {
            Name = $"обход_сугроба{_сугробы.Count}",
            Position = new Vector3(0, где.Origin.Y - 0.1f, 0),
            Height = 1.6f,
            Vertices = след.Select(т => т with { Y = 0 }).ToArray(),
            AffectNavigationMesh = true,
            CarveNavigationMesh = false,
            AvoidanceEnabled = false,
        });
        return new ТелоСугроба(тело, р, где.Origin, у_стены);
    }

    /// <summary>Снег в сугробе при таком росте (`Фон.Сугробы`): вид и форма заново,
    /// размер — в ответ. Меняются сетка и форма, а не масштаб узла: неравный масштаб
    /// тела физика Godot не любит. Тело стоит серединой высоты — от неё считают
    /// область прицела; у стены растёт от стены, а не в неё.</summary>
    private static Vector3 Сугроб_слепить(ТелоСугроба с, double рост)
    {
        var (шире, дальше) = Сугроб.Расползся(рост);
        var р = new Vector3(с.размер.X * (float)шире, Math.Max(0.05f, с.размер.Y * (float)рост), с.размер.Z * (float)дальше);
        с.тело.Position = с.место + Vector3.Up * (р.Y / 2)
                          - (с.у_стены ? с.тело.Basis.Z * ((р.Z - с.размер.Z) / 2) : Vector3.Zero);
        var сетка = Сугроб_сетка(р, с.у_стены, с.место);
        с.тело.GetChild<MeshInstance3D>(0).Mesh = сетка;
        с.тело.GetChild<CollisionShape3D>(1).Shape = сетка.CreateTrimeshShape();
        return р;
    }

    /// <summary>Сетка сугроба размером <paramref name="р"/>, серединой в нуле.</summary>
    private static ArrayMesh Сугроб_сетка(Vector3 р, bool у_стены, Vector3 место)
        => Снег_сеткой(Сугроб.ВДОЛЬ, Сугроб.ПОПЕРЁК, new Vector2(р.X, р.Z), (x, z) =>
        {
            double доля = Сугроб.Доля(2 * x / р.X, 2 * z / р.Z, у_стены);
            return р.Y * (float)(доля * Сугроб.Рябь(место.X + x, место.Z + z) - 0.5);
        }, -р.Y / 2);

    /// <summary>Снег сеткой: высота — функцией места, нормали — по её наклону.
    /// Клетки, где снега нет вовсе (<paramref name="дно"/>), не кладутся.</summary>
    private static ArrayMesh Снег_сеткой(int вдоль, int поперёк, Vector2 размер, Func<float, float, float> высота, float дно)
    {
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        const float Ш = 0.05f;
        float X(int i) => размер.X * ((float)i / вдоль - 0.5f);
        float Z(int j) => размер.Y * ((float)j / поперёк - 0.5f);
        for (int i = 0; i <= вдоль; i++)
            for (int j = 0; j <= поперёк; j++)
            {
                float x = X(i), z = Z(j);
                ст.SetNormal(new Vector3(высота(x - Ш, z) - высота(x + Ш, z), 2 * Ш, высота(x, z - Ш) - высота(x, z + Ш)).Normalized());
                ст.AddVertex(new Vector3(x, высота(x, z), z));
            }
        int N(int i, int j) => i * (поперёк + 1) + j;
        bool Есть(int i, int j) => высота(X(i), Z(j)) > дно + 0.001f;
        for (int i = 0; i < вдоль; i++)
            for (int j = 0; j < поперёк; j++)
            {
                if (!Есть(i, j) && !Есть(i + 1, j) && !Есть(i, j + 1) && !Есть(i + 1, j + 1))
                    continue;
                foreach (int n in new[] { N(i, j), N(i + 1, j), N(i + 1, j + 1), N(i, j), N(i + 1, j + 1), N(i, j + 1) })
                    ст.AddIndex(n);
            }
        return ст.Commit();
    }

    /// <summary>Скат снега от козырька до земли — вид завала у двери.</summary>
    private Node3D Завал_скатом(Material снег)
    {
        float ш = 2 * (float)ЗавалУДвери.ВБОК, г = (float)ЗавалУДвери.ВПЕРЁД;
        var скат = new MeshInstance3D
        {
            Name = "завал_вид",
            Mesh = Снег_сеткой(20, 16, new Vector2(ш, г), (x, z) =>
                (float)(ЗавалУДвери.Высота(x, г / 2 - z) * Сугроб.Рябь(1.7 * x, 1.7 * z)) - 0.03f, -0.03f),
            MaterialOverride = снег,
            Position = new Vector3(0, 0, ЗАД - г / 2),
        };
        AddChild(скат);
        return скат;
    }

    /// <summary>Проба: сугробы — высота снега над землёй, форма, обход; завал.</summary>
    public string Сугробы_словами()
        => string.Join("; ", _сугробы.Select(с => FormattableString.Invariant(
               $"({с.тело.Position.X:0.0} {с.тело.Position.Z:0.0}) верх {с.место.Y + 2 * (с.тело.Position.Y - с.место.Y):0.00} у стены {с.у_стены} форма {с.тело.GetChild<CollisionShape3D>(1).Shape?.GetType().Name}")))
           + $"; завал {Завалено} узлов {_завал.Count}";
}
