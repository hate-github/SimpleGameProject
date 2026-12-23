// Подсветка вещи: контур мелом (24.12.2026, автор о прежней: «не нравится, как
// работает выделение важных вещей — оранжевая зона, сделай иначе, а то выглядит
// неважно»). Коробка вокруг вещи осталась, но не красит её: шейдер ищет в глубине
// кадра края того, что ВНУТРИ коробки, — обрыв и излом — и ведёт по ним светлую
// линию, дрожащую шесть раз в секунду, как обводка рисованного кадра. Сама вещь
// своего цвета. Меши знать не нужно (зал магазина слит в один), сквозь стену
// не светит: за стеной видна стена, а она вне коробки.

using Godot;

namespace Дом.Годот;

public partial class Подсветка3D : MeshInstance3D
{
    private readonly ShaderMaterial _вещество;
    private Node3D? _где;                      // за кем стоит: вещь могут подвинуть и убрать
    private float _сила;

    /// <summary>Горит ли (или загорается).</summary>
    public bool Горит { get; private set; }

    public Подсветка3D()
    {
        Name = "подсветка";
        Mesh = new BoxMesh { Size = Vector3.One };
        _вещество = new ShaderMaterial { Shader = new Shader { Code = КОД }, RenderPriority = 100 };
        MaterialOverride = _вещество;
        CastShadow = ShadowCastingSetting.Off;
        GIMode = GIModeEnum.Disabled;
        Visible = false;
    }

    /// <summary>Зажечь вокруг коробки <paramref name="размер"/> с осями и серединой
    /// <paramref name="оси"/>; <paramref name="где"/> — вещь: её нет — гаснет.</summary>
    public void Зажечь(Node3D? где, Transform3D оси, Vector3 размер)
    {
        _где = где;
        GlobalTransform = new Transform3D(оси.Basis.Orthonormalized().Scaled(Vector3.One), оси.Origin)
                          * Transform3D.Identity.Scaled(размер);
        Горит = true;
        Visible = true;
    }

    public void Погасить() => Горит = false;

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        if (Горит && _где is not null && !IsInstanceValid(_где))
            Горит = false;
        _сила = Mathf.MoveToward(_сила, Горит ? 1f : 0f, (float)delta * (Горит ? 1.5f : 4f));
        _вещество.SetShaderParameter("power", _сила);
        if (!Горит && _сила <= 0f)
            Visible = false;
    }

    private const string КОД = """
        shader_type spatial;
        render_mode unshaded, fog_disabled, depth_test_disabled, depth_draw_never, cull_front, shadows_disabled, blend_mix;

        uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
        uniform vec3 tint : source_color = vec3(1.0, 0.95, 0.80);
        uniform float power = 0.0;

        varying mat4 to_box;

        void vertex() {
            to_box = inverse(MODEL_MATRIX);
        }

        vec3 view_at(vec2 uv, mat4 inv_p) {
            vec4 v = inv_p * vec4(uv * 2.0 - 1.0, textureLod(depth_tex, uv, 0.0).r, 1.0);
            return v.xyz / v.w;
        }

        float hash(vec2 p) {
            return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453);
        }

        void fragment() {
            // the line boils: six drawings a second, half a pixel of wobble
            float frame = floor(TIME * 6.0);
            vec2 cell = floor(SCREEN_UV * VIEWPORT_SIZE / 14.0);
            vec2 wob = vec2(hash(cell + frame), hash(cell - frame * 1.7)) - 0.5;
            vec2 px = (1.4 + 0.6 * wob) * max(1.0, VIEWPORT_SIZE.y / 540.0) / VIEWPORT_SIZE;
            vec3 c = view_at(SCREEN_UV, INV_PROJECTION_MATRIX);
            vec3 l = view_at(SCREEN_UV - vec2(px.x, 0.0), INV_PROJECTION_MATRIX);
            vec3 r = view_at(SCREEN_UV + vec2(px.x, 0.0), INV_PROJECTION_MATRIX);
            vec3 u = view_at(SCREEN_UV - vec2(0.0, px.y), INV_PROJECTION_MATRIX);
            vec3 d = view_at(SCREEN_UV + vec2(0.0, px.y), INV_PROJECTION_MATRIX);
            // the nearest of the five owns the edge: the line stays on the thing, not on the wall
            vec3 n = c;
            if (l.z > n.z) { n = l; }
            if (r.z > n.z) { n = r; }
            if (u.z > n.z) { n = u; }
            if (d.z > n.z) { n = d; }
            vec3 b = abs((to_box * INV_VIEW_MATRIX * vec4(n, 1.0)).xyz);
            // what the player holds (the basket at arm's length) is not the thing
            float inside = step(max(b.x, max(b.y, b.z)), 0.498) * smoothstep(0.75, 0.95, -n.z);
            float bend = max(abs(l.z + r.z - 2.0 * c.z), abs(u.z + d.z - 2.0 * c.z)) / max(0.3, -c.z);
            float line = smoothstep(0.010, 0.026, bend);
            float breath = 0.72 + 0.28 * sin(TIME * 2.6);
            ALBEDO = tint;
            ALPHA = inside * power * line * breath;
        }
        """;
}
