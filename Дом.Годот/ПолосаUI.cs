// Тонкая полоса под целью: сколько ещё гулять (шаг «прогулка», 24.12.2026).
// Рисуется сама, без узлов внутри; мышь не ловит.

using Godot;

namespace Дом.Годот;

public partial class ПолосаUI : Control
{
    private static readonly Color ФОН = new(0.05f, 0.045f, 0.04f, 0.72f), КРАЙ = new("#8c8468"), ХОД = new("#e8d8a8");
    private float _доля;

    public ПолосаUI()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        Size = new Vector2(220, 8);
    }

    public void Показать(double доля)
    {
        float д = Mathf.Clamp((float)доля, 0f, 1f);
        if (!Visible || Mathf.Abs(д - _доля) * Size.X >= 0.5f)
        {
            _доля = д;
            QueueRedraw();
        }
        Visible = true;
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), ФОН);
        DrawRect(new Rect2(2, 2, (Size.X - 4) * _доля, Size.Y - 4), ХОД);
        DrawRect(new Rect2(Vector2.Zero, Size), КРАЙ, false, 1f);
    }
}
