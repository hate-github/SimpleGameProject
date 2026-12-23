// Видео в чате, которое не грузится (правка автора 23.12.2026: «а там видео,
// подождал, когда загрузится, но не загрузилось»): тёмный кадр, дуга ходит
// по кругу, проценты доползают до нескольких и встают — сеть тормозит.

using Godot;

namespace Дом.Годот;

public partial class Крутилка : Control
{
    /// <summary>До скольких процентов доползает и за сколько секунд почти туда.</summary>
    private const float ВСТАЛО = 11f, ЗА = 2.2f;

    private double _часы;
    private int _было = -1;
    private Label _слова = null!;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(196, 112);
        MouseFilter = MouseFilterEnum.Ignore;
        _слова = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        _слова.AddThemeFontSizeOverride("font_size", 11);
        _слова.AddThemeColorOverride("font_color", new Color("#a9a290"));
        _слова.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        _слова.OffsetTop = -22;
        AddChild(_слова);
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
            return;
        _часы += delta;
        int процент = (int)(ВСТАЛО * (1 - Mathf.Exp(-(float)_часы / ЗА)));
        if (процент != _было)
        {
            _было = процент;
            _слова.Text = $"загрузка… {процент}%";
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("#0e0f11"));
        // смазанный первый кадр: пара пятен — что-то снято, а что — не видно
        DrawRect(new Rect2(Size * new Vector2(0.08f, 0.2f), Size * new Vector2(0.4f, 0.55f)), new Color("#1b1d21"));
        DrawRect(new Rect2(Size * new Vector2(0.52f, 0.12f), Size * new Vector2(0.36f, 0.6f)), new Color("#17191c"));
        var центр = Size / 2 - new Vector2(0, 8);
        DrawArc(центр, 15, 0, Mathf.Tau, 32, new Color(1, 1, 1, 0.12f), 3, true);
        float угол = (float)(_часы * 4.2);
        DrawArc(центр, 15, угол, угол + 1.7f, 16, new Color("#ece6d6"), 3, true);
    }
}
