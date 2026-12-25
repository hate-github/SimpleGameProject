// Вещь уходит в карман вне времени — на глазах (25.12.2026, закон — `Дом.Экран.УходВКарман`):
// поднялась над ладонью, сжалась в черту, черта — в точку, точка вспыхнула холодным. Узел
// вешают рядом с вещью и ведут кадром; сам он — вспышка и свет.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ВещьУходит : Node3D
{
    // Звезда о четырёх лучах, ядро и кольцо — всегда лицом к камере.
    private const string ВСПЫШКА = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled, blend_add, depth_test_disabled;
uniform float flash = 0.0;
uniform float ring = 0.0;
uniform vec3 tint : source_color = vec3(0.62, 0.74, 1.0);
void vertex() {
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
}
void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float r = length(p);
	float ray = max(0.018 / (abs(p.y) * 6.0 + 0.018) * smoothstep(1.0, 0.0, abs(p.x)),
	                0.018 / (abs(p.x) * 9.0 + 0.018) * smoothstep(0.62, 0.0, abs(p.y)));
	float core = smoothstep(0.30, 0.0, r);
	float edge = mix(0.10, 0.92, sqrt(ring));
	float circle = smoothstep(0.055 * (1.0 - ring) + 0.012, 0.0, abs(r - edge)) * step(0.001, ring) * (1.0 - ring) * (1.0 - ring);
	float a = flash * (core * 1.4 + ray) + circle * 0.8;
	ALBEDO = mix(tint, vec3(1.0), clamp(flash * core * 1.5, 0.0, 1.0)) * a;
	ALPHA = clamp(a, 0.0, 1.0);
}";

    private static Shader? _шейдер;
    private readonly ShaderMaterial _м;
    private readonly MeshInstance3D _звезда;
    private readonly OmniLight3D _свет;
    private readonly StandardMaterial3D _накал = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.80f, 0.88f, 1f, 0f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
    };
    private readonly Node3D _вещь;
    private readonly Transform3D _была;

    /// <summary><paramref name="вещь"/> — что уходит: узел-сосед, его и сжимают.</summary>
    public ВещьУходит(Node3D вещь, float размах = 0.34f)
    {
        Name = "уходит";
        _вещь = вещь;
        _была = вещь.Transform;
        Position = вещь.Position;
        _м = new ShaderMaterial { Shader = _шейдер ??= new Shader { Code = ВСПЫШКА } };
        AddChild(_звезда = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = Vector2.One * размах }, MaterialOverride = _м, Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        AddChild(_свет = new OmniLight3D { LightColor = new Color("#a9c2ff"), LightEnergy = 0f, OmniRange = 1.6f });
        // вещь белеет, сжимаясь: сверху — светлая плёнка
        foreach (var м in вещь.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            м.MaterialOverlay = _накал;
    }

    /// <summary>Доля ухода: 0 — в руке, 1 — нигде.</summary>
    public void В(float доля)
    {
        var у = УходВКарман.В(доля);
        bool есть = у.вширь > 0.001f;
        _вещь.Visible = есть;
        // встаёт прямо, лицом к глазам, — и плющится уже по экрану, а не по своим осям
        var прямо = new Basis(new Quaternion(_была.Basis.Orthonormalized()).Slerp(Quaternion.Identity, у.накал));
        float мера = _была.Basis.Scale.X;
        if (есть)
            _вещь.Transform = new Transform3D(
                Basis.FromScale(new Vector3(у.вширь, Mathf.Max(у.ввысь, 0.02f), Mathf.Max(у.ввысь, 0.02f)))
                * прямо * new Basis(Vector3.Up, у.оборот) * Basis.FromScale(Vector3.One * мера),
                _была.Origin + new Vector3(0, у.подъём, 0));
        _накал.AlbedoColor = _накал.AlbedoColor with { A = у.накал };
        Position = _была.Origin + new Vector3(0, у.подъём, 0);
        _звезда.Visible = у.вспышка > 0f || у.кольцо is > 0f and < 1f;
        _м.SetShaderParameter("flash", у.вспышка);
        _м.SetShaderParameter("ring", у.кольцо);
        _свет.LightEnergy = 1.6f * у.вспышка;
    }
}
