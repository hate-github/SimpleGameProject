// Конец на экране зала (23.12.2026): слово, которое набирают руками, и титры.
// Титры — белым по чёрному, по строке; последняя — шрифтом глаза: «запись
// сохранена.» — и тот, кто его узнал, жить уже не ушёл (`data/тридцатый.json`).

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ЗалUI
{
    private VBoxContainer _поле_слова = null!, _титры = null!;
    private LineEdit _поле = null!;
    private System.Action<string>? _набрал;

    private void Слово_построить()
    {
        _поле_слова = new VBoxContainer { Visible = false, AnchorLeft = 0.2f, AnchorRight = 0.8f, AnchorTop = 0.66f, AnchorBottom = 0.66f };
        _поле_слова.AddThemeConstantOverride("separation", 8);
        _поле = new LineEdit
        {
            Alignment = HorizontalAlignment.Center, MaxLength = 40, ContextMenuEnabled = false,
            CustomMinimumSize = new Vector2(340, 0), SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
        };
        // под полем горят угли: без своей подложки слово на них не прочесть
        var лист = new StyleBoxFlat { BgColor = new Color(0.05f, 0.04f, 0.04f, 0.94f), BorderColor = new Color("#d8a24a"), ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 6, ContentMarginBottom = 6 };
        лист.SetBorderWidthAll(2);
        _поле.AddThemeStyleboxOverride("normal", лист);
        _поле.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        _поле.AddThemeFontSizeOverride("font_size", 26);
        _поле.TextSubmitted += с => Набрал(с);
        _поле_слова.AddChild(_поле);
        var под = new Label { Text = "Enter — сказать. Промолчать — придёт кто-то другой, без памяти", HorizontalAlignment = HorizontalAlignment.Center };
        под.AddThemeFontSizeOverride("font_size", 17);
        под.AddThemeColorOverride("font_color", new Color("#e6dcc4"));
        под.AddThemeColorOverride("font_outline_color", Colors.Black);
        под.AddThemeConstantOverride("outline_size", 5);
        _поле_слова.AddChild(под);
        AddChild(_поле_слова);
    }

    /// <summary>Просит слово: поле внизу, буквы — в него.</summary>
    public void Слово(System.Action<string> набрал)
    {
        _набрал = набрал;
        _поле.Text = "";
        _поле_слова.Visible = true;
        // фокус в том же кадре, где узел стал видимым, не берётся
        _поле.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Сказать это слово — полем или пробой.</summary>
    public void Набрал(string слово)
    {
        if (!Пишет)
            return;
        _поле.ReleaseFocus();
        _поле_слова.Visible = false;
        _набрал?.Invoke(слово.Trim());
    }

    // --------------------------------------------------------------- титры

    private const float СТРОКА_ЧЕРЕЗ = 1.5f, СТРОКА_ВСПЛЫВАЕТ = 1.1f, ПОСЛЕДНЯЯ_ЧЕРЕЗ = 3.2f, ТИТРЫ_ДЕРЖАТ = 5f;
    private float _титры_t, _титры_готовы;
    private System.Action? _досмотрел;
    private AudioStreamPlayer? _музыка;

    private void Титры_построить()
    {
        _титры = new VBoxContainer { Visible = false, Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        _титры.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _титры.AddThemeConstantOverride("separation", 10);
        AddChild(_титры);
    }

    /// <summary>Чёрный экран и строки по одной; <paramref name="последняя"/> —
    /// другим шрифтом и позже. Досмотрел — <paramref name="конец"/>.</summary>
    public void Титры(IReadOnlyList<string> строки, string последняя, System.Action конец)
    {
        Молчать();
        foreach (var н in _титры.GetChildren())
        {
            _титры.RemoveChild(н);
            н.QueueFree();
        }
        bool светло = Темно && _цвет.Luminance > 0.5f;      // пришли из света — слова тёмные
        foreach (string с in строки)
            Строка_титров(с, 24, new Color(светло ? "#3b352c" : "#e6ddca"), null);
        Строка_титров(" ", 24, Colors.White, null);
        Строка_титров(Зал.На_экран(последняя), 24, new Color(светло ? "#8c2a17" : "#f0dfbd"), ШРИФТ);
        _титры_t = 0f;
        _титры_готовы = строки.Count * СТРОКА_ЧЕРЕЗ + ПОСЛЕДНЯЯ_ЧЕРЕЗ + СТРОКА_ВСПЛЫВАЕТ;
        _досмотрел = конец;
        _титры.Visible = true;
        Тьма(true, 1.4f);
        const string МУЗЫКА = "res://музыка/утро.ogg";
        if (ResourceLoader.Exists(МУЗЫКА))
        {
            if (_музыка is null)
                AddChild(_музыка = new AudioStreamPlayer { Bus = Шины.МУЗЫКА, Name = "музыка_титров" });
            _музыка.Stream = GD.Load<AudioStream>(МУЗЫКА);
            _музыка.VolumeDb = -8f;
            _музыка.Play();
        }
    }

    private void Строка_титров(string что, int размер, Color цвет, Font? шрифт)
    {
        var л = new Label { Text = что, HorizontalAlignment = HorizontalAlignment.Center, Modulate = Colors.Transparent, MouseFilter = MouseFilterEnum.Ignore };
        л.AddThemeFontSizeOverride("font_size", размер);
        л.AddThemeColorOverride("font_color", цвет);
        if (шрифт is not null)
            л.AddThemeFontOverride("font", шрифт);
        _титры.AddChild(л);
    }

    private void Титры_кадр(float dt)
    {
        if (!Титры_идут)
            return;
        _титры_t += dt;
        int всего = _титры.GetChildCount();
        for (int i = 0; i < всего; i++)
        {
            float когда = i == всего - 1 ? _титры_готовы - СТРОКА_ВСПЛЫВАЕТ : 0.6f + i * СТРОКА_ЧЕРЕЗ;
            ((Label)_титры.GetChild(i)).Modulate = new Color(1, 1, 1, Mathf.Clamp((_титры_t - когда) / СТРОКА_ВСПЛЫВАЕТ, 0f, 1f));
        }
        // музыка обрывается раньше последней строки: её читают в тишине
        if (_музыка is { Playing: true } м && _титры_t > _титры_готовы - СТРОКА_ВСПЛЫВАЕТ - 2f)
            м.VolumeDb = Mathf.MoveToward(м.VolumeDb, -60f, dt * 30f);
        if (_титры_t < _титры_готовы + ТИТРЫ_ДЕРЖАТ || _досмотрел is not { } конец)
            return;
        _досмотрел = null;
        конец();
    }
}
