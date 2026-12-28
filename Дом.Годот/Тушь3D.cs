// Тушь: контур вещей и штриховка теней (22.12.2026, стиль — `Дом.Экран.Комикс`).
//
// Один прямоугольник во весь кадр перед камерой, рисуется после твёрдых вещей
// и до прозрачных (стекло, снег, пар ложатся поверх). Берёт глубину и кадр.
//
// Контур — по глубине. Глубина в буфере — обратное расстояние, а оно вдоль
// любой плоскости меняется по прямой: вторая разность по соседним точкам
// на стене — ноль, под каким углом на неё ни смотри, а на краю вещи и в углу
// комнаты — нет. Поэтому одна формула даёт и силуэты, и рёбра, и нормали
// не нужны (в mobile их и нет).
//
// Стены и потолок дома — разные плоскости без общих вершин, и на стыке бывает
// щель тоньше точки: в один пиксель видно, что за стеной. Вторая разность рисует
// вокруг него ромбик, а при повороте головы щель попадает в другие точки —
// «чёрные точки бегают по потолку» (автор, 22.12). Поэтому, где вышла линия,
// она считается второй раз по глубине без одиночных провалов (`solid`): точка,
// что глубже соседей и слева-справа, и сверху-снизу, — щель, а не край. Вдоль
// настоящего ребра глубина идёт ровно, и правило его не трогает. Сам пиксель
// щели закрывается цветом соседнего: без чернил в нём видно, что за стеной.
//
// Штрих лежит на вещах, а не на экране: полосы считаются по точке мира, иначе
// при повороте головы они ехали бы по стенам, как грязь на стекле.
//
// Столбы подвала не обводятся (F2 29.12, № 27: «убери у неё контур»): у края, чья ближняя вещь лежит
// в одной из коробок `Без_контура`, линии нет; штрих теней на них остаётся.
//
// Шейдер — латиницей: кириллицу шейдеры Godot не принимают.

using System.Linq;
using Godot;

namespace Дом.Годот;

public partial class Тушь3D : MeshInstance3D
{
    private readonly ShaderMaterial _вещество = new() { Shader = new Shader { Code = КОД }, RenderPriority = -128 };

    public override void _Ready()
    {
        Name = "тушь";
        Mesh = new QuadMesh { Size = new Vector2(2, 2), FlipFaces = true, Material = _вещество };
        CastShadow = ShadowCastingSetting.Off;
        GIMode = GIModeEnum.Disabled;
        ExtraCullMargin = 16000f;              // место у него своё — весь кадр, отсекать нечего
        IgnoreOcclusionCulling = true;
    }

    /// <summary>Сколько коробок без контура держит шейдер.</summary>
    public const int КОРОБОК = 4;

    private static Aabb[] _без_контура = System.Array.Empty<Aabb>();
    private static event System.Action? Сменились;

    /// <summary>Вещи, которые тушь не обводит, — коробками мира; новый мир называет свои заново.</summary>
    public static void Без_контура(params Aabb[] где)
    {
        _без_контура = где.Take(КОРОБОК).ToArray();
        Сменились?.Invoke();
    }

    public override void _EnterTree()
    {
        Сменились += Коробки_в_шейдер;
        Коробки_в_шейдер();
    }

    public override void _ExitTree() => Сменились -= Коробки_в_шейдер;

    private void Коробки_в_шейдер()
    {
        Vector3[] Углы(System.Func<Aabb, Vector3> какой)
            => _без_контура.Select(какой).Concat(Enumerable.Repeat(Vector3.Zero, КОРОБОК)).Take(КОРОБОК).ToArray();
        _вещество.SetShaderParameter("bare_count", _без_контура.Length);
        _вещество.SetShaderParameter("bare_from", Углы(к => к.Position));
        _вещество.SetShaderParameter("bare_to", Углы(к => к.End));
    }

    /// <summary>Ручка шейдера — подбору вида (стенд, проба).</summary>
    public void Ручка(string имя, float сколько) => _вещество.SetShaderParameter(имя, сколько);

