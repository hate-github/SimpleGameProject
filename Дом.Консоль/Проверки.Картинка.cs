// Проверка: мир рисуется в разрешении зерна (ночь 09.12, автор: «оптимизировать
// игру уже на этом этапе… игра должна работать плавно»).
//
//  1. **Правило случаями** (`Дом.Экран.Картинка`): зерно — то же, что считает
//     шейдер фильтра; доля мира — одна точка мира на зерно, и движок, отбросив
//     дробь, получает ровно столько точек, сколько зёрен (иначе точка зерна
//     попадает между двумя точками мира и картинка расплывается); своя доля
//     игрока меньше — она и остаётся; смещение мипов возвращает текстурам
//     детальность своей доли.
//  2. **Шейдер и узлы зовут правило.** Формула зерна и точка выборки шейдера
//     (середина квадрата) — те самые, на которых держится равенство картинок;
//     долю мира ставит одно место (`ПиксельUI.Доля_мира`), фильтр мира ставит
//     её, когда встаёт, когда меняется окно и когда его прячут, `Настроить.Окно`
//     отдаёт ему свою долю, а не ставит её мимо; растяжение — линейное
//     (FSR сдвинул бы точки выборки).
//  3. **Заслон и фон меню.** Под главным меню и экраном перехода мир
//     не рисуется (`ПиксельUI.Заслонить`) — верно, пока они непрозрачны целиком
//     и не затухают; фон меню считает шейдер окошком ровно в его сетку
//     и растягивает без сглаживания (было 4.7 мс видеокарты на 1080).
//  4. **Слои поверх мира** (`ПодачаUI`, А4 и А4б): края и иней прозрачные
//     целиком не рисуются — видимость края держит то же условие, при котором
//     шейдер даёт ноль, иней ставит одно место; узор инея, не зависящий
//     от того, сколько инея, считается раз на размер окна в своё окошко,
//     а слой инея его только читает (было +2.2–3.3 мс видеокарты, пока
//     герою холодно); в коде шейдеров нет кириллицы — компилятор шейдеров
//     её не берёт, а сборка C# этого не видит.

using System.Text.RegularExpressions;
using Дом.Экран;

namespace Дом.Консоль;

