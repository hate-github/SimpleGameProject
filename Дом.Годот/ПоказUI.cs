// Список сцен сюжета вместо главного меню — только в игре, запущенной
// с ключом показа (`Дом.Экран.ПоказСцен`). Мышью, как и меню.

using Godot;

namespace Дом.Годот;

public partial class ПоказUI : PanelContainer
{
    /// <summary>Выбрали сцену.</summary>
    public System.Action<Дом.Экран.ПоказСцен.Сцена> Выбрал { get; set; } = _ => { };

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        MouseFilter = MouseFilterEnum.Stop;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color("#12110f") });
        var середина = new CenterContainer();
        AddChild(середина);
        var столбец = new VBoxContainer { CustomMinimumSize = new Vector2(760, 0) };
        столбец.AddThemeConstantOverride("separation", 8);
        середина.AddChild(столбец);
        столбец.AddChild(Строка("ПОКАЗ СЦЕН", 30, new Color("#e8e2d0")));
        столбец.AddChild(Строка("твои сохранения здесь не трогаются; из сцены сюда — Esc, «в главное меню»", 15, new Color("#8a8474")));
        var ряды = new GridContainer { Columns = 2 };
        ряды.AddThemeConstantOverride("h_separation", 14);
        ряды.AddThemeConstantOverride("v_separation", 6);
        столбец.AddChild(ряды);
        foreach (var сцена in Дом.Экран.ПоказСцен.СЦЕНЫ)
        {
            var эта = сцена;
            var кнопка = new Button { Text = эта.имя, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(330, 34) };
            кнопка.Pressed += () => Выбрал(эта);
            ряды.AddChild(кнопка);
            var о_ней = Строка(эта.что, 15, new Color("#8a8474"));
            о_ней.HorizontalAlignment = HorizontalAlignment.Left;
            ряды.AddChild(о_ней);
        }
        var выход = new Button { Text = "Выход", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(330, 34) };
        выход.Pressed += () => GetTree().Quit();
        столбец.AddChild(выход);
    }

    private static Label Строка(string текст, int кегль, Color цвет)
    {
        var л = new Label { Text = текст, HorizontalAlignment = HorizontalAlignment.Center };
        л.AddThemeFontSizeOverride("font_size", кегль);
        л.AddThemeColorOverride("font_color", цвет);
        return л;
    }
}
