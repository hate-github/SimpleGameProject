// Зал между жизнями — комната (22.12.2026, `Дом.Экран.Зал` — правила).
//
// Остров над бездной (`Зал3D.Остров.cs`), стен нет — есть темнота; пепел падает, как снег. Четыре
// чаши на камнях полукругом, за ними дверь без стены, №12. Над всем — глаз:
// прореха в обугленной корке, в ней радужка из лепестков, вокруг тлеют трещины. Зал стоит сам
// по себе, далеко от дома и не внутри `Мир`: мир между жизнями строится заново,
// а из главного меню в зал попадают, когда мира ещё нет вовсе.
//
// Воздух у зала свой (`Воздух` — на камеру героя): туман дома и небо здесь ни при чём.
//
// Время в зале — своё (`Время`): вещь ушла в карман — пепел и огонь замирают,
// а зрачок ходит. Поэтому шейдеры огня берут время отсюда, а не `TIME`.

using Godot;
using Дом.Ядро;
using Дом.Экран;

namespace Дом.Годот;

public partial class Зал3D : Node3D
{
    /// <summary>Где зал: далеко от двора, бункера и логова, ниже земли.</summary>
    public static readonly Vector3 ГДЕ = new(0, -60, 760);

    /// <summary>1 — идёт, 0 — стоит.</summary>
    public float Время { get; private set; } = 1f;

    /// <summary>Во что попали углями: подсказка и дело ставит узел.</summary>
    public IReadOnlyList<Предмет> Чаши => _предметы;
    public Предмет Дверь { get; private set; } = null!;
    public Предмет Коробок { get; private set; } = null!;

    /// <summary>Воздух зала — на камеру героя, пока он здесь.</summary>
    public Godot.Environment Воздух { get; private set; } = null!;

    private readonly List<Предмет> _предметы = new();
    private readonly List<ШагиОгня> _огни = new();
    private ShaderMaterial _глаз = null!;
    private MeshInstance3D _глаз_меш = null!;
    private SpotLight3D _глаз_свет = null!;
    private CpuParticles3D _пепел = null!;
    private Node3D _коробок = null!, _мел = null!;
    private AudioStreamPlayer? _гул;
    private float _часы, _зрачок = 0.42f, _зрачок_цель, _зрачок_ждёт = 1.5f, _веко = 1f, _веко_цель = 1f;
    private Vector2 _взгляд, _взгляд_цель;
    private bool _отвёл, _пепел_вверх, _лампы;
    private readonly RandomNumberGenerator _бросок = new() { Seed = 12 };   // вид, а не ход игры

    /// <summary>Огонь одной чаши.</summary>
    private sealed class ШагиОгня
    {
        public Навык навык;
        public float уровень, цель, вспышка;
        public ShaderMaterial пламя = null!;
        public StandardMaterial3D угли = null!;
        public MeshInstance3D лампы = null!;
        public OmniLight3D? свет;
        public CpuParticles3D? искры;
        public AudioStreamPlayer3D? звук, угли_звук;
        public float зерно;
        public Color ядро, тело, край, корень, цвет;    // какого огонь цвета, пока греет (`Не_греет`)
    }

    private sealed class Летит
    {
        public Node3D что = null!;
        public Vector3 от, к;
        public float t, длина;
        public System.Action? упал;
    }

    private readonly List<Летит> _летят = new();

    public Зал3D() => Name = "зал";

    /// <summary><paramref name="врата"/> — остров среди жизни (`Остров3D`): двери №12 на нём нет.</summary>
    public void Построить(Зал данные, bool врата = false)
    {
        Position = ГДЕ;
        Воздух = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("#050302"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("#4a2c1e"),
            AmbientLightEnergy = 1.3f,
            FogEnabled = true,
            FogLightColor = new Color("#120805"),
            FogDensity = 0.030f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        Остров_построить();
        foreach (var ч in данные.чаши)
            Чаша(ч);
        if (!врата)
            Дверь_построить();
        Вторая_построить();
        Вторая.Активен = !врата;
        Глаз_построить();
        Пепел_построить();
        Коробок_построить();
        Мел_построить();
        _гул = Звук_петлёй("бездна", ГУЛ);
    }

    private AudioStreamPlayer? Звук_петлёй(string имя, float громкость)
    {
        if (Звуки.Взять(имя, петля: true) is not { } поток)
            return null;
        var п = new AudioStreamPlayer { Stream = поток, VolumeDb = громкость, Bus = Шины.ФОН, Name = "звук_" + имя };
        AddChild(п);
        п.Play();
        return п;
    }

    // ----------------------------------------------------------------- чаши

    // Язык пламени — рисованный: три ровных цвета с твёрдой границей, без размытия.
    // Стоит стоймя и поворачивается к глазам только вокруг оси Y.
    private const string ПЛАМЯ = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_opaque;
uniform float t = 0.0;
uniform float seed = 0.0;
uniform vec2 size = vec2(0.6, 1.0);
uniform float calm = 0.0;
uniform float restless = 0.0;
uniform vec3 core : source_color = vec3(1.0, 0.93, 0.62);
uniform vec3 mid : source_color = vec3(1.0, 0.52, 0.12);
uniform vec3 edge : source_color = vec3(0.62, 0.13, 0.04);
uniform vec3 root : source_color = vec3(1.0, 0.52, 0.12);
float h(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5453); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
	return mix(mix(h(i), h(i+vec2(1,0)), f.x), mix(h(i+vec2(0,1)), h(i+vec2(1,1)), f.x), f.y); }
float fbm(vec2 p) { return n(p) * 0.6 + n(p * 2.1 + 7.3) * 0.28 + n(p * 4.3 + 1.7) * 0.12; }
void vertex() {
	vec3 to = normalize(vec3(INV_VIEW_MATRIX[3].x - MODEL_MATRIX[3].x, 0.0001, INV_VIEW_MATRIX[3].z - MODEL_MATRIX[3].z));
	vec3 side = normalize(cross(vec3(0.0, 1.0, 0.0), to));
	vec3 at = MODEL_MATRIX[3].xyz + side * VERTEX.x * size.x * 1.5 + vec3(0.0, (VERTEX.y + 0.5) * size.y * 1.25, 0.0);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(at, 1.0);
}
void fragment() {
	float y = (1.0 - UV.y) * 1.25;
	float x = (UV.x - 0.5) * 3.0;
	float sp = mix(1.9, 0.75, calm);
	float k = max(size.y, 0.25);
	vec2 q = vec2(x * 1.35, y * k * 1.7 - t * sp) + seed;
	float a = fbm(q);
	x += (fbm(vec2(y * 1.7 * k - t * sp * 0.8, seed)) - 0.5) * y * mix(1.35, 0.45, calm);
	x += restless * sin(t * 5.3 + y * 6.0 + seed) * y * 0.42;
	float tongues = 1.0 + restless * 0.35 * sin(t * 3.1 + x * 5.0);
	float w = pow(max(1.0 - y / tongues, 0.0), mix(0.72, 0.5, calm)) * (0.55 + 0.45 * smoothstep(0.0, 0.16, y));
	float v = w - abs(x) + (a - 0.5) * (0.35 + y * 1.25) * mix(1.0, 0.5, calm);
	if (v < 0.05 || y > 1.24) { discard; }
	vec3 c = edge;
	if (v > 0.20) { c = mid; }
	if (v > 0.47 && y < 0.72) { c = core; }
	c = mix(root, c, smoothstep(0.03, mix(0.10, 0.34, calm), y));
	ALBEDO = c;
}";

