// Санки у двери (план ночи 30.11.2026, блок 46). В хрущёвке детские санки
// живут на площадке у двери — и по ним видно, где ребёнок. Это не новое
// знание: у кого дети, подъезд знает по плачу за стеной и по двору до метели.
// Где стоят — решает экран (`ДверьСнаружи.санки`): там, где сейчас живёт мать
// с ребёнком, у своей двери — нет. Стоят на попа, прислонённые к стене, за
// мешками мусора — к соседней двери крыла (`Мир.Мусор.cs`).

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly Dictionary<int, Node3D> _санки = new();
    private StandardMaterial3D? _полозья, _рейки;

    private void Санки_у(ДверьКвартиры д, bool стоят)
    {
        if (!GodotObject.IsInstanceValid(д.узел))
            return;
        if (!_санки.TryGetValue(д.квартира, out var с) || !GodotObject.IsInstanceValid(с))
        {
            if (!стоят)
                return;
            с = Санки_модель(д);
            _санки[д.квартира] = с;
        }
        с.Visible = стоят;
    }

    /// <summary>Есть ли санки у двери (проба).</summary>
    public bool Санки_видны(int кв)
        => _санки.TryGetValue(кв, out var с) && GodotObject.IsInstanceValid(с) && с.Visible;

    private Node3D Санки_модель(ДверьКвартиры д)
    {
        _полозья ??= new StandardMaterial3D { AlbedoColor = new Color("#8a2a22"), Roughness = 0.5f, Metallic = 0.4f };
        _рейки ??= Материал(new Color("#a8865a"), 0.85f);
        var сосед = _двери.FirstOrDefault(о => о.квартира != д.квартира && о.в_дом == д.в_дом
                                               && Mathf.Abs(о.перед.Y - д.перед.Y) < 0.5f);
        float к_соседу = сосед is null ? 1f : Mathf.Sign(сосед.перед.Z - д.перед.Z);
        // на попа у стены: ось санок вверх, ширина — вдоль стены, наклон от стены
        var корень = new Node3D
        {
            Name = $"санки{д.квартира}",
            Position = д.перед + new Vector3(-д.в_дом * 0.72f, 0, к_соседу * 0.80f),
        };
        var санки = new Node3D { RotationDegrees = new Vector3(0, 0, д.в_дом * -12f) };
        корень.AddChild(санки);
        foreach (float z in new[] { -0.15f, 0.15f })
        {
            // полоз: прямая часть вверх и загнутый нос сверху
            санки.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.022f, 0.72f, 0.02f) },
                MaterialOverride = _полозья,
                Position = new Vector3(0, 0.37f, z),
            });
            санки.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.022f, 0.12f, 0.02f) },
                MaterialOverride = _полозья,
                Position = new Vector3(д.в_дом * 0.04f, 0.76f, z),
                RotationDegrees = new Vector3(0, 0, д.в_дом * -50f),
            });
            // стойки от полоза к сиденью
            foreach (float h in new[] { 0.16f, 0.56f })
                санки.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.11f, 0.018f, 0.018f) },
                    MaterialOverride = _полозья,
                    Position = new Vector3(д.в_дом * 0.055f, h, z),
                });
        }
        // сиденье — рейки поперёк
        for (int i = 0; i < 4; i++)
            санки.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.016f, 0.075f, 0.36f) },
                MaterialOverride = _рейки,
                Position = new Vector3(д.в_дом * 0.11f, 0.16f + i * 0.13f, 0),
            });
        AddChild(корень);
        return корень;
    }
}
