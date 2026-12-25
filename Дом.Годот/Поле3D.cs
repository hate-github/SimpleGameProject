// Белое за воротами (23.12.2026): дорога с последними фонарями, дома по сторонам,
// а дальше — ничего. Туман и ветер растут с каждым шагом (`ЗаМиром.В_поле`);
// в конце снег не стихает, а останавливается, как выключили.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Поле3D : Место3D
{
    public static readonly Vector3 ГДЕ = new(0, -60, -1400);

    public override МестоЦвета Цвет => МестоЦвета.Поле;
    private const string БУРЯ = "#7f8d9b", ПУСТО = "#a7b3bd";      // у ворот — и там, где уже ничего нет
    private AudioStreamPlayer? _ветер, _вой;
    private CpuParticles3D _снег = null!, _позёмка = null!;
    private float _дальше;                          // самое дальнее, куда дошёл, м
    private float _стало = -1f;                     // столько назад всё остановилось

    /// <summary>Сколько пройдено прямо, доля; <see cref="Назад"/> — повернул к воротам.</summary>
    public float Доля { get; private set; }
    public bool Назад { get; private set; }
    public bool Стоит => _стало >= 0f;
    public float Стоит_секунд => _стало;

    public Поле3D() => Name = "поле";

    public override void Построить()
    {
        Position = ГДЕ;
        Воздух = Новый_воздух(БУРЯ, "#9fb0c2", 0.62f, БУРЯ, 0.035f);
        var снег = Краска("#b9c6d2");
        // земля не пишет глубину: иначе тушь проводит по горизонту черту,
        // а в метель горизонта нет
        var земля = Краска("#aab8c5");
        земля.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        земля.RenderPriority = -10;
        var наст = Краска("#8f9dab");
        наст.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        наст.RenderPriority = -9;
        float длина = ЗаМиром.ДАЛЕКО + 80f, середина = -длина / 2 + 30f;
        Брус(new(220, 0.2f, длина), new(0, -0.1f, середина), земля);
        Брус(new(4.2f, 0.02f, 64), new(0, 0.005f, -26), наст);
        Твердь(this, Поверхность.СНЕГ, (new(220, 1f, длина), new(0, -0.5f, середина)));
        // ворота за спиной
        var столб = Краска("#6d3f33");
        foreach (int с in new[] { -1, 1 })
        {
            Брус(new(0.5f, 2.6f, 0.5f), new(с * 2.6f, 1.3f, 3f), столб);
            Брус(new(0.62f, 0.14f, 0.62f), new(с * 2.6f, 2.67f, 3f), снег);
            Брус(new(14f, 1.9f, 0.16f), new(с * 9.8f, 0.95f, 3f), Краска("#8a8e8c"));
        }
        // обочины: валы от грейдера, чем дальше — тем ниже
        for (int i = 0; i < 9; i++)
            foreach (int с in new[] { -1, 1 })
                Брус(new(1.6f, 0.75f - i * 0.075f, 6.6f), new(с * (3.1f + 0.2f * (i % 3)), 0.1f, -2f - i * 6.4f), снег)
                    .RotationDegrees = new(0, (i * 37 % 9 - 4) * с, с * 7);
        // фонари: четыре, последний не горит
        for (int i = 0; i < 4; i++)
            Фонарь(new(-3.4f, 0, -5f - i * 13f), горит: i < 3);
        // остановка, знак и дома — панели, что были видны из окна
        Остановка(new(4.6f, 0, -14f));
        Дом_вдали(new(-26f, 0, -16f), 34, 5, 3);
        Дом_вдали(new(27f, 0, -30f), 40, 9, 5);
        Дом_вдали(new(-30f, 0, -48f), 30, 5, 8);
        _снег = Хлопья(900, new(13, 5, 13), 0.024f, new(7.5f, -2.2f, 3f));
        _позёмка = Хлопья(260, new(12, 0.18f, 12), 0.035f, new(9f, -0.1f, 2f));
        _ветер = Гул("вьюга", -15f);
        _вой = Гул("вой", -26f);
    }

    private void Фонарь(Vector3 где, bool горит)
    {
        var железо = Краска("#4b5055");
        Брус(new(0.14f, 5.2f, 0.14f), где + new Vector3(0, 2.6f, 0), железо);
        Брус(new(1.3f, 0.09f, 0.09f), где + new Vector3(0.6f, 5.15f, 0), железо);
        Брус(new(0.55f, 0.12f, 0.24f), где + new Vector3(1.25f, 5.08f, 0), Краска(горит ? "#ffd79a" : "#6a6c6e", горит ? 2.4f : 0f));
        if (горит)
            AddChild(new OmniLight3D
            {
                Position = где + new Vector3(1.25f, 4.6f, 0), LightColor = new Color("#ffc98a"), LightEnergy = 1.6f, OmniRange = 9f,
            });
    }

    private void Остановка(Vector3 где)
    {
        var бетон = Краска("#8d948f");
        Брус(new(0.16f, 2.3f, 3.2f), где + new Vector3(0.8f, 1.15f, 0), бетон);
        foreach (int с in new[] { -1, 1 })
            Брус(new(1.6f, 2.3f, 0.16f), где + new Vector3(0, 1.15f, с * 1.6f), бетон);
        Брус(new(2.1f, 0.16f, 3.7f), где + new Vector3(-0.1f, 2.38f, 0), Краска("#59706b"));
        Брус(new(2.1f, 0.3f, 3.7f), где + new Vector3(-0.1f, 2.6f, 0), Краска("#b9c6d2"));
        Брус(new(0.45f, 0.08f, 2.4f), где + new Vector3(0.45f, 0.48f, 0), Краска("#6b4d36"));
        AddChild(new Label3D
        {
            Text = "ул. Заречная", Font = Стиль.Буквы, FontSize = 64, PixelSize = 0.0042f, Position = где + new Vector3(-1.17f, 2.4f, 0), RotationDegrees = new(0, -90, 0),
            Modulate = new Color("#e8e2cf"), OutlineSize = 0, DoubleSided = false,
        });
    }

    /// <summary>Дом силуэтом: панель, ряды окон, горит через раз.</summary>
    private void Дом_вдали(Vector3 где, float длина, int этажей, int зерно)
    {
        float высота = этажей * 2.8f;
        var узел = new Node3D { Position = где };
        AddChild(узел);
        Брус(new(11, высота, длина), new(0, высота / 2, 0), Краска("#6d7780"), узел);
        Брус(new(11.4f, 0.5f, длина + 0.4f), new(0, высота + 0.2f, 0), Краска("#b9c6d2"), узел);
        var тьма = Краска("#39434a");
        var свет = Краска("#f2c77a", 1.2f);
        float лицо = где.X < 0 ? 5.52f : -5.52f;
        for (int э = 0; э < этажей; э++)
            for (int i = 0; i < (int)(длина / 3.2f); i++)
                Брус(new(0.06f, 1.35f, 1.5f), new(лицо, 1.6f + э * 2.8f, -длина / 2 + 1.7f + i * 3.2f),
                     (э * 7 + i * 5 + зерно) % 6 == 0 ? свет : тьма, узел);
    }

    private CpuParticles3D Хлопья(int сколько, Vector3 размах, float r, Vector3 ветер)
    {
        var ч = new CpuParticles3D
        {
            Amount = сколько, Lifetime = 1.6, Preprocess = 1.6, LocalCoords = false,
            Mesh = new SphereMesh
            {
                Radius = r, Height = r * 2, RadialSegments = 5, Rings = 2,
                // прозрачные тушь не обводит: иначе снежинка — чёрная точка
                Material = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("#ffffff"),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                },
            },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = размах,
            Direction = ветер.Normalized(), Spread = 14, Gravity = Vector3.Zero,
            InitialVelocityMin = ветер.Length() * 0.75f, InitialVelocityMax = ветер.Length() * 1.3f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(ч);
        return ч;
    }

    public override void Кадр(float dt, Герой герой)
    {
        var от = герой.GlobalPosition - GlobalPosition;
        if (_стало >= 0f)
        {
            _стало += dt;
            return;
        }
        float прошёл = Mathf.Max(0f, -от.Z);
        _дальше = Mathf.Max(_дальше, прошёл);
        Доля = прошёл / ЗаМиром.ДАЛЕКО;
        Назад = _дальше > 3f && прошёл < _дальше - ЗаМиром.НАЗАД || от.Z > 2.2f;
        // в стороны не уйти: там то же белое
        if (Mathf.Abs(от.X) > 60f)
            герой.GlobalPosition = GlobalPosition + от with { X = Mathf.Clamp(от.X, -60f, 60f) };
        var (туман, ветер, снег) = ЗаМиром.В_поле(Доля);
        Воздух.FogDensity = Mathf.Lerp(Воздух.FogDensity, туман, 1f - Mathf.Exp(-1.5f * dt));
        // чем дальше, тем белее: под конец белое со всех сторон
        var цвет = new Color(БУРЯ).Lerp(new Color(ПУСТО), Mathf.SmoothStep(0.15f, 0.95f, Доля));
        Воздух.BackgroundColor = Воздух.FogLightColor = цвет;
        Воздух.AmbientLightEnergy = Mathf.Lerp(0.62f, 0.74f, Доля);
        if (_ветер is not null)
            _ветер.VolumeDb = ветер;
        if (_вой is not null)
            _вой.VolumeDb = ветер - 7f;
        _снег.GlobalPosition = герой.GlobalPosition + new Vector3(-4f, 2.5f, -1f);
        _позёмка.GlobalPosition = герой.GlobalPosition + new Vector3(-4f, 0.2f, -1f);
        _снег.SpeedScale = 0.7f + 0.9f * снег;
    }

    /// <summary>Как выключили: ни ветра, ни звука, а снежинки висят, где были.</summary>
    public void Выключить()
    {
        _стало = 0f;
        _снег.SpeedScale = _позёмка.SpeedScale = 0f;
        _ветер?.Stop();
        _вой?.Stop();
    }
}
