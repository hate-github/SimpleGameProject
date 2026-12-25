// Подложка под словами — осколок обугленной корки или дым (25.12.2026, правила —
// `Дом.Экран.ПлашкаСлов`). Прямоугольник сменился на вот это: край ломаный, тлеет,
// форма — от настроения того, кто говорит.
//
// Раскрывается за печатью: сколько сказано, столько и корки, — пустая доска во всю будущую
// строку («вещь пр……») и была той «просто прямоугольной» плашкой. Кончилась фраза —
// смыкается в черту, как веко.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ПлашкаUI : ColorRect
{
    private const string КОРКА = @"
shader_type canvas_item;
uniform vec2 size = vec2(400.0, 80.0);      // весь прямоугольник, точек
uniform vec2 at = vec2(0.0);                // где он на экране: рисунок края стоит, а не едет за печатью
uniform float px = 1.0;                     // точек экрана в точке меры
uniform float pad = 30.0;                   // запас вокруг корки — под жар и дым
uniform float t = 0.0;
uniform float chip = 4.0;
uniform float sharp = 0.3;
uniform float heat = 2.0;
uniform float bow = 0.0;
uniform float tilt = 0.0;
uniform float shake = 0.0;
uniform float smoke = 0.0;
uniform float cracks = 0.2;
uniform float body = 0.03;
uniform float solid = 0.93;
uniform float shown = 1.0;
uniform float seed = 0.0;
uniform float big = 5.0;
uniform vec3 tint : source_color = vec3(0.8, 0.46, 0.18);
uniform sampler2D grain : filter_linear, repeat_enable;      // шум и швы — готовые (`Дом.Экран.УзорКорки`)
uniform sampler2D seam : filter_linear, repeat_enable;
float h(vec2 p) { return texelFetch(grain, ivec2(mod(p, 64.0)), 0).r; }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f); return textureLod(grain, (i + f + 0.5) / 64.0, 0.0).r; }
// край: волной или остриём
float edge(float x, float row) {
	float wave = n(vec2(x * 0.020, row)) * 0.65 + n(vec2(x * 0.061, row + 5.0)) * 0.35;
	float c = x * 0.034 + n(vec2(x * 0.011, row + 9.0)) * 2.0;
	float k = floor(c), f = fract(c), a = h(vec2(k, row)), b = h(vec2(k + 1.0, row));
	float saw = mix(a, b, f) * 0.55 + (1.0 - abs(f - 0.5) * 2.0) * 0.45 * step(0.35, h(vec2(k, row + 3.0)));
	return mix(wave, saw, sharp);
}
// ломаная крупными гранями: звенья разной длины, излом — где придётся
float facet(float x, float row, float len) {
	float k = floor(x / len), f = fract(x / len), m = 0.22 + 0.56 * h(vec2(k, row + 7.0));
	float a = h(vec2(k, row)), b = h(vec2(k + 1.0, row)), mid = h(vec2(k, row + 13.0));
	return f < m ? mix(a, mid, f / m) : mix(mid, b, (f - m) / (1.0 - m));
}
vec2 seams(vec2 p) { return textureLod(seam, p / 12.0, 0.0).rg; }
void fragment() {
	vec2 p = (UV - 0.5) * size / px;
	vec2 half_ = size * 0.5 / px - pad;
	p += shake * 0.9 * vec2(sin(t * 53.0), sin(t * 41.0 + 1.3));
	p.y += p.x * tilt;
	float along = clamp(p.x / max(half_.x, 1.0), -1.2, 1.2);
	p.y += bow * (1.0 - along * along) - bow * 0.35;
	vec2 s = UV * size / px + at / px + seed * 97.0;   // рисунок — от экрана, у каждой фразы свой
	float rock = 1.0 - smoke;
	float up = half_.y - big * facet(s.x, p.y < 0.0 ? 3.0 : 21.0, 118.0) * rock - chip * edge(s.x, p.y < 0.0 ? 3.0 : 21.0);
	// бока — косые сколы, каждый в свою сторону
	float left = step(p.x, 0.0), lean = h(vec2(seed, 1.0 + left)) * 2.0 - 1.0;
	float side = half_.x - rock * (6.0 + 6.0 * lean * sign(lean) + 9.0 * lean * p.y / max(half_.y, 1.0) + 6.0 * facet(s.y, 40.0 + left, 34.0))
		- chip * 0.9 * edge(s.y * 1.7, 55.0 + left);
	// углы отколоты по-разному
	float cut = mix(5.0, 21.0, h(vec2(seed + 3.0 * left, step(p.y, 0.0) + 5.0))) * rock + 4.0;
	vec2 q = vec2(abs(p.x) - side, abs(p.y) - up);
	float d = max(max(q.x, q.y), (q.x * 0.55 + q.y) * 0.876 + cut * 0.62);
	// дым: край уходит в клубы
	float soft = 0.0;
	if (smoke > 0.0) {
		float puff = n(s * 0.030 + vec2(t * 0.10, -t * 0.16)) * 0.6 + n(s * 0.075 - vec2(t * 0.13, t * 0.09)) * 0.4;
		vec2 wall = size * 0.5 / px - abs((UV - 0.5) * size / px);     // до края самого узла: там дыму уже не быть
		soft = smoothstep(15.0, -14.0, d + (puff - 0.5) * 52.0) * smoothstep(0.0, 14.0, min(wall.x, wall.y));
	}
	float hard = smoothstep(0.7, -0.7, d);
	float a = mix(hard, soft, smoke) * solid;
	// обломки корки: каждый своей темноты, к краю светлее; швы между ними светятся
	vec2 v = seams(s * 0.021 + vec2(n(s * 0.02), n(s * 0.02 + 9.0)) * 0.9);
	float in_ = clamp(-d, 0.0, 60.0);
	float rim_in = exp(-in_ / 15.0);
	vec3 ember = tint * vec3(1.12, 0.84, 0.56), hot = min(ember * 1.45 + vec3(0.10, 0.07, 0.02), vec3(1.0));   // уголь, а не золото
	vec3 c = vec3(1.0, 0.76, 0.64) * body * (0.35 + 1.1 * v.y + 1.9 * rim_in * v.y * rock);
	float near = exp(-in_ / (3.0 + 13.0 * cracks));
	float beat = 0.78 + 0.22 * sin(t * (1.7 + 9.0 * shake) + v.y * 6.0);
	float line = smoothstep(0.03 + 0.13 * near, 0.0, v.x) * (0.10 * cracks + 0.95 * near) * beat * step(0.01, cracks);
	c = mix(c, mix(vec3(0.42, 0.045, 0.010), ember, clamp(near * 1.4, 0.0, 1.0)), clamp(line * 1.35, 0.0, 1.0) * rock);
	// край тлеет пятнами: тут ярко и широко, там погас
	float run = smoothstep(0.30, 0.72, n(vec2(s.x * 0.016 - t * 0.30, s.y * 0.030 + t * 0.12)) * 0.75 + n(s * 0.075 + t * 0.4) * 0.25);
	float w = heat * (0.34 + 1.25 * run);
	float rim = smoothstep(w, w * 0.2, -d) * step(d, 0.6) * step(0.05, heat);
	c = mix(c, mix(ember * 0.62, mix(ember, hot, run), 0.25 + 0.75 * run), rim * (0.5 + 0.5 * run) * (1.0 - smoke * 0.8));
	// и отсвет наружу — от горящих мест
	float halo = exp(-max(d, 0.0) / (2.0 + heat * 2.6)) * step(0.0, d) * 0.50 * run * step(0.05, heat) * (1.0 - smoke);
	c = mix(c, ember, step(0.0, d) * (1.0 - a) * rock);
	COLOR = vec4(c, max(a, halo) * shown);
}";

    private static Shader? _шейдер;
    private static ImageTexture? _шум, _швы;

    /// <summary>Узор корки — раз на игру: шум байтами, швы половинной точностью.</summary>
    private static void Узор()
    {
        if (_шум is not null)
            return;
        const int Ш = УзорКорки.ШУМ, В = УзорКорки.ШВЫ;
        _шум = ImageTexture.CreateFromImage(Image.CreateFromData(Ш, Ш, false, Image.Format.R8, УзорКорки.Шум()));
        float[] швы = УзорКорки.Швы();
        var байты = new byte[швы.Length * 4];
        System.Buffer.BlockCopy(швы, 0, байты, 0, байты.Length);
        var лист = Image.CreateFromData(В, В, false, Image.Format.Rgf, байты);
        лист.Convert(Image.Format.Rgh);
        _швы = ImageTexture.CreateFromImage(лист);
    }
    private readonly ShaderMaterial _м;
    private ПлашкаСлов _вид = ПлашкаСлов.МЫСЛЬ, _цель = ПлашкаСлов.МЫСЛЬ;
    private Rect2 _сказано, _сейчас;
    private int _знаков;
    private string _текст = "";
    private float _t, _видно;

    private static readonly StringName РАЗМЕР = "size", ГДЕ = "at", МЕРА = "px", ВРЕМЯ = "t", СКОЛ = "chip", ЗУБЦЫ = "sharp", ЖАР = "heat",
        ПРОГИБ = "bow", КРЕН = "tilt", ДРОЖЬ = "shake", ДЫМ = "smoke", ТРЕЩИНЫ = "cracks", ЦВЕТ = "tint", ВИДНО = "shown";

    /// <summary>Запас вокруг корки, точек меры.</summary>
    private const float ЗАПАС = 30f;

    public ПлашкаUI()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        _м = new ShaderMaterial { Shader = _шейдер ??= new Shader { Code = КОРКА } };
        Узор();
        _м.SetShaderParameter("grain", _шум!);
        _м.SetShaderParameter("seam", _швы!);
        _м.SetShaderParameter("pad", ЗАПАС);
        _м.SetShaderParameter("body", ПлашкаСлов.КОРКА);
        _м.SetShaderParameter("big", ПлашкаСлов.ГРАНЬ);
        Material = _м;
    }

    /// <summary>Насколько плотна корка: у мысли она легче.</summary>
    public float Плотно { set => _м.SetShaderParameter("solid", value); }

    /// <summary>Какой ей быть; перетекает, а не меняется щелчком.</summary>
    public void Вид(ПлашкаСлов вид) => _цель = вид;

    /// <summary>Кадр: обнять напечатанное у строки <paramref name="л"/>. Поле вокруг букв — из правил;
    /// <paramref name="мера"/> — точек экрана в точке меры.</summary>
    public void Обнять(Label л, float мера, float dt)
    {
        _t += dt;
        int всего = л.GetTotalCharacterCount();
        bool есть = всего > 0;
        if (!есть && _видно <= 0f)
        {
            Visible = false;
            _текст = "";
            return;
        }
        if (есть && !string.Equals(_текст, л.Text, StringComparison.Ordinal))
        {
            // новая фраза — новый осколок: от первой буквы
            _текст = л.Text;
            int зерно = 7;
            foreach (char б in _текст)
                зерно = (зерно * 31 + б) % 61;
            _м.SetShaderParameter("seed", (float)зерно);
            _знаков = 0;
            _сказано = default;
            _вид = _цель;
            _сейчас = default;
        }
        if (есть)
        {
            int видно = л.VisibleCharacters < 0 ? всего : Mathf.Min(л.VisibleCharacters, всего);
            for (; _знаков < видно; _знаков++)
                if (л.GetCharacterBounds(_знаков) is { Size: { X: > 0f } } б)
                    _сказано = _сказано.HasArea() ? _сказано.Merge(б) : б;
        }
        // раскрывается быстро, смыкается ещё быстрее
        _видно = Mathf.MoveToward(_видно, есть && _сказано.HasArea() ? 1f : 0f, dt * (есть ? 9f : 7f));
        if (_сказано.HasArea())
        {
            var где = new Rect2(_сказано.Position + л.Position, _сказано.Size);
            if (!_сейчас.HasArea())
                _сейчас = new Rect2(где.Position + new Vector2(0, где.Size.Y * 0.5f), new Vector2(1f, 1f));
            float к = 1f - Mathf.Exp(-dt * 20f);
            _сейчас = new Rect2(_сейчас.Position.Lerp(где.Position, к), _сейчас.Size.Lerp(где.Size, к));
        }
        Visible = _видно > 0f && _сейчас.HasArea();
        if (!Visible)
            return;
        _вид = Ближе(_вид, _цель, 1f - Mathf.Exp(-dt * 10f));
        var поле = new Vector2(ПлашкаСлов.ПОЛЕ_X, ПлашкаСлов.ПОЛЕ_Y) * мера;
        float веко = есть ? 1f : _видно;               // договорил — смыкается по высоте
        var размер = _сейчас.Size + поле * 2f;
        размер.Y *= веко;
        var весь = размер + Vector2.One * (2f * ЗАПАС * мера);
        Size = весь;
        Position = _сейчас.GetCenter() - весь * 0.5f;
        _м.SetShaderParameter(РАЗМЕР, весь);
        _м.SetShaderParameter(ГДЕ, Position);
        _м.SetShaderParameter(МЕРА, мера);
        _м.SetShaderParameter(ВРЕМЯ, _t);
        _м.SetShaderParameter(СКОЛ, _вид.скол);
        _м.SetShaderParameter(ЗУБЦЫ, _вид.зубцы);
        _м.SetShaderParameter(ЖАР, _вид.жар);
        _м.SetShaderParameter(ПРОГИБ, _вид.прогиб);
        _м.SetShaderParameter(КРЕН, Mathf.Tan(Mathf.DegToRad(_вид.крен)));
        _м.SetShaderParameter(ДРОЖЬ, _вид.дрожь);
        _м.SetShaderParameter(ДЫМ, _вид.дым);
        _м.SetShaderParameter(ТРЕЩИНЫ, _вид.трещины);
        _м.SetShaderParameter(ЦВЕТ, new Color(_вид.красный, _вид.зелёный, _вид.синий));
        _м.SetShaderParameter(ВИДНО, _видно);
    }

    /// <summary>Обнять прямоугольник, а не строку: меню чаши.</summary>
    public void Обнять(Rect2 что, float мера, float видно, float dt)
    {
        _t += dt;
        Visible = видно > 0f;
        if (!Visible)
            return;
        _вид = _цель;
        var весь = что.Size + Vector2.One * (2f * ЗАПАС * мера);
        Size = весь;
        Position = что.GetCenter() - весь * 0.5f;
        _м.SetShaderParameter(РАЗМЕР, весь);
        // меню висит над чашей и ходит с ней: рисунок края — свой, а не экрана
        _м.SetShaderParameter(ГДЕ, new Vector2(311, 97));
        _м.SetShaderParameter(МЕРА, мера);
        _м.SetShaderParameter(ВРЕМЯ, _t);
        _м.SetShaderParameter(СКОЛ, _вид.скол);
        _м.SetShaderParameter(ЗУБЦЫ, _вид.зубцы);
        _м.SetShaderParameter(ЖАР, _вид.жар);
        _м.SetShaderParameter(ТРЕЩИНЫ, _вид.трещины);
        _м.SetShaderParameter(ДЫМ, _вид.дым);
        _м.SetShaderParameter(ЦВЕТ, new Color(_вид.красный, _вид.зелёный, _вид.синий));
        _м.SetShaderParameter(ВИДНО, видно);
    }

    private static ПлашкаСлов Ближе(ПлашкаСлов а, ПлашкаСлов б, float к)
    {
        float С(float x, float y) => x + (y - x) * к;
        return new(С(а.скол, б.скол), С(а.зубцы, б.зубцы), С(а.жар, б.жар), С(а.прогиб, б.прогиб), С(а.крен, б.крен), С(а.дрожь, б.дрожь),
                   С(а.дым, б.дым), С(а.трещины, б.трещины), С(а.красный, б.красный), С(а.зелёный, б.зелёный), С(а.синий, б.синий));
    }
}
