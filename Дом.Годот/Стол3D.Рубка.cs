// Дерево, которое рубят (24.12.2026, пересмотр мини-игр, 3.7): ствол — труба частых колец,
// зарубки вдавливает в неё шейдер: клин с плоскими затёсами, в нём — свежее дерево.
// Когда ствол перерублен, та же труба рисуется дважды — пень и то, что падает; на изломе
// кольца сходятся в щепу. И снег под рубкой — вместо стола.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Стол3D
{
    public const string КОРА = "res://модели/сценки/Firewood_wood_bark.jpg";

    /// <summary>Зарубка: высота, глубина, полувысота раствора (м).</summary>
    public const int ЗАРУБОК = Рубить.ЗАРУБОК;

    private readonly List<(MeshInstance3D узел, ShaderMaterial м)> _стволы = new();
    private ArrayMesh? _стволом;
    private Shader? _рубленый;
    private int _стволов;
    private StandardMaterial3D? _снежная;
    private static readonly StringName П_КОРА = "bark", П_СТВОЛ_Р = "radius", П_ЗАРУБКИ = "notches", П_ЗАРУБОК = "notch_count", П_СБОКУ = "side",
                                       П_ОТРЕЗ = "break_at", П_ЧАСТЬ = "part";

    /// <summary>Какой кусок ствола: весь, пень (ниже излома) или то, что выше.</summary>
    public enum Ствола { ВЕСЬ, ПЕНЬ, ВЕРХ }

    /// <summary>Ствол вдоль Y места, середина — в нуле.</summary>
    public void Стволом(Transform3D место, float радиус, Vector3 сбоку, Vector4[] зарубки, int сколько, Ствола часть = Ствола.ВЕСЬ, float излом = 0f)
    {
        if (!_готов)
            return;
        _стволом ??= Стволом_сеткой();
        if (_стволов == _стволы.Count)
        {
            _рубленый ??= new Shader { Code = РУБЛЕНЫЙ };
            var н = new MeshInstance3D { ExtraCullMargin = 1f };
            var м_ = new ShaderMaterial { Shader = _рубленый };
            if (ResourceLoader.Exists(КОРА))
                м_.SetShaderParameter(П_КОРА, GD.Load<Texture2D>(КОРА));
            н.MaterialOverride = м_;
            _доска.AddChild(н);
            _стволы.Add((н, м_));
        }
        var (узел, м) = _стволы[_стволов++];
        узел.Visible = true;
        узел.Mesh = _стволом;
        узел.Transform = место;
        м.SetShaderParameter(П_СТВОЛ_Р, радиус);
        м.SetShaderParameter(П_СБОКУ, сбоку);
        м.SetShaderParameter(П_ЗАРУБКИ, зарубки);
        м.SetShaderParameter(П_ЗАРУБОК, сколько);
        м.SetShaderParameter(П_ОТРЕЗ, излом);
        м.SetShaderParameter(П_ЧАСТЬ, (int)часть);
    }

    private void Стволы_кончить()
    {
        for (int i = _стволов; i < _стволы.Count; i++)
            _стволы[i].узел.Visible = false;
    }

    /// <summary>Труба радиусом 1: там, где рубят, кольца через полсантиметра, выше — реже.</summary>
    private static ArrayMesh Стволом_сеткой()
    {
        const int КРУГОМ = 56;
        var ряды = new List<float>();
        for (float y = -0.7f; y < 0.32f; y += 0.006f)
            ряды.Add(y);
        for (float y = 0.32f; y <= 3.2f; y += 0.12f)
            ряды.Add(y);
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < ряды.Count; i++)
            for (int k = 0; k <= КРУГОМ; k++)
            {
                float а = Mathf.Tau * k / КРУГОМ;
                ст.SetNormal(new Vector3(Mathf.Cos(а), 0, Mathf.Sin(а)));
                ст.SetUV(new Vector2((float)k / КРУГОМ, ряды[i]));
                ст.AddVertex(new Vector3(Mathf.Cos(а), ряды[i], Mathf.Sin(а)));
            }
        int ш = КРУГОМ + 1;
        for (int i = 0; i + 1 < ряды.Count; i++)
            for (int k = 0; k < КРУГОМ; k++)
            {
                int a = i * ш + k;
                foreach (int т in new[] { a, a + 1, a + ш, a + 1, a + ш + 1, a + ш })
                    ст.AddIndex(т);
            }
        return ст.Commit();
    }

    private const string РУБЛЕНЫЙ = @"
shader_type spatial;
render_mode cull_disabled;
uniform sampler2D bark : source_color, repeat_enable, filter_nearest;
uniform float radius = 0.13;
uniform vec4 notches[6];
uniform int notch_count = 0;
uniform vec3 side = vec3(1.0, 0.0, 0.0);
uniform float break_at = 0.0;
uniform int part = 0;
varying vec3 whole;
varying float torn;

