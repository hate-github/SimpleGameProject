// Зал — остров над бездной (23.12.2026, просьба автора: «сама локация — типа
// парящего острова», «подходишь к краю и слышишь голоса, чьи-то души»).
//
// Верх — тот же чёрный пол в пепле, только край обломан (`Дом.Экран.Зал.Край` —
// по нему же ходит герой) и тлеет по швам. Снизу — скала клином. Под островом
// далеко — бездна: тьма, в которой ворочается жар; из неё поднимаются искры
// и бледные огоньки — души. Вокруг висят обломки, а дальше — другие острова: у каждого
// свой огонь и своя дверь. Чьи они, никто не говорит.
//
// Голоса — двумя источниками под обрывом по обе стороны от героя: чем ближе
// к краю, тем слышнее (`Зал.Голоса_внизу`), а стоя у края, слышно, что шепчут
// и слева, и справа.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Зал3D
{
    private readonly List<AudioStreamPlayer3D> _души = new();
    private readonly List<(Node3D что, Vector3 где, float фаза, float ход)> _висят = new();
    private readonly List<ShaderMaterial> _дальние_огни = new();
    private ShaderMaterial _бездна = null!;
    private CpuParticles3D _искры_снизу = null!;
    private readonly List<(Node3D что, ShaderMaterial м, float угол, float r, float фаза, float рост)> _огоньки = new();
    private float _слышно;

    /// <summary>Дно, которого нет: на этой глубине видно жар.</summary>
    private const float ГЛУБИНА = -28f;

    private const string СКАЛА = @"
shader_type spatial;
render_mode cull_disabled;
uniform vec3 here = vec3(0.0);
varying vec3 w;
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
	return mix(mix(h(i), h(i+vec2(1,0)), f.x), mix(h(i+vec2(0,1)), h(i+vec2(1,1)), f.x), f.y); }
float seam(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	float a = 9.0, b = 9.0;
	for (int y = -1; y <= 1; y++) { for (int x = -1; x <= 1; x++) {
		vec2 g = vec2(float(x), float(y));
		vec2 o = g + vec2(h(i + g), h(i + g + 37.0)) - f;
		float d = dot(o, o);
		if (d < a) { b = a; a = d; } else if (d < b) { b = d; }
	} }
	return sqrt(b) - sqrt(a);
}
void vertex() { w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz - here; }
void fragment() {
	// UV.x: 0 — середина, 1 — обрыв, дальше — вниз по скале
	vec3 c;
	if (UV.x <= 1.0) {
		float big = n(w.xz * 0.55) * 0.6 + n(w.xz * 1.7) * 0.4;
		float ash = smoothstep(0.42, 0.72, big + (n(w.xz * 9.0) - 0.5) * 0.28);
		float speck = step(0.986, h(floor(w.xz * 60.0)));
		c = mix(vec3(0.020, 0.016, 0.014), vec3(0.115, 0.100, 0.090), ash) + speck * vec3(0.16, 0.15, 0.14);
		// у обрыва пол растрескан, и в швах тлеет
		float near = smoothstep(0.80, 1.0, UV.x);
		float line = smoothstep(0.02 + 0.10 * near, 0.0, seam(w.xz * 1.15)) * near;
		EMISSION = mix(vec3(0.45, 0.05, 0.01), vec3(1.0, 0.34, 0.07), near * near) * line * 1.3;
	} else {
		float layer = n(vec2(w.x + w.z, w.y * 3.0) * 0.9) * 0.6 + n(vec2(w.x - w.z, w.y * 8.0)) * 0.4;
		c = mix(vec3(0.030, 0.022, 0.019), vec3(0.150, 0.110, 0.090), step(0.52, layer));
		// снизу его подсвечивает бездна
		EMISSION = vec3(0.20, 0.032, 0.008) * smoothstep(1.05, 1.9, UV.x) * (0.4 + 0.6 * layer);
	}
	ALBEDO = c;
	ROUGHNESS = 0.96;
}";

    // Бездна: далеко внизу ворочается жар — три ровных цвета, как у огня в чашах.
    private const string БЕЗДНА = @"
shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, cull_disabled, depth_draw_never;
uniform float t = 0.0;
uniform float far = 57.0;
varying vec2 at;
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
	return mix(mix(h(i), h(i+vec2(1,0)), f.x), mix(h(i+vec2(0,1)), h(i+vec2(1,1)), f.x), f.y); }
