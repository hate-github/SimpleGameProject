// Что за дверцей ячейки (23.12.2026): ниша, лампочка и — с 26.12 — простой куб,
// заглушка на место будущего артефакта (автор придумает его сам). Стена подвала
// сплошная — здание одной сеткой, — и дыры за дверцей нет: ниша рисуется «в глубину»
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
	float lit = max(dot(n, l / max(d, 0.001)), 0.0) * 0.55 / (0.12 + d * d * 7.0)
		+ 0.3 * max(n.z, 0.0);                       // отсвет от распахнутой дверцы: бока куба не чёрные
	ALBEDO = paint * (0.045 + lit) + paint * emit;
}";

    /// <summary>Ребро куба, м.</summary>
    private const float КУБ = 0.2f;
    private static Shader? _шейдер;
    private readonly List<ShaderMaterial> _краски = new();
    private static readonly Vector3 ЛАМПОЧКА = new(0, 0.225f, -0.15f);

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
        MeshInstance3D Брус(Vector3 размер, Vector3 где, ShaderMaterial м)
        {
            var б = new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = м,
                                         CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(б);
            return б;
        }
        const float Т = 0.02f;
        Брус(new(ШИРЕ, ВЫШЕ, Т), new(0, 0, -ГЛУБЖЕ - Т / 2), стена);
        Брус(new(Т, ВЫШЕ, ГЛУБЖЕ), new(-ШИРЕ / 2 - Т / 2 + 0.002f, 0, -ГЛУБЖЕ / 2), стена);
        Брус(new(Т, ВЫШЕ, ГЛУБЖЕ), new(ШИРЕ / 2 + Т / 2 - 0.002f, 0, -ГЛУБЖЕ / 2), стена);
        Брус(new(ШИРЕ, Т, ГЛУБЖЕ), new(0, -ВЫШЕ / 2 - Т / 2 + 0.002f, -ГЛУБЖЕ / 2), стена);
        Брус(new(ШИРЕ, Т, ГЛУБЖЕ), new(0, ВЫШЕ / 2 + Т / 2 - 0.002f, -ГЛУБЖЕ / 2), стена);
        Брус(new(КУБ, КУБ, КУБ), new(0, -ВЫШЕ / 2 + КУБ / 2, -ГЛУБЖЕ / 2), Краска("#a5a29a")).RotationDegrees = new(0, 28, 0);
        // лампочка на проводе
        Брус(new(0.008f, 0.06f, 0.008f), ЛАМПОЧКА + new Vector3(0, 0.05f, 0), Краска("#2c2a2b"));
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.026f, Height = 0.06f, RadialSegments = 10, Rings = 6 },
                                      Position = ЛАМПОЧКА, MaterialOverride = Краска("#ffe2a6", 1.57f) });
        AddChild(new OmniLight3D { Position = new(0.05f, -0.12f, 0.6f), LightColor = new Color("#ffd9a0"), LightEnergy = 0.28f, OmniRange = 2.4f });
        foreach (var м in _краски)
        {
            м.SetShaderParameter("niche", GlobalTransform);
            м.SetShaderParameter("niche_inv", GlobalTransform.AffineInverse());
        }
        Visible = false;
    }
}
