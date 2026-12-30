// Банки на леске у порога героя (`Дом.Ядро.Самоделки`): две консервных банки
// на тонкой леске поперёк порога, на палец ниже колена. Без твёрдости: герой
// переступает; гремят они чужому — это решает ядро.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private Node3D? _банки;
    private int? _банки_кв;

    /// <summary>Натянуты у двери квартиры <paramref name="кв"/> — или убраны (null).</summary>
    public void Банки_у(int? кв)
    {
        if (кв == _банки_кв && (кв is null || (_банки is not null && GodotObject.IsInstanceValid(_банки))))
            return;
        if (_банки is not null && GodotObject.IsInstanceValid(_банки))
            _банки.QueueFree();
        _банки = null;
        _банки_кв = кв;
        if (кв is not int номер || _двери.FirstOrDefault(д => д.квартира == номер) is not { } д)
            return;
        // чуть глубже проволоки ловушки: стоять могут обе
        var банки = new Node3D { Name = $"банки{номер}" };
        var жесть = Материал(new Color("#b9b5a8"), 0.45f);
        var бумага = Материал(new Color("#7d3b2c"), 0.85f);
        банки.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.0025f, BottomRadius = 0.0025f, Height = 1.04f },
            Position = new Vector3(0, 0.3f, 0),
            RotationDegrees = new Vector3(90, 0, 0),
            MaterialOverride = Материал(new Color("#c8c8c0"), 0.4f),
        });
        foreach (var (z, наклон) in new[] { (-0.14f, 7f), (-0.03f, -5f), (0.2f, 4f) })
        {
            var банка = new Node3D { Position = new Vector3(0, 0.3f, z), RotationDegrees = new Vector3(наклон, 0, 0) };
            foreach (var (r, выс, мат) in new[] { (0.036f, 0.1f, жесть), (0.0366f, 0.07f, бумага) })
                банка.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = выс, RadialSegments = 14 },
                    Position = new Vector3(0, -0.075f, 0),
                    MaterialOverride = мат,
                });
            банки.AddChild(банка);
        }
        AddChild(банки);
        банки.GlobalPosition = д.перед + д.Сдвиг(-1.42f);
        банки.Rotation = new Vector3(0, д.поворот, 0);
        _банки = банки;
    }

    /// <summary>Проба: где висят банки.</summary>
    public string Банки_вид() => _банки is { } б && GodotObject.IsInstanceValid(б) ? $"{б.GlobalPosition}" : "нет";
}
