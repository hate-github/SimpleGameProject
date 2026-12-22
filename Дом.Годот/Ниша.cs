// Что за дверцей ячейки (23.12.2026, черновик сюжета автора: «дверца открывается
// без скрипа. внутри не полка. внутри рубильник»). Стена подвала сплошная —
// здание одной сеткой, — и дыры за дверцей нет: ниша рисуется «в глубину»
// шейдером. Детали стоят за стеной по-настоящему, а видны только сквозь проём:
// луч взгляда, что прошёл мимо него, отбрасывается, глубина пишется в плоскости
// дверцы — ладонь и сама дверца заслоняют нишу, как заслоняли бы дыру.

using Godot;

namespace Дом.Годот;

public partial class Ниша : Node3D
{
    public const float ШИРЕ = 0.5f, ВЫШЕ = 0.6f, ГЛУБЖЕ = 0.36f;

    private const string ШЕЙДЕР = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;
uniform vec3 paint : source_color = vec3(0.3);
uniform float emit = 0.0;
uniform float bulb = 1.0;
uniform vec3 bulb_at = vec3(0.0);
uniform vec2 opening = vec2(0.25, 0.3);
uniform mat4 niche;
uniform mat4 niche_inv;
varying vec3 at;
varying vec3 facing;
void vertex() {
	at = (niche_inv * MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	facing = mat3(niche_inv) * mat3(MODEL_MATRIX) * NORMAL;
}
void fragment() {
	vec3 eye = (niche_inv * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
	float t = eye.z / (eye.z - at.z);
	vec2 hit = eye.xy + (at.xy - eye.xy) * t;
	if (eye.z <= 0.0 || abs(hit.x) > opening.x || abs(hit.y) > opening.y) discard;
	vec4 clip = PROJECTION_MATRIX * VIEW_MATRIX * niche * vec4(hit, 0.014 + 0.024 * at.z, 1.0);
	DEPTH = clip.z / clip.w;
	vec3 l = bulb_at - at;
	float d = length(l);
	vec3 n = normalize(facing);
	if (dot(n, eye - at) < 0.0) n = -n;
	float lit = max(dot(n, l / max(d, 0.001)), 0.0) * 0.55 / (0.12 + d * d * 7.0);
	ALBEDO = paint * (0.045 + bulb * lit) + paint * emit * (0.12 + bulb);
}";

    private const float СВЕТ = 0.28f;
    private static Shader? _шейдер;
    private readonly List<ShaderMaterial> _краски = new();
    private Node3D _рычаг = null!;
    private OmniLight3D _свет = null!;
    private AudioStreamPlayer3D? _гул;
    private float _вниз, _куда, _моргнёт = -1f, _t;
    private static readonly Vector3 ЛАМПОЧКА = new(0, 0.225f, -0.15f);

    /// <summary>Горит ли лампочка: рубильник вниз — гаснет и она.</summary>
    public bool Горит { get; private set; } = true;
    public bool Дёрнут => _куда > 0f;

    private ShaderMaterial Краска(string цвет, float светит = 0f)
    {
        var м = new ShaderMaterial { Shader = _шейдер ??= new Shader { Code = ШЕЙДЕР } };
        м.SetShaderParameter("paint", new Color(цвет));
        м.SetShaderParameter("emit", светит);
        м.SetShaderParameter("bulb_at", ЛАМПОЧКА);
        м.SetShaderParameter("opening", new Vector2(ШИРЕ / 2 - 0.004f, ВЫШЕ / 2 - 0.004f));
        _краски.Add(м);
        return м;
    }

    public override void _Ready()
    {
        var стена = Краска("#6f7a70");
        var эбонит = Краска("#1f1d1c");
        var медь = Краска("#c98a4b");
        var красное = Краска("#c23a26");
        var провод = Краска("#2c2a2b");
        MeshInstance3D Брус(Vector3 размер, Vector3 где, ShaderMaterial м, Node3D? куда = null)
        {
            var б = new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = м,
                                         CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            (куда ?? this).AddChild(б);
            return б;
        }
        const float Т = 0.02f;
        Брус(new(ШИРЕ, ВЫШЕ, Т), new(0, 0, -ГЛУБЖЕ - Т / 2), стена);
        Брус(new(Т, ВЫШЕ, ГЛУБЖЕ), new(-ШИРЕ / 2 - Т / 2 + 0.002f, 0, -ГЛУБЖЕ / 2), стена);
        Брус(new(Т, ВЫШЕ, ГЛУБЖЕ), new(ШИРЕ / 2 + Т / 2 - 0.002f, 0, -ГЛУБЖЕ / 2), стена);
        Брус(new(ШИРЕ, Т, ГЛУБЖЕ), new(0, -ВЫШЕ / 2 - Т / 2 + 0.002f, -ГЛУБЖЕ / 2), стена);
        Брус(new(ШИРЕ, Т, ГЛУБЖЕ), new(0, ВЫШЕ / 2 + Т / 2 - 0.002f, -ГЛУБЖЕ / 2), стена);
        // щиток, губки, провода вверх и вниз
        Брус(new(0.26f, 0.34f, 0.025f), new(0, -0.05f, -ГЛУБЖЕ + 0.0125f), эбонит);
        foreach (int s in new[] { -1, 1 })
        {
            Брус(new(0.03f, 0.05f, 0.05f), new(s * 0.055f, 0.06f, -ГЛУБЖЕ + 0.05f), медь);
            Брус(new(0.03f, 0.04f, 0.05f), new(s * 0.055f, -0.09f, -ГЛУБЖЕ + 0.05f), медь);
            Брус(new(0.022f, 0.2f, 0.022f), new(s * 0.055f, 0.2f, -ГЛУБЖЕ + 0.02f), провод);
            Брус(new(0.022f, 0.12f, 0.022f), new(s * 0.055f, -0.25f, -ГЛУБЖЕ + 0.02f), провод);
            Брус(new(0.012f, 0.012f, 0.006f), new(s * 0.11f, 0.1f, -ГЛУБЖЕ + 0.028f), медь);
            Брус(new(0.012f, 0.012f, 0.006f), new(s * 0.11f, -0.2f, -ГЛУБЖЕ + 0.028f), медь);
        }
        // рычаг: два ножа на оси внизу, перекладина и красная ручка
        AddChild(_рычаг = new Node3D { Position = new(0, -0.09f, -ГЛУБЖЕ + 0.065f) });
        foreach (int s in new[] { -1, 1 })
            Брус(new(0.012f, 0.18f, 0.022f), new(s * 0.055f, 0.09f, 0), медь, _рычаг);
        Брус(new(0.15f, 0.022f, 0.026f), new(0, 0.175f, 0), эбонит, _рычаг);
        Брус(new(0.032f, 0.09f, 0.032f), new(0, 0.225f, 0.004f), красное, _рычаг);
        // лампочка на проводе
        Брус(new(0.008f, 0.06f, 0.008f), ЛАМПОЧКА + new Vector3(0, 0.05f, 0), провод);
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.026f, Height = 0.06f, RadialSegments = 10, Rings = 6 },
                                      Position = ЛАМПОЧКА, MaterialOverride = Краска("#ffe2a6", 1.4f) });
        AddChild(_свет = new OmniLight3D { Position = new(0.05f, -0.12f, 0.6f), LightColor = new Color("#ffd9a0"), LightEnergy = СВЕТ, OmniRange = 2.4f });
        // бирка — на верхе рамы: её и читают, и красной ручки она не закрывает
        var картон = new StandardMaterial3D { AlbedoColor = new Color("#a89a78"), Roughness = 1f };
        AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.32f, 0.075f, 0.004f) }, Position = new(0, 0.325f, 0.034f), MaterialOverride = картон });
        AddChild(new Label3D
        {
            Text = "12. проекция", FontSize = 64, PixelSize = 0.00056f, OutlineSize = 0, Modulate = new Color("#2a2420"), Shaded = false,
            Position = new(0, 0.325f, 0.0375f), Font = ЗалUI.ШРИФТ,
        });
        foreach (var м in _краски)
        {
            м.SetShaderParameter("niche", GlobalTransform);
            м.SetShaderParameter("niche_inv", GlobalTransform.AffineInverse());
        }
        Visible = false;
    }

    public void Показать(bool да)
    {
        Visible = да;
        if (да && _гул is null)
        {
            _гул = Звуки.Точка(this, "машинный_зал", new(0, 0, 0.05f), -9f, 1.2f, 9f, true);
            _гул.Play();
        }
        else if (!да)
        {
            _гул?.QueueFree();
            _гул = null;
        }
    }

    public void Моргнуть() => _моргнёт = 0f;

    public void Дёрнуть()
    {
        _куда = 1f;
        _гул?.QueueFree();
        _гул = null;
    }

    public void Поднять()
    {
        _куда = _вниз = 0f;
        Горит = true;
    }

    /// <summary>Лампочка дрожит, пока говорят, и моргает, когда врут.</summary>
    public void Кадр(float dt, bool говорит)
    {
        _t += dt;
        _вниз = Mathf.MoveToward(_вниз, _куда, dt / 0.28f);
        _рычаг.Rotation = new Vector3(Mathf.DegToRad(150f) * _вниз * _вниз, 0, 0);
        if (_вниз >= 1f)
            Горит = false;
        float сила = !Горит ? 0f : говорит ? 0.62f + 0.38f * Mathf.Abs(Mathf.Sin(_t * 23f) * Mathf.Sin(_t * 7.3f)) : 1f;
        if (_моргнёт >= 0f)
        {
            _моргнёт += dt;
            if (_моргнёт is < 0.16f or > 0.3f and < 0.42f)
                сила = 0f;
            if (_моргнёт > 0.6f)
                _моргнёт = -1f;
        }
        foreach (var м in _краски)
            м.SetShaderParameter("bulb", сила);
        _свет.LightEnergy = СВЕТ * сила;
    }
}
