// Список показа вместо главного меню — только в игре, запущенной с ключом
// показа: сцены сюжета (`Дом.Экран.ПоказСцен`) и стенд — мини-игры, механики,
// пролог с нужного места (`Дом.Экран.СтендИгры`). Мышью, как и меню.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ПоказUI : PanelContainer
{
    /// <summary>Выбрали сцену сюжета.</summary>
    public System.Action<ПоказСцен.Сцена> Выбрал { get; set; } = _ => { };
    /// <summary>Выбрали строку стенда; второе — чья рука (`СтендИгры.РУКА`).</summary>
    public System.Action<СтендИгры.Пункт, int> Стенд_выбрал { get; set; } = (_, _) => { };
    /// <summary>Вернуться в обычную игру.</summary>
    public System.Action Выход { get; set; } = () => { };

    private static readonly Color СВЕТЛО = new("#e8e2d0"), ТИХО = new("#8a8474");
    private readonly System.Collections.Generic.List<(Button кнопка, Control страница)> _вкладки = new();
    private Label _итог = null!;
    private Button _ещё = null!, _рука = null!;
    private СтендИгры.Пункт? _последний;
    private int _чья;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        MouseFilter = MouseFilterEnum.Stop;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color("#12110f") });
        var середина = new CenterContainer();
        AddChild(середина);
        var столбец = new VBoxContainer { CustomMinimumSize = new Vector2(980, 0) };
        столбец.AddThemeConstantOverride("separation", 8);
        середина.AddChild(столбец);
        столбец.AddChild(Строка("СТЕНД", 30, СВЕТЛО));
        столбец.AddChild(Строка("твои сохранения здесь не трогаются; из сцены сюда — Esc, «в главное меню»", 15, ТИХО));

        var верх = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        верх.AddThemeConstantOverride("separation", 10);
        столбец.AddChild(верх);
        var страницы = new PanelContainer { CustomMinimumSize = new Vector2(980, 440) };
        страницы.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        столбец.AddChild(страницы);
        void Вкладка(string имя, Control страница)
        {
            var к = Кнопка(имя, 200, () => Открыть(страница));
            верх.AddChild(к);
            var прокрутка = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            прокрутка.AddChild(страница);
            страницы.AddChild(прокрутка);
            _вкладки.Add((к, страница));
        }
        GridContainer Ряды()
        {
            var р = new GridContainer { Columns = 4, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            р.AddThemeConstantOverride("h_separation", 12);
            р.AddThemeConstantOverride("v_separation", 6);
            return р;
        }
        void В_ряд(GridContainer р, string имя, string что, System.Action дело)
        {
            р.AddChild(Кнопка(имя, 230, дело));
            var о_ней = Строка(что, 14, ТИХО);
            о_ней.HorizontalAlignment = HorizontalAlignment.Left;
            о_ней.CustomMinimumSize = new Vector2(230, 0);
            о_ней.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            р.AddChild(о_ней);
        }
        foreach (var (вид, имя) in new[] { (СтендИгры.Вид.МИНИ, "мини-игры"), (СтендИгры.Вид.МЕХАНИКА, "механики"), (СтендИгры.Вид.КВАРТИРА, "квартиры соседей"), (СтендИгры.Вид.ПРОЛОГ, "пролог") })
        {
            var р = Ряды();
            foreach (var пункт in СтендИгры.ПУНКТЫ)
                if (пункт.вид == вид)
                {
                    var этот = пункт;
                    В_ряд(р, этот.имя, этот.что, () => Начать(этот));
                }
            Вкладка(имя, р);
        }
        var сцены = Ряды();
        foreach (var сцена in ПоказСцен.СЦЕНЫ)
        {
            var эта = сцена;
            В_ряд(сцены, эта.имя, эта.что, () => Выбрал(эта));
        }
        Вкладка("сцены сюжета", сцены);

        _итог = Строка("", 17, СВЕТЛО);
        столбец.AddChild(_итог);
        var низ = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        низ.AddThemeConstantOverride("separation", 10);
        столбец.AddChild(низ);
        _ещё = Кнопка("Ещё раз", 200, () => { if (_последний is { } п) Начать(п); });
        _ещё.Disabled = true;
        низ.AddChild(_ещё);
        _рука = Кнопка("", 260, () => { _чья = (_чья + 1) % СтендИгры.РУКА.Count; Рука_словом(); });
        низ.AddChild(_рука);
        Рука_словом();
        низ.AddChild(Кнопка("Назад в игру", 200, () => Выход()));
        Открыть(_вкладки[0].страница);
    }

    /// <summary>Чем кончилось то, что пробовали.</summary>
    public void Итог(string что) => _итог.Text = что;

    /// <summary>Начать строку стенда — кнопкой или пробой.</summary>
    public void Начать(СтендИгры.Пункт п)
    {
        _последний = п;
        _ещё.Disabled = false;
        _итог.Text = "";
        Стенд_выбрал(п, _чья);
    }

    private void Рука_словом() => _рука.Text = $"Герой: {СтендИгры.РУКА[_чья].имя}";

    private void Открыть(Control страница)
    {
        foreach (var (кнопка, с) in _вкладки)
        {
            с.GetParent<Control>().Visible = с == страница;
            кнопка.Modulate = с == страница ? Colors.White : new Color(1, 1, 1, 0.5f);
        }
    }

    private static Button Кнопка(string имя, float ширина, System.Action дело)
    {
        var к = new Button { Text = имя, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(ширина, 34) };
        к.Pressed += () => дело();
        return к;
    }

    private static Label Строка(string текст, int кегль, Color цвет)
    {
        var л = new Label { Text = текст, HorizontalAlignment = HorizontalAlignment.Center };
        л.AddThemeFontSizeOverride("font_size", кегль);
        л.AddThemeColorOverride("font_color", цвет);
        return л;
    }
}