float fbm(vec2 p) { return n(p) * 0.55 + n(p * 2.1 + 5.0) * 0.30 + n(p * 4.3 + 9.0) * 0.15; }
void vertex() { at = VERTEX.xz; }
void fragment() {
	vec2 q = at * 0.045;
	vec2 warp = vec2(fbm(q + vec2(0.0, t * 0.020)), fbm(q + vec2(4.0, -t * 0.016)));
	float v = abs(fbm(q * 1.3 + warp * 2.2 + t * 0.010) - 0.5) * 2.0;
	// дальше глаза не видят (`Camera3D.Far`): жар тонет в темноте раньше, чем обрежется
	float r = length(VERTEX);
	vec3 c = vec3(0.012, 0.004, 0.003);
	if (v < 0.20) { c = vec3(0.090, 0.012, 0.004); }
	if (v < 0.095) { c = vec3(0.330, 0.045, 0.008); }
	if (v < 0.035) { c = vec3(0.850, 0.230, 0.040); }
	ALBEDO = c;
	ALPHA = smoothstep(far, far * 0.52, r);
}";

    /// <summary>Скала: сверху круг с обломанным краем, снизу клин.
    /// <paramref name="край"/> — радиус по углу.</summary>
    private static ArrayMesh Скала_меш(System.Func<float, float> край, float глубина, ulong зерно, int долей)
    {
        var бросок = new RandomNumberGenerator { Seed = зерно };
        // доля радиуса, доля глубины, разброс
        var кольца = new (float r, float вниз, float мнёт)[]
        {
            (0f, 0f, 0f), (0.3f, 0f, 0f), (0.6f, 0f, 0f), (0.8f, 0f, 0f), (0.95f, 0f, 0f), (1f, 0.012f, 0.012f),
            (0.97f, 0.06f, 0.05f), (0.88f, 0.15f, 0.10f), (0.74f, 0.29f, 0.13f), (0.56f, 0.46f, 0.15f), (0.34f, 0.68f, 0.14f), (0.10f, 0.9f, 0.05f), (0f, 1f, 0f),
        };
        int верх = 5;
        var т = new Vector3[кольца.Length, долей];
        for (int i = 0; i < кольца.Length; i++)
            for (int j = 0; j < долей; j++)
            {
                float а = Mathf.Tau * j / долей, r = край(а) * (кольца[i].r + бросок.RandfRange(-1f, 1f) * кольца[i].мнёт);
                float y = -глубина * (кольца[i].вниз + (i > верх ? бросок.RandfRange(-0.4f, 0.4f) * кольца[i].мнёт : бросок.Randf() * кольца[i].мнёт));
                т[i, j] = new Vector3(Mathf.Cos(а) * r, y, Mathf.Sin(а) * r);
            }
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetSmoothGroup(uint.MaxValue);           // грани, а не галька: сколото
        float Доля(int i) => i <= верх ? кольца[i].r : 1f + кольца[i].вниз + 0.001f;
        for (int i = 0; i + 1 < кольца.Length; i++)
            for (int j = 0; j < долей; j++)
            {
                int k = (j + 1) % долей;
                foreach (var (a, b) in new[] { (i, j), (i + 1, j), (i + 1, k), (i, j), (i + 1, k), (i, k) })
                {
                    st.SetUV(new Vector2(i == верх ? Mathf.Max(Доля(a), 1.001f) : Доля(a), 0f));
                    st.AddVertex(т[a, b]);
                }
            }
        st.GenerateNormals();
        return st.Commit();
    }

    private void Остров_построить()
    {
        var скала = new ShaderMaterial { Shader = new Shader { Code = СКАЛА } };
        скала.SetShaderParameter("here", ГДЕ);
        AddChild(new MeshInstance3D { Name = "остров", Mesh = Скала_меш(Зал.Край, 11f, 5, 72), MaterialOverride = скала });
        // под ногами — ровная плита: за обрыв не пускает правило, а не форма
        var тело = new StaticBody3D { Name = "пол_зала" };
        тело.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(24, 1, 24) }, Position = new Vector3(0, -0.5f, 0) });
        Поверхность.Пометить(тело, Поверхность.БЕТОН);
        AddChild(тело);

        _бездна = new ShaderMaterial { Shader = new Shader { Code = БЕЗДНА }, RenderPriority = -2 };
        AddChild(new MeshInstance3D
        {
            Name = "бездна", Mesh = new PlaneMesh { Size = Vector2.One * 220f }, MaterialOverride = _бездна,
            Position = new Vector3(0, ГЛУБИНА, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        _бросок.Seed = 77;
        // обломки у самого края: оторвались, но не упали
        for (int k = 0; k < 24; k++)
        {
            float а = Mathf.Tau * k / 24f + _бросок.RandfRange(-0.1f, 0.1f), r = _бросок.RandfRange(0.12f, 0.5f);
            float дальше = _бросок.RandfRange(0.5f, 3.4f);
            ulong зерно = (ulong)(100 + k);
            Висит(new MeshInstance3D { Mesh = Скала_меш(_ => r, r * 1.9f, зерно, 7), MaterialOverride = скала },
                  На_круге(а, Зал.Край(а) + r + дальше, _бросок.RandfRange(-1.8f, 0.35f)), 0.10f, _бросок.RandfRange(0f, 360f));
        }
        // другие острова: у каждого свой огонь и своя дверь
        foreach (var (x, y, z, r) in new[]
                 {
                     (-25f, -5f, -15f, 3.4f), (28f, -8f, -12f, 4.0f), (-36f, 3f, 5f, 3.2f), (25f, 3.5f, 14f, 2.8f), (-15f, -11f, 25f, 4.2f),
                     (7f, -7f, 34f, 3.6f), (43f, -1f, -27f, 3.6f), (-41f, -9f, -34f, 4.4f), (14f, -17f, -40f, 4.8f),
                 })
            Чужой_остров(new Vector3(x, y, z), r, скала);

        _искры_снизу = Поднимается("искры_снизу", 90, 11f, new Vector2(0.05f, 0.05f), new Color("#ff8a2e"), 1.0f, 2.4f);
        for (int k = 0; k < 16; k++)
            Огонёк(Mathf.Tau * k / 16f + _бросок.RandfRange(-0.15f, 0.15f));

        _души.Add(Звуки.Точка(this, "души_шёпот", new Vector3(0, -2.5f, 9f), -60f, 5f, 30f, петля: true));
        _души.Add(Звуки.Точка(this, "души_стон", new Vector3(0, -2.5f, 9f), -60f, 5f, 30f, петля: true));
        foreach (var д in _души)
            д.Play();
    }

    private static Vector3 На_круге(float угол, float r, float y) => new(Mathf.Cos(угол) * r, y, Mathf.Sin(угол) * r);

    private void Висит(Node3D что, Vector3 где, float ход, float рыск)
    {
        что.Position = где;
        что.RotationDegrees = new Vector3(0, рыск, 0);
        AddChild(что);
        _висят.Add((что, где, _бросок.RandfRange(0f, Mathf.Tau), ход));
    }

    private static Shader? _шейдер_дальнего;

    private void Чужой_остров(Vector3 где, float r, ShaderMaterial скала)
    {
        float фаза = _бросок.RandfRange(0f, 6f);
        var узел = new Node3D { Name = "чужой_остров" };
        узел.AddChild(new MeshInstance3D
        {
            Mesh = Скала_меш(а => r * (1f + 0.12f * Mathf.Sin(3 * а + фаза) + 0.08f * Mathf.Sin(7 * а + фаза * 2f)), r * 1.7f, (ulong)(r * 1000), 22),
            MaterialOverride = скала,
        });
        // дверь без стены — такая же, как своя, только издали
        foreach (var (размер, место, цвет) in new[]
                 {
                     (new Vector3(1.02f, 2.10f, 0.10f), new Vector3(0, 1.05f, -r * 0.45f), "#2a1a12"),
                     (new Vector3(0.84f, 1.98f, 0.14f), new Vector3(0, 1.00f, -r * 0.45f), "#6b3d28"),
                 })
            узел.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = размер }, Position = место,
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(цвет), Roughness = 1f },
            });
        // и огонь: тот же язык пламени, но туман его не гасит — иначе его не видно
        var огонь = new ShaderMaterial { Shader = _шейдер_дальнего ??= new Shader { Code = ПЛАМЯ.Replace("render_mode unshaded,", "render_mode unshaded, fog_disabled,") } };
        огонь.SetShaderParameter("size", new Vector2(0.55f, _бросок.RandfRange(0.7f, 1.5f)));
        огонь.SetShaderParameter("seed", фаза);
        _дальние_огни.Add(огонь);
        узел.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = огонь, Position = new Vector3(r * 0.25f, 0.35f, r * 0.2f),
            CustomAabb = new Aabb(new Vector3(-2, -1, -2), new Vector3(4, 5, 4)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        узел.AddChild(new OmniLight3D { LightColor = new Color("#ff8a3c"), LightEnergy = 3f, OmniRange = r * 2.2f, Position = new Vector3(r * 0.25f, 1.2f, r * 0.2f) });
        Висит(узел, где, 0.5f, _бросок.RandfRange(0f, 360f));
    }

    /// <summary>Душа: бледный язык пламени без чаши, всплывает из бездны и гаснет.</summary>
    private void Огонёк(float угол)
    {
        var м = new ShaderMaterial { Shader = _шейдер_дальнего };
        м.SetShaderParameter("core", new Color("#e8f0f4"));
        м.SetShaderParameter("mid", new Color("#8fa3b4"));
        м.SetShaderParameter("edge", new Color("#2f3a4a"));
        м.SetShaderParameter("root", new Color("#2f3a4a"));
        м.SetShaderParameter("calm", 0.75f);
        м.SetShaderParameter("seed", _бросок.RandfRange(0f, 20f));
        м.SetShaderParameter("size", Vector2.Zero);
        var что = new MeshInstance3D
        {
            Name = "душа", Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = м,
            CustomAabb = new Aabb(new Vector3(-2, -1, -2), new Vector3(4, 5, 4)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(что);
        _огоньки.Add((что, м, угол, _бросок.RandfRange(10.2f, 19f), _бросок.Randf(), _бросок.RandfRange(0.55f, 1.15f)));
    }

    /// <summary>Сколько секунд душа всплывает.</summary>
    private const float ВСПЛЫВАЕТ = 26f;

    private void Огоньки_кадр()
    {
        foreach (var (что, м, угол, r, фаза, рост) in _огоньки)
        {
            float д = Mathf.PosMod(_часы / ВСПЛЫВАЕТ + фаза, 1f), сила = Mathf.Sin(Mathf.Pi * д);
            что.Position = На_круге(угол + 0.35f * Mathf.Sin(_часы * 0.13f + фаза * 9f), r, Mathf.Lerp(-19f, 6f, д));
            м.SetShaderParameter("t", _часы);
            м.SetShaderParameter("size", new Vector2(0.36f, 1f) * (рост * Mathf.Sqrt(сила)));
        }
    }

    /// <summary>То, что поднимается из бездны вокруг острова.</summary>
    private CpuParticles3D Поднимается(string имя, int сколько, float живёт, Vector2 размер, Color цвет, float от, float до)
    {
        var проявление = new Gradient();
        проявление.SetColor(0, new Color(1, 1, 1, 0));
        проявление.SetColor(1, new Color(1, 1, 1, 0));
        проявление.AddPoint(0.25f, Colors.White);
        проявление.AddPoint(0.6f, Colors.White);
        var м = Точкой(цвет);
        м.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        var ч = new CpuParticles3D
        {
            Name = имя, Amount = сколько, Lifetime = живёт, Preprocess = живёт, Randomness = 0.5f,
            Mesh = new QuadMesh { Size = размер, Material = м },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingHeight = 5f,
            EmissionRingRadius = 24f, EmissionRingInnerRadius = 10.5f,
            Direction = Vector3.Up, Spread = 8f, Gravity = Vector3.Zero,
            InitialVelocityMin = от, InitialVelocityMax = до, ScaleAmountMin = 0.6f, ScaleAmountMax = 1.6f,
            ColorRamp = проявление, Position = new Vector3(0, -11f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(ч);
        return ч;
    }

    private void Остров_кадр(float зал)
    {
        _бездна.SetShaderParameter("t", _часы);
        foreach (var о in _дальние_огни)
            о.SetShaderParameter("t", _часы);
        _искры_снизу.SpeedScale = Время;
        if (зал <= 0f)
            return;                             // время стоит — висят и они
        Огоньки_кадр();
        foreach (var (что, где, фаза, ход) in _висят)
        {
            что.Position = где + Vector3.Up * (Mathf.Sin(_часы * 0.45f + фаза) * ход);
            что.RotateY(зал * 0.03f * (фаза - 3f) / 3f);
        }
    }

    /// <summary>Голоса внизу: насколько слышно и где стоит герой.</summary>
    public void Души(float слышно, float x, float z, float dt)
    {
        _слышно = Mathf.MoveToward(_слышно, слышно, dt * 0.9f);
        float а = Mathf.Atan2(z, x), дб = Mathf.LinearToDb(Mathf.Max(_слышно, 0.0005f));
        for (int i = 0; i < _души.Count; i++)
        {
            // по обе стороны от героя, под обрывом, и бродят
            float где = а + (i == 0 ? -0.35f : 0.35f) + 0.25f * Mathf.Sin(_часы * (0.21f + 0.09f * i) + i * 2f);
            _души[i].Position = На_круге(где, Зал.Край(где) + 1.2f, -2.2f);
            _души[i].VolumeDb = (i == 0 ? -3f : -6f) + дб;
        }
    }
}