    // «В чашах отражается не герой, а белый потолок с лампами. Недолго.»
    private const string ЛАМПЫ = @"
shader_type spatial;
render_mode unshaded, shadows_disabled;
uniform float show = 0.0;
void fragment() {
	vec2 p = UV * vec2(3.0, 5.0);
	vec2 f = abs(fract(p) - 0.5);
	float lamp = step(f.x, 0.36) * step(f.y, 0.11);
	float grid = step(0.47, max(f.x, f.y));
	ALBEDO = mix(mix(vec3(0.62, 0.66, 0.66), vec3(0.34, 0.37, 0.38), grid), vec3(1.0), lamp);
	ALPHA = show * step(length(UV - 0.5), 0.5);
}";

    private void Чаша(Чаша ч)
    {
        var узел = new Node3D { Name = "чаша_" + ч.навык, Position = new Vector3(ч.x, 0, ч.z) };
        AddChild(узел);
        int i = _огни.Count;
        _бросок.Seed = (ulong)(31 + i * 7);
        var камень = Камень();
        // камни — под чашей и вокруг: сложены руками, а не отлиты
        for (int k = 0; k < 9; k++)
        {
            float а = Mathf.Tau * k / 9f + _бросок.RandfRange(-0.2f, 0.2f);
            bool низ = k % 3 != 0;
            float r = низ ? _бросок.RandfRange(0.25f, 0.36f) : 0.15f;
            узел.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.21f, Height = 0.36f, RadialSegments = 7, Rings = 3 },
                MaterialOverride = камень,
                Position = new Vector3(Mathf.Cos(а) * r, низ ? 0.12f : 0.38f, Mathf.Sin(а) * r),
                Rotation = new Vector3(_бросок.RandfRange(-0.4f, 0.4f), _бросок.RandfRange(0, 6), _бросок.RandfRange(-0.4f, 0.4f)),
                Scale = Vector3.One * _бросок.RandfRange(0.85f, 1.25f),
            });
        }
        узел.AddChild(new MeshInstance3D { Name = "железо", Mesh = Чаша_меш(), MaterialOverride = Железо() });

        // угли на дне — светятся и без пламени
        var угли = new StandardMaterial3D
        {
            AlbedoColor = new Color("#1a0d08"), Roughness = 1f, EmissionEnabled = true,
            Emission = ч.навык == Навык.КАРМАН ? new Color("#8f8a9a") : new Color("#ff5a1a"), EmissionEnergyMultiplier = 0.8f,
        };
        for (int k = 0; k < 16; k++)
        {
            float а = _бросок.RandfRange(0, Mathf.Tau), r = Mathf.Sqrt(_бросок.Randf()) * (Зал.ЧАША_РАДИУС - 0.13f);
            узел.AddChild(new MeshInstance3D
            {
                Mesh = УГОЛЬ, MaterialOverride = угли,
                Position = new Vector3(Mathf.Cos(а) * r, Зал.ЧАША_ВЕРХ - 0.13f + _бросок.RandfRange(0, 0.05f), Mathf.Sin(а) * r),
                Rotation = new Vector3(_бросок.RandfRange(0, 6), _бросок.RandfRange(0, 6), 0),
                Scale = Vector3.One * _бросок.RandfRange(1.0f, 1.9f),
            });
        }

        var (ядро, тело, край, корень) = ч.навык switch
        {
            Навык.УСТОЙЧИВОСТЬ => ("#fff0b8", "#ff9a2e", "#a83410", "#3d74ff"),
            Навык.СМЕКАЛКА => ("#ffffe0", "#ffd23a", "#d8641a", "#ffb02a"),
            Навык.КАРМАН => ("#7f9ad8", "#3f5078", "#141a2a", "#05070c"),
            _ => ("#fff2c0", "#ff7a1f", "#8f1c08", "#ff9a30"),
        };
        var пламя = new ShaderMaterial { Shader = _шейдер_пламени ??= new Shader { Code = ПЛАМЯ } };
        пламя.SetShaderParameter("core", new Color(ядро));
        пламя.SetShaderParameter("mid", new Color(тело));
        пламя.SetShaderParameter("edge", new Color(край));
        пламя.SetShaderParameter("root", new Color(корень));
        пламя.SetShaderParameter("calm", ч.навык == Навык.УСТОЙЧИВОСТЬ ? 1f : ч.навык == Навык.КАРМАН ? 0.55f : 0f);
        пламя.SetShaderParameter("restless", ч.навык == Навык.СМЕКАЛКА ? 1f : 0f);
        float зерно = 3.7f * (i + 1);
        пламя.SetShaderParameter("seed", зерно);
        узел.AddChild(new MeshInstance3D
        {
            Name = "пламя", Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = пламя,
            Position = new Vector3(0, Зал.ЧАША_ВЕРХ - 0.11f, 0),
            CustomAabb = new Aabb(new Vector3(-2, -1, -2), new Vector3(4, 8, 4)),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        var о = new ШагиОгня { навык = ч.навык, пламя = пламя, угли = угли, зерно = зерно, ядро = new(ядро), тело = new(тело), край = new(край), корень = new(корень) };
        if (ч.навык == Навык.СМЕКАЛКА)
            узел.AddChild(о.искры = Искры());
        // свет — у всех, кроме кармана: «огонь не отбрасывает света»
        if (ч.навык != Навык.КАРМАН)
            узел.AddChild(о.свет = new OmniLight3D
            {
                LightColor = ч.навык == Навык.СМЕКАЛКА ? new Color("#ffcf6a") : new Color("#ff8a3c"),
                OmniRange = 7f, OmniAttenuation = 1.3f, Position = new Vector3(0, Зал.ЧАША_ВЕРХ + 0.5f, 0),
            });
        о.лампы = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = Vector2.One * (Зал.ЧАША_РАДИУС * 1.75f) },
            MaterialOverride = new ShaderMaterial { Shader = _шейдер_ламп ??= new Shader { Code = ЛАМПЫ } },
            Position = new Vector3(0, Зал.ЧАША_ВЕРХ - 0.03f, 0), Visible = false,
        };
        узел.AddChild(о.лампы);
        о.звук = Звуки.Точка(узел, "огонь_1", new Vector3(0, Зал.ЧАША_ВЕРХ, 0), -20f, 1.6f, 14f, петля: true);
        if (о.звук.Stream is { } поток)
            о.звук.Play((float)(поток.GetLength() * i / 4.0));
        о.угли_звук = Звуки.Точка(узел, "тление", new Vector3(0, Зал.ЧАША_ВЕРХ, 0), -20f, 1.4f, 10f, петля: true);
        if (о.угли_звук.Stream is { } тлеет)
            о.угли_звук.Play((float)(тлеет.GetLength() * i / 4.0));
        _огни.Add(о);

        // тело — не пройти сквозь; луч прицела видит область вокруг
        var тв = new StaticBody3D { Position = new Vector3(0, 0.5f, 0) };
        тв.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.5f, Height = 1f } });
        узел.AddChild(тв);
        _предметы.Add(Предмет.Вокруг(узел, new Aabb(new Vector3(-0.5f, 0, -0.5f), new Vector3(1f, 1.5f, 1f)), 0.12f, "чаша"));
    }

    private static Shader? _шейдер_пламени, _шейдер_ламп;
    private static StandardMaterial3D? _камень, _железо;
    internal static readonly BoxMesh УГОЛЬ = new() { Size = new Vector3(0.05f, 0.038f, 0.044f) };

    internal static StandardMaterial3D Текстура(string путь, float плитка, Color цвет, float шерох)
    {
        var м = new StandardMaterial3D { Uv1Triplanar = true, Uv1Scale = Vector3.One / плитка, AlbedoColor = цвет, Roughness = шерох };
        if (ResourceLoader.Exists(путь))
            м.AlbedoTexture = GD.Load<Texture2D>(путь);
        return м;
    }

    private static StandardMaterial3D Камень() => _камень ??= Текстура("res://модели/дом/дом_concrete.jpg", 0.5f, new Color("#8d7f76"), 1f);
    private static StandardMaterial3D Железо()
    {
        if (_железо is null)
        {
            _железо = Текстура("res://модели/мебель/stove_stove_iron.jpg", 0.4f, new Color("#c2b4aa"), 0.6f);
            _железо.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        }
        return _железо;
    }

    /// <summary>Чаша — тело вращения: ножка, брюхо, отогнутый край, нутро.</summary>
    private static ArrayMesh Чаша_меш()
    {
        float r = Зал.ЧАША_РАДИУС, в = Зал.ЧАША_ВЕРХ;
        var профиль = new[]
        {
            new Vector2(0.13f, в - 0.42f), new Vector2(0.16f, в - 0.36f), new Vector2(0.30f, в - 0.29f), new Vector2(r - 0.06f, в - 0.14f),
            new Vector2(r - 0.02f, в - 0.05f), new Vector2(r + 0.05f, в - 0.02f), new Vector2(r + 0.05f, в + 0.02f), new Vector2(r - 0.02f, в + 0.01f),
            new Vector2(r - 0.09f, в - 0.10f), new Vector2(0.22f, в - 0.19f), new Vector2(0f, в - 0.21f),
        };
        const int ДОЛЕЙ = 22;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 Т(int i, int j)
        {
            float а = Mathf.Tau * j / ДОЛЕЙ;
            // край мятый: чаша старая
            float мятый = i is >= 4 and <= 7 ? 1f + 0.018f * Mathf.Sin(а * 3f + 1f) + 0.012f * Mathf.Sin(а * 7f) : 1f;
            return new Vector3(Mathf.Cos(а) * профиль[i].X * мятый, профиль[i].Y, Mathf.Sin(а) * профиль[i].X * мятый);
        }
        for (int i = 0; i + 1 < профиль.Length; i++)
            for (int j = 0; j < ДОЛЕЙ; j++)
                foreach (var (a, b) in new[] { (i, j), (i + 1, j), (i + 1, j + 1), (i, j), (i + 1, j + 1), (i, j + 1) })
                    st.AddVertex(Т(a, b));
        st.GenerateNormals();
        return st.Commit();
    }

    private static StandardMaterial3D Точкой(Color цвет, float ярко = 1f) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = цвет * ярко,
        VertexColorUseAsAlbedo = true,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
    };

    private static CpuParticles3D Искры() => new()
    {
        Name = "искры",
        Amount = 26,
        Lifetime = 1.3f,
        Randomness = 1f,
        Mesh = new QuadMesh { Size = new Vector2(0.022f, 0.022f), Material = Точкой(new Color("#ffd95a")) },
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
        EmissionSphereRadius = 0.22f,
        Direction = Vector3.Up,
        Spread = 34f,
        InitialVelocityMin = 0.7f,
        InitialVelocityMax = 2.1f,
        Gravity = new Vector3(0, -0.7f, 0),
        Position = new Vector3(0, Зал.ЧАША_ВЕРХ, 0),
        LocalCoords = true,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    /// <summary>Огни — как в наследии. Сразу или разгораясь.</summary>
    public void Уровни(System.Func<Навык, int> уровень, bool сразу)
    {
        foreach (var о in _огни)
        {
            о.цель = уровень(о.навык);
            if (сразу)
                о.уровень = о.цель;
        }
    }

    /// <summary>Чаша вспыхивает — подношение или подарок.</summary>
    public void Вспыхнуть(Навык н)
    {
        foreach (var о in _огни)
            if (о.навык == н)
            {
                о.вспышка = 1f;
                if (о.звук?.GetParent() is Node3D узел)
                    Звуки.Точка(узел, "разгорается", new Vector3(0, Зал.ЧАША_ВЕРХ, 0), -7f, 4f).Play();
            }
    }

    /// <summary>Где жерло чаши — в осях мира.</summary>
    public Vector3 Жерло(int i) => GlobalPosition + _предметы[i].GetParent<Node3D>().Position + new Vector3(0, Зал.ЧАША_ВЕРХ - 0.05f, 0);

    /// <summary>Горсть углей летит в чашу: по одному, дугой. Последний упал —
    /// <paramref name="упал"/>.</summary>
    public void Бросить(Vector3 от, int чаша, int сколько, System.Action упал)
    {
        var куда = Жерло(чаша) - GlobalPosition;
        var м = Уголь_горит();
        for (int k = 0; k < сколько; k++)
        {
            var у = new MeshInstance3D { Mesh = УГОЛЬ, MaterialOverride = м, Visible = false };
            AddChild(у);
            _летят.Add(new Летит
            {
                что = у,
                от = от - GlobalPosition + new Vector3(_бросок.RandfRange(-0.04f, 0.04f), 0, _бросок.RandfRange(-0.04f, 0.04f)),
                к = куда + new Vector3(_бросок.RandfRange(-0.2f, 0.2f), 0, _бросок.RandfRange(-0.2f, 0.2f)),
                t = -k * 0.09f,
                длина = 0.5f + _бросок.RandfRange(-0.05f, 0.08f),
                упал = k == сколько - 1 ? упал : null,
            });
        }
    }

    internal static StandardMaterial3D Уголь_горит(float жар = 1.1f) => new()
    {
        AlbedoColor = new Color("#2a0f06"), Roughness = 1f, EmissionEnabled = true,
        Emission = new Color("#e8480f"), EmissionEnergyMultiplier = жар,
    };

    // ---------------------------------------------------------------- дверь

    /// <summary>Дверь без стены: модель автора, как у своей квартиры, и номер 12.</summary>
    private void Дверь_построить()
    {
        var узел = new Node3D { Name = "дверь_зала", Position = new Vector3(0, 0, Зал.ДВЕРЬ_Z), RotationDegrees = new Vector3(0, -90, 0) };
        AddChild(узел);
        const string МОДЕЛЬ = "res://модели/мебель/door.glb";
        if (ResourceLoader.Exists(МОДЕЛЬ) && GD.Load<PackedScene>(МОДЕЛЬ)?.Instantiate() is Node3D сцена)
            узел.AddChild(сцена);
        else
            узел.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.08f, 2.05f, 0.95f) }, MaterialOverride = Железо(), Position = new Vector3(0, 1.02f, 0),
            });
        AddChild(new Label3D
        {
            Text = "12", FontSize = 96, PixelSize = 0.0011f, Modulate = new Color("#d8c48a"), OutlineSize = 10,
            OutlineModulate = new Color("#1a1208"), Position = new Vector3(0, 1.78f, Зал.ДВЕРЬ_Z + 0.09f), DoubleSided = false,
        });
        var тв = new StaticBody3D { Position = new Vector3(0, 1.03f, Зал.ДВЕРЬ_Z) };
        тв.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.06f, 2.06f, 0.16f) } });
        AddChild(тв);
        Дверь = Предмет.Вокруг(this, new Aabb(new Vector3(-0.5f, 0, Зал.ДВЕРЬ_Z - 0.1f), new Vector3(1f, 2.05f, 0.2f)), 0.14f, "дверь_12");
        // над дверью — чуть света: иначе в темноте её не найти
        AddChild(new SpotLight3D
        {
            Position = new Vector3(0, 3.6f, Зал.ДВЕРЬ_Z + 2.2f), RotationDegrees = new Vector3(-48, 0, 0),
            LightColor = new Color("#e8d2a8"), LightEnergy = 1.5f, SpotRange = 6f, SpotAngle = 26f,
        });
    }

    // ----------------------------------------------------------------- глаз

    // Прореха в обугленной корке: рваные края, раскалённые трещины вокруг и цветок
    // лепестков в темноте разлома. Лицо складывают они (`ЛицоГлаза`).
    private const string ГЛАЗ = @"
shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled, cull_disabled, depth_draw_never;
uniform float t = 0.0;
uniform float pupil = 0.42;
uniform float lid = 1.0;
uniform vec2 gaze = vec2(0.0);
uniform float cracks = 0.35;
uniform float spikes = 0.0;
uniform float slit = 0.0;
uniform vec3 top = vec3(0.5, 0.0, 0.0);
uniform vec2 low = vec2(-0.46, 0.0);
uniform vec3 tint = vec3(0.8, 0.46, 0.18);
uniform float shake = 0.0;
const float BLADES = 11.0;
const float SPAN = 1.60;
const float IR = 0.46;
const float WIDE = 0.96;
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
	return mix(mix(h(i), h(i+vec2(1,0)), f.x), mix(h(i+vec2(0,1)), h(i+vec2(1,1)), f.x), f.y); }
float bend(float k, float x) { return k * (k >= 0.0 ? 0.28 - x * x : 0.36 - 0.8 * abs(x)); }
// до ближнего шва между обломками корки; z — свой номер обломка
vec3 shards(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	float a = 9.0, b = 9.0, id = 0.0;
	for (int y = -1; y <= 1; y++) { for (int x = -1; x <= 1; x++) {
		vec2 g = vec2(float(x), float(y));
		vec2 o = g + vec2(h(i + g), h(i + g + 37.0)) - f;
		float d = dot(o, o);
		if (d < a) { b = a; a = d; id = h(i + g + 11.0); } else if (d < b) { b = d; }
	} }
	return vec3(sqrt(b) - sqrt(a), sqrt(a), id);
}
void fragment() {
	vec2 p = (UV - 0.5) * 2.0 * SPAN;
	p.y = -p.y;
	p += shake * 0.012 * vec2(sin(t * 47.0), sin(t * 39.0 + 1.3));
	// края разлома: сходятся к углам и изломаны, как скол
	float narrow = pow(max(1.0 - p.x * p.x / (WIDE * WIDE), 0.0), 0.6);
	float chip = (abs(fract(p.x * 4.3 + 0.2) - 0.5) - 0.25) * 0.11 + (n(vec2(p.x * 13.0, 2.0)) - 0.5) * 0.07;
	float chip2 = (abs(fract(p.x * 3.7 + 0.6) - 0.5) - 0.25) * 0.11 + (n(vec2(p.x * 11.0, 9.0)) - 0.5) * 0.07;
	float yu = ((top.x + top.y * p.x + bend(top.z, p.x)) * lid + chip * min(lid, 1.0)) * narrow;
	float yl = ((low.x + bend(low.y, p.x)) * lid + chip2 * min(lid, 1.0)) * narrow;
	float out_y = max(p.y - yu, yl - p.y);
	float away = length(vec2(max(abs(p.x) - WIDE, 0.0), max(out_y, 0.0)));
	vec3 c = vec3(0.0);
	float alpha = 1.0;
	if (away <= 0.0) {
		// внутри — темнота, в ней тлеет
		float ember = n(p * 5.0 + vec2(0.0, -t * 0.22)) * n(p * 11.0 + vec2(3.0, -t * 0.35));
		c = mix(vec3(0.010, 0.003, 0.002), vec3(0.17, 0.020, 0.006), smoothstep(0.22, 0.62, ember));
		vec2 q = p - gaze;
		float r = length(q);
		float ang = atan(q.y, q.x);
		float a = (ang + (r / IR) * 1.15 + pupil * 1.6) / 6.2831853 * BLADES;
		float f = fract(a);
		float k = h(vec2(mod(floor(a), BLADES), 3.0));
		// каждый лепесток кончается сам: мягко или остриём
		float peak = 1.0 - abs(f - 0.5) * 2.0;
		float tip = IR * mix(0.86 + 0.16 * sqrt(peak), 0.70 + 0.50 * peak, spikes) * (0.95 + 0.10 * k + 0.02 * sin(t * 1.7 + k * 40.0));
		if (r < tip) {
			vec3 w = mix(tint * 0.16, tint * 0.62, 0.20 + 0.80 * f);
			w *= 0.70 + 0.30 * k;
			w *= 0.80 + 0.34 * n(vec2(a * 9.0, r * 16.0));
			w = mix(w, tint, smoothstep(0.10, 0.0, r - pupil * IR) * 0.80);
			w *= mix(1.0, 0.45, smoothstep(0.62, 1.0, r / tip));
			w *= mix(0.08, 1.0, smoothstep(0.0, 0.060, min(f, 1.0 - f) * r / IR * 1.4));
			c = w;
		}
		// зрачок: многоугольник, щель или звезда
		vec2 s = slit >= 0.0 ? vec2(q.x / (1.0 + 1.1 * slit), q.y * (1.0 + 2.2 * slit)) : vec2(q.x * (1.0 - 2.2 * slit), q.y / (1.0 - 1.1 * slit));
		float seg = 6.2831853 / BLADES;
		float b = mod(atan(s.y, s.x) + pupil * 1.6, seg) - seg * 0.5;
		float hole = pupil * IR * (1.0 + spikes * 0.45 * (1.0 - abs(b) / (seg * 0.5) * 2.0));
		if (length(s) * cos(b) / cos(seg * 0.5) < hole) { c = vec3(0.003, 0.002, 0.002); }
		// тень от верхнего края
		c *= mix(0.25, 1.0, smoothstep(0.0, 0.10, yu - p.y));
	} else {
		// корка: чёрные обломки, швы между ними раскалены тем дальше, чем сильнее чувство
		vec2 w = p * 3.6 + vec2(n(p * 3.0), n(p * 3.0 + 9.0)) * 0.7;
		vec3 v = shards(w);
		float reach = 0.10 + 0.62 * cracks;
		float near = clamp(1.0 - away / reach, 0.0, 1.0);
		float beat = 0.82 + 0.18 * sin(t * (1.6 + 5.0 * shake) - away * 7.0 + v.z * 5.0);
		float line = smoothstep(0.03 + 0.15 * near, 0.0, v.x) * near * beat;
		vec3 hot = mix(vec3(0.55, 0.06, 0.012), tint, near * near);
		c = vec3(0.020, 0.013, 0.012) * (0.5 + v.z) * smoothstep(0.75, 0.0, away);
		c = mix(c, hot, clamp(line * 1.5, 0.0, 1.0));
		// сам скол светится изнутри
		c = mix(mix(tint, vec3(1.0, 0.72, 0.36), 0.35), c, smoothstep(0.022, 0.036, away));
		alpha = max(smoothstep(0.80, 0.45, away), line);
	}
	// сомкнут — глаза нет, одна темнота
	c *= smoothstep(0.0, 0.25, lid);
	ALBEDO = c;
	ALPHA = alpha * smoothstep(0.0, 0.10, lid);
}";

    /// <summary>Тот же глаз — не в зале: в окне из сна, на стене коридора, на экране.
    /// Лицо неподвижно; двигать — `SetShaderParameter`.</summary>
    internal static ShaderMaterial Глаз_краска(Настроение н)
    {
        var м = new ShaderMaterial { Shader = new Shader { Code = ГЛАЗ } };
        Глаз_лицом(м, ЛицоГлаза.У(н));
        return м;
    }

    internal static void Глаз_лицом(ShaderMaterial м, ЛицоГлаза л)
    {
        м.SetShaderParameter("cracks", л.трещины);
        м.SetShaderParameter("spikes", л.шипы);
        м.SetShaderParameter("slit", л.щель);
        м.SetShaderParameter("top", new Vector3(л.верх, л.верх_крен, л.верх_излом));
        м.SetShaderParameter("low", new Vector2(л.низ, л.низ_излом));
        м.SetShaderParameter("tint", new Vector3(л.красный, л.зелёный, л.синий));
        м.SetShaderParameter("pupil", л.зрачок);
        м.SetShaderParameter("shake", л.дрожь);
        м.SetShaderParameter("gaze", new Vector2(л.вбок, л.ввысь) * ЛицоГлаза.ХОД);
    }

    private const float СВЕТ_ГЛАЗА = 5.5f;

    private void Глаз_построить()
    {
        _глаз = new ShaderMaterial { Shader = new Shader { Code = ГЛАЗ } };
        float r = Зал.ГЛАЗ_РАДИУС;
        var где = new Vector3(0, Зал.ГЛАЗ_Y, Зал.ГЛАЗ_Z);
        _глаз_меш = new MeshInstance3D
        {
            Name = "глаз", Mesh = new QuadMesh { Size = Vector2.One * r * 2f * ЛицоГлаза.РИСУНОК }, MaterialOverride = _глаз,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        // лицом вниз и к герою: лицо квада — +Z
        _глаз_меш.Transform = new Transform3D(Basis.LookingAt(где - new Vector3(0, 1.6f, 1.5f), Vector3.Up), где);
        AddChild(_глаз_меш);
        // от него и свет: тёплый, ровный, сверху
        _глаз_свет = new SpotLight3D
        {
            LightColor = new Color("#d9a86a"), LightEnergy = СВЕТ_ГЛАЗА, SpotRange = 34f, SpotAngle = 42f, SpotAttenuation = 0.6f,
        };
        _глаз_свет.Transform = new Transform3D(Basis.Identity, где).LookingAt(new Vector3(0, 0, 0.5f), Vector3.Up);
        AddChild(_глаз_свет);
    }

    /// <summary>Веки: открыт или сомкнут; <paramref name="сразу"/> — без хода.</summary>
    public void Глаз_открыт(bool да, bool сразу = false)
    {
        _веко_цель = да ? 1f : 0f;
        if (сразу)
            _веко = _веко_цель;
    }

    /// <summary>Моргнул — раз, коротко, и свет в зале моргнул с ним. Так он делает,
    /// только когда соврал.</summary>
    public void Моргнуть() => _моргает = 0f;

    private float _моргает = -1f;
    private const float МОРГАЕТ_СЕКУНД = 0.42f;

    /// <summary>Наводит резкость: зрачок сужается и отпускает.</summary>
    public void Резкость() => _резкость = 1.1f;

    /// <summary>Лицо сменилось: сперва прищур, потом новое — перемену видно, даже
    /// если смотрели на чашу.</summary>
    public void Лицо(Настроение н)
    {
        if (н == _настроение)
            return;
        _настроение = н;
        _прищур = 1f;
    }

    private Настроение _настроение = Настроение.ПОКОЙ;
    private readonly float[] _лицо = ЛицоГлаза.У(Настроение.ПОКОЙ).Числа(), _лицо_ход = new float[15];
    private float _прищур, _резкость, _свои_часы;

    /// <summary>После подарка огонь Физики — с холодным краем, как у кармана.</summary>
    public void Физика_и_карман(bool да)
    {
        foreach (var о in _огни)
            if (о.навык == Навык.ФИЗИКА)
                о.пламя.SetShaderParameter("edge", о.край = new Color(да ? "#46598c" : "#8f1c08"));
    }

    /// <summary>Отводит взгляд — «впервые».</summary>
    public void Отвести(bool да) => _отвёл = да;

    // ---------------------------------------------------------------- пепел

    private void Пепел_построить()
    {
        var проявление = new Gradient();
        проявление.SetColor(0, new Color(1, 1, 1, 0));
        проявление.SetColor(1, new Color(1, 1, 1, 0));
        проявление.AddPoint(0.12f, Colors.White);
        проявление.AddPoint(0.85f, Colors.White);
        var м = Точкой(new Color("#8d8279"));
        м.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        // у самых глаз хлопьев нет: вблизи они — квадраты в пол-экрана
        м.DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelAlpha;
        м.DistanceFadeMinDistance = 0.9f;
        м.DistanceFadeMaxDistance = 1.8f;
        _пепел = new CpuParticles3D
        {
            Name = "пепел", Amount = 420, Lifetime = 14f, Preprocess = 14f, Randomness = 0.4f,
            Mesh = new QuadMesh { Size = new Vector2(0.032f, 0.024f), Material = м },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(9, 0.4f, 9),
            Direction = Vector3.Down, Spread = 18f,
            InitialVelocityMin = 0.35f, InitialVelocityMax = 0.62f, Gravity = Vector3.Zero,
            ScaleAmountMin = 0.5f, ScaleAmountMax = 1.5f,
            AngularVelocityMin = -60, AngularVelocityMax = 60,
            ColorRamp = проявление,
            Position = new Vector3(0, 6.4f, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_пепел);
    }

    /// <summary>Тревога — пепел идёт снизу вверх; отстранение — в чашах лампы.</summary>
    public void Рассудок(bool пепел_вверх, bool лампы)
    {
        _лампы = лампы;
        if (пепел_вверх == _пепел_вверх)
            return;
        _пепел_вверх = пепел_вверх;
        _пепел.Direction = пепел_вверх ? Vector3.Up : Vector3.Down;
        _пепел.Position = new Vector3(0, пепел_вверх ? 0.05f : 6.4f, 0);
        _пепел.Restart();
    }

    // -------------------------------------------------------- коробок и мел

    private void Коробок_построить()
    {
        _коробок = Спички();
        _коробок.Position = new Vector3(Зал.КОРОБОК_X, 0.02f, Зал.КОРОБОК_Z);
        _коробок.RotationDegrees = new Vector3(0, 24, 0);
        _коробок.Visible = false;
        // на чёрном полу коробок иначе не найти
        _коробок.AddChild(new OmniLight3D { LightColor = new Color("#ffd9a0"), LightEnergy = 0.7f, OmniRange = 1.1f, Position = new Vector3(0, 0.45f, 0.1f) });
        AddChild(_коробок);
        Коробок = Предмет.Вокруг(_коробок, new Aabb(new Vector3(-0.05f, -0.02f, -0.04f), new Vector3(0.1f, 0.06f, 0.08f)), 0.34f, "коробок");
        Коробок.Активен = false;
    }

    /// <summary>Коробок спичек — на полу и в руке.</summary>
    internal static Node3D Спички()
    {
        var узел = new Node3D { Name = "спички" };
        void К(Vector3 размер, Vector3 где, string цвет) => узел.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = размер }, Position = где,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(цвет), Roughness = 0.95f },
        });
        К(new Vector3(0.100f, 0.030f, 0.064f), Vector3.Zero, "#b8935a");
        К(new Vector3(0.102f, 0.020f, 0.066f), Vector3.Zero, "#3a2418");         // тёрка по бокам
        К(new Vector3(0.086f, 0.032f, 0.050f), Vector3.Zero, "#a8382a");         // этикетка
        узел.AddChild(new Label3D
        {
            Text = "СПИЧКИ", FontSize = 40, PixelSize = 0.00042f, Modulate = new Color("#f0e2c0"), OutlineSize = 0,
            Position = new Vector3(0, 0.0166f, 0), RotationDegrees = new Vector3(-90, 0, 0),
        });
        return узел;
    }

    public void Коробок_лежит(bool да)
    {
        _коробок.Visible = да;
        Коробок.Активен = да;
    }

    private void Мел_построить()
    {
        _мел = new Node3D { Name = "мел", Position = new Vector3(Зал.МЕЛ_X, 0.012f, Зал.МЕЛ_Z), RotationDegrees = new Vector3(-90, 28, 0), Visible = false };
        // меловая надпись — двумя неровными слоями: рука, а не трафарет
        foreach (var (dx, dy, крен, сила) in new[] { (0f, 0f, 0f, 0.62f), (0.012f, -0.009f, 1.6f, 0.30f) })
            _мел.AddChild(new Label3D
            {
                Text = "ещё", FontSize = 120, PixelSize = 0.0052f, Modulate = new Color(0.86f, 0.84f, 0.80f, сила), OutlineSize = 0,
                Position = new Vector3(dx, dy, 0), RotationDegrees = new Vector3(0, 0, крен), Font = new SystemFont { FontNames = new[] { "Segoe Print", "Comic Sans MS" } },
            });
        AddChild(_мел);
    }

    public void Мел(bool да) => _мел.Visible = да;

    /// <summary>Подошёл ли герой к меловой надписи и смотрит ли на неё.</summary>
    public bool У_мела(Vector3 глаза, Vector3 взгляд)
    {
        var к = GlobalPosition + _мел.Position - глаза;
        return _мел.Visible && new Vector2(к.X, к.Z).Length() < 2.2f && к.Normalized().Dot(взгляд) > 0.88f;
    }

    // ----------------------------------------------------------------- кадр

    /// <summary>Время зала стоит или идёт.</summary>
    public void Время_идёт(bool да)
    {
        Время = да ? 1f : 0f;
        _пепел.SpeedScale = Время;
        foreach (var о in _огни)
        {
            if (о.искры is { } и)
                и.SpeedScale = Время;
            if (о.звук is { } з)
                з.StreamPaused = !да;
            if (о.угли_звук is { } у)
                у.StreamPaused = !да;
        }
        // и бездна молчит: слышно одного его
        if (_гул is { } г)
            г.StreamPaused = !да;
        foreach (var д in _души)
            д.StreamPaused = !да;
    }

    /// <summary>Кадр зала: огонь, пепел, угли в полёте — по времени зала; глаз —
    /// всегда. <paramref name="на"/> — где глаза героя.</summary>
    public void Кадр(float dt, Vector3 на)
    {
        float зал = dt * Время;
        _часы += зал;
        Врата_кадр(dt);
        foreach (var о in _огни)
        {
            о.уровень = Mathf.MoveToward(о.уровень, о.цель, зал * 0.75f);
            о.вспышка = Mathf.MoveToward(о.вспышка, 0f, зал * 0.7f);
            var г = Зал.Горит(о.навык, о.уровень);
            float всп = о.вспышка * о.вспышка;
            о.пламя.SetShaderParameter("t", _часы);
            о.пламя.SetShaderParameter("size", new Vector2(г.ширина * (1f + 0.35f * всп), г.высота * (1f + 0.5f * всп) + 0.5f * всп));
            float мерцает = 0.86f + 0.10f * Mathf.Sin(_часы * 9.1f + о.зерно) + 0.06f * Mathf.Sin(_часы * 23.7f + о.зерно * 2f);
            о.угли.EmissionEnergyMultiplier = (1f - 0.8f * _остыло) * (1.0f + 0.3f * о.уровень + всп) * мерцает;
            if (о.свет is { } с)
            {
                с.LightEnergy = (1f - 0.45f * _остыло) * (г.свет + 1.6f * всп) * мерцает;
                с.Position = new Vector3(0, Зал.ЧАША_ВЕРХ + 0.25f + г.высота * 0.45f, 0);
            }
            if (о.искры is { } и)
                и.Emitting = о.уровень >= 0.9f;
            if (о.звук is { } з)
                з.VolumeDb = -24f + 2.6f * о.уровень + 6f * всп - 14f * Зал.Тлеет(о.уровень) * Зал.Тлеет(о.уровень);
            if (о.угли_звук is { } тлеет)
                тлеет.VolumeDb = -11f + Mathf.LinearToDb(Mathf.Max(Зал.Тлеет(о.уровень), 0.001f));
            // лампы в чаше — недолго: раз в девять секунд на полсекунды
            float миг = _лампы ? Mathf.PosMod(_часы + о.зерно, 9f) : 9f;
            о.лампы.Visible = миг < 0.55f;
            if (о.лампы.Visible)
                ((ShaderMaterial)о.лампы.MaterialOverride).SetShaderParameter("show", 0.85f);
        }
        for (int i = _летят.Count - 1; i >= 0; i--)
        {
            var л = _летят[i];
            л.t += зал;
            if (л.t < 0f)
                continue;
            float д = Mathf.Min(л.t / л.длина, 1f);
            л.что.Visible = true;
            л.что.Position = л.от.Lerp(л.к, д) + Vector3.Up * (0.55f * 4f * д * (1f - д));
            л.что.Rotation = new Vector3(л.t * 9f, л.t * 6f, 0);
            if (д < 1f)
                continue;
            л.что.QueueFree();
            _летят.RemoveAt(i);
            л.упал?.Invoke();
        }
        Остров_кадр(зал);
        Концы_кадр(dt);
        Глаз_кадр(dt, на);
    }

    private void Глаз_кадр(float dt, Vector3 на)
    {
        _веко = Mathf.MoveToward(_веко, _веко_цель, dt * 0.8f);
        float веко = _веко;
        if (_моргает >= 0f)
        {
            _моргает += dt;
            float м = _моргает / МОРГАЕТ_СЕКУНД;    // закрыл быстро, открыл медленнее
            веко *= м >= 1f ? 1f : м < 0.35f ? 1f - м / 0.35f : (м - 0.35f) / 0.65f;
            if (м >= 1f)
                _моргает = -1f;
        }
        _свои_часы += dt;                           // время зала стоит, а он — нет
        // лицо: каждое число — на своей пружине, чуть проскакивает и садится
        var цели = ЛицоГлаза.У(_настроение).Числа();
        int шагов = Mathf.CeilToInt(Mathf.Min(dt, 0.1f) / 0.017f);
        float ш = Mathf.Min(dt, 0.1f) / Mathf.Max(шагов, 1);
        for (int к = 0; к < шагов; к++)
            for (int i = 0; i < _лицо.Length; i++)
            {
                _лицо_ход[i] += ((цели[i] - _лицо[i]) * 95f - _лицо_ход[i] * 13f) * ш;
                _лицо[i] += _лицо_ход[i] * ш;
            }
        var л_ = ЛицоГлаза.Из(_лицо);
        _прищур = Mathf.MoveToward(_прищур, 0f, dt * 3.2f);
        _резкость = Mathf.MoveToward(_резкость, 0f, dt);
        // зрачок — рывками, как лепестки диафрагмы, около того, что просит лицо
        if ((_зрачок_ждёт -= dt) <= 0f)
        {
            _зрачок_цель = _бросок.RandfRange(-0.04f, 0.04f);
            _зрачок_ждёт = _бросок.RandfRange(1.2f, 3.5f);
        }
        float зрачок_цель = _резкость > 0f ? 0.16f : Mathf.Clamp(л_.зрачок + _зрачок_цель, 0.10f, 0.70f);
        _зрачок = Mathf.MoveToward(_зрачок, зрачок_цель, dt * 0.9f);
        // взгляд — за героем, скачком, когда тот ушёл с точки
        var л = _глаз_меш.GlobalTransform.AffineInverse() * на;
        var цель = _отвёл ? new Vector2(0.95f, 0.55f) : new Vector2(Mathf.Clamp(л.X / 9f, -1f, 1f), Mathf.Clamp(л.Y / 9f, -1f, 1f));
        if ((цель - _взгляд_цель).Length() > 0.07f)
            _взгляд_цель = цель;
        _взгляд = _взгляд.Lerp(_взгляд_цель, 1f - Mathf.Exp(-(_отвёл ? 1.6f : 11f) * dt));
        _глаз.SetShaderParameter("t", _свои_часы);
        float сжат = 0.45f * _прищур;
        _глаз.SetShaderParameter("cracks", Mathf.Clamp(л_.трещины + 0.35f * _прищур, 0f, 1.15f));   // перемена — вспышкой по швам
        _глаз.SetShaderParameter("spikes", Mathf.Clamp(л_.шипы, 0f, 1f));
        _глаз.SetShaderParameter("slit", Mathf.Clamp(л_.щель, -1f, 1f));
        _глаз.SetShaderParameter("top", new Vector3(Mathf.Lerp(л_.верх, 0.05f, сжат), л_.верх_крен, л_.верх_излом));
        _глаз.SetShaderParameter("low", new Vector2(Mathf.Lerp(л_.низ, -0.12f, сжат), л_.низ_излом));
        var цвет = new Vector3(л_.красный, л_.зелёный, л_.синий);
        _глаз.SetShaderParameter("tint", цвет);
        _глаз.SetShaderParameter("shake", Mathf.Clamp(л_.дрожь, 0f, 1f));
        _глаз.SetShaderParameter("pupil", _зрачок);
        _глаз.SetShaderParameter("lid", веко);
        _глаз.SetShaderParameter("gaze", (_взгляд + new Vector2(л_.вбок, л_.ввысь)).LimitLength(1.1f) * ЛицоГлаза.ХОД);
        // и свет в зале — его цвета: злится — краснеет всё
        _глаз_свет.LightColor = new Color(0.55f + 0.38f * л_.красный, 0.30f + 0.62f * л_.зелёный, 0.16f + 0.95f * л_.синий);
        _глаз_свет.LightEnergy = СВЕТ_ГЛАЗА * веко;
    }

    private const float ГУЛ = -13f;

    /// <summary>Глаз говорит — бездна притихает: слушает и она.</summary>
    public void Говорит(bool да)
    {
        if (_гул is { } г)
            г.VolumeDb = Mathf.MoveToward(г.VolumeDb, да ? ГУЛ - 7f : ГУЛ, 0.35f);
    }

    /// <summary>Зал не виден и не слышен, но пол на месте: герой ещё стоит на нём.</summary>
    public void Погасить()
    {
        Visible = false;
        _гул?.Stop();
        foreach (var о in _огни)
        {
            о.звук?.Stop();
            о.угли_звук?.Stop();
        }
        foreach (var д in _души)
            д.Stop();
    }

    /// <summary>Проба: что где горит и что с глазом.</summary>
    public string Сейчас()
        => string.Join(", ", _огни.Select(о => $"{Навыки.Имя(о.навык)} {о.уровень:0.0}/{о.цель:0}"))
           + $"; голоса внизу {_слышно:0.00}; лицо {_настроение}, веко {_веко:0.00}, зрачок {_зрачок:0.00}, взгляд {_взгляд.X:0.00} {_взгляд.Y:0.00}, время {Время:0}, летит {_летят.Count}, коробок {_коробок.Visible}, мел {_мел.Visible}";
}
