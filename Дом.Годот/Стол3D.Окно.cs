// Окно сценок (F2 25.12, № 9, 11): улица за стеклом — небо по часу, дом напротив, снег
// по погоде — и сквозняк у щели. Прежде снег за стеклом был брусками на чёрном, одинаковым
// днём и ночью, а из щели летели шарики, и намёт у неё был «овальчиками». Теперь и то и
// другое — одним полотном с шейдером: иней перьями растёт от щели и сходит там, где
// заткнули, а из прорези тянет позёмку, тонкую и рваную.
// Что за окном, решает `Дом.Экран.УлицаСейчас`, где дует — сама сценка (`Конопатить.Дует`).

using Godot;

namespace Дом.Годот;

public partial class Стол3D
{
    private readonly List<(MeshInstance3D узел, ShaderMaterial м)> _сквозняки = new();
    private int _сквозняков;
    private MeshInstance3D? _улица;
    private ShaderMaterial? _улицей;
    private static readonly StringName П_ВЕРХА = "top", П_НИЗА = "low", П_НОЧЬ = "night", П_ПЕЛЕНА = "veil", П_СНЕГ = "snow", П_ВЕТЕР = "wind",
                                       П_ПОЛОВИНА = "half_size", П_ДУЕТ = "blow", П_ДЛИНА = "len", П_ВНИЗ = "down", П_ПЫЛЬ = "dust", П_ЗЕРНО = "seed";

    /// <summary>Сколько дня в комнате: 0 — одна лампа, 1 — за окном полдень.</summary>
    private float _день, _день_кадра;
    private static readonly Color ПРИ_ЛАМПЕ = new(0.62f, 0.6f, 0.56f), ПРИ_ДНЕ = new(1.05f, 1.14f, 1.26f);

    private void Окно_кончить()
    {
        if (Mathf.Abs(_день - _день_кадра) < 0.004f)
            return;
        _день = _день_кадра;
        _среда.AmbientLightColor = ПРИ_ЛАМПЕ.Lerp(ПРИ_ДНЕ, _день);
    }

    private void Окно_сначала()
    {
        _день_кадра = 0f;
        _сквозняков = 0;
        foreach (var (н, _) in _сквозняки)
            н.Visible = false;
        if (_улица is not null)
            _улица.Visible = false;
    }

    /// <summary>Улица за окном: полотно с серединой <paramref name="ц"/>, полразмера — ш и в. Одна на кадр.</summary>
    public void Улица(Vector3 ц, float ш, float в, in Дом.Экран.УлицаСейчас что, float время)
    {
        if (!_готов)
            return;
        if (_улица is null)
        {
            _улицей = new ShaderMaterial { Shader = new Shader { Code = УЛИЦА } };
            _улица = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * 2f }, MaterialOverride = _улицей, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _доска.AddChild(_улица);
        }
        _день_кадра = что.Светит;
        _улица.Visible = true;
        _улица.Transform = new Transform3D(Basis.FromScale(new Vector3(ш, в, 1f)), ц);
        _улицей!.SetShaderParameter(П_ПОЛОВИНА, new Vector2(ш, в));
        _улицей.SetShaderParameter(П_ВЕРХА, new Vector3(что.верх.X, что.верх.Y, что.верх.Z));
        _улицей.SetShaderParameter(П_НИЗА, new Vector3(что.низ.X, что.низ.Y, что.низ.Z));
        _улицей.SetShaderParameter(П_НОЧЬ, что.ночь);
        _улицей.SetShaderParameter(П_ПЕЛЕНА, что.пелена);
        _улицей.SetShaderParameter(П_СНЕГ, что.снег);
        _улицей.SetShaderParameter(П_ВЕТЕР, что.ветер);
        _улицей.SetShaderParameter(П_ВРЕМЯ, время);
    }

    /// <summary>Иней и сквозняк у щели: середина, стоймя ли, длина, сколько дует из каждого места
    /// (слева направо, сверху вниз), как тянет и несёт ли снежную пыль.</summary>
    public void Сквозняк(Vector3 ц, bool стоймя, float длина, float[] дует, float тянет, float пылит, int номер, float время)
    {
        if (!_готов)
            return;
        if (_сквозняков == _сквозняки.Count)
        {
            var м_ = new ShaderMaterial { Shader = _сквозняки.Count > 0 ? _сквозняки[0].м.Shader : new Shader { Code = СКВОЗНЯК } };
            var н = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * 2f }, MaterialOverride = м_, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _доска.AddChild(н);
            _сквозняки.Add((н, м_));
        }
        var (узел, м) = _сквозняки[_сквозняков++];
        const float ВБОК = 0.24f;
        var половина = new Vector2(длина / 2 + 0.12f, ВБОК);
        // вдоль щели — X полотна: у стоячей он смотрит вниз, и место 0 — верхнее
        var вдоль = стоймя ? Vector3.Down : Vector3.Right;
        var вбок = Vector3.Back.Cross(вдоль);
        узел.Visible = true;
        узел.Transform = new Transform3D(new Basis(вдоль * половина.X, вбок * половина.Y, Vector3.Back), ц);
        м.SetShaderParameter(П_ПОЛОВИНА, половина);
        м.SetShaderParameter(П_ДЛИНА, длина);
        м.SetShaderParameter(П_ДУЕТ, дует);
        м.SetShaderParameter(П_ВНИЗ, new Vector2(Vector3.Down.Dot(вдоль), Vector3.Down.Dot(вбок)));
        м.SetShaderParameter(П_ВЕТЕР, тянет);
        м.SetShaderParameter(П_ПЫЛЬ, пылит);
        м.SetShaderParameter(П_ЗЕРНО, (float)номер);
        м.SetShaderParameter(П_ВРЕМЯ, время);
    }

    private const string ШУМ_ОКНА = @"
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.55); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
float fbm(vec2 p) { return 0.55 * noise(p) + 0.28 * noise(p * 2.1 + 3.7) + 0.17 * noise(p * 4.3 + 9.1); }
";

    private const string УЛИЦА = @"
