// След удара на том, что бьют (27.12.2026, автор: «давай сделаем вмятины, а не пробой» — № 7, «появляется
// овал, а должен скол» — № 19). Квадрат на грани, рисует его шейдер: вмятина своего цвета не имеет — только
// тень под верхним краем и свет на нижнем, поэтому она цвета двери; скол — светлое дерево, рваное по волокнам.
// Все следы сценки — одним MultiMesh: их бывает полсотни.

using Godot;

namespace Дом.Годот;

public partial class Стол3D
{
    public enum След { ВМЯТИНА, СКОЛ }

    private const int СЛЕДОВ = 128;
    private MultiMeshInstance3D? _следы;
    private int _следов;

    /// <summary>Им же рисуются вмятины на своей двери в квартире (`Мир.Дверь_избита`).</summary>
    internal static readonly Shader СЛЕД = new()
    {
        Code = @"shader_type spatial;
render_mode depth_draw_never, cull_disabled, shadows_disabled;
varying flat vec4 d;
void vertex() { d = INSTANCE_CUSTOM; }
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
void fragment() {
    vec2 p = UV * 2.0 - 1.0;
    float s = d.x * 61.7;
    ROUGHNESS = 1.0;
    SPECULAR = 0.0;
    if (d.y < 0.5) {
        // dent: no colour of its own, only the shade of its slopes
        vec2 q = p / max(length(p), 1e-3);
        float r = length(p) * (1.0 + 0.30 * (noise(q * 1.6 + s) - 0.5)) / 0.86;
        float slope = sin(clamp(r, 0.0, 1.0) * 3.14159) * step(r, 1.0);
        float lit = dot(q, vec2(0.34, 0.94)) * slope + 0.10 * (noise(p * 5.0 + s) - 0.5) * step(r, 1.0);
        ALBEDO = lit > 0.0 ? mix(vec3(0.36, 0.155, 0.095), vec3(0.80, 0.62, 0.38), d.w) : vec3(0.0);      // lit side: paint or wood
        ALPHA = clamp(abs(lit) * (lit > 0.0 ? 0.55 : 0.70) + 0.16 * (1.0 - smoothstep(0.0, 0.9, r)) * step(lit, 0.0), 0.0, 1.0) * d.z;
    } else {
        // chip: strands torn along the grain, each with its own ends
        float rows = 9.0, y = (p.y * 0.5 + 0.5) * rows, row = floor(y), in_row = abs(fract(y) - 0.5) * 2.0;
        float side = 1.0 - pow(abs((row + 0.5) / rows * 2.0 - 1.0), 1.7);
        float a = side * (0.42 + 0.58 * hash(vec2(row, s))), b = side * (0.42 + 0.58 * hash(vec2(row + 17.0, s)));
        float end = p.x < 0.0 ? a : b, left = (end - abs(p.x)) / 0.30;
        if (left < in_row * 0.9 * step(left, 1.0) || left <= 0.0) discard;
        float streak = noise(vec2(p.x * 2.2 + s, p.y * 26.0)), fine = noise(vec2(p.x * 5.0, p.y * 60.0 + s));
        vec3 wood = mix(vec3(0.30, 0.17, 0.08), vec3(0.62, 0.44, 0.25), 0.15 + 0.85 * streak) * (0.72 + 0.35 * fine);
        float lip = smoothstep(-0.95, -0.35, p.y * (1.0 + 0.4 * (streak - 0.5)));      // torn edge casts a shade
        wood *= mix(0.22, 1.0, lip) * mix(0.55, 1.0, smoothstep(0.0, 0.7, left));
        ALBEDO = wood;
        ALPHA = 1.0;
    }
}",
    };

    /// <summary>Поставить след: <paramref name="где"/> — квадрат единица на единицу в осях доски, лицом по Z.</summary>
    public void Следом(Transform3D где, float зерно, След какой, bool дерево = true)
    {
        if (!_готов || _следов >= СЛЕДОВ)
            return;
        if (_следы is null)
            _доска.AddChild(_следы = new MultiMeshInstance3D
            {
                Multimesh = new MultiMesh
                {
                    TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = СЛЕДОВ, VisibleInstanceCount = 0,
                },
                MaterialOverride = new ShaderMaterial { Shader = СЛЕД },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                CustomAabb = new Aabb(new Vector3(-3, -3, -3), new Vector3(6, 6, 6)),
            });
        _следы.Multimesh.SetInstanceTransform(_следов, где);
        _следы.Multimesh.SetInstanceCustomData(_следов, new Color(зерно, какой == След.СКОЛ ? 1f : 0f, 1f, дерево ? 1f : 0f));
        _следов++;
    }

    private void Следы_кончить()
    {
        if (_следы is not null && _следы.Multimesh.VisibleInstanceCount != _следов)
            _следы.Multimesh.VisibleInstanceCount = _следов;
        _следов = 0;
    }
}