public static partial class Проверки
{
    public static List<string> Картинка_(Action<string> w)
    {
        var плохо = new List<string>();
        void Беда(string с) => плохо.Add("картинка: " + с);

        // ---- 1. правило ----
        foreach (var (высота, строк, ждём) in new[] { (1080, 320, 3), (800, 320, 3), (720, 320, 2), (1440, 320, 5),
                                                      (2160, 320, 7), (1080, 200, 5), (1080, 0, 1), (100, 320, 1), (0, 320, 1) })
            if (Картинка.Зерно(высота, строк) != ждём)
                Беда($"зерно при высоте {высота} и {строк} строках — {Картинка.Зерно(высота, строк)}, а шейдер считает {ждём}");

        // одна точка мира на зерно — так, как движок усекает размер (float, дробь прочь)
        int случаев = 0;
        foreach (var (ш, в) in new[] { (1920, 1080), (1280, 720), (2560, 1440), (3840, 2160), (1366, 768), (1600, 900),
                                       (800, 600), (1024, 768), (1680, 1050), (1152, 648), (1080, 1920), (2560, 1080) })
            foreach (int строк in new[] { 180, 240, 320, 400 })
            {
                случаев++;
                int зерно = Картинка.Зерно(в, строк);
                float доля = (float)Картинка.Доля(ш, в, строк, 1);
                // движок умножает во float, и доля доходит до него не всегда тем же числом:
                // запас должен пережить пару шагов округления вниз (0.3333333 вместо трети
                // давало 639 точек на 640 зёрен — проба размыла ковёр)
                float ниже = MathF.BitDecrement(MathF.BitDecrement(доля));
                foreach (var (сторона, имя) in new[] { (ш, "ширина"), (в, "высота") })
                foreach (int внутри in new[] { (int)(сторона * доля), (int)(сторона * ниже) })
                {
                    double зёрен = сторона / (double)зерно;
                    if (сторона % зерно == 0 ? внутри != (int)зёрен : Math.Abs(внутри - зёрен) >= 1)
                        Беда($"{ш}×{в}, {строк} строк: {имя} мира {внутри} точек на {зёрен:0.##} зёрен — точка зерна мимо середины точки мира");
                }
                if (доля > 1)
                    Беда($"{ш}×{в}, {строк} строк: доля {доля} — мир крупнее экрана");
            }
        if (Math.Abs(Картинка.Доля(1920, 1080, 0, 1) - 1) > 1e-9 || Math.Abs(Картинка.Доля(1920, 1080, 0, 0.5) - 0.5) > 1e-9)
            Беда("без зерна мир рисуется не в своей доле игрока");
        if (Math.Abs(Картинка.Доля(1920, 1080, 320, 0.25) - 0.25) > 1e-9)
            Беда("своя доля игрока мельче зерна — а мир рисуется крупнее неё");
        if (Math.Abs(Картинка.Доля(1920, 1080, 320, 0) - Картинка.Доля(1920, 1080, 320, 1)) > 1e-9
            || Math.Abs(Картинка.Доля(1920, 1080, 320, 3) - Картинка.Доля(1920, 1080, 320, 1)) > 1e-9)
            Беда("своя доля вне (0, 1] не считается единицей");
        double д = Картинка.Доля(1920, 1080, 320, 1);
        if (Math.Abs(Картинка.Смещение_мипов(д, 1) - Math.Log2(д)) > 1e-9 || Картинка.Смещение_мипов(д, 1) > -1.5)
            Беда($"смещение мипов при доле {д:0.####} — {Картинка.Смещение_мипов(д, 1):0.###}, ждали log2 доли: текстуры мельче, чем в полном кадре");
        if (Картинка.Смещение_мипов(0.25, 0.25) != 0 || Картинка.Смещение_мипов(1, 1) != 0)
            Беда("мир не мельче своей доли — а мипы смещены");
        if (Math.Abs(Картинка.Смещение_мипов(д, 0.5) - Math.Log2(д / 0.5)) > 1e-9)
            Беда("смещение мипов считается от единицы, а не от своей доли игрока");

        // ---- 2. шейдер и узлы ----
        string Файл(string ф) => File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", ф)).Replace("\r\n", "\n");
        string фильтр = Файл("ПиксельUI.cs");
        if (!фильтр.Contains("float px = lines > 0.0 ? max(1.0, floor(size.y / lines + 0.5)) : 1.0;", StringComparison.Ordinal))
            Беда("шейдер фильтра считает зерно не так, как `Картинка.Зерно`");
        if (!фильтр.Contains("vec2 uv = comic ? SCREEN_UV : (cell + 0.5) * px / size;", StringComparison.Ordinal))
            Беда("шейдер берёт не середину квадрата зерна — мир в доле зерна попадает мимо");
        if (!фильтр.Contains("public int Зерно(float высота) => Картинка.Зерно((int)высота, Строк);", StringComparison.Ordinal))
            Беда("фильтр считает зерно мимо правила");
        if (!фильтр.Contains("        double доля = Картинка.Доля(размер.X, размер.Y, строк, Чёткость);\n        корень.Scaling3DScale = (float)доля;\n        корень.TextureMipmapBias = (float)Картинка.Смещение_мипов(доля, Чёткость);", StringComparison.Ordinal))
            Беда("`Доля_мира` ставит долю или мипы мимо `Картинка`");
        if (!фильтр.Contains("int строк = _мира is { } ф && IsInstanceValid(ф) && ф.Visible ? ф.Строк : 0;", StringComparison.Ordinal))
            Беда("доля мира не смотрит, виден ли фильтр: спрятанный оставил бы мир мелким и размытым");
        if (!фильтр.Contains("        if (Мира)\n        {\n            _мира = this;\n            GetViewport().SizeChanged += Окно_изменилось;", StringComparison.Ordinal)
            || !фильтр.Contains("private void Окно_изменилось() => Доля_мира(GetViewport());", StringComparison.Ordinal))
            Беда("фильтр мира не пересчитывает долю, когда меняется окно");
        if (!фильтр.Contains("        Visible = !_заслонён && (Комиксом || Строк > 0 || Оттенков > 0 || _тело || _безумие);\n        if (Мира && IsInsideTree())\n            Доля_мира(GetViewport());", StringComparison.Ordinal))
            Беда("фильтр, меняя строки или видимость, не пересчитывает долю мира");
        if (!фильтр.Contains("            ф._тело = есть;\n            ф.Обновить();", StringComparison.Ordinal))
            Беда("тело на экране меняет видимость фильтра мимо `Обновить` — доля мира не пересчитывается");
        if (!Файл("ДомУзел.cs").Contains("new ПиксельUI { Строк = Строк, Оттенков = Оттенков, Дизеринг = Дизеринг, Мира = true }", StringComparison.Ordinal))
            Беда("фильтр игры заведён не фильтром мира — мир рисуется в полный кадр");
        string настроить = Файл("Настроить.cs");
        if (!настроить.Contains("        ПиксельUI.Чёткость = н.полный && !встроено ? н.чёткость : 1;\n        ПиксельUI.Доля_мира(корень);", StringComparison.Ordinal))
            Беда("`Настроить.Окно` не отдаёт свою долю игрока фильтру мира");
        int ставят = 0;
        foreach (string ф in Directory.GetFiles(Path.Combine(Пути.Корень, "Дом.Годот"), "*.cs"))
            ставят += Regex.Matches(File.ReadAllText(ф), @"Scaling3DScale\s*=[^=]|TextureMipmapBias\s*=[^=]").Count;
        if (ставят != 2)
            Беда($"долю мира или мипы ставят {ставят} мест вместо двух строк `Доля_мира` — второе место обходит правило");
        string проект = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "project.godot"));
        if (Regex.IsMatch(проект, @"scaling_3d/(mode|scale)|textures/default_filters/texture_mipmap_bias"))
            Беда("project.godot ставит растяжение мира или мипы сам: FSR сдвигает точки выборки, своя доля спорит с правилом");

        // ---- 3. заслон и фон меню ----
        string узел = Файл("ДомУзел.cs");
        if (!узел.Contains("    public override void _Process(double delta)\n    {\n        Заслон_кадр();\n", StringComparison.Ordinal)
            || !узел.Contains("        bool заслон = _главное.Visible || _переход.Visible || _дело.Во_весь_экран || _сон3д.Во_весь_экран || _глаз_весь.Идёт || _конец3д.Идёт;\n", StringComparison.Ordinal)
            || !узел.Contains("        ПиксельUI.Заслонить(GetViewport(), заслон);\n", StringComparison.Ordinal))
            Беда("узел не закрывает мир под главным меню и экраном перехода — мир и фильтр рисуются под непрозрачным экраном");
        if (!фильтр.Contains("        корень.Disable3D = заслон;\n        if (_мира is { } ф && IsInstanceValid(ф))\n        {\n            ф._заслонён = заслон;\n            ф.Обновить();", StringComparison.Ordinal))
            Беда("`Заслонить` не прячет фильтр или не пересчитывает долю мира, открывая его");
        int гасят = 0;
        foreach (string ф in Directory.GetFiles(Path.Combine(Пути.Корень, "Дом.Годот"), "*.cs"))
            if (Path.GetFileName(ф) != "Загрузка.cs")       // она гасит на один свой кадр и возвращает: раздел «загрузка»
                гасят += Regex.Matches(File.ReadAllText(ф), @"\.Disable3D\s*=[^=]").Count;
        if (гасят != 1)
            Беда($"рисование мира гасят {гасят} мест вместо одного `Заслонить`");
        // заслон верен, только пока экран непрозрачен целиком: подложка без прозрачности, без затухания
        string переход = Файл("ПереходUI.cs"), меню = Файл("ГлавноеМенюUI.cs");
        if (!переход.Contains("var фон = new StyleBoxFlat { BgColor = new Color(\"#12110f\") };", StringComparison.Ordinal)
            || Regex.IsMatch(переход + меню, @"\bModulate\b|SelfModulate|CreateTween"))
            Беда("экран перехода или меню стал прозрачным или затухает — а мир под ним не рисуется");
        if (!меню.Contains("        AddChild(_фон);\n", StringComparison.Ordinal))
            Беда("главное меню без фона во весь экран — а мир под ним не рисуется");
        string фон = Файл("ФонМенюUI.cs");
        if (!фон.Contains("public partial class ФонМенюUI : TextureRect", StringComparison.Ordinal)
            || !фон.Contains("        TextureFilter = TextureFilterEnum.Nearest;\n", StringComparison.Ordinal)
            || !фон.Contains("        StretchMode = StretchModeEnum.Scale;\n", StringComparison.Ordinal)
            || !фон.Contains("        Texture = _окно.GetTexture();\n", StringComparison.Ordinal))
            Беда("фон меню рисуется не окошком сетки, растянутым без сглаживания");
        if (!фон.Contains("        var сетка = Сетка(размер, Строк);\n        _окно.Size = сетка;\n", StringComparison.Ordinal)
            || !фон.Contains("        float aspect = размер.X / размер.Y;\n        float rows = System.Math.Max(1, строк);\n        return new Vector2I(System.Math.Max(1, (int)System.MathF.Floor(rows * aspect)), (int)rows);", StringComparison.Ordinal)
            || !фон.Contains("    float aspect = size.x / size.y;\n    vec2 grid = vec2(floor(rows * aspect), rows);\n    vec2 px = floor(UV * grid);", StringComparison.Ordinal)
            || !фон.Contains("        м.SetShaderParameter(\"size\", размер);", StringComparison.Ordinal))
            Беда("окошко фона меню не равно сетке шейдера — клетка экрана берёт не ту краску");
        if (!фон.Contains("            _окно.RenderTargetUpdateMode = IsVisibleInTree() ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;", StringComparison.Ordinal))
            Беда("окошко фона меню рисует и тогда, когда меню не видно");

        // ---- 4. слои поверх мира ----
        string подача = Файл("ПодачаUI.cs");
        int Сколько(string где, string что) => Regex.Matches(где, Regex.Escape(что)).Count;
        string Шейдер(string где, string имя)
        {
            int н = где.IndexOf($"private const string {имя} = \"\"\"", StringComparison.Ordinal);
            int к = н < 0 ? -1 : где.IndexOf("\"\"\";", н + имя.Length + 25, StringComparison.Ordinal);
            return н < 0 || к < 0 ? "" : где[н..к];
        }
        string края = Шейдер(подача, "КРАЯ_ШЕЙДЕР"), иней = Шейдер(подача, "ИНЕЙ_ШЕЙДЕР"), узор = Шейдер(подача, "УЗОР_ШЕЙДЕР");
        // края прозрачны целиком ровно тогда, когда нет красноты и темноты и свет полный
        if (!подача.Contains("    public static bool Края_видны(Обстановка что) => что.краснота > 0 || что.темнота > 0 || что.свет < 1;", StringComparison.Ordinal)
            || !края.Contains("            float r = edge * red * (0.55 + 0.45 * breath);\n            float d = edge * dark * 0.6 + (1.0 - light) * 0.22;", StringComparison.Ordinal)
            || !края.Contains("            COLOR = vec4(c, clamp(r + d, 0.0, edge_max));", StringComparison.Ordinal)
            || Сколько(края, "uniform float") != 7)
            Беда("видимость краёв считается не по тому, от чего шейдер краёв непрозрачен: условие и шейдер разошлись");
        if (!подача.Contains("        _иней.Visible = false;\n        _края.Visible = Края_видны(_что);\n    }", StringComparison.Ordinal)
            || !подача.Contains("        Ставить(_края, \"light\", что.свет);\n        _края.Visible = Края_видны(что);\n    }", StringComparison.Ordinal))
            Беда("края или иней при нуле не прячутся — прозрачный слой рисуется на весь экран");
        if (!подача.Contains("        Ставить(_иней, \"frost\", сколько);\n        _иней.Visible = сколько > 0.001f;", StringComparison.Ordinal)
            || Сколько(подача, "Ставить(_иней, \"frost\"") != 1 || Сколько(подача, "Иней_ставить(_иней_сейчас);") != 2
            || !иней.Contains("if (frost <= 0.001) { COLOR = vec4(0.0); }", StringComparison.Ordinal))
            Беда("иней ставят мимо `Иней_ставить` или прячут не там, где шейдер прозрачен");
        // ---- 4б. у края жизни мир виден (23.12.2026, автор: «даже текст не видно») ----
        // всё худшее разом: сквозь слои видна середина, проход к ней и пол под ногами,
        // а края всё-таки закрыты — иначе плохо не читается
        double Сквозь(double u, double v) => Дом.Экран.КраяЭкрана.Видно(u, v, 1, 1, 0.25, 1, 1);
        foreach (var (u, v, не_меньше, где) in new[] { (0.5, 0.5, 0.8, "середина"), (0.3, 0.5, 0.6, "слева от середины"), (0.7, 0.5, 0.6, "справа от середины"),
                                                       (0.5, 0.2, 0.6, "над серединой"), (0.5, 0.85, 0.45, "под ногами"), (0.15, 0.5, 0.2, "у бокового края") })
            if (Сквозь(u, v) < не_меньше)
                Беда($"у умирающего {где} экрана виден на {Сквозь(u, v):0.00} — надо {не_меньше:0.00}: играть вслепую");
        if (Сквозь(0.02, 0.02) > 0.45)
            Беда($"у умирающего угол экрана виден на {Сквозь(0.02, 0.02):0.00}: по краям не видно, что плохо");
        if (Дом.Экран.КраяЭкрана.Видно(0.02, 0.02, 0, 0, 1, 0, 0) != 1)
            Беда("у целого экран закрыт");
        foreach (var (имя, число) in new[] { ("_края, \"edge_from\"", "КРАЙ_С"), ("_края, \"edge_to\"", "КРАЙ_ДО"), ("_края, \"edge_max\"", "КРАЙ_НЕ_ГУЩЕ"), ("_иней, \"frost_near\"", "ИНЕЙ_С"), ("_иней, \"frost_max\"", "ИНЕЙ_НЕ_ГУЩЕ") })
            if (!подача.Contains($"        Ставить({имя}, Дом.Экран.КраяЭкрана.{число});", StringComparison.Ordinal))
                Беда($"слой экрана берёт число не у правила: {число}");
        if (!края.Contains("float edge = smoothstep(edge_from, edge_to, length(p) * 1.35);", StringComparison.Ordinal)
            || !иней.Contains("clamp(a, 0.0, 1.0) * frost_max * clamp(frost * 1.3, 0.0, 1.0));", StringComparison.Ordinal))
            Беда("шейдер краёв или инея считает не по числам правила");
        // строки и окна — над инеем и краснотой, веки — над всем
        string узел_слоёв = Файл("ДомУзел.cs");
        if (!узел_слоёв.Contains("        _панели.MoveChild(_подача, _пиксели.GetIndex() + 1);\n        _подача.Веки_поверх(_панели, _переход);", StringComparison.Ordinal))
            Беда("иней и краснота ложатся поверх строк — текста не прочесть");
        // имя параметра шейдера — из кэша (ночь 09.12, Б11): дыхание краёв ставится каждый
        // кадр, а строка там, где движок ждёт StringName, — новый объект с финализатором
        if (!подача.Contains("        if (!_имена.TryGetValue(имя, out var параметр))\n            _имена[имя] = параметр = new StringName(имя);\n"
                             + "        ((ShaderMaterial)где.Material).SetShaderParameter(параметр, (float)v);", StringComparison.Ordinal)
            || !подача.Contains("Dictionary<string, StringName> _имена\n        = new(System.StringComparer.Ordinal);", StringComparison.Ordinal))
            Беда("края и иней ставят параметр шейдера строкой — новый StringName каждый кадр");
        // ближе границы без шума на 0.1 узор прозрачен: шум границы — от 0 до 1
        if (!иней.Contains("                float base = mix(0.95, frost_near, frost);\n                if (r <= base - 0.10) { COLOR = vec4(0.0); }", StringComparison.Ordinal)
            || !иней.Contains("                    float reach = base - n * 0.10;\n                    if (r <= reach) { COLOR = vec4(0.0); }", StringComparison.Ordinal))
            Беда("иней: середина экрана, где узор прозрачен, считается целиком — или граница сдвинута");
        // узор — те же числа, что слой инея считал каждым кадром, раз на окно
        if (Сколько(иней, "fbm(") != 0 || Сколько(иней, "noise(") != 0
            || !иней.Contains("uniform sampler2D pattern : filter_nearest;", StringComparison.Ordinal)
            || !иней.Contains("                    vec4 pat = texture(pattern, uv);\n                    float n = pat.r;", StringComparison.Ordinal)
            || !иней.Contains("                        float a = m * (0.35 + 0.85 * pat.g);", StringComparison.Ordinal))
            Беда("слой инея считает шум сам каждым кадром или читает узор не так, как тот записан");
        if (!узор.Contains("            vec2 uv = SCREEN_UV;\n            float n = fbm(uv * 7.0);\n            float grain = fbm(uv * 48.0);\n            float ridge = 1.0 - smoothstep(0.0, 0.035, abs(fbm(uv * 14.0 + n * 2.0) - 0.5));\n            float detail = 0.35 * grain + 0.5 * ridge;", StringComparison.Ordinal)
            || !узор.Contains("            COLOR = vec4(n, detail / 0.85, 0.0, 1.0);", StringComparison.Ordinal)
            || !узор.Contains("for (int k = 0; k < 5; k++) { v += a * noise(p); p *= 2.07; a *= 0.5; }", StringComparison.Ordinal))
            Беда("узор инея считает не те шумы, что прежде слой инея, — картинка инея другая");
        if (!подача.Contains("        ((ShaderMaterial)_иней.Material).SetShaderParameter(\"pattern\", _узор.GetTexture());\n        Узор_по_окну();", StringComparison.Ordinal)
            || !подача.Contains("        var окно = GetWindow().Size;", StringComparison.Ordinal)
            || !подача.Contains("        _узор.Size = размер;\n        _узор_краска.Position = Vector2.Zero;\n        _узор_краска.Size = размер;\n        _узор.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;", StringComparison.Ordinal)
            || !подача.Contains("            _веки.Size = Size;\n            _безумие.Position = Vector2.Zero;\n            _безумие.Size = Size;\n        }\n        Узор_по_окну();\n    }", StringComparison.Ordinal)
            || Сколько(подача, "UpdateMode.Always") != 0)
            Беда("окошко узора инея не по размеру окна, не пересчитывается с окном или рисует каждый кадр");
        // в коде шейдеров (без примечаний) — ни буквы кириллицы
        int шейдеров = 0;
        foreach (string ф in Directory.GetFiles(Path.Combine(Пути.Корень, "Дом.Годот"), "*.cs"))
            foreach (Match м in Regex.Matches(File.ReadAllText(ф), "\"\"\"(.*?)\"\"\"", RegexOptions.Singleline))
            {
                if (!м.Groups[1].Value.Contains("shader_type", StringComparison.Ordinal))
                    continue;
                шейдеров++;
                string код = Regex.Replace(Regex.Replace(м.Groups[1].Value, "/\\*.*?\\*/", "", RegexOptions.Singleline), "//[^\n]*", "");
                if (Regex.Match(код, "[а-яА-ЯёЁ]+") is { Success: true } буквы)
                    Беда($"{Path.GetFileName(ф)}: в коде шейдера кириллица («{буквы.Value}») — шейдер не соберётся, а сборка C# промолчит");
            }
        if (шейдеров < 7)
            Беда($"шейдеров в коде нашлось {шейдеров} — меньше семи: проверка кириллицы смотрит не туда");

        if (плохо.Count == 0)
            w($"картинка: 1920×1080 при 320 строках — мир в доле {д:0.#####} ({(int)(1920 * (float)д)}×{(int)(1080 * (float)д)}), мипы {Картинка.Смещение_мипов(д, 1):0.###}; {случаев} сочетаний окна и строк — точка на зерно");
        return плохо;
    }
}
