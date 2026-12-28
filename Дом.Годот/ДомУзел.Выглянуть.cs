// Выглянуть в окно (автор 24.12: «выглянул в окно, я как игрок ничего не увидел»).
// Из комнаты за мутным стеклом виден дом напротив да полоска неба. Пока сценарий
// смотрит на дым, глаз — у самого стекла, но в комнате (F2 29.12, № 20): своя камера
// от глаз героя к стеклу и назад; видит дальше обычной (у той 60 м).

using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ДомУзел
{
    private Camera3D? _у_стекла;
    private float _у_стекла_доля;

    /// <summary>Сколько секунд припадает к стеклу и отходит от него.</summary>
    private const float К_СТЕКЛУ = 0.9f;

    private void Выглянуть_кадр(double delta)
    {
        bool надо = _смотрит == "дым" && !_герой.Ведут && _мир.Дым_где is not null && _мир.Стекло_у(_герой.GlobalPosition) is not null;
        if (!надо && _у_стекла is null)
            return;
        _у_стекла_доля = Mathf.MoveToward(_у_стекла_доля, надо ? 1f : 0f, (float)delta / К_СТЕКЛУ);
        var глаза = _герой.глаза;
        if (_у_стекла is null || !IsInstanceValid(_у_стекла))
            AddChild(_у_стекла = new Camera3D { Name = "у_стекла", Far = ДымЗавода.ДО * 1.2f, Near = 0.03f });
        if (_у_стекла_доля <= 0f || _мир.Дым_где is not { } дым || _мир.Стекло_у(_герой.GlobalPosition) is not { } стекло)
        {
            _у_стекла_доля = 0f;
            _мир.Стёкла_чище(0f);
            _у_стекла.QueueFree();
            _у_стекла = null;
            глаза.Current = true;
            return;
        }
        float t = Mathf.SmoothStep(0f, 1f, _у_стекла_доля);
        _мир.Стёкла_чище(t);
        var туда = new Transform3D(Basis.LookingAt(дым - стекло, Vector3.Up), стекло);
        var т = глаза.GlobalTransform.Orthonormalized().InterpolateWith(туда, t);
        _у_стекла.GlobalTransform = т;
        _у_стекла.Fov = Mathf.Lerp(глаза.Fov, 60f, t);
        _у_стекла.Current = true;
    }
}
