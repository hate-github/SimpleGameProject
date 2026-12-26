// Экран между жизнями: монолог на старте и разбор на смерти.
//
// Один узел на оба, потому что это одна и та же вещь: метель остановилась,
// на весь экран несколько строк, и дальше идут только когда игрок сам
// нажмёт. Разводить их в два узла значило бы дважды написать одно и то же
// и потом дважды чинить.
//
// Отдельно — поле для слова (ГДД 11, точка невозврата). Оно появляется
// ровно один раз за петлю и ровно на одном экране, поэтому живёт здесь же,
// а не в своём.
//
// И ряды с кнопками — очки навыков (ГДД 8.2): тратит их игрок, между
// жизнями, на этом же экране. Долго их было негде тратить вовсе: монолог
// писал «очков навыков: N», а ни одна кнопка не звала `Наследие.Поднять`,
// и навыки в игре не росли. Кнопки берутся только мышью — пробел и Enter
// здесь значат «дальше».
//
// Чем кончилась жизнь — не строками, а листком календаря (26.12.2026, замечание
// автора № 75): его дают готовым (`лист`), он встаёт вместо заголовка и строк.
// И темнота (№ 74): жизнь кончилась, дом досчитывает метель — экран чёрный и немой.
//
// Чего этот экран не делает: не показывает рассудок числом. Ни на смерти,
// ни на старте — нигде. Он показывает, из чего рассудок сложился («видел
// расправу», «был один»), и этого достаточно: игрок должен заметить,
// что с героем стало, а не прочитать цифру.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ПереходUI : PanelContainer
{
    private VBoxContainer _столбец = null!;
    private Label _заголовок = null!;
    private VBoxContainer _строки = null!;
    private VBoxContainer _ряды = null!;
    private System.Func<IReadOnlyList<(string текст, string? кнопка, bool можно, System.Action? сделать)>>? _ряды_дай;
    private LineEdit _поле = null!;
    private Button _дальше = null!;
    private System.Action<string>? _ответ;
    private ФонМенюUI? _фон;
    private ColorRect _чёрное = null!;
    private Control? _лист;
    private ulong _показан;                          // когда встал: клавиша, которой сюда пришли, его не закроет
    private const ulong НЕ_СРАЗУ = 350;              // мс

    /// <summary>Сколько метели на фоне экрана: 0 — ещё обычный ноябрь.</summary>
    public float Метель_на_фоне { set { if (_фон is not null) _фон.Метель = value; } }

    public override void _Ready()
    {
        Visible = false;
        // во весь экран: SetAnchorsPreset в дереве оставил бы нулевой прямоугольник
        SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        // Непрозрачная подложка. Без неё сквозь монолог просвечивает лента
        // прошлой метели — а это ровно то, чего герой уже не видит: для него
        // сейчас утро первого дня
        var фон = new StyleBoxFlat { BgColor = new Color("#12110f") };
        AddThemeStyleboxOverride("panel", фон);
        // за словами — та же ночь, что в меню, притушенная (ночь 02.12, блок 38);
        // звуков у неё здесь нет — под экраном звучит своё
        _фон = new ФонМенюUI { Name = "фон", Тихо = true };
        AddChild(_фон);
        var притушить = new ColorRect { Color = new Color(0.02f, 0.02f, 0.025f, 0.62f), MouseFilter = MouseFilterEnum.Ignore };
        притушить.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(притушить);

        // не влезло в экран — листается (`Прокрутка`)
        var середина = Прокрутка.По_центру(this);

        _столбец = new VBoxContainer { CustomMinimumSize = new Vector2(760, 0) };
        середина.AddChild(_столбец);

        _заголовок = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        Стиль.Заголовком(_заголовок, 34);
        _заголовок.AddThemeColorOverride("font_color", new Color("#e8e2d0"));
        _столбец.AddChild(_заголовок);

        _строки = new VBoxContainer();
        _столбец.AddChild(_строки);

        _ряды = new VBoxContainer();
        _ряды.AddThemeConstantOverride("separation", 4);
        _столбец.AddChild(_ряды);

        _поле = new LineEdit
        {
            Visible = false,
            PlaceholderText = "слово",
            Alignment = HorizontalAlignment.Center,
        };
        _поле.TextSubmitted += с => Дальше(с);
        _столбец.AddChild(_поле);

        _столбец.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
        _дальше = new Button { Text = "дальше" };
        Стиль.Дальше(_дальше, Управление.Имя(Клавиши.ДЕЙСТВИЕ));
        _дальше.Pressed += () => Дальше(_поле.Visible ? _поле.Text : "");
        _столбец.AddChild(_дальше);

        _чёрное = new ColorRect { Color = Colors.Black, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        _чёрное.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_чёрное);
    }

    /// <summary>Чёрный экран без единого слова: жизнь кончилась, дом досчитывает метель
    /// молча (`ДомУзел.Ждать_дом`) — чем кончилось для дома, игроку знать неоткуда.</summary>
    public void Темнота()
    {
        Показать("", System.Array.Empty<string>(), null);
        _чёрное.Visible = true;
        _фон!.Visible = false;
    }

    /// <summary>
    /// Экран без ответа: герой уходит из игры, а дом ещё доживает его день
    /// (`ДомУзел.Уход`). Ни кнопки, ни пробела.
    /// </summary>
    public void Ждать(string заголовок, IEnumerable<string> строки)
        => Показать(заголовок, строки, null);

    /// <summary>Показать экран. <paramref name="спросить_слово"/> —
    /// только для точки невозврата. Без <paramref name="ответ"/> — экран
    /// ожидания: кнопки нет, пробел и Enter ничего не делают.</summary>
    public void Показать(string заголовок, IEnumerable<string> строки,
                         System.Action<string>? ответ, bool спросить_слово = false,
                         System.Func<IReadOnlyList<(string текст, string? кнопка, bool можно, System.Action? сделать)>>? ряды = null,
                         Control? лист = null)
    {
        _чёрное.Visible = false;
        _фон!.Visible = true;
        _показан = Time.GetTicksMsec();
        _лист?.QueueFree();
        _лист = лист;
        _заголовок.Visible = лист is null;
        if (лист is not null)
        {
            _столбец.AddChild(лист);
            _столбец.MoveChild(лист, 0);
        }
        _ряды_дай = ряды;
        Ряды();
        _заголовок.Text = заголовок;
        foreach (var узел in _строки.GetChildren())
            узел.QueueFree();
        foreach (var с in строки)
        {
            var l = new Label
            {
                Text = с,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            l.AddThemeColorOverride("font_color", new Color("#a8a294"));
            _строки.AddChild(l);
        }
        _поле.Visible = спросить_слово;
        _поле.Text = "";
        _ответ = ответ;
        Visible = true;
        _дальше.Visible = ответ is not null;
        if (ответ is null)
            return;                 // ждать: фокус некуда ставить — кнопки нет

        // Кнопку клавишей не берут вовсе (фокуса у неё нет): пробел уходил на неё
        // вместе с тем, что успело набраться в поле, и «нирвана» включалась сама.
        // Клавиши слушает сам экран — и только без поля. Полю фокус — отложенно:
        // в том же кадре, где узел только стал видимым, он не берётся
        if (спросить_слово)
            _поле.CallDeferred(Control.MethodName.GrabFocus);
    }

    public void Убрать()
    {
        Visible = false;
        _ответ = null;
        _ряды_дай = null;
    }

    /// <summary>Ряды с кнопками — заново после каждого нажатия: очки
    /// и уровни поменялись.</summary>
    private void Ряды()
    {
        foreach (var узел in _ряды.GetChildren())
        {
            _ряды.RemoveChild(узел);
            узел.QueueFree();
        }
        if (_ряды_дай is null)
            return;
        foreach (var (текст, кнопка, можно, сделать) in _ряды_дай())
        {
            var ряд = new HBoxContainer();
            ряд.AddThemeConstantOverride("separation", 12);
            var надпись = new Label
            {
                Text = текст,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            надпись.AddThemeColorOverride("font_color", new Color(кнопка is null ? "#e8e2d0" : "#c8c2b0"));
            ряд.AddChild(надпись);
            if (кнопка is not null)
            {
                var к = new Button
                {
                    Text = кнопка,
                    Disabled = !можно,
                    FocusMode = Control.FocusModeEnum.None,
                    CustomMinimumSize = new Vector2(150, 0),
                };
                var что = сделать;
                к.Pressed += () =>
                {
                    что?.Invoke();
                    Ряды();
                };
                ряд.AddChild(к);
            }
            _ряды.AddChild(ряд);
        }
    }

    private void Дальше(string слово)
    {
        var кому = _ответ;
        Убрать();
        кому?.Invoke(слово.Trim());
    }

    /// <summary>
    /// Пробел, Enter или клавиша действия — дальше. Цифры нарочно не годятся: этот экран
    /// стоит между жизнями, а цифры на нём означали бы ровно то же, что
    /// в вопросе, — и первый же зажатый «0» пролистал бы и смерть тоже.
    /// </summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (!Visible || _поле.Visible || _ответ is null || e is not InputEventKey к
            || !к.Pressed || к.Echo)
            return;
        if (к.Keycode is Key.Space or Key.Enter or Key.KpEnter   // клавиша: «дальше» между жизнями — не действие игры
            || Управление.Нажато(e, Клавиши.ДЕЙСТВИЕ))
        {
            if (Time.GetTicksMsec() - _показан < НЕ_СРАЗУ)
                return;
            Дальше("");
            AcceptEvent();
        }
    }
}
