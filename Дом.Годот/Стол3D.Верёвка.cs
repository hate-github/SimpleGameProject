// Верёвка и след волока (25.12.2026, автор: «верёвка нереалистичная, след выглядит странно»).
// Верёвка — одна трубка, сетка строится раз: ход берётся из точек в шейдере, пряди свиты им же.
// След — полоса на полу: от тела пыль стёрта неровно, с намётом по краям; от печи — две борозды и сажа.

using Godot;
using System;
using System.Collections.Generic;
using Дом.Экран;

namespace Дом.Годот;

public partial class Стол3D
{
    private sealed class Шнур3D
    {
        public required MeshInstance3D узел;
        public required ShaderMaterial краска;
        public readonly Vector3[] точки = new Vector3[Верёвка.ТОЧЕК];
    }

    private readonly List<Шнур3D> _верёвки = new();
    private int _верёвок;
    private ArrayMesh? _верёвка_сетка;
    private Shader? _верёвка_шейдер;
    private MeshInstance3D? _след;
    private ShaderMaterial? _след_краска;
    private bool _след_в_кадре;
    private static readonly StringName ТОЧКИ = "pts", ТОЛЩИНА = "radius", ДЛИНА = "len", ЦВЕТ = "tint",
                                       СЛЕД_ОТ = "from_x", СЛЕД_ДО = "to_x", СЛЕД_Y = "at_y", СЛЕД_ШИРЕ = "half_w", СЛЕД_ПЕЧЬ = "stove";

    private const string ВИТАЯ = @"shader_type spatial;
render_mode cull_back;
uniform vec3 pts[28];
uniform float radius = 0.005;
uniform float len = 1.0;
uniform vec3 tint : source_color = vec3(0.5, 0.42, 0.3);
varying float along;
varying float turn;
const float N = 27.0;
vec3 at(int i) { return pts[clamp(i, 0, 27)]; }
vec3 spline(float t) {
    int i = int(min(floor(t), N - 1.0)); float f = t - float(i);
    vec3 a = at(i - 1), b = at(i), c = at(i + 1), d = at(i + 2);
    return 0.5 * (2.0 * b + (c - a) * f + (2.0 * a - 5.0 * b + 4.0 * c - d) * f * f + (3.0 * b - a - 3.0 * c + d) * f * f * f);
}
float hash(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5); }
void vertex() {
    float t = UV.x * N;
    vec3 p = spline(t), q = spline(min(t + 0.08, N)) - spline(max(t - 0.08, 0.0));
    vec3 d = length(q) > 1e-6 ? normalize(q) : vec3(1.0, 0.0, 0.0);
    vec3 u = normalize(cross(d, abs(d.z) < 0.95 ? vec3(0.0, 0.0, 1.0) : vec3(0.0, 1.0, 0.0))), v = cross(d, u);
    along = UV.x * len / radius;
    turn = UV.y * TAU;
    vec3 n = u * cos(turn) + v * sin(turn);
    // три пряди: у каждой свой валик, между ними — ложбина
    float strand = abs(cos((turn * 3.0 - along * 1.15) * 0.5));
    VERTEX = p + n * radius * (0.80 + 0.26 * strand);
    NORMAL = n;
}
void fragment() {
    float ph = (turn * 3.0 - along * 1.15) * 0.5, strand = abs(cos(ph));
    float fibre = hash(floor(vec2(ph * 9.0 + along * 0.6, along * 1.7)));
    vec3 c = tint * mix(0.34, 1.08, smoothstep(0.05, 0.75, strand)) * (0.82 + 0.30 * fibre);
    ALBEDO = c;
    ROUGHNESS = 1.0;
}";

    private const string СЛЕДОМ = @"shader_type spatial;
