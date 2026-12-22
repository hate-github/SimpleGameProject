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
// Штрих лежит на вещах, а не на экране: полосы считаются по точке мира, иначе
// при повороте головы они ехали бы по стенам, как грязь на стекле.
//
// Шейдер — латиницей: кириллицу шейдеры Godot не принимают.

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
        // штрих: ниже какой яркости и сколько полос на метр
        uniform float hatch_below = 0.060;
        uniform float hatch_scale = 26.0;
        uniform float hatch = 0.85;
        uniform float black_below = 0.010;

        void vertex() {
            POSITION = vec4(VERTEX.xy, 1.0, 1.0);
        }

        float lap(vec2 uv, vec2 o, float c) {
            float a = texture(depth_tex, uv + o).r + texture(depth_tex, uv - o).r - 2.0 * c;
            return abs(a);
        }

        void fragment() {
            vec2 px = 1.0 / vec2(textureSize(depth_tex, 0));
            float c = texture(depth_tex, SCREEN_UV).r;
            vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, c, 1.0);
            vec3 view = v.xyz / v.w;
            float z = c > 0.0 ? -view.z : 1000.0;
            // ближняя вещь обведена толще дальней
            float w = mix(width_near, 1.0, smoothstep(1.0, 6.0, z));
            float l = lap(SCREEN_UV, vec2(px.x * w, 0.0), c) + lap(SCREEN_UV, vec2(0.0, px.y * w), c)
                    + 0.5 * lap(SCREEN_UV, px * w * 0.75, c) + 0.5 * lap(SCREEN_UV, vec2(px.x, -px.y) * w * 0.75, c);
            // у дальней стороны края делитель — ближняя вещь: линия ложится на обе точки
            float near_d = max(c, max(max(texture(depth_tex, SCREEN_UV + vec2(px.x * w, 0.0)).r, texture(depth_tex, SCREEN_UV - vec2(px.x * w, 0.0)).r),
                                      max(texture(depth_tex, SCREEN_UV + vec2(0.0, px.y * w)).r, texture(depth_tex, SCREEN_UV - vec2(0.0, px.y * w)).r)));
            float ink = near_d > 0.0 ? smoothstep(edge_from, edge_to, l / near_d) : 0.0;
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
        }
        """;
}
