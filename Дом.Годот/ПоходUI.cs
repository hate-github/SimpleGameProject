// Окна похода: ворота в город (куда пойти) и прилавок магазина (что купить).
//
// Решают не окна. Куда можно и сколько часов — `Округа.Нельзя`
// и `Округа.Часы_дороги`; цена, склад и кошелёк — `Магазин`. Окно
// показывает строки, которые ему дали, и зовёт то, что ему дали. Как
// верстак: закрывается клавишей действия или Esc.
//
// **Разговор** (просьба автора 01.10.2026: «при диалоге — окно, как на
// скриншоте, но в стиле игры»). Окно с собеседником — беседа у двери,
// рассказ знатока, прилавок с продавщицей — показывается не столбцом
// посреди затемнённого экрана, а полосой внизу: слева лицо в рамке
// (`ПортретUI`), справа кто, что сказал и ответы, сверху тонкая полоса
// цвета вести. Экран почти не темнеет — сосед в дверях остаётся виден.
// Надписи и строки те же самые: они переставляются из столбца в полосу
// и обратно. Лица нет — окно прежнее.
//
// **Голос и печать** (заметки автора 03.12.2026: «текст плавно появлялся»,
// «добавь звук для разговоров»). Пока печатается строка собеседника, под неё
// бубнит голос (`Дом.Экран.Голоса`: чей — по лицу или словом шага сценария;
// ремарка и слова героя — молча). Ответы встают, когда реплика допечатана:
// сперва слушают, потом отвечают; клавиша действия — допечатать сразу.
// Полосой бывает и окно без лица (`разговором`): голос в трубке, продавец
// без портрета — тот же разговор, только слева никого.

using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

/// <summary>Строка окна: что написано, можно ли нажать и что при нажатии.</summary>
public sealed record СтрокаОкна(string текст, bool можно, System.Action? сделать);

public partial class ПоходUI : PanelContainer
{
    private Label _заголовок = null!, _текст = null!, _весть = null!;
    // в разговоре текст — лентой в цвете (вечер 02.12): герой — приглушённо-голубым,
    // ремарка — серым курсивом, сосед — тёплым; печатается по буквам так же
    private RichTextLabel _лента = null!;
    private VBoxContainer _строки = null!;
    private Button _закрыть = null!;
    private bool _без_выхода;      // окно ждёт ответа: не отойти ни кнопкой, ни E, ни Esc
    private System.Func<IReadOnlyList<СтрокаОкна>> _строки_дай = () => System.Array.Empty<СтрокаОкна>();
    private System.Func<string> _текст_дай = () => "";

    // посередине: прокрутка со столбцом
    private Control _середина = null!;
    private VBoxContainer _столбец = null!;
    // разговор: полоса внизу, слева лицо
    private Control _низ_слой = null!;
    private PanelContainer _низ = null!;
    private VBoxContainer _низ_столбец = null!;
    private ScrollContainer _низ_строки = null!;
    private ПортретUI _портрет = null!;
    private VBoxContainer _левый = null!;       // лицо и подпись под ним; без лица — не видно
    private Label _под_портретом = null!;      // кто он герою и как смотрит (`ПортретUI.Подпись`)
    private HBoxContainer _шапка = null!;     // имя и «отойти» — одной строкой: полоса ниже
    private ColorRect _черта = null!;          // тонкая черта под именем
    private string? _лицо;
    private StyleBoxFlat _фон = null!;
    // ответы в разговоре — строками с чертой слева, а не серыми кнопками
    // (замечание автора 02.12: окно после колеса «скудно, неинтересно»)
    private StyleBoxFlat _ответ = null!, _ответ_наведён = null!, _ответ_нажат = null!, _ответ_нельзя = null!;
    private bool _разговор;
    private readonly List<Button> _ответы = new();   // кнопки по номерам — для цифр

