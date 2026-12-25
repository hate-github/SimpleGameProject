// Глаз показывает дверь (25.12.2026, замечание автора № 44: «глаз слегка отлетел и показал
// дверь… на двери возникает слабый эффект для антуража, а потом глаз возвращается»).
//
// Отлетает вбок и дальше, смотрит на дверь и светит туда же; по щелям двери — свет с той
// стороны, на пол перед ней ложится дорожка. Сколько отлететь — `Дом.Экран.Зал.ОТЛЁТ_*`.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Зал3D
{
    private const string ЩЕЛИ = @"
shader_type spatial;
render_mode unshaded, blend_add, shadows_disabled, fog_disabled, cull_disabled, depth_draw_never;
uniform float t = 0.0;
uniform float show = 0.0;
uniform vec2 half_ = vec2(0.50, 1.03);
uniform vec2 quad = vec2(2.6, 3.0);
uniform vec3 tint : source_color = vec3(1.0, 0.84, 0.52);
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
	return mix(mix(h(i), h(i+vec2(1,0)), f.x), mix(h(i+vec2(0,1)), h(i+vec2(1,1)), f.x), f.y); }
void fragment() {
	vec2 p = (UV - 0.5) * quad;
	vec2 q = abs(p) - half_;
	float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0);
	float run = 0.62 + 0.38 * n(vec2((p.x + p.y) * 3.0, t * 0.9));
	float seam = smoothstep(0.026, 0.004, abs(d)) * run;
	// наружу — лучами: щель узкая, свет из неё веером
	vec2 e = clamp(p, -half_, half_);
	vec2 out_ = p - e;
	float along = abs(q.x) < abs(q.y) ? e.x : e.y;
	float rays = 0.35 + 0.65 * smoothstep(0.35, 0.75, n(vec2(along * 9.0 + t * 0.12, t * 0.35)));
	float halo = d > 0.0 ? exp(-d * 6.5) * 0.42 * rays : exp(d * 15.0) * 0.18;
	float a = (seam + halo * run) * show;
	ALBEDO = mix(tint, vec3(1.0, 0.96, 0.84), seam) * a;
	ALPHA = clamp(a, 0.0, 1.0);
}";

    private float _показ, _показ_цель;
    private Vector3 _глаз_дом;
    private ShaderMaterial? _щели;
    private MeshInstance3D? _щели_меш;
    private SpotLight3D? _дорожка;

    /// <summary>Середина двери — в осях мира: на неё смотрит и герой.</summary>
    public Vector3 Дверь_где => GlobalPosition + new Vector3(0, 1.05f, Зал.ДВЕРЬ_Z);

    /// <summary>Где глаз сейчас — в осях мира.</summary>
    public Vector3 Глаз_где => _глаз_меш.GlobalPosition;

    /// <summary>Отлететь и показать дверь — или вернуться.</summary>
    public void Показать_дверь(bool да)
    {
        _показ_цель = да ? 1f : 0f;
        if (!да || _щели is not null)
            return;
        _щели = new ShaderMaterial { Shader = new Shader { Code = ЩЕЛИ } };
        AddChild(_щели_меш = new MeshInstance3D
        {
            Name = "щели_двери", Mesh = new QuadMesh { Size = new Vector2(2.6f, 3.0f) }, MaterialOverride = _щели,
            Position = new Vector3(0, 1.03f, Зал.ДВЕРЬ_Z + 0.10f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        AddChild(_дорожка = new SpotLight3D
        {
            Position = new Vector3(0, 1.3f, Зал.ДВЕРЬ_Z + 0.25f), RotationDegrees = new Vector3(-24, 180, 0),
            LightColor = new Color("#ffd9a0"), LightEnergy = 0f, SpotRange = 7f, SpotAngle = 34f, SpotAttenuation = 0.8f,
        });
    }

    /// <summary>Кадр показа: где глаз, куда светит, как горят щели.</summary>
    private void Показ_кадр(float dt)
    {
        if (_показ == 0f && _показ_цель == 0f)
            return;
        _показ = Mathf.MoveToward(_показ, _показ_цель, dt / Зал.ОТЛЁТ_СЕКУНД);
        float д = _показ * _показ * (3f - 2f * _показ);
        // вбок уходит дугой: сперва от двери, потом вглубь
        var где = _глаз_дом + new Vector3(Зал.ОТЛЁТ_X * д, Зал.ОТЛЁТ_Y * д + 0.9f * Mathf.Sin(д * Mathf.Pi), Зал.ОТЛЁТ_Z * д * д);
        _глаз_меш.Transform = new Transform3D(Basis.LookingAt(где - new Vector3(0, 1.6f, 1.5f), Vector3.Up), где);
        _глаз_свет.Transform = new Transform3D(Basis.Identity, где)
            .LookingAt(new Vector3(0, 0, 0.5f).Lerp(new Vector3(0, 0.6f, Зал.ДВЕРЬ_Z), д), Vector3.Up);
        _глаз_свет.SpotAngle = Mathf.Lerp(42f, 17f, д);
        float видно = Mathf.Clamp((_показ - 0.35f) / 0.65f, 0f, 1f);
        _щели?.SetShaderParameter("t", _свои_часы);
        _щели?.SetShaderParameter("show", видно);
        if (_щели_меш is { } м)
            м.Visible = видно > 0f;
        if (_дорожка is { } с)
            с.LightEnergy = 2.2f * видно * (0.9f + 0.1f * Mathf.Sin(_свои_часы * 2.3f));
    }

    /// <summary>Куда смотрит глаз: на героя, а пока показывает дверь — на неё.</summary>
    private Vector3 Взгляд_на(Vector3 герой) => _показ_цель > 0f ? Дверь_где : герой;
}
