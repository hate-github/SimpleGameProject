// Что видно телом (ГДД 23): красные края, потемнение, дрожь, дыхание.
//
// Ни одной картинки и ни одной модели: всё рисуется шейдером прямо
// из чисел, которые считает `Дом.Экран.Подача`. Это не «пока сойдёт»,
// а честное разделение: когда придёт художник, он поменяет здесь материалы
// и меши, а откуда берётся краснота краёв — не поменяет никто, потому
// что это симуляция, а не оформление.
//
// Тумана и снега здесь **больше нет**, и это не потеря, а переезд. В первой,
// панельной версии игра была плоской, и метель приходилось рисовать плёнкой
// поверх экрана. В объёме она настоящая: туман стоит в воздухе
// (`Обстановка3D`), снег летит за окном частицами. Плёнка поверх всего
// этого не добавляла метели — она белила картинку до ровного молока,
// и подъезда за ней не было видно вовсе.
//
// Остаётся здесь только то, чего в мире нет и быть не может: не то,
// что снаружи, а то, что с телом. Края краснеют не у подъезда — у глаз.
//
// Чего здесь нет: low poly интерьеров, мягкого освещения, узнаваемо
// постсоветских комнат. Это работа художника, и подделывать её кодом
// нельзя — можно только оставить для неё место и не занять его собой.
//
// Слой лежит поверх всего и не ловит мышь: он показывает состояние,
// а не принимает ввод.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ПодачаUI : Control
{
    private ColorRect _края = null!;
    private ColorRect _иней = null!;            // морозный узор у краёв (вечер 02.12)
    private float _иней_цель, _иней_сейчас;
    private bool _тает_быстро;                  // снег в лицо тает быстрее инея (`Залепило`)
    private const float ТАЕТ_ИНЕЙ = 0.08f, ТАЕТ_СНЕГ = 0.3f;     // доля в секунду
    private Обстановка _что = new(0, 0, 0, 0, 0.6, 0.55, 1);
    private double _часы;

    /// <summary>Куда трясти: узел, который дрожит вместе с героем.
    /// Ставится корневым — дрожит весь верхний ряд, а не подача.</summary>
    public Control? Трясти { get; set; }

    private Vector2 _где;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;

        // Размер берётся у вьюпорта прямо, а не якорями. `Control`, который
        // висит прямым ребёнком обычного `Node`, размера от окна не получает:
        // якоря считает раскладка родителя, а у `Node` её нет. Первый заход
        // это и показал — слой был (0, 0), и метели не было видно вовсе,
        // хотя шейдеры компилировались и параметры ставились
        По_окну();
        GetViewport().SizeChanged += По_окну;

        // ---- края: краснота и потемнение ----
        _края = Слой(КРАЯ_ШЕЙДЕР);
        // ---- иней: герою холодно — края затягивает узором ----
        _иней = Слой(ИНЕЙ_ШЕЙДЕР);
    }

    private void По_окну()
    {
        Position = Vector2.Zero;
        Size = GetViewportRect().Size;
        foreach (var узел in GetChildren())
            if (узел is Control к)
            {
                к.Position = Vector2.Zero;
                к.Size = Size;
            }
    }

    private ColorRect Слой(string код)
    {
        var шейдер = new Shader { Code = код };
        var материал = new ShaderMaterial { Shader = шейдер };
        var слой = new ColorRect
        {
            Material = материал,
            MouseFilter = MouseFilterEnum.Ignore,
            Color = new Color(1, 1, 1, 1),
        };
        AddChild(слой);
        слой.Position = Vector2.Zero;
        слой.Size = Size;
        return слой;
    }

    public void Обновить(Обстановка что)
    {
        _что = что;
        Ставить(_края, "red", что.краснота);
        Ставить(_края, "dark", что.темнота);
        Ставить(_края, "light", что.свет);
    }

    /// <summary>Сколько инея у глаз — 0..1 (`Фон.Иней_у_глаз`); наползает
    /// и тает плавно, а не скачком на вопросе.</summary>
    public void Иней(double сколько) => _иней_цель = Mathf.Clamp((float)сколько, 0f, 1f);

    /// <summary>Снег в лицо (вечер 02.12): края залепило сразу на <paramref name="сколько"/>
    /// и тает быстрее инея — пара секунд, а не минута. Середина чистая, как всегда.</summary>
    public void Залепило(float сколько)
    {
        _иней_сейчас = Mathf.Max(_иней_сейчас, Mathf.Clamp(сколько, 0f, 1f));
        _тает_быстро = true;
        Ставить(_иней, "frost", _иней_сейчас);
    }

    /// <summary>Сколько инея у краёв сейчас (проба).</summary>
    public float Иней_сейчас => _иней_сейчас;

    private static void Ставить(ColorRect где, string имя, double v)
        => ((ShaderMaterial)где.Material).SetShaderParameter(имя, (float)v);

    public override void _Process(double delta)
    {
        _часы += delta;
        if (Mathf.Abs(_иней_сейчас - _иней_цель) > 0.001f)
        {
            float скорость = _тает_быстро && _иней_сейчас > _иней_цель ? ТАЕТ_СНЕГ : ТАЕТ_ИНЕЙ;
            _иней_сейчас = Mathf.MoveToward(_иней_сейчас, _иней_цель, (float)delta * скорость);
            Ставить(_иней, "frost", _иней_сейчас);
            if (_иней_сейчас <= _иней_цель)
                _тает_быстро = false;
        }

        // дыхание — медленное, дрожь — быстрая и мелкая. Обе из тела,
        // а не из таймера настроения: человек дрожит, потому что замёрз
        Ставить(_края, "breath",
                _что.дыхание * (0.5 + 0.5 * Mathf.Sin((float)_часы * 1.1f)));

        if (Трясти is null)
            return;
        if (_где == Vector2.Zero)
            _где = Трясти.Position;
        float сила = (float)_что.дрожь * 2.4f;
        Трясти.Position = _где + new Vector2(
            Mathf.Sin((float)_часы * 37.0f) * сила,
            Mathf.Cos((float)_часы * 41.0f) * сила);
    }

    /// <summary>
    /// Края: красная виньетка и потемнение (ГДД 4, 23).
    ///
    /// Полосок нет — есть края. Чем ближе к смерти, тем сильнее они
    /// краснеют и тем меньше остаётся видно; при этом ничто не мигает
    /// и не мелькает: тревога должна нарастать, а не привлекать внимание.
    /// </summary>
    /// <summary>
    /// Иней: морозный узор по краям — шумом, с ветвистыми прожилками; чем
    /// гуще, тем дальше к середине. Середина остаётся чистой всегда: игроку
    /// надо видеть, куда он идёт.
    /// </summary>
    private const string ИНЕЙ_ШЕЙДЕР = """
        shader_type canvas_item;
        uniform float frost = 0.0;

        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float noise(vec2 p) {
            vec2 i = floor(p); vec2 f = fract(p);
            vec2 u = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
        }
        float fbm(vec2 p) {
            float v = 0.0; float a = 0.5;
            for (int k = 0; k < 5; k++) { v += a * noise(p); p *= 2.07; a *= 0.5; }
            return v;
        }

        void fragment() {
            if (frost <= 0.001) { COLOR = vec4(0.0); }
            else {
                vec2 uv = SCREEN_UV;
                vec2 p = uv - vec2(0.5);
                p.x *= SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
                float r = length(p * vec2(1.0, 1.35));
                // граница узора неровная: шум по краю; середина чиста всегда
                float n = fbm(uv * 7.0);
                float reach = mix(0.95, 0.52, frost) - n * 0.10;
                float m = smoothstep(reach, reach + 0.25, r);
                // мелкое зерно и тонкие ледяные прожилки — гребни шума
                float grain = fbm(uv * 48.0);
                float ridge = 1.0 - smoothstep(0.0, 0.035, abs(fbm(uv * 14.0 + n * 2.0) - 0.5));
                float a = m * (0.35 + 0.35 * grain + 0.5 * ridge);
                COLOR = vec4(vec3(0.88, 0.93, 0.98), clamp(a, 0.0, 1.0) * 0.7 * clamp(frost * 1.3, 0.0, 1.0));
            }
        }
        """;

    private const string КРАЯ_ШЕЙДЕР = """
        shader_type canvas_item;
        uniform float red = 0.0;
        uniform float dark = 0.0;
        uniform float breath = 0.0;
        uniform float light = 1.0;

        void fragment() {
            vec2 p = SCREEN_UV - vec2(0.5);
            float edge = smoothstep(0.22, 0.72, length(p) * 1.35);

            float r = edge * red * (0.55 + 0.45 * breath);
            float d = edge * dark * 0.9 + (1.0 - light) * 0.35;

            vec3 c = mix(vec3(0.0), vec3(0.42, 0.03, 0.03),
                         r / max(r + d, 0.0001));
            COLOR = vec4(c, clamp(r + d, 0.0, 0.92));
        }
        """;
}
