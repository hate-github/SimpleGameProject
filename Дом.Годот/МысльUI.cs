// Слова на ходу внизу экрана: мысль героя и что бросил сосед (26.12.2026, замечание
// автора № 3: «субтитры съезжают при открытом телефоне, не нравится фон и постановка
// мыслей»). Плашки нет: под словами мягкая тень без краёв, под важной мыслью темнеет
// весь экран (`ДомУзел.Живое.cs`). Мысль — наклонно и без тире, чужие слова — прямо.
// Место всегда посередине: открыли телефон — строка у́же, но не съезжает.
//
// `Text` — слова как сказаны (их ждут пробы и дневник); что нарисовано — переносы
// поровну (`Дом.Экран.Перенос`), посчитанные до печати по буквам.

using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class МысльUI : СтрокаНаФоне
{
    private string _слова = "";
    private int _кегль = 20;
    private bool _мысль;
    private (string слова, float шире, float x, float y, bool от_низа, int кегль) _лёг;
    private static Font? _наклонный;
    private static ImageTexture? _тень;
    private readonly TextureRect _под;

    public МысльUI()
    {
        HorizontalAlignment = HorizontalAlignment.Center;
        MouseFilter = MouseFilterEnum.Ignore;
        // буквы проявляются на своих местах: строка не ползёт от середины
        VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
        AddThemeColorOverride("font_outline_color", new Color(0.02f, 0.02f, 0.02f, 0.9f));
        AddThemeConstantOverride("outline_size", 5);
        AddThemeConstantOverride("line_spacing", 1);
        AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
        _под = new TextureRect
        {
            Texture = Тень, ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
        };
        _под.SetAnchorsPreset(LayoutPreset.FullRect);
        (_под.OffsetLeft, _под.OffsetRight, _под.OffsetTop, _под.OffsetBottom) = (-110, 110, -38, 38);
        AddChild(_под);
    }

    public new string Text
    {
        get => _слова;
        set
        {
            _слова = value;
            _лёг = default;
            // мысль узнаётся по наклону — тире ей ни к чему
            _мысль = Голоса.Мысль_героя(value);
            base.Text = _мысль ? value[2..] : value;
        }
    }

    /// <summary>Важная — крупнее; кегль — от высоты экрана.</summary>
    public void Вид(bool важно, float высота)
    {
        _кегль = Mathf.Max(15, Mathf.RoundToInt(высота * (важно ? 0.031f : 0.025f)));
        AddThemeFontSizeOverride("font_size", _кегль);
        AddThemeColorOverride("font_color", new Color(_мысль ? "#f1e9d4" : "#d9cfb8"));
        if (_мысль)
            AddThemeFontOverride("font", Наклонный);
        else
            RemoveThemeFontOverride("font");
        // под важной темнеет весь экран — своя тень ей почти ни к чему
        _под.Modulate = new Color(1, 1, 1, важно ? 0.35f : 0.75f);
        _лёг = default;
    }

    /// <summary>Встать серединой на <paramref name="x"/>, верхом (или низом) на <paramref name="y"/>,
    /// не шире <paramref name="шире_не"/>.</summary>
    public void Лечь(float шире_не, float x, float y, bool от_низа = false)
    {
        var как = (_слова, шире_не, x, y, от_низа, _кегль);
        if (_слова.Length == 0 || _лёг == как)
            return;
        _лёг = как;
        var шрифт = _мысль ? Наклонный : ThemeDB.FallbackFont;
        float Ширина(string с) => шрифт.GetStringSize(с, HorizontalAlignment.Left, -1, _кегль).X;
        var строки = Перенос.Поровну(_мысль ? _слова[2..] : _слова, Ширина, шире_не);
        base.Text = string.Join("\n", строки);
        Size = new Vector2(Mathf.Ceil(строки.Max(Ширина)) + 6, 0);
        var р = new Vector2(Size.X, GetMinimumSize().Y);
        Size = р;
        Position = new Vector2(x - р.X / 2, от_низа ? y - р.Y : y).Round();
    }

    private static Font Наклонный => _наклонный ??= new FontVariation
    {
        BaseFont = ThemeDB.FallbackFont,
        VariationTransform = new Transform2D(new Vector2(1, 0.17f), new Vector2(0, 1), Vector2.Zero),
    };

    /// <summary>Мягкое пятно: сверху вниз ровного места нет вовсе — плашкой не читается.</summary>
    private static ImageTexture Тень
    {
        get
        {
            if (_тень is not null)
                return _тень;
            const int N = 64;
            var к = Image.CreateEmpty(N, N, false, Image.Format.Rgba8);
            static float Край(int i, float доля) => Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, (Mathf.Min(i, N - 1 - i) + 0.5f) / N / доля));
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    к.SetPixel(x, y, new Color(0, 0, 0, Край(x, 0.34f) * Край(y, 0.5f)));
            return _тень = ImageTexture.CreateFromImage(к);
        }
    }
}
