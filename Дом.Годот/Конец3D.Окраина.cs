// Дверь колонии — наружу (23.12.2026): герой выходит из ворот и видит, где всё
// это время лежал. Поле, битая дорога, провода, теплотрасса; дома поодиночке,
// недострой — а у горизонта город стоит стеной. Снега нет: метель была не здесь.
// План — `Дом.Экран.Окраина`, когда показать — `ДомУзел.Колония.cs`.

using Godot;
using Дом.Экран;
using План = Дом.Экран.Окраина;

namespace Дом.Годот;

public partial class Конец3D
{
    public const string ОКРАИНА = "окраина";

    /// <summary>Идёт столько секунд и столько метров; потом стоит и смотрит.</summary>
    private const float ВЫХОДИТ = 7.5f, ПРОШЁЛ = 6.5f, НАСМОТРЕЛСЯ = 13.5f;

    /// <summary>Вышел и осмотрелся: картину можно кончать.</summary>
    public bool Насмотрелся => _что == ОКРАИНА && _t > НАСМОТРЕЛСЯ;

    private AudioStreamPlayer? _идёт;

    private void За_дверью()
    {
        Воздух("#9a9a92", "#8f9290", 0.8f, 0.0040f);
        _глаза.Far = 2400f;
        _солнце = Солнечный(new(-17f, 128f, 0), "#f4dcb8", 0.62f);
        Небо_окраины();

        // земля: жухлая трава, у ворот — утоптано
        Плита(new(900, 0.2f, 760), new(0, -0.13f, -330), Краска("#67634c"));
        var голо = Краска("#554e3e");
        var трава = Краска("#777257");
        foreach (var (x, z, r) in new[] { (-6f, -13f, 3.2f), (9f, -21f, 4.4f), (-14f, -31f, 6f), (17f, -40f, 5f), (-22f, -52f, 8f), (4.5f, -9f, 1.7f) })
            Пятно(new(x, -0.025f, z), r, ((int)Mathf.Abs(x) & 1) == 0 ? голо : трава);
        Дорога_окраины();
        Бурьян();

        // забор колонии: в створе ворот герой стоит, дальше он остаётся за спиной
        foreach (int с in new[] { -1, 1 })
            for (int i = 0; i < 9; i++)
            {
                float x = с * (4.9f + i * 3.0f);
                Без_снега(Поставить(ДВОР + "FencePanel.glb", new(x, 0, -2.2f), 0));
                foreach (float в in new[] { 2.55f, 2.7f, 2.85f })
                    Плита(new(3.0f, 0.012f, 0.012f), new(x, в, -2.2f), Краска("#3a3834"));
                Плита(new(0.05f, 0.55f, 0.05f), new(x - 1.5f, 2.62f, -2.2f), Краска("#3a3834"));
            }
        Без_снега(Поставить(ПРОМЗОНА + "GuardBooth.glb", new(5.3f, 0, -5.4f), -38));
        Без_снега(Поставить(ПРОМЗОНА + "Barrier.glb", new(-3.3f, 0, -5.2f), 0));

        // вдоль дороги — провода, поперёк поля — теплотрасса
        float рыск = 90f - Mathf.RadToDeg(Mathf.Atan(План.УВОДИТ));
        foreach (float z in new[] { -34f, -86f, -138f })
            Без_снега(Поставить(ДВОР + "PowerLine.glb", new(План.Дорога(z) - 7.5f, 0, z), рыск));
        for (int i = 0; i < 12; i++)
            if (i != 5)
                Без_снега(Поставить(ДВОР + "HeatPipe.glb", new(-31f + i * 6f, 0, -43f), 0));
        Без_снега(Поставить(ДВОР + "HeatArch.glb", new(План.Дорога(-43f), 0, -43f), 0));

        foreach (var д in План.ДОМА)
            Одинокий_дом(д);
        Недострой(План.НЕДОСТРОЙ);
        // гаражи у дороги: железные, разного цвета
        string[] железо = { "#6b4a38", "#56604f", "#77705f", "#4f5a63", "#71503a" };
        for (int i = 0; i < железо.Length; i++)
        {
            var г = new Vector3(-13.5f - i * 3.25f, 0, -26.5f);
            Плита(new(3.1f, 2.3f, 5.4f), г + new Vector3(0, 1.15f, 0), Краска(железо[i]));
            Плита(new(3.25f, 0.1f, 5.6f), г + new Vector3(0, 2.34f, 0), Краска("#45413a"));
            Плита(new(2.5f, 1.95f, 0.05f), г + new Vector3(0, 1.0f, 2.72f), Краска("#3f3a33"));
        }
        foreach (var (x, z, к) in new[] { (-10f, -18f, 0), (13.5f, -31f, 1), (-19f, -61f, 2), (31f, -78f, 0), (-46f, -98f, 1) })
            Дерево(new(x, 0, z), 5.2f, к);
        Центр_вдали();

        Глаза(new(0.2f, 1.62f, 1.2f), -3f, 0.5f);
        Звук("ветер_в_окне", -20f, петля: true);
        Звук("город", -24f, петля: true);
        _идёт = Звук("шаги_пол", -14f, петля: true);
    }