shader_type spatial;
render_mode unshaded, shadows_disabled;
uniform vec2 half_size = vec2(1.4, 1.3);
uniform vec3 top = vec3(0.4);
uniform vec3 low = vec3(0.6);
uniform float night = 0.0;
uniform float veil = 0.5;
uniform float snow = 0.5;
uniform float wind = 0.5;
uniform float clock = 0.0;
varying vec2 at;
" + ШУМ_ОКНА + @"
void vertex() { at = VERTEX.xy * half_size; }
// one depth of falling snow: a flake per cell, drawn out along its flight by the wind
float flakes(vec2 p, vec2 dir, float cell, float speed, float r, float key) {
    float stretch = 1.0 + 5.0 * wind * wind;
    vec2 side = vec2(-dir.y, dir.x);
    float sway = (1.0 - wind) * 0.35 * cell * sin(clock * 1.3 + key * 5.0 + p.y * 7.0);
    vec2 q = vec2(dot(p, dir) - clock * speed, dot(p, side) + sway) / vec2(cell * stretch, cell);
    float got = 0.0;
    for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) {
        vec2 c = floor(q) + vec2(float(a), float(b));
        float h = hash(c + key * 17.0);
        if (h > 0.10 + 0.85 * snow) { continue; }
        vec2 o = vec2(hash(c + key * 31.0 + 2.0), hash(c + key * 13.0 + 5.0));
        vec2 d = (q - c - 0.15 - 0.7 * o) * vec2(cell * stretch, cell);
        float s = r * (0.55 + 0.9 * hash(c + 41.0));
        got = max(got, 1.0 - smoothstep(0.35, 1.0, length(d / vec2(s * (1.0 + 3.0 * wind * wind), s))));
    }
    return got;
}
void fragment() {
    float y = clamp(at.y / half_size.y * 0.5 + 0.5, 0.0, 1.0);
    vec3 c = mix(low, top, smoothstep(0.35, 1.0, y));
    // the block across the yard: a flat roof and rows of dark windows; the veil swallows it
    float roof = 0.36 + 0.02 * step(0.35, fract(at.x * 1.7));
    float wall = (1.0 - smoothstep(roof, roof + 0.012, at.y)) * (1.0 - smoothstep(0.62, 0.632, at.x));
    vec2 w = fract(vec2(at.x / 0.15, at.y / 0.21));
    float pane = step(0.26, w.x) * step(w.x, 0.74) * step(0.30, w.y) * step(w.y, 0.78);
    float seam = 1.0 - 0.06 * step(0.94, w.x) - 0.06 * step(0.95, w.y);
    vec3 house = mix(low * 0.62, low * 0.62 * vec3(1.02, 0.98, 0.92), 0.5) * seam * (0.94 + 0.12 * fbm(at * 9.0));
    house = mix(house, low * 0.26, pane);
    house = mix(house, low * 1.05, (1.0 - smoothstep(0.0, 0.018, abs(at.y - roof))) * 0.7);
    c = mix(c, house, wall * (1.0 - smoothstep(0.30, 0.95, veil)) * 0.9);
    vec3 white = mix(vec3(0.90, 0.93, 0.97), vec3(0.23, 0.27, 0.34), night);
    // gusts: the storm goes past in waves
    vec2 dir = normalize(vec2(0.15 + 2.2 * wind, -1.0));
    float gust = fbm(vec2(dot(at, dir) * 1.1 - clock * (0.3 + 1.7 * wind), dot(at, vec2(-dir.y, dir.x)) * 3.2));
    c = mix(c, white * 0.88, smoothstep(0.42, 0.85, gust) * 0.55 * wind);
    float far = flakes(at, dir, 0.045, 0.16 + 0.9 * wind, 0.0030, 1.0) + flakes(at, dir, 0.065, 0.20 + 1.2 * wind, 0.0042, 2.0);
    float near = max(flakes(at, dir, 0.105, 0.26 + 1.6 * wind, 0.0062, 3.0), flakes(at, dir, 0.17, 0.34 + 2.1 * wind, 0.0088, 4.0));
    c = mix(c, white, clamp(far, 0.0, 1.0) * 0.55);
    c = mix(c, white * 1.06, near * 0.85);
    ALBEDO = c;
}";

    private const string СКВОЗНЯК = @"
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
uniform vec2 half_size = vec2(0.4, 0.24);
uniform float len = 0.6;
uniform float blow[6];
uniform vec2 down = vec2(0.0, -1.0);
uniform float wind = 0.5;
uniform float dust = 0.5;
uniform float seed = 0.0;
uniform float clock = 0.0;
varying vec2 at;
" + ШУМ_ОКНА + @"
void vertex() { at = VERTEX.xy * half_size; }
// how hard it blows at this point along the crack; nothing past its ends
float at_place(float u) {
    float s = clamp((u / len + 0.5) * 6.0 - 0.5, 0.0, 5.0);
    int i = int(floor(s));
    return mix(blow[i], blow[min(i + 1, 5)], smoothstep(0.0, 1.0, fract(s))) * (1.0 - smoothstep(len * 0.5 - 0.02, len * 0.5 + 0.02, abs(u)));
}
void fragment() {
    float v = abs(at.y), far = v - 0.016;
    vec2 key = vec2(seed * 7.3, sign(at.y) * 3.1);
    // hoarfrost: feathers grown out of the crack over the paint, longer where it blows harder
    float b = at_place(at.x + 0.02 * (noise(at * 30.0 + key) - 0.5));
    float tuft = noise(vec2(at.x * 19.0, 1.0) + key), needle = noise(vec2(at.x * 170.0 + 26.0 * far * (tuft - 0.5), far * 22.0) + key);
    float reach = (0.012 + 0.042 * tuft * tuft + 0.020 * needle) * smoothstep(0.02, 0.9, b);
    float grain = noise(at * 260.0 + key);
    float frost = (1.0 - smoothstep(reach * 0.35, reach + 0.0015, far)) * (0.45 + 0.55 * needle) * (0.62 + 0.38 * grain);
    frost *= step(0.0, far) * smoothstep(0.0, 0.12, b) * 0.92;
    // the draught: thin torn sheets of powder, driven out, slowing and sinking
    float t = clock * (0.10 + 0.34 * wind);
    vec2 p = at - down * 0.55 * v * v / 0.12;
    float r = abs(p.y), bb = at_place(p.x + 0.05 * (noise(vec2(p.x * 8.0, t * 4.0) + key) - 0.5));
    float curl = fbm(vec2(p.x * 7.0, r * 5.0 - t * 6.0) + key);
    float sheet = 1.0 - abs(2.0 * fbm(vec2(p.x * 15.0 + 1.6 * curl, r * 7.0 - t * 14.0) + key) - 1.0);
    sheet = smoothstep(0.66, 1.0, sheet) * smoothstep(0.22, 0.58, fbm(vec2(p.x * 4.0, t * 5.0) + key + 5.0));
    float gone = exp(-r / (0.035 + 0.045 * wind)) * (1.0 - smoothstep(0.7, 1.0, v / half_size.y));
    gone *= smoothstep(0.014, 0.026, v);          // not over the black of the crack itself
    float breath = sheet * gone * bb * (0.14 + 0.52 * dust);
    // the powder itself: grains a pixel wide riding the same stream
    vec2 g = vec2(p.x + 0.010 * curl, r - t * 0.55) / 0.0042;
    float speck = step(0.980, hash(floor(g) + key)) * step(0.35, curl) * smoothstep(0.014, 0.020, v) * exp(-r / 0.095) * bb * dust * (1.0 - smoothstep(0.7, 1.0, v / half_size.y));
    float a = max(frost, max(breath, speck * 0.75));
    ALBEDO = mix(vec3(0.80, 0.87, 0.95), vec3(0.92, 0.95, 0.98), max(needle * grain, speck));
    ROUGHNESS = 0.7;
    ALPHA = clamp(a, 0.0, 0.95);
}";
}
