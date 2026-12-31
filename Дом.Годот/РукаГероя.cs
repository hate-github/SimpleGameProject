// Рука героя к тому, что трогают (ночь 11.12, план ночи Н15) — правило
// `Дом.Экран.Тянется`. Кисть героя (`Кисть3D`) с рукавом от запястья за край
// кадра, как у вещи в руке (`Руки3D`): из-под края кадра — к прицелу, касание,
// назад. Пальцы по дороге раскрываются и ложатся на вещь; стучат — кулаком.
// Узел стоит у камеры героя в её осях; нет файла кисти — руки не видно, как было.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class РукаГероя : Node3D
{
    private Кисть3D? _кисть;
    private Node3D? _рукав;
    private MeshInstance3D? _плечо;

    /// <summary>Плечо — за плоскостью кадра справа внизу (у левой — слева), рука —
    /// предплечье и плечо с локтем наружу и вниз: у края кадра согнута, к цели
    /// выпрямляется (прямым цилиндром из угла кадра она читалась трубой — проба).</summary>
    public static readonly Vector3 ПЛЕЧО = new(0.21f, -0.33f, 0.06f);
    public const float ПЛЕЧЕВАЯ = 0.36f, ПРЕДПЛЕЧЬЕ = 0.33f;
    private bool _левая;
    private float _t = -1f, _до = Тянется.ДОТЯНУТЬСЯ;
    /// <summary>Стучит: миги ударов записи (`Тянется.Удары_стука`); null — тянется к вещи.</summary>
    private float[]? _удары;

    /// <summary>Какой рукой тянется сейчас: true — левой, false — правой, null — не тянется.</summary>
    public bool? Тянется_какой => _t < 0f ? null : _левая;

    /// <summary>Тянется ли сейчас и какой рукой — для пробы.</summary>
    public string Вид => _t < 0f ? "покой"
        : $"{(_левая ? "левая" : "правая")}{(_удары is null ? "" : " стучит")} {_t:0.00} с, доля {Доля(_t):0.00}, замах {(_удары is null ? 0f : Тянется.Замах(_t, _удары)):0.00}, до {_до:0.00} м";

    private float Доля(float t) => _удары is null ? Тянется.Доля(t) : Тянется.Доля_стука(t, _удары);
    private float Длина => _удары is null ? Тянется.ДЛИНА : Тянется.Длина_стука(_удары);

    public override void _Ready() => Visible = false;

    /// <summary>Потянуться к цели в <paramref name="до_цели"/> м от глаз (null — нет
    /// цели под прицелом) правой или левой рукой.</summary>
    public void Тянуться(float? до_цели, bool левая, float[]? удары = null)
    {
        _удары = удары;
        if (_кисть is null || _левая != левая)
            Собрать(левая);
        if (_кисть is null)
            return;                                          // перчатки нет — как было
        _до = Тянется.Дальность(до_цели);
        _t = 0f;
        Visible = true;
        if (_плечо is not null)
            _плечо.MaterialOverride = Руки3D.Ткань;              // в куртке или в свитере
        Поставить(0f);
        Звуки.Сыграть(this, "шорох", -19f, 0f, Сок.РАЗБРОС);      // рукав куртки шуршит
    }

    private void Собрать(bool левая)
    {
        foreach (var н in GetChildren())
            н.QueueFree();
        _кисть = null;
        _рукав = _плечо = null;
        _левая = левая;
        if (Кисть3D.Создать(левая, Кисть.ПОКОЙ) is not { } кисть)
            return;
        кисть.Name = "кисть";
        AddChild(кисть);
        _кисть = кисть;
        _рукав = Руки3D.Рукав(this, "рукав");
        _плечо = new MeshInstance3D
        {
            Name = "плечо",
            Mesh = new CylinderMesh { TopRadius = Хват.РУКАВ_У_КРАЯ + 0.006f, BottomRadius = Хват.РУКАВ_У_КРАЯ, Height = 1f, RadialSegments = 14, Rings = 1 },
            MaterialOverride = Руки3D.Ткань,
        };
        AddChild(_плечо);
    }

    /// <summary>Локоть: две кости от плеча <paramref name="п"/> к запястью <paramref name="з"/>
    /// длиной <paramref name="a"/> и <paramref name="b"/>, сгиб — в сторону <paramref name="наружу"/>;
    /// не дотянуться — рука прямая (чуть тянется), ближе — сгибается.</summary>
    public static Vector3 Локоть(Vector3 п, Vector3 з, float a, float b, Vector3 наружу)
    {
        var ось = з - п;
        float d = Mathf.Clamp(ось.Length(), Mathf.Abs(a - b) + 1e-3f, a + b - 1e-3f);
        var u = ось.Normalized();
        var v = (наружу - u * наружу.Dot(u)).Normalized();
        float cosα = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
        float α = Mathf.Acos(cosα);
        return п + a * (Mathf.Cos(α) * u + Mathf.Sin(α) * v);
    }

    public override void _Process(double delta)
    {
        if (_t < 0f)
            return;
        _t += (float)delta;
        if (_t >= Длина)
        {
            _t = -1f;
            Visible = false;
            return;
        }
        Поставить(Доля(_t));
    }

    /// <summary>Под краем кадра — справа внизу (левая — слева); у цели — чуть в сторону
    /// своей руки и ниже прицела, на дальности до цели. Кулак костяшками вперёд;
    /// снизу он выходит, задрав пальцы, у цели — ровно.</summary>
    private void Поставить(float доля)
    {
        if (_кисть is null || _рукав is null)
            return;
        float с = _левая ? -1f : 1f;
        var от = new Vector3(0.24f * с, -0.46f, -0.30f);
        var к = new Vector3(0.06f * с, -0.075f, -_до);
        var где = от.Lerp(к, доля);
        if (_удары is not null)
            где += (от - к).Normalized() * (Тянется.ЗАМАХ_М * Тянется.Замах(_t, _удары));     // замах перед ударом
        var базис = new Basis(Vector3.Right, Mathf.DegToRad(28f * (1f - доля)))
                    * new Basis(Vector3.Up, Mathf.DegToRad(-12f * с));
        _кисть.Transform = new Transform3D(базис, где);
        _кисть.Поставить(_удары is not null ? Кисть.КУЛАК : Кисть.Тянется(доля));
        var запястье = _кисть.Запястье;
        var плечо = ПЛЕЧО with { X = ПЛЕЧО.X * с };
        var локоть = Локоть(плечо, запястье, ПЛЕЧЕВАЯ, ПРЕДПЛЕЧЬЕ, new Vector3(с, -1f, 0.2f));
        Руки3D.Натянуть(_рукав, запястье, локоть, (ПРЕДПЛЕЧЬЕ + 0.03f) / Хват.РУКАВ_ДЛИНА);
        _кисть.Локоть(локоть - запястье);
        if (_плечо is { } пл)
        {
            var ось = плечо - локоть;
            float длина = ось.Length();
            if (длина > 1e-3f)
            {
                var y = ось / длина;
                var x = (Mathf.Abs(y.Dot(Vector3.Up)) > 0.95f ? Vector3.Right : Vector3.Up).Cross(y).Normalized();
                пл.Transform = new Transform3D(new Basis(x, y * длина, x.Cross(y)), локоть + ось / 2);
            }
        }
    }
}
