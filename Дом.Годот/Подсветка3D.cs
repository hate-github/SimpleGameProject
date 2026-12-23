// Подсветка вещи (правка автора 23.12.2026): коробка вокруг неё, а шейдер красит
// тёплым всё, что видно ВНУТРИ коробки, — по глубине кадра. Меши вещи знать
// не нужно (зал магазина слит в один, тушёнка на доске — вещь без своего узла),
// сквозь стену не светит: за стеной видна стена, а она вне коробки. Свет ходит
// волной снизу вверх — глаз ловит движение, а не цвет.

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
        uniform vec3 tint : source_color = vec3(1.0, 0.55, 0.08);
        uniform float power = 0.0;

        varying mat4 to_box;

        void vertex() {
            to_box = inverse(MODEL_MATRIX);
        }

        void fragment() {
            float d = textureLod(depth_tex, SCREEN_UV, 0.0).r;
            vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0);
            vec3 world = (INV_VIEW_MATRIX * vec4(v.xyz / v.w, 1.0)).xyz;
            vec3 b = (to_box * vec4(world, 1.0)).xyz;
            vec3 a = abs(b);
            // soft edge of the box: no hard square on the wall behind
            float inside = 1.0 - smoothstep(0.42, 0.5, max(a.x, max(a.y, a.z)));
            float pulse = 0.5 + 0.5 * sin(TIME * 3.0);
            float wave = smoothstep(0.16, 0.0, abs(fract(b.y * 0.5 + 0.5 - TIME * 0.45) - 0.5));
            // over, not added: on a white fridge there is nothing left to add
            ALBEDO = tint;
            ALPHA = inside * power * (0.12 + 0.16 * pulse + 0.34 * wave);
        }
        """;
}
