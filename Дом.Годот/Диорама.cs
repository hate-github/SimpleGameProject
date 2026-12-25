// Картина со своим миром (23.12.2026): окно, камера, воздух, рисованный фильтр
// и кирпичи — брус, свет, комната, дверь, снег, звук. На ней стоят сны о смертях
// (`Сон3D`) и концы (`Конец3D`): что в картине и как движется, знают они.
//
// Мир — свой (`SubViewport.OwnWorld3D`, как у `Стол3D`): дома картина не трогает.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public abstract partial class Диорама : Control
{
    protected SubViewport _вид = null!;
    protected Camera3D _глаза = null!;
    protected Godot.Environment _воздух = null!;
    protected ПиксельUI _фильтр = null!;
    protected Node3D? _сцена, _створка;
    protected float _t;
    protected readonly HashSet<int> _было = new();
    protected readonly List<AudioStreamPlayer> _звучит = new();

    /// <summary>Окно на весь экран со своим миром, камерой и тем же фильтром, что у игры.</summary>
    protected void Окно_в_картину()
    {
        var окно = new SubViewportContainer { Stretch = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(окно);
        окно.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _вид = new SubViewport { OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible, HandleInputLocally = false };
        окно.AddChild(_вид);
        _воздух = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, AmbientLightSource = Godot.Environment.AmbientSource.Color,
            FogEnabled = true, TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        _вид.AddChild(new WorldEnvironment { Environment = _воздух });
        _глаза = new Camera3D { Fov = 72, Far = 60, Current = true };
        _вид.AddChild(_глаза);
        _глаза.AddChild(new Тушь3D());
        _фильтр = new ПиксельUI { Комиксом = true };
        AddChild(_фильтр);
    }

    /// <summary>Картины больше нет — и звуков её тоже.</summary>
    protected void Стихло()
    {
        foreach (var п in _звучит)
            if (IsInstanceValid(п))
                п.QueueFree();
        _звучит.Clear();
    }

    /// <summary>Раз за сон, как настало время.</summary>
    protected bool Раз(int что, float когда) => _t >= когда && _было.Add(что);

    // -------------------------------------------------------------- звук

    protected AudioStreamPlayer? Звук(string имя, float дб, bool петля = false, float высота = 1f)
        => Звук(Звуки.Взять(имя, петля: петля), дб, высота);

    protected AudioStreamPlayer? Звук(AudioStream? поток, float дб, float высота = 1f)
    {
        if (поток is null)
            return null;
        var п = new AudioStreamPlayer { Stream = поток, VolumeDb = дб, PitchScale = высота, Bus = Шины.ШАГИ };
        AddChild(п);
        п.Play();
        _звучит.Add(п);
        return п;
    }

    // ------------------------------------------------------------- кирпичи

    protected void Воздух(string фон, string свет, float сила, float туман)
    {
        _воздух.BackgroundColor = new Color(фон);
        _воздух.AmbientLightColor = new Color(свет);
        _воздух.AmbientLightEnergy = сила;
        _воздух.FogLightColor = new Color(фон);
        _воздух.FogDensity = туман;
    }

    protected static StandardMaterial3D Краска(string цвет, float светит = 0f)
        => new()
        {
            AlbedoColor = new Color(цвет), Roughness = 1f,
            EmissionEnabled = светит > 0f, Emission = new Color(цвет), EmissionEnergyMultiplier = светит,
        };

    protected MeshInstance3D Брус(Vector3 размер, Vector3 где, string цвет, float светит = 0f, Node3D? куда = null)
    {
        var м = new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = Краска(цвет, светит) };
        (куда ?? _сцена!).AddChild(м);
        return м;
    }

    protected OmniLight3D Свет(Vector3 где, string цвет, float сила, float дальше)
    {
        var л = new OmniLight3D { Position = где, LightColor = new Color(цвет), LightEnergy = сила, OmniRange = дальше, ShadowEnabled = true };
        _сцена!.AddChild(л);
        return л;
    }

    /// <summary>Комната: пол, потолок, стены; спереди — стена, если не нужна дверь.</summary>
    protected void Комната(float ширина, float от, float до, float высота, string стены, string пол, bool глухая = true)
    {
        float z = (от + до) / 2, д = Mathf.Abs(до - от);
        Брус(new(ширина, 0.1f, д), new(0, -0.05f, z), пол);
        Брус(new(ширина, 0.1f, д), new(0, высота + 0.05f, z), "#8f887a");
        Брус(new(0.1f, высота, д), new(-ширина / 2 - 0.05f, высота / 2, z), стены);
        Брус(new(0.1f, высота, д), new(ширина / 2 + 0.05f, высота / 2, z), стены);
        if (глухая)
            Брус(new(ширина, высота, 0.1f), new(0, высота / 2, до - 0.05f), стены);
    }

    /// <summary>Дверь в стене поперёк: косяки, стена вокруг, створка на петле слева.</summary>
    protected void Дверь(float z, float ширина, float высота, string стены, string цвет)
    {
        float бок = (ширина - 0.9f) / 2;
        if (бок > 0.01f)
            foreach (int с in new[] { -1, 1 })
                Брус(new(бок, высота, 0.12f), new(с * (0.45f + бок / 2), высота / 2, z), стены);
        Брус(new(0.9f, высота - 2.05f, 0.12f), new(0, (высота + 2.05f) / 2, z), стены);
        foreach (int с in new[] { -1, 1 })
            Брус(new(0.07f, 2.1f, 0.18f), new(с * 0.47f, 1.05f, z), "#3a2a1e");
        Брус(new(1.01f, 0.07f, 0.18f), new(0, 2.08f, z), "#3a2a1e");
        _створка = new Node3D { Position = new(-0.44f, 0, z) };
        _сцена!.AddChild(_створка);
        Брус(new(0.88f, 2.02f, 0.05f), new(0.44f, 1.03f, 0), цвет, куда: _створка);
        Брус(new(0.62f, 0.7f, 0.02f), new(0.44f, 1.5f, 0.03f), "#4a2c1c", куда: _створка);
        Брус(new(0.62f, 0.7f, 0.02f), new(0.44f, 0.6f, 0.03f), "#4a2c1c", куда: _створка);
        Брус(new(0.12f, 0.03f, 0.06f), new(0.78f, 1.02f, 0.06f), "#b8a878", куда: _створка);
    }

    protected CpuParticles3D Снег(Vector3 где, Vector3 размах, int сколько, float падает, float вбок)
    {
        var м = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("#e9eef2"),
            // прозрачные тушь не обводит: в глубину они не пишут, иначе снежинка — чёрная точка
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        var ч = new CpuParticles3D
        {
            Amount = сколько, Lifetime = 5, Preprocess = 5, Position = где,
            Mesh = new SphereMesh { Radius = 0.013f, Height = 0.026f, RadialSegments = 6, Rings = 3, Material = м },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = размах,
            Direction = new Vector3(вбок, -падает, 0).Normalized(), Spread = 12, Gravity = Vector3.Zero,
            InitialVelocityMin = 0.7f * new Vector2(вбок, падает).Length(), InitialVelocityMax = 1.3f * new Vector2(вбок, падает).Length(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _сцена!.AddChild(ч);
        return ч;
    }

    protected void Номер(Vector3 где, float точка, string цвет)
        => _сцена!.AddChild(new Label3D
        {
            Text = "12", FontSize = 96, PixelSize = точка, Position = где, Modulate = new Color(цвет), OutlineSize = 0, DoubleSided = false,
        });

    protected void Смотреть(Vector3 откуда, float рыск, float тангаж, float крен = 0f)
    {
        _глаза.Position = откуда;
        _глаза.RotationDegrees = new(тангаж, рыск, крен);
    }

    protected static float Доля(float t, float от, float до) => Mathf.SmoothStep(от, до, t);
}
