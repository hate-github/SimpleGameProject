// Слово удара поверх сценки: «ТУК!», «СТУК!» — и мат решётками, красный и дрожащий
// (правило — `Дом.Экран.СловоУдара`; вид — тот же, что у слов в мире, `СловоЗвука`).

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class СловоУдараUI : Label
{
    private readonly Vector2 _где;
    private readonly bool _мат;
    private float _t;

    /// <param name="где">Середина слова на экране.</param>
    public СловоУдараUI(string слово, Vector2 где, float кегль, bool мат)
    {
        (_где, _мат) = (где, мат);
        Text = слово;
        MouseFilter = MouseFilterEnum.Ignore;
        LabelSettings = new LabelSettings
        {
            Font = СловоЗвука.Шрифт(), FontSize = Mathf.RoundToInt(кегль), OutlineSize = Mathf.RoundToInt(кегль * 0.36f),
            FontColor = мат ? new Color("#e8432a") : new Color("#f2e6b8"), OutlineColor = new Color("#060507"),
        };
        Встать();
    }

    public override void _Process(double delta)
    {
        _t = СловоЗвука.Держать ? Mathf.Min(_t + (float)delta, 0.4f) : _t + (float)delta;
        if (_t >= (_мат ? СловоУдара.МАТ_ЖИВЁТ : Звукопись.ЖИВЁТ))
            QueueFree();
        else
            Встать();
    }

    private void Встать()
    {
        var мера = GetMinimumSize();
        var (dx, dy, поворот) = _мат ? СловоУдара.Дрожит(_t) : (0f, 0f, 0f);
        Size = мера;
        PivotOffset = мера / 2;
        // у края экрана слово отодвигается, а не режется
        var окно = GetParent() is Control { Size: var р } ? р : _где * 2 + мера;
        var место = new Vector2(Mathf.Clamp(_где.X, мера.X / 2 + 16, Mathf.Max(мера.X / 2 + 16, окно.X - мера.X / 2 - 16)),
                                Mathf.Clamp(_где.Y, мера.Y / 2 + 16, Mathf.Max(мера.Y / 2 + 16, окно.Y - мера.Y / 2 - 16)));
        Position = место - мера / 2 + new Vector2(dx, dy) * мера.Y;
        Rotation = поворот - 0.06f;
        Scale = Vector2.One * Mathf.Max(0.01f, _мат ? Mathf.Max(Звукопись.Размах(Mathf.Min(_t, 0.5f)), 0.01f) : Звукопись.Размах(_t));
        Modulate = Colors.White with { A = _мат ? СловоУдара.Видность_мата(_t) : Звукопись.Видность(_t) };
    }
}
