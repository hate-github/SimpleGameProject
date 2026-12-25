// Вещь ушла в карман вне времени — на его же экране (25.12.2026, замечание автора № 48):
// строка сплющилась в черту, черта — в точку, точка вспыхнула. Закон — тот же, что у вещи
// в руке (`Дом.Экран.УходВКарман`), только без подъёма: строке подниматься неоткуда.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class СжатиеUI : Control
{
    private static readonly Color ХОЛОД = new("#a9c2ff");
    private Vector2 _где;
    private float _t = 1f;

    public СжатиеUI()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    /// <summary>Сжаться там, где нажали.</summary>
    public void Здесь()
    {
        _где = GetLocalMousePosition();
        if (!new Rect2(Vector2.Zero, Size).HasPoint(_где))
            _где = Size / 2;                // кнопку нажали клавишей
        _t = 0.22f;                       // строка уже на месте: сразу плющится
        Visible = true;
        MoveToFront();
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        _t += (float)(delta / УходВКарман.СЕКУНД);
        Visible = _t < 1f;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var у = УходВКарман.В(_t);
        if (у.вширь > 0.001f)
        {
            var р = new Vector2(190f * у.вширь, Mathf.Max(30f * у.ввысь, 2.5f));
            DrawRect(new Rect2(_где - р / 2, р), ХОЛОД.Lerp(Colors.White, у.накал) with { A = 0.25f + 0.70f * у.накал });
        }
        if (у.вспышка > 0f)
        {
            for (int i = 4; i >= 1; i--)
                DrawCircle(_где, 9f * i * (0.5f + 0.5f * у.вспышка), ХОЛОД with { A = 0.16f * у.вспышка });
            DrawCircle(_где, 6f, Colors.White with { A = у.вспышка });
            foreach (var луч in new[] { new Vector2(150f, 0), new Vector2(0, 62f) })
                DrawPolyline(new[] { _где - луч * у.вспышка, _где, _где + луч * у.вспышка }, Colors.White with { A = 0.7f * у.вспышка }, 1.6f, true);
        }
        if (у.кольцо is > 0f and < 1f)
            DrawArc(_где, 14f + 74f * Mathf.Sqrt(у.кольцо), 0f, Mathf.Tau, 48, ХОЛОД with { A = 0.6f * (1f - у.кольцо) * (1f - у.кольцо) }, 2f, true);
    }
}
