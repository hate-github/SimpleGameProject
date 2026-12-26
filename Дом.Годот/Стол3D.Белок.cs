using Godot;
using Дом.Экран;

namespace Дом.Годот;

// Яйца на сковороде (26.12, F2 № 5: «я могу разбить яйца друг в друга — исправь, сделай чтобы они
// расплывались»). Были плоские лужицы одного размера: второе яйцо ложилось точно в первое. Теперь
// весь белок — одна поверхность: сколько его в точке, считает `Разбить.Налито`, и шейдер — так же;
// где соседние сходятся, там сливаются. Сырой — прозрачный, схватывается от края к желтку, по краю
// румянится. Лопнувшие желтки — здесь же, пятном в белке. Шейдеру — только латиница.
public partial class Стол3D
{
    private const string БЕЛКОМ = @"
shader_type spatial;
render_mode cull_disabled;
uniform vec4 egg_at[4];     // where from the pan centre (field axes), half axes across and along the rim
uniform vec4 egg_is[4];     // cos and sin of the rim side, set 0..1, broken yolk radius (0 - whole)
uniform int eggs = 0;
uniform float pan = 0.29;
uniform float thick = 1.2;
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
float poured(vec2 p) {
    float all = 0.0;
    for (int i = 0; i < eggs; i++) {
        vec2 d = p - egg_at[i].xy;
        float u = (d.x * egg_is[i].x + d.y * egg_is[i].y) / egg_at[i].z;
        float v = (d.y * egg_is[i].x - d.x * egg_is[i].y) / egg_at[i].w;
        all += exp(-thick * (u * u + v * v));
    }
    return all;
}
void fragment() {
    vec2 p = (UV - vec2(0.5)) * 2.0 * pan;
    float ragged = 1.0 + 0.30 * (noise(p * 21.0) - 0.5) + 0.16 * (noise(p * 60.0 + 7.0) - 0.5);
    float f = poured(p) * ragged;
    float rim = exp(-thick);
    float a = smoothstep(rim - 0.015, rim + 0.03, f) * (1.0 - smoothstep(pan - 0.008, pan, length(p)));
    if (a < 0.02) discard;
    // whose egg it is here - its age
    float set = 0.0, sum = 0.0001, yolk = 0.0;
    for (int i = 0; i < eggs; i++) {
        vec2 d = p - egg_at[i].xy;
        float w = exp(-3.0 * dot(d, d) / (egg_at[i].z * egg_at[i].w));
        set += egg_is[i].z * w;
        sum += w;
        if (egg_is[i].w > 0.0)
            yolk += exp(-1.4 * dot(d, d) / (egg_is[i].w * egg_is[i].w)) * (0.8 + 0.5 * noise(p * 30.0 + float(i) * 3.0));
    }
    set /= sum;
    float deep = smoothstep(rim, 1.0, f);
    // the thin edge sets first, the thick middle last
    float white = smoothstep(0.0, 1.0, clamp(set * 1.7 - 0.7 * deep, 0.0, 1.0));
    float bubble = smoothstep(0.66, 0.80, noise(p * 85.0)) * white * (1.0 - deep);
    vec3 c = mix(vec3(0.60, 0.59, 0.47), vec3(0.80, 0.79, 0.75), white);
    c *= 1.0 - 0.10 * bubble - 0.05 * (noise(p * 34.0) - 0.5);
    float lace = (1.0 - smoothstep(rim + 0.01, rim + 0.13, f)) * smoothstep(0.55, 1.0, set);
    c = mix(c, vec3(0.62, 0.38, 0.15), 0.75 * lace * noise(p * 48.0 + 3.0));
    float y = smoothstep(0.30, 0.46, yolk);
    c = mix(c, vec3(0.78, 0.29, 0.01) * (0.88 + 0.2 * noise(p * 26.0)), y);
    // thick: shines and rounds down to the edge
    float e = 0.004;
    vec2 g = vec2(poured(p + vec2(e, 0.0)) - poured(p - vec2(e, 0.0)), poured(p + vec2(0.0, e)) - poured(p - vec2(0.0, e))) / (2.0 * e);
    float round_edge = 1.0 - smoothstep(rim, rim + 0.35, f);
    vec2 slope = clamp(-g * (0.022 + 0.06 * round_edge), vec2(-0.8), vec2(0.8)) + 0.12 * vec2(noise(p * 40.0) - 0.5, noise(p * 40.0 + 9.0) - 0.5);
    NORMAL = normalize(NORMAL + TANGENT * slope.x - BINORMAL * slope.y);
    ALBEDO = c;
    ALPHA = a * max(mix(0.42, 0.97, white), 0.95 * y);
    ROUGHNESS = mix(0.14, 0.34, white);
    SPECULAR = 0.55;
}";

