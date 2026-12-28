// Человек в окне (план ночи 02.12.2026, блок 4): когда — `Дом.Экран.Силуэт`,
// где — по стеклу квартиры из файла дома, как труба (`Стёкла_фасада`):
// первое окно фасада, тёмная фигура по стеклу снаружи, против света.
// Только вечером, только в горящем окне, и не за одеялом — сквозь него
// не видно; своё окно — без фигуры: ты не дома, раз смотришь на него.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly Dictionary<int, MeshInstance3D> _силуэты = new();
    private double _силуэты_t, _силуэты_след;
    private StandardMaterial3D? _силуэт_мат;

    private void Силуэты_кадр(double delta)
    {
        _силуэты_t += delta;
        if (_силуэты_t < _силуэты_след)
            return;
        _силуэты_след = _силуэты_t + 0.5;
        foreach (var (кв, стекло) in _стёкла_квартир)
        {
            if (кв == _кв_старика && _окно_старика_цело)
            {
                // у старика за стеклом комната и он сам (`Мир.ОкноСтарика.cs`)
                foreach (var тени in new[] { _силуэты, _силуэты_во_двор })
                    if (тени.TryGetValue(кв, out var т) && GodotObject.IsInstanceValid(т))
                        т.Visible = false;
                continue;
            }
            bool держит = кв == Держит_у_окна;
            bool стоит = держит || кв != _своя && _горят.Contains(кв) && _ночь_окон > 0.35f
                         && _сквозь.GetValueOrDefault(кв, 1f) >= 0.6f
                         && !Дом.Экран.Комнаты.Задёрнуто(кв, _час_мира)     // за задёрнутыми шторами у окна не стоят
                         && (Проба_все_силуэты || Дом.Экран.Силуэт.Стоит(кв, _силуэты_t));
            // кого сценарий держит у окна, тот смотрит во двор: фигура — на стекле
            // со стороны двора (прочие — в первом окне фасада, как были)
            var словарь = держит ? _силуэты_во_двор : _силуэты;
            if (!словарь.TryGetValue(кв, out var ф) || !GodotObject.IsInstanceValid(ф))
            {
                if (!стоит || !GodotObject.IsInstanceValid(стекло) || Силуэт_в(стекло, во_двор: держит) is not { } новый)
                    continue;
                словарь[кв] = ф = новый;
            }
            ф.Visible = стоит;
            if (держит && _силуэты.TryGetValue(кв, out var прежний) && GodotObject.IsInstanceValid(прежний))
                прежний.Visible = false;
        }
        foreach (var (кв, ф) in _силуэты_во_двор)
            if (кв != Держит_у_окна && GodotObject.IsInstanceValid(ф))
                ф.Visible = false;
    }

    private readonly Dictionary<int, MeshInstance3D> _силуэты_во_двор = new();

    /// <summary>
    /// Сценарий держит соседа у окна своей квартиры (заметки автора 04.12: «гг
    /// выходит во двор и видит, как сумасшедший сосед смотрит на него из своего
    /// окна»): фигура стоит в окне этой квартиры со стороны двора, днём и ночью,
    /// пока не сказано иначе (null — отошёл).
    /// </summary>
    public int? Держит_у_окна { get; set; }

    /// <summary>Где фигура соседа, которого сценарий держит у окна, — середина
    /// её на стекле; не стоит (нет окна во двор) — null.</summary>
    public Vector3? Фигура_у_окна
        => Старик_на_стекле is { } сам ? сам
           : Держит_у_окна is int кв && _силуэты_во_двор.TryGetValue(кв, out var ф)
           && GodotObject.IsInstanceValid(ф) && ф.Visible && ф.IsInsideTree() ? ф.GlobalPosition : null;

    /// <summary>Проба (ставит только песочница): у всех горящих окон разом.</summary>
    public bool Проба_все_силуэты { get; set; }

    /// <summary>Проба: всем, кто стоит на лестнице, — это в руки.</summary>
    public int Проба_в_руки(Дом.Экран.Руки руки)
    {
        int n = 0;
        foreach (var ф in _люди.Values.Where(GodotObject.IsInstanceValid))
        {
            ф.Держать(руки, new Дом.Экран.Движение(Дом.Экран.Анимация.Idle));
            n++;
        }
        return n;
    }

    /// <summary>Сколько фигур сейчас стоит в окнах (проба).</summary>
    public int Силуэтов_видно() => _силуэты.Values.Count(ф => GodotObject.IsInstanceValid(ф) && ф.Visible);

    /// <summary>Рамка стёкол квартиры на фасаде во двор (двор — за домом,
    /// по −Z, `Во_дворе`): окон во двор нет — null.</summary>
    private static Aabb? Стёкла_во_двор(MeshInstance3D стекло)
    {
        if (стекло.Mesh is not { } меш || меш.GetSurfaceCount() == 0)
            return null;
        var вершины = меш.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var т = стекло.GlobalTransform;
        var во_двор = вершины.Select(v => т * v).Where(v => v.Z < 0).ToList();
        if (во_двор.Count < 4)
            return null;
        float край = во_двор.Min(v => v.Z);
        var на_фасаде = во_двор.Where(v => v.Z < край + 0.15f).ToList();
        if (на_фасаде.Count < 4)
            return null;
        var р = new Aabb(на_фасаде[0], Vector3.Zero);
        foreach (var v in на_фасаде)
            р = р.Expand(v);
        return р;
    }

    private MeshInstance3D? Силуэт_в(MeshInstance3D стекло, bool во_двор = false)
    {
        if ((во_двор ? Стёкла_во_двор(стекло) : Стёкла_фасада(стекло)) is not Aabb р || р.Size.Y < 0.5f)
            return null;
        if (!ResourceLoader.Exists("res://модели/квартира/силуэт.png"))
            return null;
        _силуэт_мат ??= new StandardMaterial3D
        {
            AlbedoTexture = GD.Load<Texture2D>("res://модели/квартира/силуэт.png"),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Back,
        };
        bool вдоль_x = р.Size.X >= р.Size.Z;
        float знак = вдоль_x ? (Mathf.Sign(р.GetCenter().Z) is 0 ? 1 : Mathf.Sign(р.GetCenter().Z))
                             : (Mathf.Sign(р.GetCenter().X) is 0 ? 1 : Mathf.Sign(р.GetCenter().X));
        var наружу = вдоль_x ? new Vector3(0, 0, знак) : new Vector3(знак, 0, 0);
        var вдоль = вдоль_x ? Vector3.Right : Vector3.Back;
        float начало = вдоль_x ? р.Position.X : р.Position.Z;
        var лицо = р.GetCenter() + наружу * ((вдоль_x ? р.Size.Z : р.Size.X) / 2 + 0.012f);
        float высота = р.Size.Y * 0.96f;
        // в первое окно фасада, ближе к середине его
        var где = лицо + вдоль * (начало + 0.6f - (вдоль_x ? лицо.X : лицо.Z))
                  + Vector3.Up * (р.Position.Y + высота / 2 - лицо.Y);
        float рыск = вдоль_x ? (знак > 0 ? 0 : 180) : (знак > 0 ? 90 : -90);
        var ф = new MeshInstance3D
        {
            Name = "силуэт_в_окне",
            Mesh = new QuadMesh { Size = new Vector2(высота / 1.5f, высота) },
            Position = где,
            RotationDegrees = new Vector3(0, рыск, 0),
            MaterialOverride = _силуэт_мат,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        AddChild(ф);
        return ф;
    }
}
