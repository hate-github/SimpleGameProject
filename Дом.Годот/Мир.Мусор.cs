// Мусор у дверей (план ночи 30.11.2026, блок 43). В метель мусор не вынести:
// у живых дверей на площадке копятся мешки — по одному на три дня, не больше
// трёх. С площадки видно, где за дверью едят и живут, а где давно тихо, —
// то же знание, что щель света и доски на двери, не чужой шкаф. Сколько —
// решает экран (`ДверьСнаружи.мусор`); у своей двери мешков нет: свой мусор
// герой не выставлял.
//
// Мешки стоят у стены сбоку от створки — к соседней двери того же крыла,
// у ног: дверь открывается в квартиру, и ни створке, ни проходу они не мешают.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly Dictionary<int, Node3D> _мусор = new();
    private StandardMaterial3D[]? _мешки;

    /// <summary>Мешки у двери: сколько из трёх видно.</summary>
    private void Мусор_у(ДверьКвартиры д, int сколько)
    {
        if (!GodotObject.IsInstanceValid(д.узел))
            return;
        if (!_мусор.TryGetValue(д.квартира, out var кучка) || !GodotObject.IsInstanceValid(кучка))
        {
            if (сколько <= 0)
                return;
            кучка = Кучка_мешков(д);
            _мусор[д.квартира] = кучка;
        }
        for (int i = 0; i < кучка.GetChildCount(); i++)
            ((Node3D)кучка.GetChild(i)).Visible = i < сколько;
    }

    /// <summary>Сколько мешков сейчас видно у двери (проба).</summary>
    public int Мешков_у(int кв)
        => _мусор.TryGetValue(кв, out var к) && GodotObject.IsInstanceValid(к)
            ? к.GetChildren().OfType<Node3D>().Count(м => м.Visible) : 0;

    private Node3D Кучка_мешков(ДверьКвартиры д)
    {
        _мешки ??= new[]
        {
            Мешок_вещество(new Color("#15171b")),   // чёрный
            Мешок_вещество(new Color("#1c2740")),   // синий
            Мешок_вещество(new Color("#2b2f2a")),   // серо-зелёный, из-под картошки
        };
        // к соседней двери того же крыла — там простенок, а не лестница
        var сосед = _двери.FirstOrDefault(о => о.квартира != д.квартира && о.в_дом == д.в_дом
                                               && Mathf.Abs(о.перед.Y - д.перед.Y) < 0.5f);
        float к_соседу = сосед is null ? 1f : Mathf.Sign(сосед.перед.Z - д.перед.Z);
        // у стены: лицо створки — в 0.9 − 0.07 м от «перед», мешок — ещё на 0.2 от неё
        var у_стены = д.перед + new Vector3(-д.в_дом * 0.63f, 0, 0);
        var кучка = new Node3D { Name = $"мусор{д.квартира}" };
        (float вдоль, float от_стены, float рост)[] места =
        {
            (0.20f, 0.00f, 1.00f),
            (0.46f, 0.03f, 0.85f),
            (0.33f, 0.27f, 0.92f),
        };
        for (int i = 0; i < места.Length; i++)
        {
            var (вдоль, от_стены, рост) = места[i];
            var мешок = new Node3D
            {
                Name = $"мешок{i}",
                Position = у_стены + new Vector3(д.в_дом * от_стены, 0, к_соседу * вдоль),
                RotationDegrees = new Vector3(0, (д.квартира * 37 + i * 71) % 360, (i - 1) * 4),
                Visible = false,
            };
            var вещество = _мешки[(д.квартира + i) % _мешки.Length];
            // тело — осевший на пол низ, верх собран к горлышку: мешок, а не шар
            мешок.Scale = Vector3.One * рост;
            мешок.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.17f, Height = 0.26f, RadialSegments = 9, Rings = 5 },
                MaterialOverride = вещество,
                Position = new Vector3(0, 0.12f, 0),
                Scale = new Vector3(1f, 1f, 0.8f),
            });
            мешок.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.135f, Height = 0.15f, RadialSegments = 9 },
                MaterialOverride = вещество,
                Position = new Vector3(0.01f, 0.27f, 0),
                Scale = new Vector3(1f, 1f, 0.8f),
                RotationDegrees = new Vector3(0, 0, 6),
            });
            // завязанное горлышко и два уха
            мешок.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.012f, BottomRadius = 0.03f, Height = 0.06f, RadialSegments = 6 },
                MaterialOverride = вещество,
                Position = new Vector3(0.02f, 0.37f, 0),
            });
            foreach (float s in new[] { -1f, 1f })
                мешок.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.07f, 0.012f, 0.03f) },
                    MaterialOverride = вещество,
                    Position = new Vector3(0.02f + s * 0.035f, 0.41f, 0),
                    RotationDegrees = new Vector3(0, 0, s * 35),
                });
            кучка.AddChild(мешок);
        }
        AddChild(кучка);
        return кучка;
    }

    private static StandardMaterial3D Мешок_вещество(Color цвет) => new()
    {
        AlbedoColor = цвет,
        Roughness = 0.62f,
        Metallic = 0f,
    };
}
