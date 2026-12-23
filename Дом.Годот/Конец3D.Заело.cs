// «Жить» — обман (23.12.2026, решение автора): кухня и мама — та же симуляция.
// Мама поздоровалась — картинку дёрнуло, и она здоровается ещё раз, слово в
// слово; а кухня с этой секунды — на экране: строки, бегущая полоса, номер
// в углу, тот же, что на браслете. Объяснять это некому и не надо.

using Godot;

namespace Дом.Годот;

public partial class Конец3D
{
    /// <summary>Столько секунд рвёт картинку; дальше она просто на экране.</summary>
    private const float РВЁТ = 0.75f;

    private ColorRect? _экраном;
    private Label? _номер_экрана;
    private float _заело = -1f;
    private readonly List<CpuParticles3D> _пар = new();

    public bool Заела => _заело >= 0f;

    /// <summary>Картинку заело: всё встаёт, и видно, что это картинка.</summary>
    public void Заело()
    {
        _заело = 0f;
        if (_экраном is null)
        {
            // фильтр уже брал кадр: чтобы взять его ещё раз, нужна своя копия
            AddChild(new BackBufferCopy { CopyMode = BackBufferCopy.CopyModeEnum.Viewport, Name = "копия_кадра" });
            _экраном = new ColorRect { MouseFilter = MouseFilterEnum.Ignore, Material = new ShaderMaterial { Shader = new Shader { Code = ЭКРАНОМ } } };
            AddChild(_экраном);
            _экраном.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _номер_экрана = new Label { Text = Дом.Экран.Колония.СВОЯ.ToString(), MouseFilter = MouseFilterEnum.Ignore, AnchorLeft = 0.075f, AnchorTop = 0.085f };
            _номер_экрана.AddThemeFontOverride("font", ЗалUI.ШРИФТ);
            _номер_экрана.AddThemeFontSizeOverride("font_size", 30);
            _номер_экрана.AddThemeColorOverride("font_color", new Color("#cfeee4"));
            AddChild(_номер_экрана);
        }
        _экраном.Visible = _номер_экрана!.Visible = true;
        Звук("радио_помехи", -15f);
        foreach (var з in _звучит.SkipLast(1))
            if (IsInstanceValid(з))
                з.StreamPaused = true;
        _пар.Clear();
        _пар.AddRange(_сцена!.FindChildren("*", "CPUParticles3D", true, false).OfType<CpuParticles3D>());
        foreach (var ч in _пар)
            ч.SpeedScale = 0;
        Заело_кадр(0f);
    }

    private void Не_заело()
    {
        _заело = -1f;
        _пар.Clear();
        if (_экраном is not null)
            _экраном.Visible = _номер_экрана!.Visible = false;
    }

    private void Заело_кадр(float dt)
    {
        if (_заело < 0f || _экраном?.Material is not ShaderMaterial м)
            return;
        float было = _заело;
        _заело += dt;
        м.SetShaderParameter("t", _заело);
        м.SetShaderParameter("burst", Mathf.Clamp(1f - _заело / РВЁТ, 0f, 1f));
        if (было >= РВЁТ || _заело < РВЁТ)
            return;
        // отпустило: чайник кипит дальше, помех не слышно
        foreach (var ч in _пар)
            if (IsInstanceValid(ч))
                ч.SpeedScale = 1;
        for (int i = 0; i < _звучит.Count; i++)
            if (IsInstanceValid(_звучит[i]))
            {
                if (i == _звучит.Count - 1)
                    _звучит[i].Stop();
                else
                    _звучит[i].StreamPaused = false;
            }
    }

    // шейдер — латиницей: кириллицу шейдеры Godot не принимают
    private const string ЭКРАНОМ = @"
shader_type canvas_item;
uniform sampler2D screen : hint_screen_texture, filter_linear, repeat_disable;
uniform float t = 0.0;
uniform float burst = 0.0;
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void fragment() {
	vec2 p = SCREEN_UV - 0.5;
	// выпуклое стекло: картинка чуть меньше экрана, за краем темно
	vec2 q = p * (1.07 + 0.16 * dot(p, p));
	float row = floor(SCREEN_UV.y * 54.0);
	float beat = floor(t * 22.0);
	float tear = burst * step(0.55, h(vec2(row, beat))) * (h(vec2(row + 3.0, beat)) - 0.5) * 0.22;
	float slow = fract(SCREEN_UV.y * 0.9 - t * 0.16);
	float band = smoothstep(0.0, 0.06, slow) * smoothstep(0.16, 0.06, slow);
	q.x += tear + band * 0.0022 * sin(SCREEN_UV.y * 260.0 + t * 30.0);
	vec2 u = q + 0.5;
	float split = 0.0016 + 0.012 * burst;
	vec3 c = vec3(texture(screen, u + vec2(split, 0.0)).r, texture(screen, u).g, texture(screen, u - vec2(split, 0.0)).b);
	float l = dot(c, vec3(0.30, 0.59, 0.11));
	c = mix(c, l * vec3(0.80, 1.06, 0.98), 0.50);
	c *= 0.86 + 0.20 * step(0.5, fract(SCREEN_UV.y * 160.0));
	c += band * 0.055;
	c = mix(c, vec3(h(floor(SCREEN_UV * vec2(320.0, 180.0)) + beat)), 0.45 * burst + 0.035);
	vec2 e = abs(q) - vec2(0.5);
	float edge = max(e.x, e.y);
	c *= smoothstep(0.004, -0.012, edge) * (1.0 - 1.1 * dot(p, p));
	COLOR = vec4(c, 1.0);
}
";
}
