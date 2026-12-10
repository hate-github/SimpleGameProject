// Рука героя к тому, что трогают (ночь 11.12, план ночи Н15) — правило
// `Дом.Экран.Тянется`. Перчатка героя (`в_руках/код/Glove.glb`, левая —
// `GloveL.glb`) с рукавом от запястья за край кадра, как у вещи в руке
// (`Руки3D`): из-под края кадра — к прицелу, касание, назад. Узел стоит
// у камеры героя в её осях; нет файла перчатки — руки не видно, как было.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class РукаГероя : Node3D
{
    private Node3D? _кисть;
    private MeshInstance3D? _рукав, _обшлаг;
    private bool _левая;
    private float _t = -1f, _до = Тянется.ДОТЯНУТЬСЯ;

    private static readonly StandardMaterial3D СУКНО = new() { AlbedoColor = new Color("#3b352f"), Roughness = 0.96f };
    private static readonly StandardMaterial3D ОБШЛАГ_СУКНО = new() { AlbedoColor = new Color("#2c2723"), Roughness = 0.98f };

    /// <summary>Тянется ли сейчас и какой рукой — для пробы.</summary>
    public string Вид => _t < 0f ? "покой" : $"{(_левая ? "левая" : "правая")} {_t:0.00} с, доля {Тянется.Доля(_t):0.00}, до {_до:0.00} м";

    public override void _Ready() => Visible = false;

    /// <summary>Потянуться к цели в <paramref name="до_цели"/> м от глаз (null — нет
    /// цели под прицелом) правой или левой рукой.</summary>
    public void Тянуться(float? до_цели, bool левая)
    {
        if (_кисть is null || _левая != левая)
            Собрать(левая);
        if (_кисть is null)
            return;                                          // перчатки нет — как было
        _до = Тянется.Дальность(до_цели);
        _t = 0f;
        Visible = true;
        Поставить(0f);
    }

    private void Собрать(bool левая)
    {
        foreach (var н in GetChildren())
            н.QueueFree();
        _кисть = null;
        _рукав = _обшлаг = null;
        _левая = левая;
        if (Руки3D.Модель(левая ? "GloveL" : "Glove") is not { } кисть)
            return;
        кисть.Name = "перчатка";
        AddChild(кисть);
        _кисть = кисть;
        // ось цилиндра — +Y: низ у запястья, верх — у края кадра
        _рукав = new MeshInstance3D
        {
            Name = "рукав",
            Mesh = new CylinderMesh { TopRadius = Хват.РУКАВ_У_КРАЯ, BottomRadius = Хват.РУКАВ_У_КИСТИ, Height = 1f, RadialSegments = 14, Rings = 1 },
            MaterialOverride = СУКНО,
        };
        _обшлаг = new MeshInstance3D
        {
            Name = "обшлаг",
            Mesh = new CylinderMesh { TopRadius = Хват.ОБШЛАГ, BottomRadius = Хват.ОБШЛАГ, Height = 0.045f, RadialSegments = 14, Rings = 1 },
            MaterialOverride = ОБШЛАГ_СУКНО,
        };
        AddChild(_рукав);
        AddChild(_обшлаг);
    }

    public override void _Process(double delta)
    {
        if (_t < 0f)
            return;
        _t += (float)delta;
        if (_t >= Тянется.ДЛИНА)
        {
            _t = -1f;
            Visible = false;
            return;
        }
        Поставить(Тянется.Доля(_t));
    }

    /// <summary>Под краем кадра — справа внизу (левая — слева); у цели — чуть в сторону
    /// своей руки и ниже прицела, на дальности до цели. Кулак костяшками вперёд;
    /// снизу он выходит, задрав пальцы, у цели — ровно.</summary>
    private void Поставить(float доля)
    {
        if (_кисть is null || _рукав is null || _обшлаг is null)
            return;
        float с = _левая ? -1f : 1f;
        var от = new Vector3(0.24f * с, -0.46f, -0.30f);
        var к = new Vector3(0.06f * с, -0.075f, -_до);
        var где = от.Lerp(к, доля);
        var базис = new Basis(Vector3.Right, Mathf.DegToRad(28f * (1f - доля)))
                    * new Basis(Vector3.Up, Mathf.DegToRad(-12f * с));
        _кисть.Transform = new Transform3D(базис, где);
        var з = Хват.ЗАПЯСТЬЕ;
        var запястье = _кисть.Transform * new Vector3(з.x * с, з.y, з.z);
        var край = _левая ? new Vector3(Хват.РУКАВ_ЛЕВОЙ.x, Хват.РУКАВ_ЛЕВОЙ.y, Хват.РУКАВ_ЛЕВОЙ.z)
                          : new Vector3(Хват.РУКАВ.x, Хват.РУКАВ.y, Хват.РУКАВ.z);
        Руки3D.Натянуть(_рукав, _обшлаг, запястье, край);
    }
}
