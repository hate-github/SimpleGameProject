// Записать замечание, не выходя из игры (`Клавиши.ЗАМЕЧАНИЕ`; просьба 24.12.2026:
// автор пишет замечания по памяти, и место потом ищут пробами).
//
// Нажал — игра встала, поверх неё строка: что не так. Enter — записать, Esc —
// бросить. На диск (`Пути.Замечания`) ложатся снимок и запись рядом с ним;
// что в записи — `Дом.Экран.Замечание`, откуда берётся — `ДомУзел.Замечание.cs`.
//
// Окно должно открываться откуда угодно — из разговора, телефона, мини-игры,
// меню, зала, сна, — и ни одно из этих мест о нём не знает. Поэтому узел:
//
//  · висит последним у корня дерева, а не среди панелей: ввод идёт с конца,
//    и клавиша приходит сюда раньше, чем её проглотит сон или колесо;
//  · снимает кадр **до** показа окна: на экране ещё последний кадр игры;
//  · запоминает паузу, мышь и фокус и возвращает их, какими были: пауза могла
//    стоять и до него (настройки);
//  · пока открыт, забирает весь ввод: буквы — строке, остальное — никому.
//    Клавиша, которой открыли или закрыли, игре не достаётся и потом — ни
//    повтором, ни отпусканием: Enter, зажатый на миг дольше, нажал бы кнопку
//    под окном.
//
// Дом при этом не трогается: узел читает и пишет только свой файл.

using System;
using System.IO;
using System.Text;
using Дом.Экран;
using Godot;

namespace Дом.Годот;

public partial class ЗамечаниеUI : CanvasLayer
{
    private const double ВЕСТЬ_СЕКУНД = 1.6;

    private Control _окно = null!;
    private LineEdit _поле = null!;
    private Label _беда = null!, _весть = null!;

    private Image? _снимок;
    private DateTime _когда;
    private МигИгры _миг = new();
    private bool _пауза_была;
    private Input.MouseModeEnum _мышь_была;
    private Control? _фокус_был;
    private Key _хвост = Key.None;          // клавиша, что открыла или закрыла: её повторы и отпускание — наши
    private double _весть_ещё;

    /// <summary>Что игра знает об этом миге (`ДомУзел.Миг_замечания`).</summary>
    public Func<МигИгры> Миг { get; init; } = () => new МигИгры();
    /// <summary>Клавиша сейчас занята другим: её назначают в настройках.</summary>
    public Func<bool> Нельзя { get; init; } = () => false;

    public bool открыт => _окно.Visible;