render_mode depth_draw_never, blend_mix;
uniform float from_x = 0.0;
uniform float to_x = 0.0;
uniform float at_y = 0.0;
uniform float half_w = 0.06;
uniform float stove = 0.0;
varying vec2 p;
float hash(vec2 q) { return fract(sin(dot(q, vec2(41.3, 289.1))) * 43758.5); }
float noise(vec2 q) {
    vec2 i = floor(q), f = fract(q); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
void vertex() { p = VERTEX.xy; }
void fragment() {
    float ends = smoothstep(from_x - 0.01, from_x + 0.03, p.x) * (1.0 - smoothstep(to_x - 0.05, to_x + 0.05 + 0.04 * noise(p * 40.0), p.x));
    float y = p.y - at_y + 0.010 * (noise(vec2(p.x * 7.0, 1.0)) - 0.5);
    float streak = noise(vec2(p.x * 9.0, y * 330.0)) * 0.6 + noise(vec2(p.x * 31.0, y * 900.0)) * 0.4;
    if (stove < 0.5) {
        // пыль стёрта: посередине пол чище и темнее, по краям её сдвинуло валиком
        float d = abs(y) / half_w * (0.90 + 0.25 * noise(p * vec2(16.0, 30.0)));
        float inside = 1.0 - smoothstep(0.55, 0.95, d), rim = smoothstep(0.70, 0.98, d) * (1.0 - smoothstep(1.0, 1.35, d));
        ALBEDO = mix(vec3(0.030, 0.024, 0.020), vec3(0.34, 0.29, 0.23), step(inside * 0.9, rim));
        ALPHA = ends * max(inside * (0.12 + 0.26 * streak), rim * 0.17 * noise(p * 70.0));
    } else {
        // ножки: две царапины до светлого, и сажа между ними
        float g = min(abs(y - half_w * 0.72), abs(y + half_w * 0.66));
        float cut = (1.0 - smoothstep(0.0012, 0.0030, g)) * smoothstep(0.25, 0.55, noise(vec2(p.x * 24.0, sign(y) * 5.0)) + 0.25);
        float soot = (1.0 - smoothstep(0.6, 1.1, abs(y) / half_w)) * (0.06 + 0.26 * streak * noise(p * vec2(12.0, 40.0)));
        ALBEDO = mix(vec3(0.02), vec3(0.50, 0.42, 0.32), cut);
        ALPHA = ends * max(cut * 0.55, soot);
    }
    ROUGHNESS = 0.95;
}";

    private void Верёвки_начать()
    {
        _верёвок = 0;
        _след_в_кадре = false;
    }

    private void Верёвки_кончить()
    {
        for (int i = _верёвок; i < _верёвки.Count; i++)
            _верёвки[i].узел.Visible = false;
        if (_след is not null)
            _след.Visible = _след_в_кадре;
    }

    /// <summary>Витая верёвка по точкам (<see cref="Верёвка.ТОЧЕК"/>) радиуса <paramref name="r"/>.</summary>
    public void Витой(ReadOnlySpan<System.Numerics.Vector3> точки, float r, Color цвет)
    {
        if (!_готов || точки.Length != Верёвка.ТОЧЕК)
            return;
        if (_верёвок == _верёвки.Count)
        {
            _верёвка_шейдер ??= new Shader { Code = ВИТАЯ };
            _верёвка_сетка ??= Трубкой();
            var краска = new ShaderMaterial { Shader = _верёвка_шейдер };
            var узел = new MeshInstance3D { Mesh = _верёвка_сетка, MaterialOverride = краска };
            _доска.AddChild(узел);
            _верёвки.Add(new Шнур3D { узел = узел, краска = краска });
        }
        var ш = _верёвки[_верёвок++];
        float длина = 0;
        for (int i = 0; i < точки.Length; i++)
        {
            ш.точки[i] = new Vector3(точки[i].X, точки[i].Y, точки[i].Z);
            if (i > 0)
                длина += ш.точки[i].DistanceTo(ш.точки[i - 1]);
        }
        ш.краска.SetShaderParameter(ТОЧКИ, ш.точки);
        ш.краска.SetShaderParameter(ТОЛЩИНА, r);
        ш.краска.SetShaderParameter(ДЛИНА, длина);
        ш.краска.SetShaderParameter(ЦВЕТ, цвет);
        ш.узел.Visible = true;
    }

    /// <summary>След груза на полу: от <paramref name="от"/> до <paramref name="до"/> поля, посередине — <paramref name="y"/>.</summary>
    public void Следом(float от, float до, float y, float полширины, bool печь)
    {
        if (!_готов || до - от < 0.01f)
            return;
        if (_след is null)
        {
            _след_краска = new ShaderMaterial { Shader = new Shader { Code = СЛЕДОМ } };
            var ст = new SurfaceTool();
            ст.Begin(Mesh.PrimitiveType.Triangles);
            foreach (var (x, в) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, 1f), (1f, -1f) })
            {
                ст.SetNormal(Vector3.Back);
                ст.AddVertex(new Vector3(x, в * 0.3f, 0f));
            }
            _доска.AddChild(_след = new MeshInstance3D { Mesh = ст.Commit(), MaterialOverride = _след_краска, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        _след.Position = new Vector3(0, 0, 0.0018f);
        var (а, б) = (П(от, y), П(до, y));
        _след_краска!.SetShaderParameter(СЛЕД_ОТ, а.X);
        _след_краска.SetShaderParameter(СЛЕД_ДО, б.X);
        _след_краска.SetShaderParameter(СЛЕД_Y, а.Y);
        _след_краска.SetShaderParameter(СЛЕД_ШИРЕ, полширины);
        _след_краска.SetShaderParameter(СЛЕД_ПЕЧЬ, печь ? 1f : 0f);
        _след_в_кадре = true;
    }

    private static ArrayMesh Трубкой()
    {
        const int РЯДОВ = 169, ГРАНЕЙ = 15;
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < РЯДОВ; i++)
            for (int k = 0; k <= ГРАНЕЙ; k++)
            {
                ст.SetNormal(Vector3.Back);
                ст.SetUV(new Vector2(i / (РЯДОВ - 1f), k / (float)ГРАНЕЙ));
                ст.AddVertex(Vector3.Zero);
            }
        for (int i = 0; i + 1 < РЯДОВ; i++)
            for (int k = 0; k < ГРАНЕЙ; k++)
            {
                int а = i * (ГРАНЕЙ + 1) + k, б = а + ГРАНЕЙ + 1;
                foreach (int в in new[] { а, б, б + 1, а, б + 1, а + 1 })
                    ст.AddIndex(в);
            }
        var сетка = ст.Commit();
        сетка.CustomAabb = new Aabb(new Vector3(-1.4f, -1.2f, -0.5f), new Vector3(2.8f, 2.4f, 1.5f));
        return сетка;
    }
}