    private const string ПРОМЗОНА = "res://модели/промзона/";

    private void Выходит(float dt)
    {
        float д = Доля(_t, 0.3f, ВЫХОДИТ);
        // шаг: качает, пока идёт
        float шаг = Mathf.Clamp(Mathf.Min(_t - 0.3f, ВЫХОДИТ - _t), 0f, 1f);
        _стоит = new(0.2f - 0.4f * д, 1.62f + 0.022f * шаг * Mathf.Sin(_t * 9.2f), 1.2f - ПРОШЁЛ * д);
        // сперва под ноги и на дорогу, потом — туда, где город
        _тангаж = Mathf.Lerp(-7f, 1.5f, Доля(_t, 3f, 8.5f));
        _рыск = Mathf.Lerp(3f, -6f, Доля(_t, 4f, 11f));
        if (_t > ВЫХОДИТ - 0.4f && Раз(1, 0f))
            _идёт?.Stop();
        if (Раз(2, 5.5f))
            Звук("ворона", -20f);
        if (Раз(3, 9.4f))
            Звук("лай", -30f);
    }

    /// <summary>Небо пасмурное, у земли светлее: город подсвечен с краю.</summary>
    private void Небо_окраины()
    {
        var г = new Gradient { Offsets = new[] { 0f, 0.55f, 0.80f, 1f }, Colors = new[] { new Color("#59626b"), new Color("#6f787d"), new Color("#94968f"), new Color("#b3a98f") } };
        _сцена!.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new(4200, 1300) }, Position = new(0, 600, -600), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, DisableFog = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoTexture = new GradientTexture2D { Gradient = г, FillFrom = Vector2.Zero, FillTo = Vector2.Down, Width = 8, Height = 256 },
            },
        });
    }

    private void Дорога_окраины()
    {
        const float ДЛИНА = 226f;
        float рыск = -Mathf.RadToDeg(Mathf.Atan(План.УВОДИТ));
        var у = new Node3D { RotationDegrees = new(0, рыск, 0) };
        _сцена!.AddChild(у);
        Плита(new(План.ОБОЧИНА * 2 + 1.6f, 0.02f, ДЛИНА), new(0, -0.022f, -ДЛИНА / 2 + 4f), Краска("#746b57"), у);
        Плита(new(План.ОБОЧИНА * 2, 0.02f, ДЛИНА), new(0, -0.008f, -ДЛИНА / 2 + 4f), Зал3D.Текстура(ДОМ + "concrete.jpg", 2.6f, new Color("#a5a29a"), 1f), у);
        // выбоины с водой: небо в них светлее дороги
        var вода = new StandardMaterial3D { AlbedoColor = new Color("#a3a79f"), Roughness = 0.12f, Metallic = 0.35f };
        foreach (var (x, z, r) in new[] { (-0.9f, -7.5f, 0.62f), (1.3f, -11.8f, 0.85f), (-1.4f, -19f, 1.0f), (0.6f, -28f, 1.1f) })
            Пятно(new(x + План.Дорога(z), 0.006f, z), r, вода);
    }

    /// <summary>Сухой бурьян: пучки по обочинам и в поле, одной сеткой.</summary>
    private void Бурьян()
    {
        var кость = new Random(47);
        float К(float от, float до) => от + (до - от) * (float)кость.NextDouble();
        var где = new List<Transform3D>();
        while (где.Count < 2600)
        {
            float z = -К(3f, 9f) * К(1f, 7f), x = К(-1f, 1f) * (8f - z * 0.9f);
            if (Mathf.Abs(x - План.Дорога(z)) < План.ОБОЧИНА + 0.9f)
                continue;
            var б = Basis.FromEuler(new(К(-0.35f, 0.35f), К(0, Mathf.Tau), К(-0.35f, 0.35f))).Scaled(new(1, К(0.5f, 1.4f), 1));
            где.Add(new Transform3D(б, new(x, 0, z)));
        }
        var мн = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, InstanceCount = где.Count,
            Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.03f, Height = 0.62f, RadialSegments = 3, Rings = 1, Material = СУХОЕ },
        };
        for (int i = 0; i < где.Count; i++)
            мн.SetInstanceTransform(i, где[i]);
        _сцена!.AddChild(new MultiMeshInstance3D { Multimesh = мн, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>Прозрачное тушь не обводит: стебель тоньше самой линии и вышел бы чёрной палкой.</summary>
    private static readonly StandardMaterial3D СУХОЕ = new() { AlbedoColor = new Color("#a39468"), Roughness = 1f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };

    private void Одинокий_дом(ДомОкраины д)
    {
        var у = new Node3D { Position = new(д.x, -0.05f, д.z), RotationDegrees = new(0, д.рыск, 0) };
        _сцена!.AddChild(у);
        float в = д.этажей * План.ЭТАЖ + 1.1f;
        Плита(new(д.ширина, в, д.глубина), new(0, в / 2, 0), Зал3D.Текстура(ДОМ + "facade.jpg", 3f, new Color(д.этажей > 5 ? "#aaa79c" : "#a5957d"), 1f), у);
        Плита(new(д.ширина + 0.3f, 0.35f, д.глубина + 0.3f), new(0, в + 0.1f, 0), Краска("#55524b"), у);
        int n = (int)(д.ширина / 2.9f), подъезд = Mathf.Max(3, n / 3);
        var стекло = new StandardMaterial3D { AlbedoColor = new Color("#39424a"), Roughness = 0.3f, Metallic = 0.2f };
        var окна = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = new(1.35f, 1.4f, 0.1f), Material = стекло }, InstanceCount = n * д.этажей };
        for (int э = 0; э < д.этажей; э++)
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * 2.9f, y = 1.75f + э * План.ЭТАЖ;
                окна.SetInstanceTransform(э * n + i, new Transform3D(Basis.Identity, new(x, y, д.глубина / 2 + 0.02f)));
                if (э > 0 && i % 3 == 1)
                    Плита(new(2.5f, 0.95f, 0.9f), new(x, y - 0.72f, д.глубина / 2 + 0.45f), Краска((i + э) % 4 == 0 ? "#6f7c74" : "#8b887d"), у);
            }
        у.AddChild(new MultiMeshInstance3D { Multimesh = окна });
        for (int i = подъезд / 2; i < n; i += подъезд)
            Плита(new(1.4f, 2.2f, 0.12f), new((i - (n - 1) / 2f) * 2.9f + 1.45f, 1.1f, д.глубина / 2 + 0.03f), Краска("#3b3029"), у);
    }

    private void Недострой(ДомОкраины д)
    {
        var у = new Node3D { Position = new(д.x, -0.05f, д.z), RotationDegrees = new(0, д.рыск, 0) };
        _сцена!.AddChild(у);
        var бетон = Зал3D.Текстура(ДОМ + "concrete.jpg", 3f, new Color("#a09c90"), 1f);
        for (int э = 0; э <= д.этажей; э++)
        {
            Плита(new(д.ширина, 0.24f, д.глубина), new(0, э * План.ЭТАЖ + 0.1f, 0), бетон, у);
            for (int i = 0; i < 5; i++)
                foreach (int с in new[] { -1, 1 })
                {
                    // верхний ярус — одни огрызки колонн с арматурой
                    float в = э == д.этажей ? 0.7f + 0.35f * ((i * 3 + с) & 3) : План.ЭТАЖ;
                    var г = new Vector3((i - 2) * (д.ширина - 0.6f) / 4, э * План.ЭТАЖ + в / 2 + 0.1f, с * (д.глубина / 2 - 0.35f));
                    Плита(new(0.38f, в, 0.38f), г, бетон, у);
                    if (э == д.этажей)
                        Плита(new(0.03f, 0.8f, 0.03f), г + new Vector3(0.1f, в / 2 + 0.35f, 0), Краска("#5b3423"), у);
                }
        }
        // кирпичом заложить успели только угол
        Плита(new(д.ширина * 0.45f, План.ЭТАЖ, 0.2f), new(-д.ширина * 0.26f, План.ЭТАЖ / 2 + 0.1f, д.глубина / 2 - 0.3f), Краска("#7d5040"), у);
    }

    private void Центр_вдали()
    {
        var дома = План.Центр();
        var мн = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, InstanceCount = дома.Count,
            Mesh = new BoxMesh { Size = Vector3.One, Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f } },
        };
        for (int i = 0; i < дома.Count; i++)
        {
            var д = дома[i];
            мн.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(new(д.ш, д.в, д.г)), new(д.x, д.в / 2, д.z)));
            float я = 0.40f + 0.09f * (i * 7 % 5) / 4f;
            мн.SetInstanceColor(i, new Color(я * 1.02f, я, я * 0.95f));
        }
        _сцена!.AddChild(new MultiMeshInstance3D { Multimesh = мн, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // две трубы с дымом: город топится
        foreach (var (x, z, в) in new[] { (-84f, -232f, 62f), (96f, -262f, 74f) })
        {
            _сцена.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 1.7f, BottomRadius = 3.2f, Height = в, RadialSegments = 12 }, Position = new(x, в / 2, z), MaterialOverride = Краска("#6a5c52") });
            _сцена.AddChild(new CpuParticles3D
            {
                Amount = 26, Lifetime = 15, Preprocess = 15, Position = new(x, в + 1f, z), Direction = new(0.75f, 0.55f, 0), Spread = 9, Gravity = Vector3.Zero,
                InitialVelocityMin = 2.4f, InitialVelocityMax = 3.4f, ScaleAmountMin = 0.7f, ScaleAmountMax = 1.5f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Mesh = new QuadMesh
                {
                    Size = new(17, 17),
                    Material = new StandardMaterial3D
                    {
                        AlbedoColor = new Color(0.86f, 0.85f, 0.81f, 0.34f), AlbedoTexture = Мир.Пятно(), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, DisableFog = true,
                    },
                },
            });
        }
    }

    /// <summary>Модели двора — зимние: здесь снег на них — просто грязный бетон.</summary>
    private static void Без_снега(Node3D? вещь)
    {
        if (вещь is null)
            return;
        foreach (var н in вещь.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
            for (int i = 0; i < (н.Mesh?.GetSurfaceCount() ?? 0); i++)
                if (н.Mesh!.SurfaceGetMaterial(i)?.ResourceName is { } имя && (имя.Contains("снег", StringComparison.Ordinal) || имя.Contains("лёд", StringComparison.Ordinal)))
                    н.SetSurfaceOverrideMaterial(i, БЕЗ_СНЕГА);
    }

    private static readonly StandardMaterial3D БЕЗ_СНЕГА = Краска("#7c776a");
}
