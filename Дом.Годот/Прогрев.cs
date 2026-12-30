// Первый взгляд — под листом загрузки (F2 31.12.2026, № 1: «небольшие фризы, когда появляюсь в игре»). Краски
// и картинки видеокарта готовит, когда рисует их впервые: первый же кадр мира стоил до полутора секунд, и стоял он уже
// на глазах. Пока лист закрыт, своя камера оглядывается на месте героя: дальность растёт шагами, поэтому новое входит
// в кадр понемногу и ходики под листом не встают. Мир на это время стоит. Ведёт `Загрузка.cs`.

using Godot;

namespace Дом.Годот;

internal sealed class Прогрев
{
    private static readonly float[] ДАЛЬ = { 2.5f, 4f, 6f, 9f, 14f, 24f, 60f, 400f };
    private const int СТОРОН = 4;

    private readonly Camera3D _глаза, _грелка;
    private int _шаг;

    public Прогрев(Camera3D глаза)
    {
        _глаза = глаза;
        _грелка = new Camera3D
        {
            Name = "прогрев", Fov = 100, Near = глаза.Near, CullMask = глаза.CullMask, Environment = глаза.Environment, Attributes = глаза.Attributes,
        };
        глаза.GetTree().Root.AddChild(_грелка);
        _грелка.MakeCurrent();
    }

    /// <summary>Следующий взгляд; ложь — огляделся, камера героя снова своя.</summary>
    public bool Кадр()
    {
        if (_шаг == ДАЛЬ.Length * СТОРОН || !GodotObject.IsInstanceValid(_глаза))
        {
            if (GodotObject.IsInstanceValid(_глаза))
                _глаза.MakeCurrent();
            _грелка.QueueFree();
            return false;
        }
        float рыск = _глаза.GlobalRotation.Y + Mathf.Tau * (_шаг / ДАЛЬ.Length) / СТОРОН;
        _грелка.GlobalTransform = new Transform3D(new Basis(Vector3.Up, рыск), _глаза.GlobalPosition);
        _грелка.Far = ДАЛЬ[_шаг % ДАЛЬ.Length];
        _шаг++;
        return true;
    }
}
