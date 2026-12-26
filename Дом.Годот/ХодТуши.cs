// Ход дела краской по туши (26.12.2026, замечание автора № 46: «мне не нравится, как
// выглядит полоска прогресса»). Лежит внутри чёрного мазка (`ТушьUI`) и ползёт вправо
// рваным краем — тем же, что у рамки экрана. Форма — `Дом.Экран.КрайТуши`.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ХодТуши : Control
{
    private float _доля;

    /// <summary>Сколько сделано, 0…1.</summary>
    public float Доля
    {
        get => _доля;
        set
        {
            // точка экрана — и перерисовать: дело идёт каждый кадр, а край — нет
            if (Mathf.RoundToInt(value * Size.X) == Mathf.RoundToInt(_доля * Size.X))
                return;
            _доля = value;
            QueueRedraw();
        }
    }

    public ХодТуши() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Draw()
    {
        float ш = Size.X * Mathf.Clamp(_доля, 0f, 1f);
        if (ш < 6 || Size.Y < 6)
            return;
        var край = КрайТуши.Язык(ш, Size.Y, 23, рвань: 2.4f, конец: 9f, слева_рвано: true);
        var т = new Vector2[край.Length];
        for (int i = 0; i < т.Length; i++)
            т[i] = new Vector2(край[i].x, край[i].y);
        DrawColoredPolygon(т, ТушьUI.ВЫБРАН);
    }
}
