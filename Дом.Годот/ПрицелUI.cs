// Прицел (22.12.2026) — правило `Дом.Экран.ВидПрицела`: точка тушью, а когда
// под ней есть за что взяться — скобки по бокам; нажал — они сжались.
// Перерисовывается, только пока меняется.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ПрицелUI : Control
{
    /// <summary>Есть ли под прицелом дело — узел, каждым кадром.</summary>
    public bool Есть_дело { get; set; }

    private float _раскрытие, _с_нажатия = 9f, _показано = -1f;

    private static readonly Color КРАСКА = new("#f2e6b8"), ТУШЬ = new("#060507");

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    /// <summary>Нажал клавишу действия.</summary>
    public void Нажато() => _с_нажатия = 0f;

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        _раскрытие = ВидПрицела.Раскрытие(_раскрытие, Есть_дело, (float)delta);
        _с_нажатия += (float)delta;
        float вид = ВидПрицела.Полуширина(_раскрытие, _с_нажатия) + _раскрытие * 100f;
        if (Mathf.IsEqualApprox(вид, _показано))
            return;
        _показано = вид;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var ц = Size / 2;
        float м = GetViewportRect().Size.Y / 800f;
        DrawCircle(ц, 3.4f * м, ТУШЬ);
        DrawCircle(ц, 1.9f * м, КРАСКА);
        if (_раскрытие <= 0.01f)
            return;
        float ш = ВидПрицела.Полуширина(_раскрытие, _с_нажатия) * м, в = 6.5f * м * _раскрытие, ус = 3.5f * м;
        foreach (int к in new[] { -1, 1 })
        {
            var скоба = new[]
            {
                ц + new Vector2(к * (ш - ус), -в), ц + new Vector2(к * ш, -в),
                ц + new Vector2(к * ш, в), ц + new Vector2(к * (ш - ус), в),
            };
            DrawPolyline(скоба, ТУШЬ, 5f * м);
            DrawPolyline(скоба, КРАСКА, 2.2f * м, true);
        }
    }
}
