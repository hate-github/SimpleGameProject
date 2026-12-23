// Вид экранов (24.12.2026; автор: «у меню нет стиля, то же самое и в конце дня»).
//
// Буквы заголовков — свои, вырезанные ножом (`конвейер/шрифт_кодом.py` →
// `шрифты/opyat.ttf`; только прописные, прочие знаки — запасным шрифтом).
// Серые кнопки движка сменяет одна тема на всю игру: правится тема
// по умолчанию, а не каждый экран, — так её видят и окна под `CanvasLayer`,
// сквозь который своя тема узла не проходит.

using Godot;

namespace Дом.Годот;

public static class Стиль
{
    public static readonly Color СВЕТЛО = new("#ece4cf");
    public static readonly Color ТИХО = new("#9a917d");
    public static readonly Color КРАСНОЕ = new("#b5321f");
    public static readonly Color БУМАГА = new("#e6ddc3");
    public static readonly Color ЧЕРНИЛА = new("#26221d");

    public const string ШРИФТ = "res://шрифты/opyat.ttf";

    private static Font? _буквы;

    /// <summary>Шрифт заголовков; файла нет — обычный.</summary>
    public static Font Буквы
    {
        get
        {
            if (_буквы is not null)
                return _буквы;
            if (!ResourceLoader.Exists(ШРИФТ) || ResourceLoader.Load<FontFile>(ШРИФТ) is not { } ф)
                return _буквы = ThemeDB.FallbackFont;
            ф.Fallbacks = new Godot.Collections.Array<Font> { ThemeDB.FallbackFont };
            return _буквы = ф;
        }
    }

    /// <summary>Подпись — заголовком: свои буквы и кегль.</summary>
    public static void Заголовком(Label л, int кегль)
    {
        л.AddThemeFontOverride("font", Буквы);
        л.AddThemeFontSizeOverride("font_size", кегль);
    }

    /// <summary>Кнопка — словом без коробки: наведён — под словом косая красная плашка.</summary>
    public static void Словом(Button к, int кегль)
    {
        к.Alignment = HorizontalAlignment.Left;
        к.AddThemeFontOverride("font", Буквы);
        к.AddThemeFontSizeOverride("font_size", кегль);
        var пусто = Плашка(new Color(0, 0, 0, 0), 14, 4);
        var красная = Плашка(КРАСНОЕ, 14, 4);
        красная.Skew = new Vector2(0.22f, 0f);
        var нажата = Плашка(new Color("#7f1f12"), 14, 4);
        нажата.Skew = new Vector2(0.22f, 0f);
        к.AddThemeStyleboxOverride("normal", пусто);
        к.AddThemeStyleboxOverride("disabled", пусто);
        к.AddThemeStyleboxOverride("hover", красная);
        к.AddThemeStyleboxOverride("pressed", нажата);
        к.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        к.AddThemeColorOverride("font_color", СВЕТЛО);
        к.AddThemeColorOverride("font_hover_color", new Color("#fff6df"));
        к.AddThemeColorOverride("font_pressed_color", new Color("#fff6df"));
        к.AddThemeColorOverride("font_disabled_color", new Color("#5f594d"));
        к.AddThemeColorOverride("font_outline_color", new Color("#0a0908"));
        к.AddThemeConstantOverride("outline_size", 6);
    }

    private static StyleBoxFlat Плашка(Color фон, int вбок, int вверх) => new()
    {
        BgColor = фон,
        ContentMarginLeft = вбок, ContentMarginRight = вбок,
        ContentMarginTop = вверх, ContentMarginBottom = вверх,
    };

    private static StyleBoxFlat С_чертой(Color фон, Color черта, int снизу = 2)
    {
        var п = Плашка(фон, 9, 4);
        п.BorderColor = черта;
        п.BorderWidthBottom = снизу;
        return п;
    }

    /// <summary>Тема всей игры — один раз, до постройки экранов.</summary>
    public static void Поставить()
    {
        var т = ThemeDB.GetDefaultTheme();
        foreach (string вид in new[] { "Button", "OptionButton" })
        {
            т.SetStylebox("normal", вид, С_чертой(new Color("#24211c"), new Color("#5a5346")));
            т.SetStylebox("hover", вид, С_чертой(new Color("#3a2620"), КРАСНОЕ));
            т.SetStylebox("pressed", вид, С_чертой(new Color("#5a2418"), new Color("#e0573c")));
            т.SetStylebox("disabled", вид, С_чертой(new Color("#1a1815"), new Color("#2d2a24")));
            т.SetStylebox("focus", вид, new StyleBoxEmpty());
            т.SetColor("font_color", вид, new Color("#dcd3bd"));
            т.SetColor("font_hover_color", вид, new Color("#fff3d8"));
            т.SetColor("font_pressed_color", вид, new Color("#fff3d8"));
            т.SetColor("font_focus_color", вид, new Color("#fff3d8"));
            т.SetColor("font_disabled_color", вид, new Color("#6a6458"));
        }
        т.SetStylebox("normal", "LineEdit", С_чертой(new Color("#1b1916"), new Color("#8a7f68")));
        т.SetStylebox("focus", "LineEdit", С_чертой(new Color(0, 0, 0, 0), КРАСНОЕ));
        т.SetStylebox("panel", "TabContainer", Плашка(new Color("#191714"), 14, 12));
        т.SetStylebox("tab_selected", "TabContainer", С_чертой(new Color("#191714"), КРАСНОЕ, 3));
        т.SetStylebox("tab_unselected", "TabContainer", С_чертой(new Color("#24211c"), new Color("#24211c"), 3));
        т.SetStylebox("tab_hovered", "TabContainer", С_чертой(new Color("#3a2620"), new Color("#3a2620"), 3));
        т.SetStylebox("tab_focus", "TabContainer", new StyleBoxEmpty());
    }
}