    public override void _Ready()
    {
        Layer = 120;                                    // выше всего, что рисует игра
        ProcessMode = ProcessModeEnum.Always;           // пауза — это он сам
        // подложка во весь экран: щелчок мимо строки до игры не доходит.
        // Почти прозрачная: о чём пишешь, должно быть видно
        _окно = new ColorRect { Color = new Color(0, 0, 0, 0.25f), Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        AddChild(_окно);
        _окно.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var место = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _окно.AddChild(место);
        место.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        место.OffsetTop = 40;
        var рамка = new PanelContainer();
        рамка.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.065f, 0.06f, 0.94f),
            ContentMarginLeft = 22, ContentMarginRight = 22, ContentMarginTop = 14, ContentMarginBottom = 14,
        });
        место.AddChild(рамка);
        var столбец = new VBoxContainer { CustomMinimumSize = new Vector2(820, 0) };
        столбец.AddThemeConstantOverride("separation", 8);
        рамка.AddChild(столбец);

        var заголовок = new Label { Text = "ЗАМЕЧАНИЕ" };
        Стиль.Заголовком(заголовок, 24);
        заголовок.AddThemeColorOverride("font_color", Стиль.СВЕТЛО);
        столбец.AddChild(заголовок);
        _поле = new LineEdit
        {
            PlaceholderText = "что не так",
            MaxLength = Замечание.ДЛИНА,
            CustomMinimumSize = new Vector2(0, 40),
        };
        столбец.AddChild(_поле);
        var подсказка = new Label { Text = "Enter — записать, Esc — отменить. Снимок и место игра приложит сама." };
        подсказка.AddThemeColorOverride("font_color", Стиль.ТИХО);
        столбец.AddChild(подсказка);
        _беда = new Label { Visible = false, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _беда.AddThemeColorOverride("font_color", new Color("#c86a5a"));
        столбец.AddChild(_беда);

        _весть = new Label { Visible = false, Position = new Vector2(24, 16), MouseFilter = Control.MouseFilterEnum.Ignore };
        _весть.AddThemeColorOverride("font_color", Стиль.СВЕТЛО);
        _весть.AddThemeColorOverride("font_outline_color", Colors.Black);
        _весть.AddThemeConstantOverride("outline_size", 6);
        AddChild(_весть);
    }

    public override void _Process(double delta)
    {
        if (_весть_ещё > 0 && (_весть_ещё -= delta) <= 0)
            _весть.Visible = false;
    }

    /// <summary>Крестик окна посреди фразы: написанное не теряется, а пауза
    /// снимается — уход из игры ждёт дом, а дом на паузе не живёт.</summary>
    public override void _Notification(int что)
    {
        if (что != NotificationWMCloseRequest || _окно is null || !открыт)
            return;
        if (!Замечание.Годится(_поле.Text) || !Записать())
            Закрыть();
    }

    // ------------------------------------------------------------ ввод

    public override void _Input(InputEvent e)
    {
        if (Хвост(e))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!открыт)
        {
            if (Управление.Нажато(e, Клавиши.ЗАМЕЧАНИЕ) && !Нельзя() && !Пишут(e))
            {
                GetViewport().SetInputAsHandled();
                _хвост = Код(e);
                Открыть();
            }
            return;
        }
        if (e is not InputEventKey { Pressed: true, Echo: false } к)
            return;
        if (к.Keycode is Key.Enter or Key.KpEnter)      // клавиша: записать — как во всякой строке ввода
        {
            GetViewport().SetInputAsHandled();
            if (Записать())
                _хвост = Код(e);
        }
        else if (к.Keycode == Key.Escape)               // клавиша: Esc закрывает всё
        {
            GetViewport().SetInputAsHandled();
            _хвост = Код(e);
            Закрыть();
        }
    }

    /// <summary>Строке не пригодилось — игре тоже не достанется: без этого F
    /// при потерянном фокусе доставал бы вещь, а цифра отвечала дому.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (открыт)
            GetViewport().SetInputAsHandled();
    }

    /// <summary>Клавишу-открывашку переназначили на букву, а человек пишет
    /// в чужой строке (имя героя, слово): буква — его.</summary>
    private bool Пишут(InputEvent e)
        => e is InputEventKey { Unicode: not 0 } && GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit;

    private static Key Код(InputEvent e) => e is InputEventKey к ? к.PhysicalKeycode : Key.None;

    /// <summary>Повтор и отпускание клавиши, что открыла или закрыла окно.</summary>
    private bool Хвост(InputEvent e)
    {
        if (_хвост == Key.None || e is not InputEventKey к || к.PhysicalKeycode != _хвост)
            return false;
        if (к.Pressed && к.Echo)
            return true;
        _хвост = Key.None;
        return !к.Pressed;
    }

    // ------------------------------------------------------------ открыть и закрыть

    private void Открыть()
    {
        // сперва снимок и обстановка — мир ещё такой, каким его видели
        _снимок = Кадр();
        _когда = DateTime.Now;
        try
        {
            _миг = Миг();
        }
        catch (Exception беда)
        {
            // замечание чаще всего и пишут, когда что-то сломалось: слова
            // и снимок важнее обстановки, а о беде скажет сама запись
            GD.PushError($"[замечание] обстановка не прочлась: {беда}");
            _миг = new МигИгры { беда = "обстановка не прочлась: " + беда.Message };
        }
        _пауза_была = GetTree().Paused;
        _мышь_была = Input.MouseMode;
        _фокус_был = GetViewport().GuiGetFocusOwner();
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _весть.Visible = false;
        _беда.Visible = false;
        _поле.Text = "";
        _окно.Visible = true;
        // в том же кадре, где строка стала видимой, фокус не встаёт
        _поле.CallDeferred(LineEdit.MethodName.Edit);
    }

    private void Закрыть()
    {
        _окно.Visible = false;
        _снимок = null;
        _поле.ReleaseFocus();
        GetTree().Paused = _пауза_была;
        Input.MouseMode = _мышь_была;
        if (_фокус_был is { } ф && IsInstanceValid(ф) && ф.IsVisibleInTree())
            ф.CallDeferred(Control.MethodName.GrabFocus);
        _фокус_был = null;
    }

    /// <summary>Последний кадр игры — или ничего: без окна рисовать некому.</summary>
    private Image? Кадр()
    {
        if (DisplayServer.GetName() == "headless")
            return null;
        var к = GetViewport().GetTexture().GetImage();
        return к is null || к.IsEmpty() ? null : к;
    }

    // ------------------------------------------------------------ записать

    /// <summary>Записано — окно закрылось. Пусто или диск не дал — окно стоит,
    /// и слова целы.</summary>
    private bool Записать()
    {
        if (!Замечание.Годится(_поле.Text))
        {
            Сказать_беду("Пусто — записывать нечего. Esc — отменить.");
            return false;
        }
        string папка = Пути.Замечания, имя;
        try
        {
            Directory.CreateDirectory(папка);
            имя = Замечание.Имя(_когда, и => File.Exists(Path.Combine(папка, и + ".json")) || File.Exists(Path.Combine(папка, и + ".png")));
            string? снимок = null;
            // снимок не лёг — запись всё равно пишется, только без него
            if (_снимок is not null && _снимок.SavePng(Path.Combine(папка, имя + ".png")) == Error.Ok)
                снимок = имя + ".png";
            File.WriteAllText(Path.Combine(папка, имя + ".json"),
                              Замечание.ВJson(_поле.Text, _когда, снимок, _миг), new UTF8Encoding(false));
        }
        catch (Exception беда) when (беда is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"[замечание] не записано: {беда.Message}");
            Сказать_беду($"Не записалось: {беда.Message}");
            return false;
        }
        GD.Print($"[замечание] {имя}: {_поле.Text.Trim()}");
        Закрыть();
        _весть.Text = "замечание записано";
        _весть.Visible = true;
        _весть_ещё = ВЕСТЬ_СЕКУНД;
        return true;
    }

    private void Сказать_беду(string что)
    {
        _беда.Text = что;
        _беда.Visible = true;
    }
}
