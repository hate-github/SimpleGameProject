// Снег с веток (вечер 02.12.2026): снежок в дерево — с кроны сыплется снежная
// пыль. Деревья — модель без твёрдости, поэтому попадание решает место: у оси
// ствола, от земли до двух третей высоты (`В_дерево`). Пыль — частицы над стволом,
// медленно вниз и вширь; через четыре секунды узел убирается.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly List<(Vector3 где, float высота)> _деревья = new();
    private const float СТВОЛ_ШИРЕ = 0.45f;

    /// <summary>Снежок в точке <paramref name="где"/> — в ствол ли; да — где ствол и какой высоты дерево.</summary>
    public (Vector3 где, float высота)? В_дерево(Vector3 где)
    {
        foreach (var (д, в) in _деревья)
            if (new Vector2(д.X - где.X, д.Z - где.Z).Length() <= СТВОЛ_ШИРЕ && где.Y >= д.Y && где.Y <= д.Y + в * 0.66f)
                return (д, в);
        return null;
    }

    /// <summary>Снег с веток дерева у <paramref name="ствол"/> высотой <paramref name="высота"/>.</summary>
    public void С_веток(Vector3 ствол, float высота)
    {
        var пыль = new CpuParticles3D
        {
            Name = "снег_с_веток",
            OneShot = true,
            Emitting = false,
            Amount = 70,
            Lifetime = 2.6,
            Explosiveness = 0.85f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(1.4f, 0.5f, 1.4f),
            Direction = Vector3.Down,
            Spread = 25,
            InitialVelocityMin = 0.2f,
            InitialVelocityMax = 0.8f,
            Gravity = new Vector3(0, -2.2f, 0),
            ScaleAmountMin = 0.4f,
            ScaleAmountMax = 1.1f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new QuadMesh
            {
                Size = new Vector2(0.06f, 0.06f),
                Material = new StandardMaterial3D
                {
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                    AlbedoColor = new Color(0.93f, 0.95f, 0.97f, 0.85f),
                    AlbedoTexture = Пятно(),
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            },
        };
        AddChild(пыль);
        пыль.GlobalPosition = ствол + Vector3.Up * (высота * 0.75f);
        пыль.Restart();
        GetTree().CreateTimer(4.0).Timeout += () =>
        {
            if (IsInstanceValid(пыль))
                пыль.QueueFree();
        };
    }

    /// <summary>Где первое дерево (проба).</summary>
    public (Vector3 где, float высота)? Первое_дерево => _деревья.Count == 0 ? null : _деревья[0];
}
