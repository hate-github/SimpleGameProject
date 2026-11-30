// Следы на снегу (план ночи 30.11.2026, блок 35). Двор был нетронутым, сколько
// бы по нему ни ходили: к гаражу, к урнам, в проход за дом. Теперь каждый шаг
// по снегу — героя и соседей (`Герой`, `Сосед3D.Шаги_кадр`) — оставляет след
// под ногой, левой или правой; со временем его заносит: свежий — тёмный,
// потом бледнеет и пропадает. Видно, где ходили, — не кто (как в жизни).
//
// Следы — общая плоская сетка на три вещества по возрасту, без тел и без
// столкновений; держится не больше `СЛЕДОВ` штук.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Наступили на снег: где, куда смотрит идущий (рыск), какая нога.
    /// Зовут герой и соседи; слушает текущий мир.</summary>
    public static System.Action<Vector3, float, int>? Наступили;

    private const int СЛЕДОВ = 400;

    /// <summary>Двор за домом (снег под ногами): у соседей «не в секции» — это ещё
    /// и лавки с участком, где пол, а не снег.</summary>
    public static bool Во_дворе(Vector3 п) => п.Z < -5.5f && п.Z > -45f && Mathf.Abs(п.X) < 45f && п.Y < 1.5f;
    private const double СВЕЖИЙ = 60, ЗАНОСИТ = 180, ЗАНЕСЛО = 300;   // секунды

    private readonly Queue<(MeshInstance3D след, double когда)> _следы = new();
    private StandardMaterial3D[]? _след_мат;
    private QuadMesh? _след_меш;
    private double _часы_следов;
    private double _следы_проверены;

    /// <summary>Положить след под ногу.</summary>
    private void След(Vector3 где, float рыск, int нога)
    {
        if (!IsInsideTree())
            return;
        _след_меш ??= new QuadMesh { Size = new Vector2(0.11f, 0.27f) };
        _след_мат ??= new[]
        {
            Мат_следа(0.42f), Мат_следа(0.26f), Мат_следа(0.12f),
        };
        var вбок = new Vector3(Mathf.Cos(рыск), 0, -Mathf.Sin(рыск)) * (нога == 0 ? -0.1f : 0.1f);
        var след = new MeshInstance3D
        {
            Mesh = _след_меш,
            MaterialOverride = _след_мат[0],
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = где + вбок + new Vector3(0, 0.015f, 0),
            RotationDegrees = new Vector3(-90, Mathf.RadToDeg(рыск), 0),
            Name = "след",
        };
        AddChild(след);
        _следы.Enqueue((след, _часы_следов));
        while (_следы.Count > СЛЕДОВ)
        {
            var (старый, _) = _следы.Dequeue();
            if (IsInstanceValid(старый))
                старый.QueueFree();
        }
    }

    private static StandardMaterial3D Мат_следа(float сила) => new()
    {
        AlbedoColor = new Color(0.32f, 0.36f, 0.44f, сила),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        Roughness = 1f,
    };

    /// <summary>Заносит: раз в пару секунд следы стареют на ступень и пропадают.</summary>
    private void Следы_кадр(double delta)
    {
        _часы_следов += delta;
        if (_часы_следов - _следы_проверены < 2.0 || _след_мат is null)
            return;
        _следы_проверены = _часы_следов;
        while (_следы.Count > 0 && _часы_следов - _следы.Peek().когда > ЗАНЕСЛО)
        {
            var (старый, _) = _следы.Dequeue();
            if (IsInstanceValid(старый))
                старый.QueueFree();
        }
        foreach (var (след, когда) in _следы)
        {
            if (!IsInstanceValid(след))
                continue;
            double возраст = _часы_следов - когда;
            след.MaterialOverride = возраст < СВЕЖИЙ ? _след_мат[0] : возраст < ЗАНОСИТ ? _след_мат[1] : _след_мат[2];
        }
    }

    public override void _EnterTree() => Наступили = След;

    public override void _ExitTree()
    {
        if (Наступили == След)
            Наступили = null;
    }

    public override void _Process(double delta)
    {
        Следы_кадр(delta);
        Окна_кадр(delta);                // телевизор в окнах (`Мир.Окна.cs`)
        Качели_кадр(delta);              // ветер качает качели (`Мир.ДворМодели.cs`)
        Провода_кадр(delta);             // сквозняк — лампочки (`Мир.Подъезд.cs`)
    }

    /// <summary>Сколько следов на снегу (проба).</summary>
    public int Следов => _следы.Count;
}
