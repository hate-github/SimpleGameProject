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

    public const string ШРИФТ_ОТ_РУКИ = "res://шрифты/pocherk.ttf";

    private static Font? _почерк, _жирный;

    /// <summary>Почерк: записки, объявления, мел, надписи жильцов (`конвейер/почерк_кодом.py`);
    /// <paramref name="жирно"/> — маркером, мелом, краской. Файла нет — обычный.</summary>
    public static Font Почерк(bool жирно = false)
    {
        if (_почерк is null)
        {
            _почерк = _жирный = ThemeDB.FallbackFont;
            if (ResourceLoader.Exists(ШРИФТ_ОТ_РУКИ) && ResourceLoader.Load<FontFile>(ШРИФТ_ОТ_РУКИ) is { } ф)
            {
                ф.Fallbacks = new Godot.Collections.Array<Font> { ThemeDB.FallbackFont };
                _почерк = ф;
                _жирный = new FontVariation { BaseFont = ф, VariationEmbolden = 0.9f };
            }
        }
        return жирно ? _жирный! : _почерк;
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

    /// <summary>Ответ героя в разговоре — его словами на полосе туши, растущей из рамки
    /// (26.12.2026, замечание № 2; выбирает и красит `СтолбецОтветов`). <paramref name="слева"/> —
    /// от края экрана до цифры; <paramref name="номер"/> — клавиша, тише слов. Длинный — в две
    /// строки поровну; кавычек вокруг слов нет (`Пузырь.Без_кавычек`).</summary>
    public static (ТушьUI тушь, Label? номер) Ответом(Button к, string номер, int кегль, float слева, float шире_не, bool тихо)
    {
        var шрифт = ThemeDB.FallbackFont;
        float отступ = слева + кегль * 1.6f;
        к.Text = string.Join("\n", Дом.Экран.Перенос.Поровну(Дом.Экран.Пузырь.Без_кавычек(к.Text),
            с => шрифт.GetStringSize(с, HorizontalAlignment.Left, -1, кегль).X, шире_не));
        к.Alignment = HorizontalAlignment.Left;
        к.AddThemeFontSizeOverride("font_size", кегль);
        var поля = new StyleBoxEmpty { ContentMarginLeft = отступ, ContentMarginRight = 10, ContentMarginTop = 6, ContentMarginBottom = 6 };
        foreach (string вид in new[] { "normal", "disabled", "hover", "pressed", "focus" })
            к.AddThemeStyleboxOverride(вид, поля);
        к.AddThemeColorOverride("font_color", new Color(тихо ? "#b9ad92" : "#ece4cf"));
        foreach (string вид in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
            к.AddThemeColorOverride(вид, new Color("#fff6df"));
        к.AddThemeColorOverride("font_disabled_color", new Color("#7d7565"));
        к.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        к.FocusMode = Control.FocusModeEnum.None;
        var тушь = new ТушьUI { Зерно = (int)(GD.Hash(к.Text) % 97), Стрелка = слева + кегль * 0.35f };
        к.AddChild(тушь);
        if (номер.Length == 0)
            return (тушь, null);
        var н = new Label { Text = номер, Position = new Vector2(слева + кегль * 0.45f, 6), MouseFilter = Control.MouseFilterEnum.Ignore };
        н.AddThemeFontSizeOverride("font_size", кегль);
        н.AddThemeColorOverride("font_color", new Color("#8f866f"));
        к.AddChild(н);
        return (тушь, н);
    }

    /// <summary>Единственная кнопка экрана — «дальше», «спать» (26.12.2026, замечание автора № 48):
    /// слово буквами игры на красном мазке, рядом клавиша на клочке бумаги. Стоит по середине,
    /// по слову, а не во всю ширину.</summary>
    public static void Дальше(Button к, string клавиша, int кегль = 30)
    {
        float бирка = клавиша.Length > 0 ? БиркаUI.Ширина(клавиша, (int)(кегль * 0.8f)) + кегль * 0.45f : 0;
        к.AddThemeFontOverride("font", Буквы);
        к.AddThemeFontSizeOverride("font_size", кегль);
        к.Alignment = HorizontalAlignment.Left;
        var поля = new StyleBoxEmpty
        {
            ContentMarginLeft = кегль * 0.75f, ContentMarginRight = кегль * 0.75f + бирка,
            ContentMarginTop = кегль * 0.26f, ContentMarginBottom = кегль * 0.26f,
        };
        foreach (string вид in new[] { "normal", "disabled", "hover", "pressed", "focus" })
            к.AddThemeStyleboxOverride(вид, поля);
        foreach (string вид in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            к.AddThemeColorOverride(вид, new Color("#fff6df"));
        к.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        к.FocusMode = Control.FocusModeEnum.None;
        var тушь = new ТушьUI { Зерно = 41, Слева_рвано = true, Краска = new Color("#6f1a10") };
        к.AddChild(тушь);
        // кнопку одевают заново на каждом окне, и прежней туши на ней уже нет, а мышь ещё помнит о ней
        void Навели(bool да)
        {
            if (GodotObject.IsInstanceValid(тушь))
                тушь.Выбрать(да);
        }
        к.MouseEntered += () => Навели(true);
        к.MouseExited += () => Навели(false);
        if (клавиша.Length == 0)
            return;
        var б = new БиркаUI(клавиша, (int)(кегль * 0.8f)) { Rotation = 0.05f };
        к.AddChild(б);
        void Место()
        {
            // окно открыли снова, и бирка у кнопки уже другая — прежней места не ищут
            if (GodotObject.IsInstanceValid(б))
                б.Position = new Vector2(к.Size.X - кегль * 0.7f - б.Size.X, (к.Size.Y - б.Size.Y) / 2);
            else
                к.Resized -= Место;
        }
        к.Resized += Место;
        Место();
    }

    /// <summary>Надпись поверх мира, без плашки: чёрная обводка.</summary>
    public static void По_миру(Label л, int кегль, Color цвет)
    {
        л.AddThemeFontSizeOverride("font_size", кегль);
        л.AddThemeColorOverride("font_color", цвет);
        л.AddThemeColorOverride("font_outline_color", new Color("#0a0908"));
        л.AddThemeConstantOverride("outline_size", 6);
    }

    /// <summary>Строка над ответами разговора: в одну линию с их цифрами, на той же туши;
    /// строки — поровну и сразу по всей фразе, как бы она ни печаталась.</summary>
    public static void Над_ответами(Label л, int кегль, Color цвет, float слева, float шире_не)
    {
        var шрифт = ThemeDB.FallbackFont;
        л.Text = string.Join("\n", Дом.Экран.Перенос.Поровну(л.Text,
            с => шрифт.GetStringSize(с, HorizontalAlignment.Left, -1, кегль).X, шире_не));
        л.AutowrapMode = TextServer.AutowrapMode.Off;
        л.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        л.AddThemeFontSizeOverride("font_size", кегль);
        л.AddThemeColorOverride("font_color", цвет);
        л.AddThemeStyleboxOverride("normal", new StyleBoxEmpty
        {
            ContentMarginLeft = слева + кегль * 0.45f, ContentMarginRight = 12, ContentMarginTop = 7, ContentMarginBottom = 7,
        });
        if (л.GetNodeOrNull("тушь") is null)
            л.AddChild(new ТушьUI { Name = "тушь", Зерно = (int)(л.GetInstanceId() % 97) });
    }

    /// <summary>От края экрана до цифры ответа: тушь растёт из рамки, слова — чуть отступив.</summary>
    public static float Слева(float ширина) => Mathf.Max(20, ширина * 0.028f);

    /// <summary>Кегль слов разговора — по высоте экрана.</summary>
    public static int Кегль_разговора(float высота, int ответов)
        => Mathf.Clamp(Mathf.RoundToInt(высота * (ответов > 7 ? 0.0225f : 0.0275f)), 15, 40);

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
