// Пиксели: мир рисуется крупным зерном, как на старой приставке.
//
// Не уменьшенный вьюпорт, а шейдер поверх: он берёт уже нарисованный кадр,
// собирает его в квадраты и сжимает цвета до нескольких ступеней на канал
// с мелкой сеткой дизеринга. Лежит самым первым среди панелей, поэтому под
// него попадает только мир: подсказки, лист вопроса и края экрана
// (`ПодачаUI`) рисуются поверх и остаются чёткими.
//
// Зерно задаётся **строками кадра**, а не точками экрана. Первая версия
// брала три точки — и на экране 1920×1080 это 360 строк: зерно было,
// но на пёстрых текстурах его не было видно. Двести строк — это пять точек
// на таком экране и четыре на окне в 800, и приставка узнаётся сразу.
// Автору это показалось слишком крупным: по умолчанию теперь 320 строк —
// три точки на 1080.
//
// Сетка дизеринга — вторая половина «зернистости»: при шестнадцати
// ступенях она покрывала кадр ровной точечной рябью, и мелкое зерно
// её не убирало. Поэтому у неё своя сила (`Дизеринг`): единица — полная
// сетка, как было, ноль — голые ступени цвета.
//
// Шейдер написан латиницей: кириллицу шейдеры Godot не принимают.
//
// Мир под фильтром рисуется в разрешении зерна (ночь 09.12, `Дом.Экран.Картинка`):
// шейдер берёт из квадрата зерна одну точку, и полный кадр под ним считался
// впустую — на встроенной видеокарте автора это была половина кадра. Долю мира
// и смещение мипов ставит фильтр мира (`Мира`), когда встаёт, когда меняется
// окно и когда меняется своя доля игрока (`Чёткость`, `Настроить.Окно`).
//
// Под непрозрачным экраном (главное меню, экран перехода) мир не рисуется
// вовсе и фильтр спрятан (`Заслонить`): замер — меню стояло 3.5 мс видеокарты,
// из них мир и фильтр под ним — всё, чего не видно.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ПиксельUI : ColorRect
{
    /// <summary>Строк кадра по вертикали. 0 — без зерна.</summary>
    public int Строк { get; set; } = 320;

    /// <summary>Оттенков на канал. 0 — цвета как есть.</summary>
    public int Оттенков { get; set; } = 16;

    /// <summary>Сила сетки дизеринга: 1 — полная, 0 — без неё.</summary>
    public float Дизеринг { get; set; } = 0.35f;

    /// <summary>Этот фильтр — над миром игры, и по нему мир рисуется в разрешении
    /// зерна. У стендов (`Мебель`) — нет: там доля мира своя.</summary>
    public bool Мира { get; init; }

    /// <summary>Рисованный вид (`Дом.Экран.Комикс`): вместо зерна и ступеней —
    /// ступени света с мягким краем, провал теней, уклон места и рваная рамка.
    /// Контур и штрих кладёт мир (`Тушь3D`).</summary>
    public bool Комиксом { get; set; }

    private static readonly StringName УКЛОН_ТЕНЬ = "tone_shade", УКЛОН_СВЕТ = "tone_light", УКЛОН_СОК = "tone_sat", ШТРИХИ = "rush";

    /// <summary>Цветовой уклон места — фильтру мира, каждым кадром, пока цвет течёт.</summary>
    public static void Цвет(Уклон у)
    {
        if (_мира is not { } ф || !IsInstanceValid(ф) || ф.Material is not ShaderMaterial м)
            return;
        м.SetShaderParameter(УКЛОН_ТЕНЬ, new Vector3(у.тень.r, у.тень.g, у.тень.b));
        м.SetShaderParameter(УКЛОН_СВЕТ, new Vector3(у.свет.r, у.свет.g, у.свет.b));
        м.SetShaderParameter(УКЛОН_СОК, у.насыщенность);
    }

    /// <summary>Штрихи скорости тушью по краям кадра: 0 — нет, 1 — бег.</summary>
    public static void Штрихи(float сколько) => (_мира?.Material as ShaderMaterial)?.SetShaderParameter(ШТРИХИ, сколько);

    /// <summary>Ручка шейдера — подбору вида (проба).</summary>
    public static void Ручка(string имя, float сколько) => (_мира?.Material as ShaderMaterial)?.SetShaderParameter(имя, сколько);

    /// <summary>Своя доля игрока для мира («чёткость» на весь экран; в окне —
    /// единица). Ставит `Настроить.Окно`.</summary>
    public static double Чёткость { get; set; } = 1;

    /// <summary>Фильтр мира, который стоит сейчас.</summary>
    private static ПиксельUI? _мира;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        // Не SetAnchorsPreset: тот в дереве сохраняет прежний прямоугольник,
        // а он нулевой — и фильтр оставался размером с точку
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Material = new ShaderMaterial { Shader = new Shader { Code = КОД } };
        if (Мира)
        {
            _мира = this;
            GetViewport().SizeChanged += Окно_изменилось;
        }
        Обновить();
    }

    public override void _ExitTree()
    {
        if (!Мира)
            return;
        GetViewport().SizeChanged -= Окно_изменилось;
        if (ReferenceEquals(_мира, this))
            _мира = null;
    }

    private void Окно_изменилось() => Доля_мира(GetViewport());

    /// <summary>Применить строки и оттенки. Фильтр, который ничего
    /// не меняет, не рисуется вовсе.</summary>
    public void Обновить()
    {
        if (Material is not ShaderMaterial м)
            return;
        м.SetShaderParameter("lines", (float)System.Math.Max(0, Строк));
        м.SetShaderParameter("levels", (float)System.Math.Max(0, Оттенков));
        м.SetShaderParameter("comic", Комиксом);
        м.SetShaderParameter("dither", System.Math.Clamp(Дизеринг, 0f, 1f));
        Visible = !_заслонён && (Комиксом || Строк > 0 || Оттенков > 0 || _тело || _безумие);
        if (Мира && IsInsideTree())
            Доля_мира(GetViewport());
    }

    /// <summary>Мир закрыт непрозрачным экраном.</summary>
    private bool _заслонён;

    // ---- тело на экране (вечер 10.12, `Дом.Экран.Ощущения`) ----

    private static readonly StringName БЕЗУМИЕ = "mad";
    private bool _безумие;

    /// <summary>Безумие в цвете мира (`Дом.Экран.Безумие.сила`): всё уходит в охру
    /// и серое, красное остаётся, у краёв картинка плывёт. Ноль — как не было.</summary>
    public static void Безумие(float сила)
    {
        if (_мира is not { } ф || !IsInstanceValid(ф) || ф.Material is not ShaderMaterial м)
            return;
        м.SetShaderParameter(БЕЗУМИЕ, сила);
        bool есть = сила > 0.001f;
        if (есть != ф._безумие)
        {
            ф._безумие = есть;
            ф.Обновить();
        }
    }

    /// <summary>Тело видно в кадре: фильтр нужен и без зерна.</summary>
    private bool _тело;

    // имена параметров — из кэша: ставятся каждым кадром, строка в `StringName`
    // приводилась бы новым объектом на каждый вызов (ночь 09.12, Б11)
    private static readonly StringName МУТЬ = "blur", ВЫЦВЕТ = "desat", СИНЕВА = "cold", ЗЕЛЕНЬ = "sick",
        ХРОМАТИКА = "chroma", ДВОЕНИЕ = "doubled";

    /// <summary>
    /// Тело героя на экране мира — тем же проходом, что зерно (лишнего прохода
    /// по кадру нет): муть, выцвет, синева холода, разошедшиеся цвета, двоение.
    /// Веки и туннель — слой поверх (`ПодачаUI`): они закрывают и интерфейс.
    /// Ставит `ДомУзел` каждым кадром; фильтра мира нет — ничего.
    /// </summary>
    public static void Тело(НаЭкране э)
    {
        if (_мира is not { } ф || !IsInstanceValid(ф) || ф.Material is not ShaderMaterial м)
            return;
        м.SetShaderParameter(МУТЬ, э.муть);
        м.SetShaderParameter(ВЫЦВЕТ, э.выцвет);
        м.SetShaderParameter(СИНЕВА, э.синева);
        м.SetShaderParameter(ХРОМАТИКА, э.хроматика);
        м.SetShaderParameter(ДВОЕНИЕ, э.двоение);
        м.SetShaderParameter(ЗЕЛЕНЬ, э.зелень);
        bool есть = э.муть > 0.001f || э.выцвет > 0.001f || э.синева > 0.001f
                    || э.хроматика > 0.001f || э.двоение > 0.001f || э.зелень > 0.001f;
        if (есть != ф._тело)
        {
            ф._тело = есть;
            ф.Обновить();            // видимость — одним путём, с долей мира
        }
    }

    /// <summary>
    /// Мир закрыт непрозрачным экраном во весь кадр — или открыт снова.
    /// Закрыт: корень не рисует трёхмерное (`Disable3D` — рисование, а не ход:
    /// физика, звук и камера живут), фильтр мира спрятан. Открыт — как было,
    /// и доля мира считается заново.
    /// </summary>
    public static void Заслонить(Viewport корень, bool заслон)
    {
        корень.Disable3D = заслон;
        if (_мира is { } ф && IsInstanceValid(ф))
        {
            ф._заслонён = заслон;
            ф.Обновить();
        }
    }

    /// <summary>Зерно (точек на квадрат), оттенки и сетка фильтра мира — сценка
    /// мини-игры рисуется так же, как мир (вечер 10.12). Фильтра нет — без зерна.</summary>
    public static (int зерно, int оттенков, float дизеринг) Как_мир(float высота)
        => _мира is { } ф && IsInstanceValid(ф)
           ? (ф.Строк > 0 ? Картинка.Зерно((int)высота, ф.Строк) : 1, ф.Оттенков, ф.Дизеринг)
           : (1, 0, 0f);

    /// <summary>Сторона зерна в точках при такой высоте кадра — та же,
    /// что считает шейдер. Для лога.</summary>
    public int Зерно(float высота) => Картинка.Зерно((int)высота, Строк);

    /// <summary>
    /// Доля мира (`Scaling3DScale`) и смещение мипов — по зерну фильтра мира,
    /// если он стоит и виден, и по своей доле игрока. Высота — окна, как
    /// у шейдера: он считает зерно от размера кадра, а не от холста.
    /// </summary>
    public static void Доля_мира(Viewport корень)
    {
        int строк = _мира is { } ф && IsInstanceValid(ф) && ф.Visible ? ф.Строк : 0;
        var размер = корень is Window окно ? окно.Size : DisplayServer.WindowGetSize();
        double доля = Картинка.Доля(размер.X, размер.Y, строк, Чёткость, дробно: _мира is { Комиксом: true });
        корень.Scaling3DScale = (float)доля;
        корень.TextureMipmapBias = (float)Картинка.Смещение_мипов(доля, Чёткость);
    }

    private const string КОД = """
        shader_type canvas_item;

        uniform sampler2D screen : hint_screen_texture, filter_nearest;
        // рисованный вид (`Дом.Экран.Комикс`)
        uniform bool comic = false;
        uniform vec3 tone_shade = vec3(1.0);
        uniform vec3 tone_light = vec3(1.0);
        uniform float tone_sat = 1.3;
        uniform float bands = 6.0;
        uniform float band_mix = 0.7;
        uniform float gain = 1.12;
        uniform float crush = 0.07;
        uniform float frame = 1.0;
        uniform float rush = 0.0;
        uniform float lines = 320.0;
        uniform float levels = 16.0;
        uniform float dither = 0.35;
        // тело на экране (`Дом.Экран.Ощущения`): ноль — как не было
        uniform float blur = 0.0;
        uniform float desat = 0.0;
        uniform float cold = 0.0;
        uniform float chroma = 0.0;
        uniform float doubled = 0.0;
        uniform float sick = 0.0;
        uniform float mad = 0.0;            // `Дом.Экран.Безумие`

        const float BAYER[16] = float[16](
            0.0, 8.0, 2.0, 10.0,
            12.0, 4.0, 14.0, 6.0,
            3.0, 11.0, 1.0, 9.0,
            15.0, 7.0, 13.0, 5.0);

        float luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }

        float hash(float n) { return fract(sin(n * 127.1) * 43758.5453); }

        // рваный край: крупная волна и мелкие зубцы вдоль стороны кадра
        float rag(float t, float seed) {
            float i = floor(t); float f = fract(t);
            float big = mix(hash(i + seed), hash(i + 1.0 + seed), f * f * (3.0 - 2.0 * f));
            float t2 = t * 5.3; float i2 = floor(t2); float f2 = fract(t2);
            return big * 0.7 + mix(hash(i2 + seed * 3.0), hash(i2 + 1.0 + seed * 3.0), f2) * 0.3;
        }

        vec3 draw(vec3 c, vec2 uv, vec2 size) {
            c *= gain;
            float l = luma(c);
            // ступени света с мягким краем: краска ложится плоскостями
            float s = sqrt(clamp(l, 0.0, 1.0)) * bands;
            float f = fract(s);
            float q = (floor(s) + smoothstep(0.35, 0.65, f)) / bands;
            float lq = mix(l, q * q, band_mix);
            lq = max(0.0, lq - crush * (1.0 - smoothstep(0.0, 0.35, lq)) * 0.6);
            c *= l > 0.001 ? lq / l : 0.0;
            // уклон места: тени — в одно, света — в другое; яркость та же
            vec3 tone = mix(tone_shade, tone_light, smoothstep(0.05, 0.55, lq));
            c *= tone / max(0.001, luma(tone));
            float m = luma(c);
            c = max(vec3(0.0), mix(vec3(m), c, tone_sat));
            // рваная рамка тушью: зубцы не толще сотой доли кадра
            float e = size.y;
            vec2 p = uv * size / e;
            float ax = size.x / e;
            float d = min(min(p.x - rag(p.y * 9.0, 1.0) * 0.016, ax - p.x - rag(p.y * 9.0, 7.0) * 0.016),
                          min(p.y - rag(p.x * 9.0, 13.0) * 0.014, 1.0 - p.y - rag(p.x * 9.0, 19.0) * 0.014));
            float ink = mix(1.0, smoothstep(0.0, 0.0025, d), frame);
            // бег: редкие бледные клинья в углах кадра (22.12, автор: «слишком сильный» —
            // были втрое гуще, вдвое длиннее и почти чёрные)
            if (rush > 0.0) {
                vec2 q = uv * 2.0 - 1.0;
                float a = atan(q.y, q.x) * 14.0;
                float k = floor(a);
                float seed = hash(k + floor(TIME * 7.0) * 17.0);
                float from = 1.42 - 0.28 * seed * rush;
                float w = (length(q) - from) * 1.1;
                ink *= seed > 0.8 ? 1.0 - smoothstep(-0.03, 0.03, w - abs(fract(a) - 0.5)) * 0.35 * rush : 1.0;
            }
            return c * ink;
        }

        void fragment() {
            vec2 size = vec2(textureSize(screen, 0));
            float px = lines > 0.0 ? max(1.0, floor(size.y / lines + 0.5)) : 1.0;
            vec2 cell = floor(FRAGCOORD.xy / px);
            vec2 uv = comic ? SCREEN_UV : (cell + 0.5) * px / size;
            if (mad > 0.001) {
                float far = smoothstep(0.18, 0.62, length(uv - 0.5));
                uv += vec2(sin(uv.y * 13.0 + TIME * 1.1), cos(uv.x * 11.0 + TIME * 0.9)) * 0.0055 * mad * far;
                uv = clamp(uv, vec2(0.001), vec2(0.999));
            }
            if (sick > 0.001) {
                uv += vec2(sin(uv.y * 5.0 + TIME * 1.7), cos(uv.x * 4.0 + TIME * 1.3)) * 0.007 * sick;
                uv = clamp(uv, vec2(0.001), vec2(0.999));
            }
            vec3 c = texture(screen, uv).rgb;
            if (mad > 0.001) {
                // everything drains to ochre and grey, red stays red
                float l = dot(c, vec3(0.299, 0.587, 0.114));
                float red = clamp((c.r - max(c.g, c.b)) * 3.2 - 0.25, 0.0, 1.0);
                vec3 dry = l * vec3(1.10, 0.97, 0.70);
                dry = mix(dry, dry * 0.86, smoothstep(0.2, 0.7, length(uv - 0.5)));
                c = mix(c, mix(dry, c * vec3(1.12, 0.8, 0.8), red), 0.82 * mad);
            }
            // цвета расходятся от середины: красный наружу, синий внутрь
            if (chroma > 0.001) {
                vec2 d = (uv - vec2(0.5)) * chroma * 0.02;
                c.r = texture(screen, uv + d).r;
                c.b = texture(screen, uv - d).b;
            }
            // муть: четыре соседа на шаг зерна и дальше — чем сильнее, тем шире
            if (blur > 0.001) {
                vec2 o = vec2(px * (1.0 + 3.0 * blur)) / size;
                vec3 s = texture(screen, uv + vec2(o.x, 0.0)).rgb + texture(screen, uv - vec2(o.x, 0.0)).rgb
                       + texture(screen, uv + vec2(0.0, o.y)).rgb + texture(screen, uv - vec2(0.0, o.y)).rgb;
                c = mix(c, (c + s) / 5.0, clamp(blur, 0.0, 1.0));
            }
            // двоение: второе изображение чуть вправо и вниз
            if (doubled > 0.001) {
                vec3 g = texture(screen, uv + vec2(doubled * 0.018, doubled * 0.004)).rgb;
                c = mix(c, g, 0.45 * clamp(doubled, 0.0, 1.0));
            }
            if (desat > 0.001) {
                float l = dot(c, vec3(0.299, 0.587, 0.114));
                c = mix(c, vec3(l), clamp(desat, 0.0, 1.0));
            }
            // холод: красное уходит, синее остаётся
            if (cold > 0.001) {
                c = mix(c, c * vec3(0.8, 0.94, 1.16) + vec3(0.0, 0.008, 0.03), clamp(cold, 0.0, 1.0));
            }
            // мутит: мир зеленеет от краёв и ходит волной (план пересмотра мини-игр, 2.9)
            if (sick > 0.001) {
                float edge = mix(0.45, 1.0, smoothstep(0.1, 0.65, length(uv - 0.5)));
                float g = dot(c, vec3(0.299, 0.587, 0.114));
                c = mix(c, mix(c, vec3(g), 0.4) * vec3(0.86, 1.06, 0.52) + vec3(0.0, 0.012, 0.0), clamp(sick, 0.0, 1.0) * edge);
            }
            if (comic) {
                c = draw(c, uv, size);
            } else if (levels > 0.0) {
                int i = int(mod(cell.x, 4.0)) + int(mod(cell.y, 4.0)) * 4;
                float d = (BAYER[i] / 16.0 - 0.5) / levels * dither;
                c = floor((c + d) * levels + 0.5) / levels;
            }
            COLOR = vec4(clamp(c, 0.0, 1.0), 1.0);
        }
        """;
}
