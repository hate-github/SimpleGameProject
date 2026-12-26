// Верёвка из простыней за окном комнаты и двор под ним (`ДомУзел.Побег.cs`).

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private Node3D? _верёвка_за_окном;

    /// <summary>Окно комнаты для побега: карниз снаружи и куда от него на улицу.</summary>
    public (Vector3 карниз, Vector3 наружу)? Окно_побега
        => _окно_комнаты is not Vector3 о ? null
         : (о + Vector3.Up * (ПОДОКОННИК - 1.5f) - Окно_комнаты_внутрь * 0.2f, -Окно_комнаты_внутрь);

    /// <summary>Земля (снег) под точкой.</summary>
    public float Земля_под(Vector3 где)
    {
        var луч = PhysicsRayQueryParameters3D.Create(где, где + Vector3.Down * 30f, 1u);
        return GetWorld3D().DirectSpaceState.IntersectRay(луч) is { Count: > 0 } задел ? задел["position"].AsVector3().Y : 0.0f;
    }

    /// <summary>Откуда выбегут к тому, кто слез: вдоль дома, со стороны подъезда.</summary>
    public Vector3 Откуда_выбегут(Vector3 под_окном)
    {
        var где = под_окном with { X = под_окном.X - Mathf.Sign(под_окном.X) * 9.5f };
        return где with { Y = Земля_под(где + Vector3.Up * 2f) };
    }

    /// <summary>Верёвка: простыни скручены и связаны узлами, от карниза почти до земли. null — убрать.</summary>
    public void Верёвка_из_окна((Vector3 карниз, Vector3 наружу)? где)
    {
        if (_верёвка_за_окном is not null && IsInstanceValid(_верёвка_за_окном))
            _верёвка_за_окном.QueueFree();
        _верёвка_за_окном = null;
        if (где is not var (карниз, наружу))
            return;
        AddChild(_верёвка_за_окном = new Node3D { Name = "sheet_rope", Position = карниз });
        float вниз = карниз.Y - Земля_под(карниз + наружу * 0.5f) - 0.5f;
        var ткани = new[] { Материал(new Color("#d3cdbf"), 1f), Материал(new Color("#aeb6bd"), 1f), Материал(new Color("#c9b8a6"), 1f) };
        const float КУСОК = 0.95f;
        void Кусок(Mesh меш, Material чем, Vector3 место)
            => _верёвка_за_окном.AddChild(new MeshInstance3D { Mesh = меш, MaterialOverride = чем, Position = место });
        // через подоконник — внутрь
        var перегиб = new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.022f, Height = 0.6f, RadialSegments = 7 };
        var через = new MeshInstance3D { Mesh = перегиб, MaterialOverride = ткани[0], Position = -наружу * 0.2f + Vector3.Up * 0.04f };
        через.Basis = new Basis(наружу.Cross(Vector3.Up).Normalized(), Mathf.Pi / 2);
        _верёвка_за_окном.AddChild(через);
        for (int i = 0; i * КУСОК < вниз; i++)
        {
            float длина = Mathf.Min(КУСОК, вниз - i * КУСОК);
            var ось = наружу * (0.1f + 0.012f * (i % 3));
            Кусок(new CylinderMesh { TopRadius = 0.021f + 0.005f * (i % 2), BottomRadius = 0.018f, Height = длина, RadialSegments = 7 }, ткани[i % 3], ось + Vector3.Down * (i * КУСОК + длина / 2));
            Кусок(new SphereMesh { Radius = 0.038f, Height = 0.07f, RadialSegments = 8, Rings = 4 }, ткани[(i + 1) % 3], ось + Vector3.Down * (i * КУСОК + длина));
        }
    }
}