    private const string КОД = """
        shader_type spatial;
        render_mode unshaded, fog_disabled, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled;

        uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
        uniform sampler2D screen_tex : hint_screen_texture, filter_nearest, repeat_disable;
        // край вещи и ребро: с какой второй разности начинается линия
        uniform float edge_from = 0.010;
        uniform float edge_to = 0.035;
        uniform float far_from = 14.0;
        uniform float far_to = 34.0;
        uniform float width_near = 1.6;
        uniform float seam_deep = 0.15;
        // штрих: ниже какой яркости и сколько полос на метр
        uniform float hatch_below = 0.060;
        uniform float hatch_scale = 26.0;
        uniform float hatch = 0.85;
        uniform float black_below = 0.010;
        // things drawn without an outline: world boxes
        uniform int bare_count = 0;
        uniform vec3 bare_from[4];
        uniform vec3 bare_to[4];

        void vertex() {
            POSITION = vec4(VERTEX.xy, 1.0, 1.0);
        }

        float raw(vec2 uv) {
            return textureLod(depth_tex, uv, 0.0).r;
        }

        // depth without pinholes: a lone pixel deeper than both pairs of its
        // neighbours is a hairline seam, not an edge; a plane stays as it is
        float solid(vec2 uv, vec2 px) {
            float c = raw(uv);
            float h = min(raw(uv + vec2(px.x, 0.0)), raw(uv - vec2(px.x, 0.0)));
            float v = min(raw(uv + vec2(0.0, px.y)), raw(uv - vec2(0.0, px.y)));
            float both = min(h, v);
            float one = max(h, v);
            // two seam pixels side by side: deep only across, but much deeper
            return c < both ? both : (c < one * (1.0 - seam_deep) ? one : c);
        }

        // line at a point: second difference over the nearest depth around
        float line_at(vec2 uv, vec2 px, float w, bool clean, out float c, out float near_d) {
            vec2 o[4] = { vec2(px.x * w, 0.0), vec2(0.0, px.y * w), px * w * 0.75, vec2(px.x, -px.y) * w * 0.75 };
            c = clean ? solid(uv, px) : raw(uv);
            near_d = c;
            float l = 0.0;
            for (int i = 0; i < 4; i++) {
                float a = clean ? solid(uv + o[i], px) : raw(uv + o[i]);
                float b = clean ? solid(uv - o[i], px) : raw(uv - o[i]);
                l += abs(a + b - 2.0 * c) * (i < 2 ? 1.0 : 0.5);
                // far side of an edge: the divisor is the near thing, so the line covers both pixels
                if (i < 2) near_d = max(near_d, max(a, b));
            }
            return near_d > 0.0 ? smoothstep(edge_from, edge_to, l / near_d) : 0.0;
        }

        void fragment() {
            vec2 px = 1.0 / vec2(textureSize(depth_tex, 0));
            float c = texture(depth_tex, SCREEN_UV).r;
            vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, c, 1.0);
            vec3 view = v.xyz / v.w;
            float z = c > 0.0 ? -view.z : 1000.0;
            // ближняя вещь обведена толще дальней
            float w = mix(width_near, 1.0, smoothstep(1.0, 6.0, z));
            float cc;
            float near_d;
            float ink = line_at(SCREEN_UV, px, w, false, cc, near_d);
            // the seam pixel itself shows what is behind the wall: cover it with
            // the colour of the nearest neighbour
            vec3 patch_colour = vec3(0.0);
            bool seam = false;
            if (ink > 0.0) {
                ink = line_at(SCREEN_UV, px, w, true, cc, near_d);
                seam = cc > c;
                if (seam) {
                    vec2 best = vec2(px.x, 0.0);
                    if (raw(SCREEN_UV - vec2(px.x, 0.0)) > raw(SCREEN_UV + best)) best = -vec2(px.x, 0.0);
                    if (raw(SCREEN_UV + vec2(0.0, px.y)) > raw(SCREEN_UV + best)) best = vec2(0.0, px.y);
                    if (raw(SCREEN_UV - vec2(0.0, px.y)) > raw(SCREEN_UV + best)) best = -vec2(0.0, px.y);
                    patch_colour = textureLod(screen_tex, SCREEN_UV + best, 0.0).rgb;
                }
            }
            // the near side of the edge belongs to a bare thing: no line
            if (ink > 0.0 && bare_count > 0 && near_d > 0.0) {
                vec4 q = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, near_d, 1.0);
                vec3 at = (INV_VIEW_MATRIX * vec4(q.xyz / q.w, 1.0)).xyz;
                for (int i = 0; i < bare_count; i++) {
                    if (all(greaterThan(at, bare_from[i])) && all(lessThan(at, bare_to[i]))) ink = 0.0;
                }
            }
            float zn = near_d > 0.0 ? z * c / near_d : 1000.0;
            ink *= 1.0 - smoothstep(far_from, far_to, zn);

            // штрих и чёрное — по яркости кадра
            float lum = dot(texture(screen_tex, SCREEN_UV).rgb, vec3(0.299, 0.587, 0.114));
            float dark = 1.0 - smoothstep(black_below, hatch_below, lum);
            float lines = 0.0;
            if (dark > 0.0 && c > 0.0) {
                vec3 p = (INV_VIEW_MATRIX * vec4(view, 1.0)).xyz;
                // чем дальше, тем реже полосы: на экране они одной толщины
                float oct = log2(max(z, 0.25));
                float f0 = hatch_scale / exp2(floor(oct));
                float s = (p.x + p.y * 1.3 + p.z) * f0;
                float d0 = abs(fract(s) - 0.5) * 2.0;
                float d1 = abs(fract(s * 0.5) - 0.5) * 2.0;
                float d = mix(d0, d1, smoothstep(0.75, 1.0, fract(oct)));
                float aa = fwidth(s) * 1.5;
                lines = smoothstep(1.0 - dark - aa, 1.0 - dark + aa, d) * hatch * smoothstep(0.0, 0.25, dark);
                lines *= 1.0 - smoothstep(far_from, far_to, z);
            }
            ALBEDO = vec3(0.004, 0.003, 0.006);
            ALPHA = clamp(max(ink, lines), 0.0, 1.0);
            if (seam) {
                ALBEDO = mix(patch_colour, ALBEDO, ink);
                ALPHA = 1.0;
            }
        }
        """;
}