    // Реплики печатаются по буквам (живая беседа, 02.12.2026): в разговоре
    // новое в ленте проявляется, как его говорят, а не всё разом. Сколько
    // знаков уже видно и с какой скоростью; −1 — видно всё.
    private float _видно = -1;
    private double _жизнь;                    // часы портрета: дыхание и речь (вечер 02.12)
    private const float ЗНАКОВ_В_СЕКУНДУ = 75f;
    private float _знаков = ЗНАКОВ_В_СЕКУНДУ;  // у окна своя скорость: сценарий говорит медленнее

    // голос собеседника — пока печатается его строка (`Дом.Экран.Голоса`)
    private string _голос = "";               // запись голоса этого окна; пусто — молча
    private float _высота = 1f;
    private AudioStreamPlayer? _говорит;
    private string _говорит_запись = "";
    private const float ГРОМКОСТЬ_ГОЛОСА = -11f;

    /// <summary>Лицо в окне → запись голоса (узел: жилец — по полу и возрасту).</summary>
    public System.Func<string?, string>? Голос_дай { get; set; }

    /// <summary>
    /// Ленту беседы — в цвет: строка героя («ты: …», «ты (…)») — приглушённо-
    /// голубым, ремарка в скобках в начале строки соседа — серым курсивом,
    /// прочее — тёплым по умолчанию. Видимых знаков столько же, сколько
    /// в простом тексте: печать по буквам считает по нему.
    /// </summary>
    public static string Раскрасить(string текст)
    {
        var т = new System.Text.StringBuilder();
        var строки = текст.Split((char)10);
        for (int i = 0; i < строки.Length; i++)
        {
            if (i > 0)
                т.Append((char)10);
            string с = строки[i].Replace("[", "[lb]", System.StringComparison.Ordinal);
            if (с.StartsWith("ты", System.StringComparison.Ordinal))
                т.Append("[color=#9fb6c8]").Append(с).Append("[/color]");
            else if (с.StartsWith("(", System.StringComparison.Ordinal) && с.IndexOf(')') is int к and > 0)
                т.Append("[i][color=#8a8474]").Append(с[..(к + 1)]).Append("[/color][/i]").Append(с[(к + 1)..]);
            else
                т.Append(с);
        }
        return т.ToString();
    }

    /// <summary>С какого знака печатать новый текст: прежний текст — уже сказан.
    /// Лента сдвинулась (старые строки ушли за «…») — ищется последняя прежняя
    /// строка; не нашлась — текст новый целиком.</summary>
    public static int Новое_с(string было, string стало)
    {
        if (было.Length == 0)
            return 0;
        if (стало.StartsWith(было, System.StringComparison.Ordinal))
            return было.Length;
        string хвост = было[(было.LastIndexOf('\n') + 1)..];
        if (хвост.Length < 4)
            return 0;
        int i = стало.LastIndexOf(хвост, System.StringComparison.Ordinal);
        return i < 0 ? 0 : i + хвост.Length;
    }

    private static readonly Color ТЕМНО = new(0.07f, 0.065f, 0.06f, 0.92f);
    private static readonly Color ПОЧТИ_ВИДНО = new(0.07f, 0.065f, 0.06f, 0.22f);

    public bool открыт => Visible;

    /// <summary>Чьё лицо в открытом окне (id соседа, продавца) — или null.</summary>
    public string? Лицо => Visible ? _лицо : null;

    /// <summary>Закрывает его только ответ (сценарий, поборы).</summary>
    public bool Без_выхода => _без_выхода;
    /// <summary>Заголовок открытого окна (пробы).</summary>
    public string Заголовок => _заголовок.Text;

    /// <summary>Верх полосы разговора внизу экрана — или null, если окно
    /// закрыто или стоит посередине. Весть о поступке кладётся над ним: прежде
    /// она ложилась на ответы 1–2 (проба соседей подряд, ночь 03.12).</summary>
    public float? Верх_полосы => Visible && _низ_слой.Visible ? _низ.Position.Y : null;