    private static readonly StringName П_ГДЕ_ЯЙЦО = "egg_at", П_КАКОЕ_ЯЙЦО = "egg_is", П_ЯИЦ = "eggs", П_СКОВОРОДА = "pan", П_ГУСТО = "thick";
    private MeshInstance3D? _белок;
    private ShaderMaterial? _белок_м;
    private bool _белок_виден;
    private readonly Vector4[] _где_яйцо = new Vector4[4], _какое_яйцо = new Vector4[4];
    private StandardMaterial3D? _желтком;

    private int _яйца_грели;

    /// <summary>Первые кадры сценки, пока сковорода пуста: белок без единого яйца и желток под дном. Их шейдеры
    /// собираются здесь, при открытии, а не под рукой: первое яйцо давало кадр в 84 мс (26.12, F2 № 15).</summary>
    private bool Яйца_греть => _яйца_грели < ГРЕТЬ_КАДРОВ;

    /// <summary>Весь белок в сковороде — одной поверхностью: <paramref name="ц"/> — середина дна,
    /// <paramref name="r"/> — докуда он дотекает.</summary>
    public void Белок(Разбить р, Vector3 ц, float r)
    {
        if (!_готов || р.в_сковороде.Count == 0 && !Яйца_греть)
            return;
        if (_белок is null)
        {
            _белок_м = new ShaderMaterial { Shader = new Shader { Code = БЕЛКОМ } };
            _белок = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = _белок_м, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _доска.AddChild(_белок);
        }
        int яиц = System.Math.Min(р.в_сковороде.Count, _где_яйцо.Length);
        for (int i = 0; i < яиц; i++)
        {
            var я = р.в_сковороде[i];
            var (a, b, борт) = р.Пятно(i);
            _где_яйцо[i] = new Vector4(я.x - Разбить.ЦX, я.y - Разбить.ЦY, a, b);
            // лопнувший желток растекается вместе с белком
            _какое_яйцо[i] = new Vector4(Mathf.Cos(борт), Mathf.Sin(борт), р.Схватился(i),
                                         я.желток ? 0f : Разбить.ЛОПНУЛ * Mathf.Min(1f, 0.5f + (float)(р.Лежит(i) / Разбить.ТЕЧЁТ)));
        }
        _белок_м!.SetShaderParameter(П_ГДЕ_ЯЙЦО, _где_яйцо);
        _белок_м.SetShaderParameter(П_КАКОЕ_ЯЙЦО, _какое_яйцо);
        _белок_м.SetShaderParameter(П_ЯИЦ, яиц);
        _белок_м.SetShaderParameter(П_СКОВОРОДА, r);
        _белок_м.SetShaderParameter(П_ГУСТО, Разбить.ГУСТО);
        _белок.Transform = new Transform3D(Basis.FromScale(new Vector3(2 * r, 2 * r, 1f)), ц);
        _белок_виден = true;
        if (яиц == 0)
        {
            _яйца_грели++;
            Желток(ц - new Vector3(0, 0, 0.05f), 0.004f, 0.004f);
        }
    }

    /// <summary>Белок, что тянется из надколотого яйца.</summary>
    public static readonly Color СЫРОЙ_БЕЛОК = new(0.97f, 0.95f, 0.9f, 0.85f);

    /// <summary>Целый желток: тугая блестящая шапка.</summary>
    public void Желток(Vector3 ц, float r, float высота)
    {
        if (!_готов)
            return;
        var н = Взять(ШАР, new Color("#e8950f"), 0f, false);
        н.MaterialOverride = _желтком ??= new StandardMaterial3D { AlbedoColor = new Color("#e8950f"), Roughness = 0.12f, MetallicSpecular = 0.65f };
        н.Transform = new Transform3D(Basis.FromScale(new Vector3(2 * r, 2 * r, 2 * высота)), ц);
    }
}
