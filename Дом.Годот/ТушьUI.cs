// Тушь под словами (26.12.2026, замечания автора № 2, 3, 14, 46, 48): тот же чёрный
// с рваным краем, что и рамка экрана. Форму считает `Дом.Экран.КрайТуши`, здесь — краска.
//
// Кладётся ребёнком под саму строку или кнопку (`ShowBehindParent`): куда они —
// туда и тушь, раскладку она не трогает.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ТушьUI : Control
{
    public static readonly Color ТУШЬ = new(0.024f, 0.022f, 0.02f, 0.93f);
    public static readonly Color ВЫБРАН = new("#8f2214");

    /// <summary>На сколько тушь выходит за строку вправо; у выбранного — ещё на столько же.</summary>
    public float Хвост { get; init; } = 14f;
    /// <summary>Оторван и левый край: тушь стоит посреди экрана, а не растёт из рамки.</summary>
    public bool Слева_рвано { get; init; }
    public int Зерно { get; init; }
    public Color Краска { get; init; } = ТУШЬ;
    /// <summary>Где стоит стрелка выбранного (низ её древка слева); null — стрелки нет.</summary>
    public float? Стрелка { get; init; }

    private float _выбран;
    private bool _выбрать;

    public ТушьUI()
    {
        ShowBehindParent = true;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        SetProcess(false);
    }

    public override void _Ready() => Resized += QueueRedraw;

    /// <summary>Выбран — краснеет, вытягивается, слева въезжает стрелка.</summary>
    public void Выбрать(bool да)
    {
        if (_выбрать == да)
            return;
        _выбрать = да;
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        float цель = _выбрать ? 1f : 0f;
        _выбран = Mathf.MoveToward(_выбран, цель, (float)delta * 9f);
        QueueRedraw();
        if (_выбран == цель)
            SetProcess(false);
    }

    public override void _Draw()
    {
        if (Size.X < 4 || Size.Y < 4)
            return;
        float в = 1 - (1 - _выбран) * (1 - _выбран);
        float слева = Слева_рвано ? Хвост * 0.6f : 0f;
        var край = КрайТуши.Язык(Size.X + слева + Хвост * (1 + в * 1.4f), Size.Y, Зерно, слева_рвано: Слева_рвано);
        var т = new Vector2[край.Length];
        for (int i = 0; i < т.Length; i++)
            т[i] = new Vector2(край[i].x - слева, край[i].y);
        DrawColoredPolygon(т, Краска.Lerp(ВЫБРАН with { A = 0.97f }, в));
        if (Стрелка is not float x || в < 0.02f)
            return;
        float р = Mathf.Min(Size.Y * 0.3f, 12f), y = Size.Y / 2, x0 = x - (1 - в) * р * 1.6f;
        DrawColoredPolygon(new[]
        {
            new Vector2(x0, y - р), new Vector2(x0 + р * 1.55f, y - р * 0.08f), new Vector2(x0 + р * 0.12f, y + р * 0.94f), new Vector2(x0 + р * 0.42f, y),
        }, new Color("#fff6df") with { A = в });
    }
}