    /// <summary>Столбец окна посередине (своя дверь, полка, печь) на экране —
    /// или null: окно закрыто или это полоса разговора внизу. Весть о поступке
    /// ложилась на его строки (проба ловушки, вечер 03.12: плашка «у порога
    /// сработала ловушка…» закрыла «взвести ловушку снова»).</summary>
    public Rect2? Столбец_посередине => Visible && !_низ_слой.Visible ? _столбец.GetGlobalRect() : null;

    /// <summary>Закрыли — корневому узлу надо вернуть мышь и ходьбу.</summary>
    public System.Action Закрыт { get; set; } = () => { };

    public override void _Ready()
    {
        Visible = false;
        SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _фон = new StyleBoxFlat { BgColor = ТЕМНО };
        AddThemeStyleboxOverride("panel", _фон);
        // не влезло в экран — листается (`Прокрутка`)
        var центр = Прокрутка.По_центру(this);
        _середина = (Control)центр.GetParent();
        _столбец = new VBoxContainer { CustomMinimumSize = new Vector2(620, 0) };
        _столбец.AddThemeConstantOverride("separation", 12);
        центр.AddChild(_столбец);

        _заголовок = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        Стиль.Заголовком(_заголовок, 26);
        _заголовок.AddThemeColorOverride("font_color", new Color("#e8e2d0"));
        _столбец.AddChild(_заголовок);

        _текст = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _текст.AddThemeColorOverride("font_color", new Color("#b8b0a0"));
        _столбец.AddChild(_текст);
        _лента = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Visible = false,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _лента.AddThemeColorOverride("default_color", new Color("#e8d8a8"));
        _столбец.AddChild(_лента);

        _строки = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _строки.AddThemeConstantOverride("separation", 4);
        _столбец.AddChild(_строки);

        _весть = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _весть.AddThemeColorOverride("font_color", new Color("#d8b070"));
        _столбец.AddChild(_весть);

        _закрыть = new Button { Text = "Отойти  [Esc]" };
        _закрыть.Pressed += Убрать;
        _столбец.AddChild(_закрыть);

        // ---- разговор ----
        _низ_слой = new Control { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_низ_слой);
        _низ = new PanelContainer();
        _низ.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.055f, 0.05f, 0.97f),
            BorderColor = new Color("#d8b070"),
            BorderWidthTop = 3,
            ContentMarginLeft = 18,
            ContentMarginRight = 18,
            ContentMarginTop = 16,
            ContentMarginBottom = 14,
        });
        _низ_слой.AddChild(_низ);
        var ряд = new HBoxContainer();
        ряд.AddThemeConstantOverride("separation", 18);
        _низ.AddChild(ряд);
        var левый = new VBoxContainer();
        _левый = левый;
        левый.AddThemeConstantOverride("separation", 8);
        ряд.AddChild(левый);
        _портрет = new ПортретUI();
        левый.AddChild(_портрет);
        _под_портретом = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(ПортретUI.РАЗМЕР.X + 10, 0),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _под_портретом.AddThemeFontSizeOverride("font_size", 13);
        _под_портретом.AddThemeColorOverride("font_color", new Color("#a39a86"));
        _под_портретом.AddThemeConstantOverride("line_spacing", 2);
        левый.AddChild(_под_портретом);
        _черта = new ColorRect
        {
            Color = new Color(0.85f, 0.69f, 0.44f, 0.35f),
            CustomMinimumSize = new Vector2(0, 1),
            MouseFilter = MouseFilterEnum.Ignore,
            Visible = false,
        };
        _ответ = Плашка_ответа(new Color(1, 1, 1, 0.035f), new Color("#5a5346"), 2);
        _ответ_наведён = Плашка_ответа(new Color(0.85f, 0.69f, 0.44f, 0.15f), new Color("#d8b070"), 3);
        _ответ_нажат = Плашка_ответа(new Color(0.85f, 0.69f, 0.44f, 0.26f), new Color("#f0d090"), 3);
        _ответ_нельзя = Плашка_ответа(new Color(0, 0, 0, 0), new Color("#36322b"), 2);
        _низ_столбец = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _низ_столбец.AddThemeConstantOverride("separation", 8);
        ряд.AddChild(_низ_столбец);
        _шапка = new HBoxContainer();
        _низ_столбец.AddChild(_шапка);
        _низ_строки = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        _низ_столбец.AddChild(_низ_строки);
    }

    /// <summary>Показать окно: заголовок, строки (их просят заново после
    /// каждого нажатия — склад и кошелёк меняются) и текст над ними.
    /// <paramref name="лицо"/> — с кем разговор (id жильца или «продавщица»):
    /// есть у него лицо — окно встаёт разговором внизу. <paramref name="без_выхода"/> —
    /// закрывает окно только ответ (сценарий пролога: отошёл — и окно встало бы снова).
    /// <paramref name="разговором"/> — полосой внизу и без лица; <paramref name="голос"/> —
    /// запись голоса (пусто — молча; не задан — по лицу); <paramref name="знаков"/> —
    /// скорость печати, знаков в секунду (ноль — обычная).</summary>
    public void Показать(string заголовок, System.Func<string> текст,
                         System.Func<IReadOnlyList<СтрокаОкна>> строки, string? лицо = null,
                         bool без_выхода = false, bool разговором = false, string? голос = null,
                         float знаков = 0f, Control? лист = null)
    {
        _голос = голос ?? Голос_дай?.Invoke(лицо) ?? "";
        _высота = Голоса.Высота(лицо ?? заголовок);
        _знаков = знаков > 0f ? знаков : ЗНАКОВ_В_СЕКУНДУ;
        _без_выхода = без_выхода;
        _закрыть.Visible = !без_выхода;
        _заголовок.Text = заголовок;
        _текст_дай = текст;
        _строки_дай = строки;
        Весть("");
        _лицо = лицо;
        bool с_лицом = _портрет.Показать(лицо);
        _левый.Visible = с_лицом;
        Разговором(с_лицом || разговором);
        На_листе(лист);
        Visible = true;
        Разложить();
    }

    private Control? _лист;                   // итог дня рисованным листом (`ЛистДняUI`)

    /// <summary>Вместо заголовка и текста — рисованный лист; null — прежний убрать.</summary>
    private void На_листе(Control? лист)
    {
        _лист?.QueueFree();
        _лист = лист;
        _заголовок.Visible = лист is null;
        if (лист is null)
            return;
        _текст.Visible = false;
        _закрыть.Visible = false;               // лист закрывает «дальше», E и Esc
        _столбец.AddChild(лист);
        _столбец.MoveChild(лист, 0);
    }

    /// <summary>Плашка строки ответа: еле видный фон и черта слева.</summary>
    private static StyleBoxFlat Плашка_ответа(Color фон, Color черта, int ширина) => new()
    {
        BgColor = фон,
        BorderColor = черта,
        BorderWidthLeft = ширина,
        CornerRadiusTopRight = 3,
        CornerRadiusBottomRight = 3,
        ContentMarginLeft = 12,
        ContentMarginRight = 10,
        ContentMarginTop = 5,
        ContentMarginBottom = 5,
    };

    /// <summary>Строка ответа в разговоре: черта слева, наведён — теплее;
    /// «попрощаться», «отойти» — тише прочих.</summary>
    private void Ответом(Button к, string текст)
    {
        к.AddThemeStyleboxOverride("normal", _ответ);
        к.AddThemeStyleboxOverride("hover", _ответ_наведён);
        к.AddThemeStyleboxOverride("pressed", _ответ_нажат);
        к.AddThemeStyleboxOverride("hover_pressed", _ответ_нажат);
        к.AddThemeStyleboxOverride("disabled", _ответ_нельзя);
        к.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        bool уйти = текст.StartsWith("попрощаться", System.StringComparison.Ordinal)
                    || текст.StartsWith("отойти", System.StringComparison.Ordinal)
                    || текст.StartsWith("уйти", System.StringComparison.Ordinal);
        к.AddThemeColorOverride("font_color", new Color(уйти ? "#a39a86" : "#ddd4c2"));
        к.AddThemeColorOverride("font_hover_color", new Color("#f3e4b8"));
        к.AddThemeColorOverride("font_pressed_color", new Color("#fff0c8"));
        к.AddThemeColorOverride("font_disabled_color", new Color("#6a6458"));
    }

    /// <summary>Сказать под строками, чем кончилось нажатие.</summary>
    public void Весть(string что)
    {
        _весть.Text = что;
        _весть.Visible = что.Length > 0;
    }

    /// <summary>Переставить надписи и строки: в полосу разговора или в столбец посередине.</summary>
    private void Разговором(bool да)
    {
        _разговор = да;
        if (да)
        {
            В(_заголовок, _шапка, 0);
            В(_закрыть, _шапка, 1);
            _низ_столбец.MoveChild(_шапка, 0);
            В(_черта, _низ_столбец, 1);
            В(_текст, _низ_столбец, 2);
            В(_лента, _низ_столбец, 3);
            В(_строки, _низ_строки);
            В(_весть, _низ_столбец);
        }
        else
        {
            foreach (var у in new Control[] { _заголовок, _текст, _лента, _строки, _весть, _закрыть })
                В(у, _столбец);
            _текст.CustomMinimumSize = Vector2.Zero;
        }
        var выровнять = да ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        _заголовок.HorizontalAlignment = выровнять;
        _заголовок.SizeFlagsHorizontal = да ? SizeFlags.ExpandFill : SizeFlags.Fill;
        _текст.HorizontalAlignment = выровнять;
        _весть.HorizontalAlignment = выровнять;
        _заголовок.AddThemeFontSizeOverride("font_size", да ? 20 : 26);
        _текст.AddThemeColorOverride("font_color", new Color(да ? "#e8d8a8" : "#b8b0a0"));
        _текст.Visible = !да;
        _лента.Visible = да;
        _черта.Visible = да;
        _закрыть.SizeFlagsHorizontal = да ? SizeFlags.ShrinkEnd : SizeFlags.Fill;
        _середина.Visible = !да;
        _низ_слой.Visible = да;
        _фон.BgColor = да ? ПОЧТИ_ВИДНО : ТЕМНО;
    }

    private static void В(Control что, Control куда, int место = -1)
    {
        if (что.GetParent() != куда)
        {
            что.GetParent()?.RemoveChild(что);
            куда.AddChild(что);
        }
        if (место >= 0)
            куда.MoveChild(что, место);
    }

    private void Разложить()
    {
        foreach (var узел in _строки.GetChildren())
        {
            _строки.RemoveChild(узел);
            узел.QueueFree();
        }
        string было = Visible && _разговор ? _текст.Text : "";
        _текст.Text = _текст_дай();
        if (_разговор)
            _лента.Text = Раскрасить(_текст.Text);
        // в разговоре новое печатается по буквам; в прочих окнах — сразу
        if (_разговор && _текст.Text != было)
        {
            _видно = Новое_с(было, _текст.Text);
            _лента.VisibleCharacters = (int)_видно;
        }
        else if (_видно < 0)
            _лента.VisibleCharacters = -1;
        // ответы — когда реплика допечатана: сперва слушают, потом отвечают
        _низ_строки.Visible = !_разговор || _видно < 0;
        _ответы.Clear();
        // под лицом — кто он герою и как смотрит; после ответа может перемениться
        _под_портретом.Text = _разговор && _лицо is not null ? ПортретUI.Подпись?.Invoke(_лицо) ?? "" : "";
        _под_портретом.Visible = _под_портретом.Text.Length > 0;
        _строки.AddThemeConstantOverride("separation", _разговор ? 3 : 4);
        var все = _строки_дай();
        // тем много и все короткие — в два столбца: полоса ниже, собеседник виден
        GridContainer? два = null;
        if (_разговор && КадрБеседы.В_два_столбца(все.Where(с => с.сделать is not null).Select(с => с.текст).ToList()))
        {
            два = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            два.AddThemeConstantOverride("h_separation", 8);
            два.AddThemeConstantOverride("v_separation", 3);
        }
        foreach (var с in все)
        {
            if (с.сделать is null)
            {
                var надпись = new Label { Text = с.текст };
                надпись.AddThemeColorOverride("font_color", new Color("#8a8474"));
                _строки.AddChild(надпись);
                continue;
            }
            // в разговоре ответы с номерами от нуля и цифрой — как в окне вопроса
            int номер = _ответы.Count;
            var к = new Button
            {
                Text = _разговор && номер < 10 ? $"{номер}.  {с.текст}" : с.текст,
                Alignment = HorizontalAlignment.Left,
                Disabled = !с.можно,
            };
            if (_разговор)
                Ответом(к, с.текст);
            _ответы.Add(к);
            var дело = с.сделать;
            к.Pressed += () =>
            {
                дело();
                if (Visible)
                    Разложить();
            };
            if (два is null)
            {
                _строки.AddChild(к);
                continue;
            }
            к.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            if (два.GetParent() is null)
                _строки.AddChild(два);
            два.AddChild(к);
        }
    }

    /// <summary>Полоса разговора — внизу, шириной с окно вопроса-разговора;
    /// строк много — листаются, а полоса не выше половины экрана.</summary>
    public override void _Process(double delta)
    {
        if (_видно >= 0)
        {
            _видно += (float)delta * _знаков;
            if (!Visible || _видно >= _текст.Text.Length)
            {
                _видно = -1;
                _лента.VisibleCharacters = -1;
                _низ_строки.Visible = true;
            }
            else
                _лента.VisibleCharacters = (int)_видно;
        }
        Голос_кадр(delta);
        if (!Visible || !_разговор)
            return;
        // портрет живой: еле заметно дышит, а пока печатается реплика — «говорит»
        _жизнь += delta;
        _портрет.PivotOffset = _портрет.Size / 2;
        float дыхание = 1f + 0.008f * Mathf.Sin((float)_жизнь * 1.6f);
        float речь = _говорит is { Playing: true } ? 0.012f * Mathf.Abs(Mathf.Sin((float)_жизнь * 17f)) : 0f;
        _портрет.Scale = new Vector2(дыхание, дыхание + речь);
        var экран = Size;
        float ширина = Mathf.Min(1000, экран.X * 0.8f);
        // ширина текста известна заранее: подпись с переносом при нулевой
        // ширине просит высоту в строку на слово (ловушка телефона)
        float под_текст = ширина - (_левый.Visible ? ПортретUI.РАЗМЕР.X + 90 : 50);
        _текст.CustomMinimumSize = new Vector2(под_текст, 0);
        _лента.CustomMinimumSize = new Vector2(под_текст, 0);
        _низ_строки.CustomMinimumSize = new Vector2(0, Mathf.Min(экран.Y * 0.42f, _строки.GetCombinedMinimumSize().Y));
        float высота = Mathf.Min(экран.Y - 60, _низ.GetCombinedMinimumSize().Y);
        _низ.Size = new Vector2(ширина, высота);
        _низ.Position = new Vector2((экран.X - ширина) / 2, экран.Y - высота - 28);
    }

    /// <summary>Голос собеседника: звучит, пока печатается его строка; ремарка,
    /// слова героя, конец печати, закрытое окно — гаснет за десятую долю секунды.</summary>
    private void Голос_кадр(double delta)
    {
        bool говорит = Visible && _видно >= 0 && _голос.Length > 0
                       && Голоса.Говорит(Голоса.Строка_у(_текст.Text, (int)_видно));
        Говорит_собеседник = говорит;
        Сказано = говорит ? ЖестСлов.Сказано(_текст.Text, (int)_видно) : "";
        if (говорит)
        {
            if (_говорит is null)
            {
                _говорит = new AudioStreamPlayer { Bus = Шины.ШАГИ, Name = "голос" };
                AddChild(_говорит);
            }
            if (!_говорит.Playing || _говорит_запись != _голос)
            {
                if (Звуки.Взять(_голос, петля: true) is not { } поток)
                {
                    _голос = "";        // нет записи — молча, без строки в лог на каждый кадр
                    return;
                }
                _говорит.Stream = поток;
                _говорит_запись = _голос;
                _говорит.PitchScale = _высота;
                // с разного места: одна реплика не начинается тем же слогом, что прошлая
                _говорит.Play((float)GD.RandRange(0.0, System.Math.Max(0.0, поток.GetLength() - 0.6)));
            }
            _говорит.VolumeDb = ГРОМКОСТЬ_ГОЛОСА;
        }
        else if (_говорит is { Playing: true })
        {
            _говорит.VolumeDb -= (float)delta * 360f;
            if (_говорит.VolumeDb < ГРОМКОСТЬ_ГОЛОСА - 34f)
                _говорит.Stop();
        }
    }

    /// <summary>Печатается ли ещё реплика.</summary>
    public bool Печатает => Visible && _видно >= 0;

    /// <summary>Звучит ли сейчас голос собеседника — печатается его реплика,
    /// а не ремарка и не слова героя: тогда его фигура кивает (`Сосед3D.Слушает_героя`).</summary>
    public bool Говорит_собеседник { get; private set; }

    /// <summary>Сколько строки собеседник уже сказал — по этим словам его тело
    /// делает жест (`Сосед3D.Жест_слов`).</summary>
    public string Сказано { get; private set; } = "";

    /// <summary>Допечатать сразу: клавиша действия, пока строка идёт.</summary>
    public void Допечатать()
    {
        if (_видно >= 0)
            _видно = _текст.Text.Length;
    }

    public void Убрать()
    {
        if (!Visible)
            return;
        Visible = false;
        _видно = -1;
        _говорит?.Stop();
        Закрыт();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!Visible)
            return;
        // строка ещё печатается — клавиша действия допечатывает, а не закрывает
        if (_видно >= 0 && Управление.Нажато(e, Клавиши.ДЕЙСТВИЕ))
        {
            Допечатать();
            AcceptEvent();
            return;
        }
        if (!_без_выхода && (Управление.Нажато(e, Клавиши.ДЕЙСТВИЕ)
            || e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }))
        {
            Убрать();
            AcceptEvent();
            return;
        }
        // в разговоре — цифра: ответ с этим номером; повтор клавиши отбрасывается
        if (_разговор && e is InputEventKey { Pressed: true, Echo: false } к)
        {
            int номер = к.Keycode switch
            {
                >= Key.Key0 and <= Key.Key9 => (int)(к.Keycode - Key.Key0),
                >= Key.Kp0 and <= Key.Kp9 => (int)(к.Keycode - Key.Kp0),
                _ => -1,
            };
            if (номер >= 0 && номер < _ответы.Count && !_ответы[номер].Disabled && _видно < 0)
            {
                _ответы[номер].EmitSignal(BaseButton.SignalName.Pressed);
                AcceptEvent();
            }
        }
    }

    /// <summary>Проба (только песочница): виден ли ответ <paramref name="i"/>
    /// (реплика допечатана, не серый) — и нажать его, если <paramref name="нажать"/>.</summary>
    public string Проба_ответ(int i, bool нажать)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (!Visible || i < 0 || i >= _ответы.Count)
            return $"нет ответа {i}: ответов {_ответы.Count}, окно {(Visible ? "открыто" : "закрыто")}";
        if (_видно >= 0 || _ответы[i].Disabled)
            return $"ответ {i} не виден: {(_видно >= 0 ? "печатается" : "серый")}";
        if (нажать)
            _ответы[i].EmitSignal(BaseButton.SignalName.Pressed);
        return $"{(нажать ? "ответил" : "видно")} {i}: {_ответы[i].Text}";
    }
}
