// Иней на стекле (план ночи 30.11.2026, блок 4). Холод в комнате был виден
// только числом у печи. Теперь своё окно затягивает инеем: морозный узор
// шумом по миру, тем гуще, чем холоднее (градусы `Подача.Внутри`, то же
// число, что печь говорит словами): при +5° инея нет, к −15° стекло
// затянуто почти целиком. Наложение поверх стекла — рамы и доски не трогает.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private ShaderMaterial? _иней;
    private float _иней_сила;

    /// <summary>Сколько инея при такой температуре в комнате: 0 — нет, 1 — сплошь.</summary>
    public static float Иней_при(double градусов) => Mathf.Clamp((float)((5.0 - градусов) / 20.0), 0f, 1f);

    private ShaderMaterial Иней_вещество()
    {
        if (_иней is not null)
            return _иней;
        _иней = new ShaderMaterial { Shader = new Shader { Code = ИНЕЙ } };
        _иней.SetShaderParameter("frost", _иней_сила);
        return _иней;
    }

    /// <summary>Наложить иней на стекло (меш окна своей квартиры).</summary>
    private void Заиндеветь(MeshInstance3D стекло) => стекло.MaterialOverlay = Иней_вещество();

    private Tween? _глазок;

    /// <summary>
    /// Продышать глазок (вечер 02.12): в инее своего окна у этой точки —
    /// чистый круг в 0.24 м, и он зарастает за <paramref name="секунд"/>.
    /// </summary>
    public void Продышать(Vector3 где, float секунд)
    {
        var в = Иней_вещество();
        в.SetShaderParameter("hole", где);
        в.SetShaderParameter("hole_r", ГЛАЗОК_М);
        _глазок?.Kill();
        _глазок = CreateTween();
        _глазок.TweenMethod(Callable.From<float>(r => в.SetShaderParameter("hole_r", r)), ГЛАЗОК_М, 0f, секунд)
               .SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
    }

    /// <summary>Поперечник глазка, м.</summary>
    public const float ГЛАЗОК_М = 0.24f;

    /// <summary>Сколько глазка ещё не заросло (проба), м.</summary>
    public float Глазок_сейчас => _иней is null ? 0f : (float)_иней.GetShaderParameter("hole_r");

    /// <summary>Холод в комнате — иней на всех её окнах.</summary>
    public void Иней(double градусов)
    {
        _иней_сила = Иней_при(градусов);
        _иней?.SetShaderParameter("frost", _иней_сила);
    }

    // Окна подъезда (ночь 30.11, блок 41): свой иней — по холоду подъезда
    // (`Подача.Подъезд`), а не своей комнаты.
    private ShaderMaterial? _иней_подъезда;
    private float _иней_подъезда_сила;

    private ShaderMaterial Иней_подъезда_вещество()
    {
        if (_иней_подъезда is not null)
            return _иней_подъезда;
        _иней_подъезда = new ShaderMaterial { Shader = new Shader { Code = ИНЕЙ } };
        _иней_подъезда.SetShaderParameter("frost", _иней_подъезда_сила);
        return _иней_подъезда;
    }

    /// <summary>Холод в подъезде — иней на его окнах.</summary>
    public void Иней_подъезда(double градусов)
    {
        _иней_подъезда_сила = Иней_при(градусов);
        _иней_подъезда?.SetShaderParameter("frost", _иней_подъезда_сила);
    }

    /// <summary>Сила инея на окнах подъезда (проба).</summary>
    public float Иней_подъезда_сейчас => _иней_подъезда_сила;

    /// <summary>Сила инея сейчас (проба).</summary>
    public float Иней_сейчас => _иней_сила;

    // Шейдер латиницей: кириллицу шейдеры Godot не принимают.
    private const string ИНЕЙ = @"
shader_type spatial;
render_mode blend_mix, cull_disabled, depth_draw_never, specular_disabled;

uniform float frost : hint_range(0.0, 1.0) = 0.0;
uniform vec3 hole = vec3(0.0, -1000.0, 0.0);
uniform float hole_r = 0.0;

float hash3(vec3 p) {
	p = fract(p * 0.3183099 + 0.1);
	p *= 17.0;
	return fract(p.x * p.y * p.z * (p.x + p.y + p.z));
}
float noise3(vec3 p) {
	vec3 i = floor(p);
	vec3 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash3(i), hash3(i + vec3(1,0,0)), f.x), mix(hash3(i + vec3(0,1,0)), hash3(i + vec3(1,1,0)), f.x), f.y),
	           mix(mix(hash3(i + vec3(0,0,1)), hash3(i + vec3(1,0,1)), f.x), mix(hash3(i + vec3(0,1,1)), hash3(i + vec3(1,1,1)), f.x), f.y), f.z);
}
float fbm(vec3 p) {
	float v = 0.0;
	float a = 0.5;
	for (int k = 0; k < 5; k++) { v += a * noise3(p); p *= 2.07; a *= 0.5; }
	return v;
}

void fragment() {
	vec3 wp = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float n = fbm(wp * 9.0) * 0.65 + fbm(wp * 47.0) * 0.35;
	// frost grows from the sill: it is colder below
	n += (0.5 - fract(wp.y / 2.8)) * 0.15;
	float edge = 0.85 - frost * 0.75;
	float cover = smoothstep(edge, edge + 0.12, n);
	// a peephole breathed into the frost: clear in the middle, ragged at the rim
	if (hole_r > 0.002) {
		// in the plane of the glass: the item sits mid-wall, the pane is offset outward
		vec3 nw = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
		vec3 dv = wp - hole;
		dv -= nw * dot(dv, nw);
		float d = length(dv) + (n - 0.5) * 0.04;
		cover *= smoothstep(hole_r * 0.55, hole_r, d);
	}
	ALBEDO = vec3(0.86, 0.9, 0.94);
	ROUGHNESS = 0.9;
	ALPHA = cover * 0.88 * smoothstep(0.0, 0.08, frost);
}
";
}
