// Дым из труб (план ночи 30.11.2026, блок 20). В метель буржуйку выводят
// трубой в форточку — и со двора видно, у кого сейчас топят: колено трубы
// из верха окна и дым над ним. Знание то же, что свет в окне: в квартире
// жгут (`ДверьСнаружи.дымит`, считает экран) — а сколько у них дров, не видно.
//
// Место — по стеклу квартиры из файла дома: первое окно (левый край рамки
// стёкол), верх, наружу по фасаду. Труба и дым ставятся при первом дыме
// и дальше только гаснут и зажигаются.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly Dictionary<int, MeshInstance3D> _стёкла_квартир = new();
    private readonly Dictionary<int, (Node3D труба, CpuParticles3D дым)> _дым = new();
    private StandardMaterial3D? _дым_мат, _труба_мат;

    private static GradientTexture2D? _пятно;

    /// <summary>Мягкое круглое пятно для частиц дыма и пара: без него каждая
    /// частица — квадрат с резким краем.</summary>
    public static GradientTexture2D Пятно()
    {
        if (_пятно is not null)
            return _пятно;
        var г = new Gradient();
        г.SetColor(0, new Color(1, 1, 1, 1));
        г.SetColor(1, new Color(1, 1, 1, 0));
        _пятно = new GradientTexture2D
        {
            Gradient = г,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1.0f, 0.5f),
            Width = 64,
            Height = 64,
        };
        return _пятно;
    }

    /// <summary>Дымит ли труба из окна квартиры.</summary>
    private void Дым(int кв, bool дымит)
    {
        if (!_дым.TryGetValue(кв, out var д) || !GodotObject.IsInstanceValid(д.труба))
        {
            if (!дымит)
                return;
            // своя — в то же окно, куда труба ведёт изнутри (`Мир.Ковёр.cs`)
            if (кв == _своя && _труба_окна is { } т)
                д = Колено(т.где, т.наружу);
            else if (_стёкла_квартир.TryGetValue(кв, out var стекло) && GodotObject.IsInstanceValid(стекло))
                д = Труба_в_окно(стекло);
            else
                return;
            _дым[кв] = д;
        }
        д.труба.Visible = дымит;
        д.дым.Emitting = дымит;
    }

    /// <summary>Сколько труб сейчас дымит (проба).</summary>
    public int Дымит_труб() => _дым.Values.Count(д => GodotObject.IsInstanceValid(д.дым) && д.дым.Emitting);

    /// <summary>Рамка стёкол квартиры только в крайней по фасаду плоскости:
    /// у квартиры с окнами и на фасаде, и в торце рамка всех стёкол толстая,
    /// и труба встала бы посреди квартиры — внутри дома.</summary>
    private static Aabb? Стёкла_фасада(MeshInstance3D стекло)
    {
        if (стекло.Mesh is not { } меш || меш.GetSurfaceCount() == 0)
            return null;
        var вершины = меш.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        if (вершины.Length == 0)
            return null;
        var т = стекло.GlobalTransform;
        var мир = вершины.Select(v => т * v).ToList();
        float край = мир.Max(v => Mathf.Abs(v.Z));
        var на_фасаде = мир.Where(v => Mathf.Abs(v.Z) > край - 0.15f).ToList();
        if (на_фасаде.Count < 4)
            return null;
        var р = new Aabb(на_фасаде[0], Vector3.Zero);
        foreach (var v in на_фасаде)
            р = р.Expand(v);
        return р;
    }

    private (Node3D, CpuParticles3D) Труба_в_окно(MeshInstance3D стекло)
    {
        var р = Стёкла_фасада(стекло) ?? стекло.GlobalTransform * стекло.GetAabb();
        // фасад: стекло тонкое поперёк него; наружу — от середины дома
        bool вдоль_x = р.Size.X >= р.Size.Z;
        var наружу = вдоль_x
            ? new Vector3(0, 0, Mathf.Sign(р.GetCenter().Z) is 0 ? 1 : Mathf.Sign(р.GetCenter().Z))
            : new Vector3(Mathf.Sign(р.GetCenter().X) is 0 ? 1 : Mathf.Sign(р.GetCenter().X), 0, 0);
        var вдоль = вдоль_x ? new Vector3(1, 0, 0) : new Vector3(0, 0, 1);
        float начало = вдоль_x ? р.Position.X : р.Position.Z;
        var лицо = р.GetCenter() + наружу * (вдоль_x ? р.Size.Z : р.Size.X) / 2;
        // в первое окно квартиры, в форточку под верхом
        var выход = лицо + вдоль * (начало + 0.35f - (вдоль_x ? лицо.X : лицо.Z)) + Vector3.Up * (р.End.Y - лицо.Y - 0.22f);
        return Колено(выход, наружу);
    }

    /// <summary>Колено трубы на улице и дым над ним: из точки в стекле — наружу и вверх.</summary>
    private (Node3D, CpuParticles3D) Колено(Vector3 выход, Vector3 наружу)
    {
        bool вдоль_x = Mathf.Abs(наружу.Z) > Mathf.Abs(наружу.X);
        _труба_мат ??= Материал(new Color("#2a2622"), 0.8f);
        _дым_мат ??= new StandardMaterial3D
        {
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
            VertexColorUseAsAlbedo = true,
            AlbedoColor = new Color(0.8f, 0.8f, 0.78f),
            AlbedoTexture = Пятно(),
            Roughness = 1f,
        };
        var труба = new Node3D { Name = "труба_в_окно", Position = выход };
        // колено: наружу на 0.35 и вверх на 0.5
        var гор = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.06f, Height = 0.35f, RadialSegments = 8 },
            MaterialOverride = _труба_мат,
            Position = наружу * 0.175f,
            // ось цилиндра (Y) — наружу, поперёк фасада
            RotationDegrees = вдоль_x ? new Vector3(90, 0, 0) : new Vector3(0, 0, 90),
        };
        труба.AddChild(гор);
        труба.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.06f, Height = 0.5f, RadialSegments = 8 },
            MaterialOverride = _труба_мат,
            Position = наружу * 0.35f + Vector3.Up * 0.25f,
        });
        var прозрачность = new Gradient();
        прозрачность.SetColor(0, new Color(1, 1, 1, 0.7f));
        прозрачность.SetColor(1, new Color(1, 1, 1, 0f));
        var рост = new Curve();
        рост.AddPoint(new Vector2(0, 0.4f));
        рост.AddPoint(new Vector2(1, 1.8f));
        var дым = new CpuParticles3D
        {
            Position = наружу * 0.35f + Vector3.Up * 0.52f,
            Amount = 20,
            Lifetime = 4.5,
            Preprocess = 3,
            Emitting = false,
            Direction = Vector3.Up,
            Spread = 12,
            InitialVelocityMin = 0.35f,
            InitialVelocityMax = 0.6f,
            Gravity = new Vector3(0.12f, 0.18f, 0),
            ScaleAmountMin = 0.7f,
            ScaleAmountMax = 1.3f,
            ScaleAmountCurve = рост,
            ColorRamp = прозрачность,
            Mesh = new QuadMesh { Size = new Vector2(0.45f, 0.45f), Material = _дым_мат },
        };
        труба.AddChild(дым);
        AddChild(труба);
        return (труба, дым);
    }
}