float hash(vec2 p) { return fract(sin(dot(p, vec2(12.99, 78.23))) * 43758.55); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
// how far the trunk still reaches towards the axe at this height; slope of the facet
vec2 reach(float y, float across) {
    float left = radius * 1.2, slope = 0.0;
    for (int i = 0; i < notch_count; i++) {
        vec4 n = notches[i];
        // every blow leaves its own facet: the wedge is not perfectly straight
        float dy = y - n.x + 0.010 * (noise(vec2(across * 30.0, n.x * 50.0)) - 0.5);
        float l = radius - n.y * (1.0 - abs(dy) / n.z);
        l += 0.006 * (noise(vec2(floor(y * 46.0), across * 22.0 + n.x * 9.0)) - 0.5);
        if (abs(dy) < n.z && l < left) { left = l; slope = n.y / n.z * sign(dy); }
    }
    return vec2(left, slope);
}
void vertex() {
    float lumps = 1.0 + 0.05 * sin(atan(VERTEX.z, VERTEX.x) * 3.0 + VERTEX.y * 2.0) + 0.035 * sin(atan(VERTEX.z, VERTEX.x) * 7.0 - VERTEX.y * 5.0);
    float flare = 1.0 + 0.35 * smoothstep(-0.36, -0.56, VERTEX.y);
    vec3 p = vec3(VERTEX.x * radius * lumps * flare, VERTEX.y, VERTEX.z * radius * lumps * flare);
    torn = 0.0;
    if (part != 0) {
        // past the break the rings close in: a jagged splintered end instead of a hollow pipe
        float past = part == 1 ? p.y - break_at : break_at - p.y;
        if (past > 0.0) {
            float in_ = clamp(1.0 - past / 0.05, 0.0, 1.0);
            p.xz *= in_;
            float splinter = noise(p.xz * 120.0 + float(part) * 7.0);
            p.y = break_at + (part == 1 ? 1.0 : -1.0) * (0.055 * splinter * splinter);
            torn = 1.0;
        }
    }
    whole = p;
    float d = dot(p, side);
    vec3 cross_ = vec3(-side.z, 0.0, side.x);
    float l = reach(p.y, dot(p, cross_)).x;
    if (d > l) { p -= side * (d - l); }
    VERTEX = p;
}
void fragment() {
    vec3 cross_ = vec3(-side.z, 0.0, side.x);
    float across = dot(whole, cross_);
    vec2 r = reach(whole.y, across);
    float d = dot(whole, side);
    float cut = d > r.x ? 1.0 : 0.0;
    vec3 skin = texture(bark, vec2(UV.x * 1.0, -UV.y * 1.25)).rgb;
    // fresh wood: long pale fibres, a darker core, dirt at the lip
    float fibre = noise(vec2(across * 190.0, whole.y * 9.0)), wide = noise(vec2(across * 45.0, whole.y * 4.0));
    vec3 wood = vec3(0.80, 0.62, 0.40) * (0.72 + 0.26 * fibre + 0.14 * wide);
    wood *= mix(0.78, 1.0, smoothstep(0.0, radius, abs(r.x) + abs(across) * 0.6));
    wood *= 1.0 - 0.35 * step(0.86, noise(vec2(across * 60.0 + 9.0, floor(whole.y * 46.0) * 3.0)));
    float lip = smoothstep(0.012, 0.0, d - r.x);
    wood = mix(wood, vec3(0.42, 0.30, 0.19), lip * 0.8);
    vec3 splint = vec3(0.86, 0.68, 0.45) * (0.55 + 0.6 * noise(whole.xz * 160.0));
    float fresh = max(cut, step(0.5, torn));
    ALBEDO = mix(skin, torn > 0.5 && cut < 0.5 ? splint : wood, fresh);
    ROUGHNESS = mix(0.97, 0.75, fresh);
    SPECULAR = mix(0.1, 0.3, fresh);
    if (cut > 0.5) {
        vec3 n = normalize(side - vec3(0.0, -r.y, 0.0));
        NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(n, 0.0)).xyz);
    } else if (!FRONT_FACING) {
        NORMAL = -NORMAL;
    }
}";

    /// <summary>Снег под рубкой — вместо стола.</summary>
    public void Снегом(Color тон, float h)
    {
        Основа(тон, h);
        if (_основа is null)
            return;
        _снежная ??= Текстура(
            new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Frequency = 0.02f, FractalOctaves = 4, Seed = 23 },
            new Vector3(1.6f, 1.2f, 1f), 0.86f, 1.0f, 1.0f, 6f);
        _снежная.AlbedoColor = тон;
        _основа.MaterialOverride = _снежная;
    }
}
