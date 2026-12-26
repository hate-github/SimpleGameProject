// Фон главного меню (просьба автора 01.12.2026: «сделай интересней фон
// главного меню»). Был тёмной заливкой. Теперь — та же ночь, что в игре:
// хрущёвка в метель, крупным пикселем, как мир через `ПиксельUI`.
//
// Всё — один шейдер на весь экран, без сцены и без моделей: меню открыто,
// пока мир не построен, и грузить ради него ничего нельзя. В кадре:
//   · небо в облаках, за ними луна; дальние дома с редкими окнами;
//   · наш дом — три подъезда по пять этажей: горит столько окон, сколько жильцов
//     осталось в сохранении, свет у всех один — тёплый (26.12, замечание автора № 1:
//     «почему окна разноцветные»); изредка одно гаснет, а другое загорается;
//   · в одном окне временами стоит человек и смотрит наружу — и пропадает;
//   · над средним подъездом фонарь, в его конусе снег виден ярче; тока нет — погас;
//   · двор заметает по дням, к концу метели — по окна второго этажа.
//     Сколько чего — `Дом.Экран.НочьМеню`;
//   · снег тремя слоями с порывами ветра, позёмка у сугробов.
// Цвета сведены сеткой дизеринга, как в мире (`ПиксельUI`).
// И звучит (ночь 02.12, блок 9): вьюга за окном и ходики — тихо, пока меню
// видно; меню спряталось — смолкли.
//
// Шейдер написан латиницей: кириллицу шейдеры Godot не принимают.
//
// Рисуется он не на весь экран, а в окошке размером с его сетку (ночь 09.12,
// замер: 4.7 мс видеокарты на 1080 — дороже всего мира в игре). Шейдер и так
// считает одну краску на клетку сетки (`rows` строк), а точек экрана на клетку
// при 1080 — около двадцати четырёх: двадцать три считались впустую. Теперь
// клетка — точка окошка (`SubViewport` ровно `grid` точек), а на экран оно
// ложится растянутым без сглаживания: точка экрана берёт ту клетку, которую
// взял бы шейдер, — floor(UV · grid) с обеих сторон, и `size` у шейдера
// прежний, размер узла. Окошко рисует, только пока фон виден.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ФонМенюUI : TextureRect
{
    /// <summary>Сколько метели (0..1): в меню и в метель — вся, на экране
    /// первой жизни до неё — редкий снег (ещё обычный ноябрь).</summary>
    public float Метель
    {
        get => _метель;
        set
        {
            _метель = value;
            if (_краска?.Material is ShaderMaterial м)
                м.SetShaderParameter("storm", value);
        }
    }

    private float _метель = 1f;

    /// <summary>Что за дом за меню: сколько окон горит, сколько намело, есть ли ток.</summary>
    public НочьМеню Ночь
    {
        get => _ночь;
        set
        {
            _ночь = value;
            Метель = value.метель;
            Зажечь();
        }
    }

    private const double ТАКТ = 24;                 // столько секунд горят одни и те же окна
    private НочьМеню _ночь = НочьМеню.ПОЛНЫЙ;
    private double _время;
    private int _такт;

    private void Зажечь()
    {
        if (_краска?.Material is not ShaderMaterial м)
            return;
        м.SetShaderParameter("lamps", _ночь.Горят(_такт));
        м.SetShaderParameter("heap", _ночь.сугроб);
        м.SetShaderParameter("power", _ночь.свет ? 1f : 0f);
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || (_время += delta) < ТАКТ)
            return;
        _время = 0;
        _такт++;
        Зажечь();
    }

    /// <summary>Без звука: под экраном перехода звучит своё.</summary>
    public bool Тихо { get; set; }

    /// <summary>Строк кадра по вертикали — зерно пикселя.</summary>
    public int Строк { get; set; } = 220;

    /// <summary>Окошко в клетку сетки и краска в нём — шейдер.</summary>
    private SubViewport? _окно;
    private ColorRect? _краска;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.Scale;
        TextureFilter = TextureFilterEnum.Nearest;
        _окно = new SubViewport
        {
            Disable3D = true,
            TransparentBg = false,
            Size = new Vector2I(1, 1),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
        };
        _краска = new ColorRect { Material = new ShaderMaterial { Shader = new Shader { Code = КОД } } };
        _окно.AddChild(_краска);
        AddChild(_окно);
        Texture = _окно.GetTexture();
        Обновить();
        Зажечь();
        Resized += Обновить;
        // вьюга — на шину ветра, ходики — фон: громкость двигают те же ползунки
        _вьюга = new AudioStreamPlayer { Stream = Звуки.Взять("вьюга", петля: true), VolumeDb = -22f, Bus = Шины.МЕТЕЛЬ };
        _ходики = new AudioStreamPlayer { Stream = Звуки.Взять("тиканье", петля: true), VolumeDb = -30f, Bus = Шины.ФОН };
        AddChild(_вьюга);
        AddChild(_ходики);
        Звучать();
    }

    private AudioStreamPlayer? _вьюга, _ходики;

    public override void _Notification(int what)
    {
        if (what == NotificationVisibilityChanged)
            Звучать();
    }

    /// <summary>Меню видно — звучит, нет — тихо. И окошко рисует, только пока
    /// фон виден.</summary>
    private void Звучать()
    {
        if (_окно is not null && IsInstanceValid(_окно))
            _окно.RenderTargetUpdateMode = IsVisibleInTree() ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        bool видно = IsVisibleInTree() && !Тихо;
        foreach (var п in new[] { _вьюга, _ходики })
            if (п is not null && IsInstanceValid(п) && п.Playing != видно)
            {
                if (видно)
                    п.Play();
                else
                    п.Stop();
            }
    }

    private void Обновить()
    {
        if (_краска?.Material is not ShaderMaterial м || _окно is null)
            return;
        var размер = new Vector2(System.Math.Max(Size.X, 1), System.Math.Max(Size.Y, 1));
        м.SetShaderParameter("size", размер);
        м.SetShaderParameter("rows", (float)Строк);
        м.SetShaderParameter("storm", _метель);
        var сетка = Сетка(размер, Строк);
        _окно.Size = сетка;
        _краска.Position = Vector2.Zero;
        _краска.Size = сетка;
    }

    /// <summary>Сетка шейдера (`grid`) — тем же счётом во float, что в шейдере:
    /// floor(rows · size.x / size.y) × rows.</summary>
    public static Vector2I Сетка(Vector2 размер, int строк)
    {
        float aspect = размер.X / размер.Y;
        float rows = System.Math.Max(1, строк);
        return new Vector2I(System.Math.Max(1, (int)System.MathF.Floor(rows * aspect)), (int)rows);
    }

    private const string КОД = """
shader_type canvas_item;

uniform vec2 size = vec2(1280.0, 800.0);
uniform float rows = 220.0;
uniform float storm = 1.0;
uniform int lamps[5];
uniform float heap = 0.0;
uniform float power = 1.0;

const float BAYER[16] = float[16](0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0,
                                  3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0);

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x),
               mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

float fbm(vec2 p) {
    float v = 0.0;
    float a = 0.5;
    for (int i = 0; i < 4; i++) { v += a * noise(p); p *= 2.03; a *= 0.5; }
    return v;
}

// one snow layer: flakes in a jittered grid, falling and drifting with the wind
float snow(vec2 p, float scale, float fall, float wind, float t, float sz) {
    vec2 q = p * scale + vec2(-t * wind - sin(t * 0.3 + p.y * 2.0) * 0.4, t * fall);
    vec2 c = floor(q);
    vec2 f = fract(q);
    float h = hash(c);
    if (h < 0.55) return 0.0;
    vec2 at = vec2(hash(c + 3.1), hash(c + 7.7)) * 0.7 + 0.15;
    return smoothstep(sz, sz * 0.4, length(f - at));
}

void fragment() {
    float aspect = size.x / size.y;
    vec2 grid = vec2(floor(rows * aspect), rows);
    vec2 px = floor(UV * grid);
    vec2 uv = (px + 0.5) / grid;
    vec2 p = vec2(uv.x * aspect, 1.0 - uv.y);
    float t = TIME;

    // sky, clouds, moon behind them
    vec3 col = mix(vec3(0.035, 0.04, 0.055), vec3(0.10, 0.11, 0.14), p.y);
    vec2 moon = vec2(aspect * 0.80, 0.86);
    float md = length(p - moon);
    float cl = fbm(vec2(p.x * 1.6 + t * 0.015, p.y * 2.6 - t * 0.004));
    col += vec3(0.30, 0.32, 0.36) * exp(-md * 7.0) * (1.0 - smoothstep(0.35, 0.75, cl) * 0.8);
    col += vec3(0.55, 0.56, 0.6) * smoothstep(0.045, 0.035, md) * (1.0 - smoothstep(0.45, 0.7, cl));
    col = mix(col, vec3(0.12, 0.13, 0.16), smoothstep(0.42, 0.78, cl) * 0.55 * smoothstep(0.2, 0.9, p.y));

    // distant blocks: stepped skyline with rare lit windows
    float xb = floor(p.x * 7.0);
    float far = 0.30 + 0.07 * hash(vec2(xb, 3.0)) + 0.05 * step(0.6, hash(vec2(xb, 9.0)));
    if (p.y < far) {
        col = vec3(0.055, 0.06, 0.075);
        vec2 w = vec2(p.x * 110.0, p.y * 80.0);
        vec2 wi = floor(w);
        vec2 wf = fract(w);
        float win = step(0.25, wf.x) * step(wf.x, 0.75) * step(0.25, wf.y) * step(wf.y, 0.75);
        float lit = step(0.94, hash(wi + 0.5)) * win;
        col = mix(col, vec3(0.42, 0.32, 0.17), lit * 0.55);
    }

    // our building: three entrances, five floors
    float bx0 = aspect * 0.10;
    float bx1 = aspect * 0.90;
    float base = 0.08;
    float top = 0.60;
    float floorh = (top - base) / 5.0;
    float cols = 24.0;
    float cw = (bx1 - bx0) / cols;
    if (p.x > bx0 && p.x < bx1 && p.y > base && p.y < top + 0.012) {
        float wall = 0.115 + 0.02 * noise(p * 60.0) - 0.015 * step(top, p.y);
        col = vec3(wall, wall, wall * 1.08);
        // panel seams
        float fy = (p.y - base) / floorh;
        float fx = (p.x - bx0) / cw;
        if (fract(fy) < 0.04 || fract(fx) < 0.03) col *= 0.82;
        float ci = floor(fx);
        float fi = floor(fy);
        vec2 wf = vec2(fract(fx), fract(fy));
        bool stair = mod(ci, 8.0) == 4.0;
        if (stair) {
            // stairwell windows sit between floors: nobody lives there, no light
            vec2 sf = vec2(wf.x, fract(fy + 0.5));
            float sw = step(0.22, sf.x) * step(sf.x, 0.78) * step(0.3, sf.y) * step(sf.y, 0.72);
            col = mix(col, vec3(0.04, 0.043, 0.05), sw * step(0.5, fy));
        } else if (p.y < top) {
            float win = step(0.2, wf.x) * step(wf.x, 0.8) * step(0.3, wf.y) * step(wf.y, 0.78);
            vec2 id = vec2(ci, fi);
            vec3 glass = vec3(0.03, 0.035, 0.045);
            bool on = ((lamps[int(fi)] >> int(ci)) & 1) == 1;
            if (on) {
                // one warm light for every window; no power - a candle: dimmer, breathing
                float candle = 0.50 + 0.16 * noise(vec2(t * 2.5, hash(id) * 30.0));
                glass = vec3(0.64, 0.47, 0.24) * (0.88 + 0.12 * hash(id + 2.0)) * mix(candle, 1.0, power);
                if (wf.x > 0.48 && wf.x < 0.52) glass *= 0.55;                          // frame
            }
            // the watcher: one window, a still figure that comes and goes
            if (on && ci == 18.0 && fi == 2.0) {
                float here = step(0.5, fract(t / 46.0 + 0.3));
                vec2 q = wf - vec2(0.5, 0.56);
                float head = step(length(q * vec2(1.0, 0.8)), 0.085);
                float body = step(abs(wf.x - 0.5), 0.17) * step(wf.y, 0.47);
                glass = mix(glass, vec3(0.02, 0.02, 0.025), here * max(head, body));
            }
            // frost on the lower edge of the glass
            glass = mix(glass, on ? glass * 0.72 : vec3(0.45, 0.5, 0.55), smoothstep(0.42, 0.3, wf.y) * (on ? 1.0 : 0.25));
            col = mix(col, glass, win);
        }
    }
    // roof edge
    if (p.x > bx0 - 0.01 && p.x < bx1 + 0.01 && p.y > top && p.y < top + 0.02) col = vec3(0.07, 0.07, 0.08);
    // middle entrance: canopy, door, lamp and its cone of light
    float ex = bx0 + cw * 12.5;
    if (abs(p.x - ex) < cw * 0.45 && p.y > base && p.y < base + floorh * 0.62) col = vec3(0.12, 0.105, 0.085);
    if (abs(p.x - ex) < cw * 0.8 && p.y > base + floorh * 0.66 && p.y < base + floorh * 0.72) col = vec3(0.06, 0.06, 0.07);
    vec2 lamp = vec2(ex, base + floorh * 0.78);
    float lampd = length((p - lamp) * vec2(1.0, 1.4));
    float flick = (0.85 + 0.15 * noise(vec2(t * 3.0, 1.0))) * power;
    col += vec3(1.0, 0.82, 0.5) * smoothstep(0.012, 0.004, lampd) * flick;
    float cone = smoothstep(0.30, 0.0, abs(p.x - ex) / max(lamp.y - p.y + 0.02, 0.02)) * step(p.y, lamp.y);
    col += vec3(0.28, 0.21, 0.12) * cone * smoothstep(0.35, 0.0, lamp.y - p.y) * flick;

    // ground: drifts and blowing snow
    // the snow climbs with every day, only the way to the door is kept
    float kept = smoothstep(cw * 0.5, cw * 2.6, abs(p.x - ex));
    float drift = base + 0.025 * fbm(vec2(p.x * 3.0, 1.0)) - 0.01
                + heap * floorh * mix(0.08, 0.72 + 0.5 * fbm(vec2(p.x * 2.2, 7.0)), kept);
    if (p.y < drift) {
        float g = 0.36 + 0.08 * fbm(vec2(p.x * 8.0, p.y * 20.0));
        col = vec3(g * 0.92, g * 0.95, g * 1.05);
        col += vec3(0.25, 0.19, 0.11) * smoothstep(0.25, 0.0, abs(p.x - ex)) * 0.6 * power;
    }
    float gust = 0.5 + 0.5 * sin(t * 0.21) * sin(t * 0.13 + 1.0);
    float pozem = fbm(vec2(p.x * 4.0 - t * (0.6 + gust), p.y * 30.0));
    col = mix(col, vec3(0.55, 0.58, 0.64), smoothstep(0.14, 0.0, p.y) * smoothstep(0.45, 0.8, pozem) * 0.5);
    // blizzard haze rolling across
    float haze = fbm(vec2(p.x * 1.2 - t * (0.08 + 0.12 * gust), p.y * 2.0 + t * 0.02));
    col = mix(col, vec3(0.20, 0.22, 0.26), smoothstep(0.5, 0.85, haze) * 0.35);

    // falling snow, three layers, near ones bigger and faster
    float wind = (0.25 + 0.6 * gust) * (0.3 + 0.7 * storm);
    float sn = snow(p, 34.0, 2.2, wind * 3.0, t, 0.13) * 0.4
             + snow(p + 3.7, 22.0, 3.0, wind * 4.0, t, 0.15) * 0.65
             + snow(p + 9.1, 13.0, 4.2, wind * 5.5, t, 0.16);
    float inlight = 1.0 + 2.0 * cone;
    col += vec3(0.8, 0.82, 0.88) * sn * 0.55 * inlight * (0.2 + 0.8 * storm);

    // vignette and a quiet middle for the menu
    vec2 v = uv - 0.5;
    col *= 1.0 - dot(v, v) * 1.2;

    // colour steps with ordered dithering, like the game
    float b = BAYER[int(mod(px.y, 4.0)) * 4 + int(mod(px.x, 4.0))] / 16.0 - 0.5;
    col = floor(col * 18.0 + b + 0.5) / 18.0;
    COLOR = vec4(col, 1.0);
}
""";
}
