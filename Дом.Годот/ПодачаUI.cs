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
    private ColorRect _безумие = null!;         // чернота с глазами (24.12, `Дом.Экран.Безумие`)
    private ColorRect _веки = null!;            // веки и туннель (вечер 10.12, `Дом.Экран.Ощущения`)
    private SubViewport? _узор;                 // узор инея — раз на размер окна (ночь 09.12, А4б)
    private ColorRect? _узор_краска;
    private float _иней_цель, _иней_сейчас;
    private bool _тает_быстро;                  // снег в лицо тает быстрее инея (`Залепило`)
    private const float ТАЕТ_ИНЕЙ = 0.08f, ТАЕТ_СНЕГ = 0.3f;     // доля в секунду
    private Обстановка _что = ЧИСТО;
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
        _узор = new SubViewport
        {
            Disable3D = true,
            TransparentBg = false,
            Size = new Vector2I(1, 1),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
        };
        _узор_краска = new ColorRect
        {
            Material = new ShaderMaterial { Shader = new Shader { Code = УЗОР_ШЕЙДЕР } },
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _узор.AddChild(_узор_краска);
        AddChild(_узор);
        ((ShaderMaterial)_иней.Material).SetShaderParameter("pattern", _узор.GetTexture());
        Узор_по_окну();
        // ---- веки и туннель: хочет спать — моргает и проваливается; страх —
        // края темнеют в такт сердцу (вечер 10.12). Поверх всего: веки
        // закрывают и интерфейс, как настоящие ----
        // ---- безумие: чернота у краёв, глаза и тень в ней ----
        _безумие = Слой(БЕЗУМИЕ_ШЕЙДЕР);
        _безумие.Visible = false;
        Ставить(_безумие, "edge", Дом.Экран.Безумие.КРАЙ);
        Ставить(_безумие, "wave", Дом.Экран.Безумие.ВОЛНА);
        Ставить(_безумие, "reach", Дом.Экран.Безумие.РУКА);
        Ставить(_безумие, "dense", Дом.Экран.Безумие.ГУЩЕ);
        _веки = Слой(ВЕКИ_ШЕЙДЕР);
        _веки.Visible = false;
        // сколько закрывают края — числами правила: по ним консоль сверяет, что
        // мир видно и у самого края жизни (23.12.2026)
        Ставить(_края, "edge_from", Дом.Экран.КраяЭкрана.КРАЙ_С);
        Ставить(_края, "edge_to", Дом.Экран.КраяЭкрана.КРАЙ_ДО);
        Ставить(_края, "edge_max", Дом.Экран.КраяЭкрана.КРАЙ_НЕ_ГУЩЕ);
        Ставить(_иней, "frost_near", Дом.Экран.КраяЭкрана.ИНЕЙ_С);
        Ставить(_иней, "frost_max", Дом.Экран.КраяЭкрана.ИНЕЙ_НЕ_ГУЩЕ);
        // при нуле оба слоя прозрачны целиком — не рисуются вовсе (ночь 09.12, А4)
        _иней.Visible = false;
        _края.Visible = Края_видны(_что);
    }

    /// <summary>Веки — поверх интерфейса, прочее — под ним (23.12.2026, автор:
    /// «даже текст не видно»): иней и краснота легли на мир, а строки, окна
    /// и телефон — над ними.</summary>
    public void Веки_поверх(Control где, Node под)
    {
        // безумие — рядом, а не внутри: за миром панели спрятаны, а оно там и нужно
        RemoveChild(_безумие);
        где.AddChild(_безумие);
        где.MoveChild(_безумие, GetIndex() + 1);
        RemoveChild(_веки);
        где.AddChild(_веки);
        где.MoveChild(_веки, под.GetIndex());
        По_окну();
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
        if (_веки is not null && _веки.GetParent() != this)
        {
            _веки.Position = Vector2.Zero;
            _веки.Size = Size;
            _безумие.Position = Vector2.Zero;
            _безумие.Size = Size;
        }
        Узор_по_окну();
    }

    /// <summary>
    /// Узор инея — шум неровной границы, зерно и прожилки — зависит только
    /// от места на экране, а не от того, сколько инея (ночь 09.12, А4б):
    /// три шума по пять октав на каждую точку экрана стоили кадру метели
    /// 1.1–1.8 мс видеокарты, пока герою холодно. Теперь узор считается раз
    /// на размер окна в своё окошко (`УЗОР_ШЕЙДЕР`, точка в точку с кадром:
    /// размер — в точках окна, выборка — ближайшая), а каждый кадр слой
    /// инея читает его и считает только границу по `frost`. Картинка та же
    /// с точностью до восьми бит канала.
    /// </summary>
    private void Узор_по_окну()
    {
        if (_узор is null || _узор_краска is null)
            return;
        var окно = GetWindow().Size;
        var размер = new Vector2I(System.Math.Max(окно.X, 1), System.Math.Max(окно.Y, 1));
        if (_узор.Size == размер && _узор_краска.Size == (Vector2)размер)
            return;
        _узор.Size = размер;
        _узор_краска.Position = Vector2.Zero;
        _узор_краска.Size = размер;
        _узор.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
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
        _края.Visible = Края_видны(что);
    }

    /// <summary>
    /// Слои поверх мира — проход через весь экран каждым кадром, даже когда
    /// они прозрачны (ночь 09.12, А4). Края прозрачны целиком, когда нет
    /// ни красноты, ни темноты и свет полный: прозрачность в шейдере —
    /// `r + d`, и оба слагаемых тогда ноль при любом дыхании.
    /// </summary>
    public static bool Края_видны(Обстановка что) => что.краснота > 0 || что.темнота > 0 || что.свет < 1;

    /// <summary>Иней: при нуле шейдер отдаёт прозрачное (`frost <= 0.001`) —
    /// слой не рисуется вовсе.</summary>
    private void Иней_ставить(float сколько)
    {
        Ставить(_иней, "frost", сколько);
        _иней.Visible = сколько > 0.001f;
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
        Иней_ставить(_иней_сейчас);
    }

    /// <summary>
    /// Новое тело (23.12.2026, автор: «после смерти и нового рана осталось
    /// оледенение на экране»): умер замёрзшим — цель инея так и стояла полной,
    /// пока шёл зал, а в новой жизни узор таял ещё двенадцать секунд. Всё, что
    /// рисовало прежнее тело, — иней, краснота, темнота, дрожь — снимается
    /// сразу, а не тает.
    /// </summary>
    public void Сначала()
    {
        _иней_цель = _иней_сейчас = 0f;
        _тает_быстро = false;
        Иней_ставить(0f);
        Веки(0, 0);
        _безумие.Visible = false;
        Обновить(ЧИСТО);
    }

    private static readonly Обстановка ЧИСТО = new(0, 0, 0, 0, 0.6, 0.55, 1);

    /// <summary>Сколько инея у краёв сейчас (проба).</summary>
    public float Иней_сейчас => _иней_сейчас;

    /// <summary>Веки и туннель (`Дом.Экран.НаЭкране`: веки, туннель). При нуле
    /// обоих слой не рисуется.</summary>
    public void Веки(float закрыто, float туннель)
    {
        Ставить(_веки, "lids", закрыто);
        Ставить(_веки, "tunnel", туннель);
        _веки.Visible = закрыто > 0.001f || туннель > 0.001f;
        Закрыто = закрыто;
    }

    private static readonly StringName ГЛАЗА_ИМЯ = "eyes", ТЕНЬ_ИМЯ = "figure";
    private readonly Vector4[] _глаза = new Vector4[Дом.Экран.Безумие.ГЛАЗ];

    /// <summary>Безумие: чернота по силе, глаза и тень — где велит правило.
    /// При нуле слой не рисуется.</summary>
    public void Безумие(Дом.Экран.Безумие б)
    {
        _безумие.Visible = б.сила > 0.001;
        if (!_безумие.Visible)
            return;
        Ставить(_безумие, "mad", б.сила);
        for (int i = 0; i < _глаза.Length; i++)
            _глаза[i] = new Vector4(б.глаза[i].x, б.глаза[i].y, б.глаза[i].открыты, б.глаза[i].размер);
        var м = (ShaderMaterial)_безумие.Material;
        м.SetShaderParameter(ГЛАЗА_ИМЯ, _глаза);
        м.SetShaderParameter(ТЕНЬ_ИМЯ, new Vector2(б.тень.сторона, б.тень.вышла));
    }

    /// <summary>Насколько закрыты глаза сейчас (проба).</summary>
    public float Закрыто { get; private set; }

    // Имя параметра движку — из кэша: строка приводится к `StringName` молча,
    // новым объектом с финализатором на каждый вызов, а дыхание краёв ставится
    // каждый кадр (ночь 09.12, Б11: 96 Б на кадр). Имён пять, и они не меняются.
    private static readonly System.Collections.Generic.Dictionary<string, StringName> _имена
        = new(System.StringComparer.Ordinal);

    private static void Ставить(ColorRect где, string имя, double v)
    {
        if (!_имена.TryGetValue(имя, out var параметр))
            _имена[имя] = параметр = new StringName(имя);
        ((ShaderMaterial)где.Material).SetShaderParameter(параметр, (float)v);
    }

    public override void _Process(double delta)
    {
        _часы += delta;
        if (Mathf.Abs(_иней_сейчас - _иней_цель) > 0.001f)
        {
            float скорость = _тает_быстро && _иней_сейчас > _иней_цель ? ТАЕТ_СНЕГ : ТАЕТ_ИНЕЙ;
            _иней_сейчас = Mathf.MoveToward(_иней_сейчас, _иней_цель, (float)delta * скорость);
            Иней_ставить(_иней_сейчас);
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
        uniform float frost_near = 0.68;    // `Дом.Экран.КраяЭкрана`
        uniform float frost_max = 0.55;
        // узор — раз на размер окна (`УЗОР_ШЕЙДЕР`): r — шум границы, g — зерно
        // и прожилки, (detail − 0.35) / 0.85
        uniform sampler2D pattern : filter_nearest;

        void fragment() {
            if (frost <= 0.001) { COLOR = vec4(0.0); }
            else {
                vec2 uv = SCREEN_UV;
                vec2 p = uv - vec2(0.5);
                p.x *= SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
                float r = length(p * vec2(1.0, 1.35));
                // граница узора неровная: шум по краю; середина чиста всегда.
                // Ближе границы узор прозрачен (m = 0) — там шум не считается:
                // fbm меньше единицы, и граница не ближе, чем без шума на 0.1
                float base = mix(0.95, frost_near, frost);
                if (r <= base - 0.10) { COLOR = vec4(0.0); }
                else {
                    vec4 pat = texture(pattern, uv);
                    float n = pat.r;
                    float reach = base - n * 0.10;
                    if (r <= reach) { COLOR = vec4(0.0); }
                    else {
                        float m = smoothstep(reach, reach + 0.25, r);
                        // мелкое зерно и тонкие ледяные прожилки — из узора
                        float a = m * (0.35 + 0.85 * pat.g);
                        COLOR = vec4(vec3(0.88, 0.93, 0.98), clamp(a, 0.0, 1.0) * frost_max * clamp(frost * 1.3, 0.0, 1.0));
                    }
                }
            }
        }
        """;

    /// <summary>Узор инея: то, что не зависит от `frost`, — шум неровной границы
    /// (r) и зерно с прожилками (g). Те же числа, что считал слой инея
    /// каждым кадром.</summary>
    private const string УЗОР_ШЕЙДЕР = """
        shader_type canvas_item;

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
            vec2 uv = SCREEN_UV;
            float n = fbm(uv * 7.0);
            float grain = fbm(uv * 48.0);
            float ridge = 1.0 - smoothstep(0.0, 0.035, abs(fbm(uv * 14.0 + n * 2.0) - 0.5));
            float detail = 0.35 * grain + 0.5 * ridge;      // 0.35 + detail — как было
            COLOR = vec4(n, detail / 0.85, 0.0, 1.0);
        }
        """;

    /// <summary>
    /// Веки: верхнее опускается, нижнее поднимается; край мягкий и дугой —
    /// посередине глаз открыт шире, к углам веко ниже. Закрыты целиком — почти
    /// чёрное с тёплым отсветом (свет сквозь веки). Туннель — края темнеют
    /// к середине, сила приходит пульсом сердца из правила.
    /// </summary>
    private const string ВЕКИ_ШЕЙДЕР = """
        shader_type canvas_item;
        uniform float lids = 0.0;
        uniform float tunnel = 0.0;

        void fragment() {
            vec2 uv = SCREEN_UV;
            float x = (uv.x - 0.5) * 2.0;
            float a = 0.0;
            if (lids > 0.001) {
                float soft = 0.02 + 0.05 * (1.0 - lids);
                float top = lids * 0.53 + lids * (1.0 - lids) * 0.14 * x * x;
                float bot = 1.0 - (lids * 0.5 + lids * (1.0 - lids) * 0.09 * x * x);
                float up = 1.0 - smoothstep(top - soft, top + soft, uv.y);
                float down = smoothstep(bot - soft, bot + soft, uv.y);
                a = max(up, down);
            }
            if (tunnel > 0.001) {
                vec2 p = uv - vec2(0.5);
                p.x *= SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
                float r = length(p);
                a = max(a, tunnel * smoothstep(0.62 - 0.32 * tunnel, 0.95, r * 1.25));
            }
            COLOR = vec4(0.05, 0.018, 0.014, clamp(a, 0.0, 1.0));
        }
        """;

    /// <summary>
    /// Чернота ползёт от краёв: ровная кромка, волна и редкие тонкие «руки».
    /// В ней открываются бледные глаза, сбоку — длинная тень. Середина чиста:
    /// границу держат числа `Дом.Экран.Безумие`.
    /// </summary>
    private const string БЕЗУМИЕ_ШЕЙДЕР = """
        shader_type canvas_item;
        uniform float mad = 0.0;
        uniform float edge = 0.05;
        uniform float wave = 0.07;
        uniform float reach = 0.13;
        uniform float dense = 0.94;
        uniform vec4 eyes[3];               // x, y, open, size
        uniform vec2 figure = vec2(0.0);    // side, how far out

        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float noise(vec2 p) {
            vec2 i = floor(p); vec2 f = fract(p);
            vec2 u = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
        }

        void fragment() {
            vec2 uv = SCREEN_UV;
            float ax = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
            vec2 p = (uv - 0.5) * vec2(ax, 1.0);
            float d = min(min(uv.x, 1.0 - uv.x) * ax, min(uv.y, 1.0 - uv.y));
            vec2 dir = normalize(p + vec2(0.0001));
            float n = noise(dir * 4.0 + vec2(TIME * 0.16, 3.0));
            // fingers: thin ridges of noise, each breathes on its own
            float ridge = 1.0 - abs(noise(dir * 13.0 + vec2(5.0, TIME * 0.10)) * 2.0 - 1.0);
            float finger = pow(ridge, 7.0) * noise(dir * 6.0 + vec2(TIME * 0.3, 9.0));
            float lim = mad * (edge + wave * n + reach * finger);
            float a = (1.0 - smoothstep(lim * 0.35, lim, d)) * dense;
            // tall figure by the side
            if (figure.y > 0.001) {
                float sx = figure.x < 0.0 ? uv.x * ax : (1.0 - uv.x) * ax;
                float out_ = figure.y * 0.17;
                float y = uv.y;
                float sway = 0.006 * sin(TIME * 1.3 + y * 5.0);
                vec2 h = vec2(sx - out_ + 0.055 + sway, (y - 0.30) * 0.82);
                float head = 1.0 - smoothstep(0.024, 0.031, length(h));
                float w = 0.017 + 0.05 * smoothstep(0.37, 0.46, y) - 0.022 * smoothstep(0.5, 0.95, y);
                float body = (1.0 - smoothstep(w, w + 0.012, abs(sx - out_ + 0.055 + sway * 0.6))) * smoothstep(0.32, 0.35, y);
                float arm = (1.0 - smoothstep(0.006, 0.013, abs(sx - out_ + 0.055 - 0.066 - 0.02 * sin(y * 9.0)))) * smoothstep(0.40, 0.44, y) * (1.0 - smoothstep(0.86, 0.93, y));
                a = max(a, max(max(head, body), arm) * 0.86 * figure.y);
            }
            vec3 c = vec3(0.012, 0.010, 0.012);
            for (int i = 0; i < 3; i++) {
                if (eyes[i].z <= 0.01) { continue; }
                vec2 q = (uv - eyes[i].xy) * vec2(ax, 1.0) / eyes[i].w;
                // darkness behind, so they never hang on a lit wall
                a = max(a, (1.0 - smoothstep(1.2, 3.4, length(q * vec2(0.8, 1.15)))) * dense * min(1.0, eyes[i].z * 1.6));
                q.x = abs(q.x) - 0.72;
                q.y += q.x * 0.22;
                float e = length(vec2(q.x, q.y / max(0.08, eyes[i].z * 0.62)));
                float eye = 1.0 - smoothstep(0.34, 0.46, e);
                float pupil = 1.0 - smoothstep(0.05, 0.11, length(q));
                c = mix(c, vec3(0.93, 0.90, 0.80), eye * (1.0 - pupil));
            }
            COLOR = vec4(c, clamp(a, 0.0, 1.0));
        }
        """;

    private const string КРАЯ_ШЕЙДЕР = """
        shader_type canvas_item;
        uniform float red = 0.0;
        uniform float dark = 0.0;
        uniform float breath = 0.0;
        uniform float light = 1.0;
        uniform float edge_from = 0.34;     // `Дом.Экран.КраяЭкрана`
        uniform float edge_to = 1.0;
        uniform float edge_max = 0.6;

        void fragment() {
            vec2 p = SCREEN_UV - vec2(0.5);
            float edge = smoothstep(edge_from, edge_to, length(p) * 1.35);

            float r = edge * red * (0.55 + 0.45 * breath);
            float d = edge * dark * 0.6 + (1.0 - light) * 0.22;

            vec3 c = mix(vec3(0.0), vec3(0.42, 0.03, 0.03),
                         r / max(r + d, 0.0001));
            COLOR = vec4(c, clamp(r + d, 0.0, edge_max));
        }
        """;
}
