// Сварной шов (25.12.2026, автор: «переделать, как выглядит сварка»). Прежде шов был цепочкой
// шариков, а побежалость — серыми кружками. Теперь это одна лента вдоль всего пути: валик чешуёй,
// который растёт под дугой, вокруг — цвета побежалости, где прожёг — рваная дыра, а где ещё не
// варено — чёрная щель. С 27.12 недоваренное и видно недоваренным: каплями с щелью между ними,
// пока клетка не держит (автор: «полностью прошёлся сваркой, а мини-игра не кончилась»); ровна ли
// чешуя — от мастерства (`skill`, `Сварка.ровно`). Сетка строится раз на дело; что где наплавлено, шейдер берёт
// из картинки в одну строку: точка — клетка `Сварка.клетки` (металл, жар, дыра).

using Godot;
using System.Collections.Generic;
using Дом.Экран;

namespace Дом.Годот;

public partial class Стол3D
{
    private MeshInstance3D? _шов;
    private ShaderMaterial? _шов_краска;
    private Image? _шов_клетки;
    private ImageTexture? _шов_картинка;
    private Сварка? _шов_чей;
    private bool _шов_в_кадре;

    private const string ШОВ = @"shader_type spatial;
render_mode cull_disabled, depth_draw_always;
uniform sampler2D cells : filter_linear, repeat_disable;
uniform float count = 1.0;
uniform float glow = 1.0;
uniform float skill = 1.0;
uniform float holds = 0.6;
varying float s;
varying float across;
varying vec2 lat;
varying vec2 at;
const float REACH = 0.040;
vec4 state(float cell) { return textureLod(cells, vec2(cell / count, 0.5), 0.0); }
float wide(float m) { return (0.0062 + 0.0050 * min(m, 2.2)) * smoothstep(0.0, 0.35, m); }
float high(float m) { return (0.0040 + 0.0030 * min(m, 2.2)) * smoothstep(0.0, 0.35, m); }
// прихватка: пока клетка не держит, металл лежит каплей, между каплями — щель; к `holds` капли срослись
float tack(float s_, float m) {
    float grown = clamp(m / holds, 0.0, 1.0), r = 0.30 + 0.78 * grown, k = abs(fract(s_) - 0.5) * 2.0 / r;
    return mix(sqrt(max(0.0, 1.0 - k * k)), 1.0, smoothstep(0.90, 1.0, grown));
}
float hash(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
void vertex() {
    s = UV.x;
    lat = UV2;
    vec4 st = state(UV.y);
    // первые и последние ряды — побежалость на листе, середина — сам валик
    float rough = 1.0 - skill, v = COLOR.r * 2.0 - 1.0;
    float w = wide(st.r) * (1.0 + (0.05 + 0.40 * rough) * (noise(vec2(s * 1.7, 3.0)) - 0.5) * 2.0);
    float bead = COLOR.g;
    across = bead > 0.5 ? v * max(w, 0.0024) : sign(v) * mix(max(w, 0.0024), REACH, COLOR.b);
    VERTEX.xy += lat * (across + 0.0050 * rough * (noise(vec2(s * 1.1, 9.0)) - 0.5) * 2.0 * smoothstep(0.05, 0.4, st.r));
    VERTEX.z += bead > 0.5 ? high(st.r) * (1.0 + 0.7 * rough * (noise(vec2(s * 2.6, 5.0)) - 0.5) * 2.0) * mix(0.25, 1.0, tack(s, st.r)) * (1.0 - 0.9 * st.b) * sqrt(max(0.0, 1.0 - v * v)) + 0.0006 : 0.0005;
    at = VERTEX.xy;
}
void fragment() {
    vec4 st = state(UV.y);
    float m = st.r, heat = st.g, hole = st.b, w = max(wide(m), 0.0001), d = abs(across);
    float a = across / w;
    float rough = 1.0 - skill, drop = tack(s, m), laid = smoothstep(0.02, 0.10, m) * smoothstep(0.0, 0.10, drop - abs(a) * 0.92 * (1.0 - smoothstep(0.90, 1.0, m / holds)));
    float n1 = noise(at * 420.0), n2 = noise(at * 95.0);
    // чешуя: дужками назад по ходу, край каждой — ступенькой
    float ph = s * 3.3 + a * a * 0.85 + (0.10 + 1.7 * rough) * (n2 - 0.5) + 1.3 * rough * (noise(vec2(s * 0.9, 7.0)) - 0.5);
    float f = fract(ph), step_ = smoothstep(0.0, 0.16, f) * (1.0 - smoothstep(0.62, 1.0, f) * 0.75);
    vec3 steel = mix(vec3(0.11, 0.115, 0.13), vec3(0.33, 0.335, 0.35), step_) * (0.86 + 0.28 * n1);
    steel = mix(steel, vec3(0.34, 0.30, 0.42), 0.30 * smoothstep(0.45, 0.95, abs(a)) + 0.14 * n2);
    steel = mix(steel, vec3(0.13, 0.11, 0.10), 0.55 * rough * smoothstep(0.45, 0.75, noise(at * 160.0)));      // шлак и поры
    vec3 up = NORMAL;
    if (d <= w && laid > 0.0) {
        vec3 lt = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(lat, 0.0, 0.0)).xyz);
        vec3 out_ = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(0.0, 0.0, 1.0, 0.0)).xyz);
        vec3 al = cross(out_, lt);
        float tilt = (f < 0.16 ? 1.0 : -0.32);
        NORMAL = normalize(out_ * sqrt(max(0.06, 1.0 - a * a)) + lt * a * 0.95 + al * tilt * 0.55);
        ALBEDO = steel;
        ALPHA = laid;
        ROUGHNESS = 0.42;
        METALLIC = 0.45;
    } else {
        NORMAL = up;
        // побежалость: у шва синяя, дальше бурая и соломенная — и сходит на нет
        float t = clamp((d - w) / (REACH - w), 0.0, 1.0) + 0.14 * (n2 - 0.5);
        vec3 c = mix(vec3(0.10, 0.12, 0.24), vec3(0.27, 0.13, 0.22), smoothstep(0.10, 0.30, t));
        c = mix(c, vec3(0.42, 0.26, 0.10), smoothstep(0.28, 0.52, t));
        c = mix(c, vec3(0.52, 0.43, 0.24), smoothstep(0.50, 0.85, t));
        ALBEDO = c;
        ALPHA = 0.62 * laid * (1.0 - smoothstep(0.35, 1.0, t)) * (0.75 + 0.5 * n1);
        ROUGHNESS = 0.5;
        // ещё не варено: щель между железом чернеет
    }
    if (laid < 0.5 && d < 0.0026) { NORMAL = up; ALBEDO = vec3(0.012); ALPHA = 1.0 - laid; ROUGHNESS = 1.0; METALLIC = 0.0; }
    // раскалённое: добела, рыжим, тёмно-красным — и гаснет
    float hot = clamp((heat - 0.26) / 0.74, 0.0, 1.0) * (d <= w ? 1.0 : exp(-(d - w) * 170.0) * 0.55);
    vec3 glows = mix(vec3(0.45, 0.03, 0.0), vec3(1.0, 0.32, 0.04), smoothstep(0.05, 0.45, hot));
    glows = mix(glows, vec3(1.0, 0.86, 0.55), smoothstep(0.55, 0.95, hot));
    EMISSION = glows * hot * hot * 3.4 * glow * (d <= w ? 0.7 + 0.3 * step_ : 1.0) * laid;
    // прожог: рваный край, внутри пусто
    float r = length(vec2((fract(s) - 0.5) * 0.9, across / 0.030)) + 0.30 * (noise(at * 210.0) - 0.5);
    float burnt = smoothstep(0.45, 0.60, hole);
    if (burnt > 0.0 && r < 0.62) {
        float inside = 1.0 - smoothstep(0.34, 0.40, r);
        ALBEDO = mix(vec3(0.16, 0.15, 0.16), vec3(0.004), inside);
        ALPHA = 1.0;
        EMISSION *= 1.0 - inside;
        ROUGHNESS = 0.9;
        METALLIC = 0.0;
    }
}";

    /// <summary>Поперечина ленты: место поперёк (−1…1), валик ли это и насколько далеко от него (0…1).</summary>
    private static readonly (float v, bool валик, float далеко)[] ПОПЕРЁК =
    {
        (-1f, false, 1f), (-1f, false, 0f), (-1f, true, 0f), (-0.86f, true, 0f), (-0.5f, true, 0f), (0f, true, 0f), (0.5f, true, 0f), (0.86f, true, 0f), (1f, true, 0f), (1f, false, 0f), (1f, false, 1f),
    };

    private void Шов_начать() => _шов_в_кадре = false;

    private void Шов_кончить()
    {
        if (_шов is not null)
            _шов.Visible = _шов_в_кадре;
    }

    /// <summary>Шов дела <paramref name="с"/> на высоте <paramref name="h"/> доски.</summary>
    public void Швом(Сварка с, float h)
    {
        if (!_готов)
            return;
        int n = с.клетки.Count;
        if (_шов is null)
        {
            _шов_краска = new ShaderMaterial { Shader = new Shader { Code = ШОВ } };
            _доска.AddChild(_шов = new MeshInstance3D { MaterialOverride = _шов_краска, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        if (!ReferenceEquals(_шов_чей, с))
        {
            _шов_чей = с;
            _шов.Mesh = Шов_сеткой(с);
            _шов_клетки = Image.CreateEmpty(n, 1, false, Image.Format.Rgbaf);
            _шов_картинка = null;
        }
        for (int i = 0; i < n; i++)
            _шов_клетки!.SetPixel(i, 0, new Color((float)с.металл[i], (float)с.жар[i], с.дыра[i] ? 1f : 0f, 1f));
        if (_шов_картинка is null)
        {
            _шов_картинка = ImageTexture.CreateFromImage(_шов_клетки);
            _шов_краска!.SetShaderParameter("cells", _шов_картинка);
            _шов_краска.SetShaderParameter("count", (float)n);
        }
        else
            _шов_картинка.Update(_шов_клетки);
        _шов_краска!.SetShaderParameter("glow", 1f / Mathf.Max(0.2f, Подсветка) * Mathf.Min(1f, Подсветка + 0.6f));
        _шов_краска.SetShaderParameter("skill", (float)с.ровно);
        _шов_краска.SetShaderParameter("holds", (float)Сварка.ДЕРЖИТ);
        _шов.Position = new Vector3(0, 0, h);
        _шов_в_кадре = true;
    }

    /// <summary>Лента по клеткам: по пять рядов на клетку, на углу — под половинным углом, чтобы шов
    /// огибал его, а не рвался. UV: счёт клеток для чешуи и место в картинке (у концов линии — её же крайняя клетка).</summary>
    private static ArrayMesh Шов_сеткой(Сварка с)
    {
        const int РЯДОВ = 5;
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        int точек = 0, k = ПОПЕРЁК.Length;
        for (int от = 0; от < с.клетки.Count;)
        {
            int до = от;
            while (до + 1 < с.клетки.Count && с.линия[до + 1] == с.линия[от])
                до++;
            var начало = с.клетки[от];
            var конец = с.клетки[до];
            // шов кольцом (воротник трубы): концы сходятся
            bool кольцом = до > от + 2 && new Vector2(начало.x - начало.dx * с.длины[от] / 2 - конец.x - конец.dx * с.длины[до] / 2,
                                                      начало.y - начало.dy * с.длины[от] / 2 - конец.y - конец.dy * с.длины[до] / 2).Length() < 0.004f;
            int рядов = (до - от + 1) * РЯДОВ + 1;
            for (int j = 0; j < рядов; j++)
            {
                int i = Mathf.Min(до, от + j / РЯДОВ);
                float т = (j - (i - от) * РЯДОВ) / (float)РЯДОВ;          // 0…1 по клетке
                var к = с.клетки[i];
                var д = new Vector2(к.dx, -к.dy);
                float шаг = с.длины[i];
                var место = П(к.x + к.dx * шаг * (т - 0.5f), к.y + к.dy * шаг * (т - 0.5f));
                var поперёк = new Vector2(-д.Y, д.X);
                if (т is 0f or 1f)
                {
                    int сосед = т == 0f ? i - 1 : i + 1;
                    if (кольцом)
                        сосед = сосед < от ? до : сосед > до ? от : сосед;
                    if (сосед >= от && сосед <= до)
                    {
                        var п2 = new Vector2(с.клетки[сосед].dy, с.клетки[сосед].dx);
                        var серед = (поперёк + п2).Normalized();
                        поперёк = серед / Mathf.Max(0.5f, серед.Dot(поперёк));
                    }
                }
                float s = i + т, взять = Mathf.Clamp(s, от + 0.5f, до + 0.5f);
                foreach (var (v, валик, далеко) in ПОПЕРЁК)
                {
                    ст.SetNormal(Vector3.Back);
                    ст.SetColor(new Color(v * 0.5f + 0.5f, валик ? 1f : 0f, далеко));
                    ст.SetUV(new Vector2(s, взять));
                    ст.SetUV2(поперёк);
                    ст.AddVertex(место);
                }
                if (j == 0)
                    continue;
                int а = точек + (j - 1) * k, б = точек + j * k;
                for (int q = 0; q + 1 < k; q++)
                    foreach (int в in new[] { а + q, б + q, б + q + 1, а + q, б + q + 1, а + q + 1 })
                        ст.AddIndex(в);
            }
            точек += рядов * k;
            от = до + 1;
        }
        var сетка = ст.Commit();
        сетка.CustomAabb = new Aabb(new Vector3(-1.2f, -1f, -0.1f), new Vector3(2.4f, 2f, 0.3f));
        return сетка;
    }
}
