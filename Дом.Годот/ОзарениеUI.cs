// Просьба, что вспыхивает в голове (25.12.2026, замечание автора № 47: «подсказку, куда убрать,
// сделать красивее, она как будто вспыхивает в мозгу»). Не плашка: во тьме расходятся тонкие
// горящие нити, слово влетает крупным и садится, а нити гаснут и раз в две секунды вспыхивают
// снова — пока герой не сделает.

using Godot;

namespace Дом.Годот;

public partial class ОзарениеUI : Control
{
    private const string НИТИ = @"
shader_type canvas_item;
uniform float t = 0.0;
uniform float k = 0.0;
uniform float shown = 0.0;
uniform vec2 stretch = vec2(1.0);
float h(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n(vec3 p) { vec3 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
	return mix(mix(mix(h(i), h(i+vec3(1,0,0)), f.x), mix(h(i+vec3(0,1,0)), h(i+vec3(1,1,0)), f.x), f.y),
	           mix(mix(h(i+vec3(0,0,1)), h(i+vec3(1,0,1)), f.x), mix(h(i+vec3(0,1,1)), h(i+vec3(1,1,1)), f.x), f.y), f.z); }
void fragment() {
	vec2 p = (UV - 0.5) * 2.0 * stretch;
	float r = length(p);
	vec2 dir = p / max(r, 0.001);
	// нить держит своё направление и виляет — как ток по веткам
	float sway = (n(vec3(dir * 1.6, r * 5.0 - t * 0.5)) - 0.5) * (0.5 + r * 1.4);
	dir = mat2(vec2(cos(sway), sin(sway)), vec2(-sin(sway), cos(sway))) * dir;
	float a = 1.0 - abs(n(vec3(dir * 3.1, 1.0 + r * 0.7)) * 2.0 - 1.0);
	float b = 1.0 - abs(n(vec3(dir * 6.3, 5.0 + r * 1.6)) * 2.0 - 1.0);
	float thin = smoothstep(0.955 - 0.02 * k, 1.0, a) + 0.6 * smoothstep(0.965 - 0.02 * k, 1.0, b);
	// бежит от середины к краям
	float reach = 0.52 + 0.44 * clamp(k, 0.0, 1.2);
	float fall = smoothstep(reach, reach * 0.25, r) * smoothstep(0.06, 0.20, r);
	float run = 0.55 + 0.45 * sin(r * 16.0 - t * 7.0 + a * 9.0);
	float line = thin * fall * (0.46 + 0.9 * k) * (0.6 + 0.4 * run);
	float core = exp(-r * r * 9.0) * (0.10 + 0.55 * k);
	vec3 hot = mix(vec3(1.0, 0.45, 0.10), vec3(1.0, 0.94, 0.78), clamp(line * 0.9 + core, 0.0, 1.0));
	// под словом — тень: на свету нитей буквы не тонут
	float dark = exp(-p.x * p.x * 5.0 - p.y * p.y * 26.0) * 0.62;
	float light = clamp(line + core * 0.55, 0.0, 1.0);
	COLOR = vec4(hot * light / max(light + dark * (1.0 - light), 0.001), clamp(light + dark * (1.0 - light), 0.0, 1.0) * shown);
}";

    private readonly ColorRect _нити;
    private readonly ShaderMaterial _м;
    private readonly Label _слово;
    private float _t, _видно;

    private static readonly StringName ВРЕМЯ = "t", СИЛА = "k", ВИДНО = "shown";

    /// <summary>Через столько секунд вспыхивает опять.</summary>
    private const float СНОВА = 2.2f;

    public ОзарениеUI()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _м = new ShaderMaterial { Shader = new Shader { Code = НИТИ } };
        _нити = new ColorRect { Material = _м, MouseFilter = MouseFilterEnum.Ignore };
        _слово = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        Стиль.Заголовком(_слово, 46);
        _слово.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.02f, 0.01f, 0.95f));
        _слово.AddThemeConstantOverride("outline_size", 10);
        AddChild(_нити);
        AddChild(_слово);
        Visible = false;
    }

    /// <summary>Кадр: что просить (пусто — ничего) и где середина вспышки.</summary>
    public void Кадр(string что, Vector2 где, float мера, float dt)
    {
        bool да = что.Length > 0;
        if (да && _видно <= 0f)
            _t = 0f;
        if (да && !string.Equals(_слово.Text, что, StringComparison.Ordinal))
            _слово.Text = что;
        _t += dt;
        // взялся — гаснет разом, а не тает: понял
        _видно = Mathf.MoveToward(_видно, да ? 1f : 0f, dt * (да ? 14f : 7f));
        Visible = _видно > 0f;
        if (!Visible)
            return;
        float опять = Mathf.PosMod(_t, СНОВА), сила = _t < СНОВА ? 1.35f * Mathf.Exp(-_t * 3.0f) : 0.75f * Mathf.Exp(-опять * 3.4f);
        var размер = new Vector2(760, 460) * мера;
        _нити.Size = размер;
        _нити.Position = где - размер / 2;
        _м.SetShaderParameter("stretch", new Vector2(1.35f, 0.82f));
        _м.SetShaderParameter(ВРЕМЯ, _t);
        _м.SetShaderParameter(СИЛА, сила);
        _м.SetShaderParameter(ВИДНО, _видно);
        // слово влетает крупным и садится; на каждой вспышке чуть вздрагивает
        _слово.ResetSize();
        _слово.PivotOffset = _слово.Size / 2;
        _слово.Position = где - _слово.Size / 2;
        _слово.Scale = Vector2.One * мера * (1f + 0.85f * Mathf.Exp(-_t * 11f) + (_t < СНОВА ? 0f : 0.05f * Mathf.Exp(-опять * 6f)));
        _слово.Modulate = new Color("#f3c27a").Lerp(new Color("#fffbf0"), Mathf.Clamp(сила * 1.1f, 0f, 1f)) with { A = _видно };
    }
}
