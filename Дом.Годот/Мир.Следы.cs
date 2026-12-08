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

    // Отпечаток в сугробе (вечер 02.12): полежал в снегу и встал сам — на снегу
    // остаётся вмятина в рост человека, мягкая по краям; заносит её, как следы.

    /// <summary>Встал из снега: где лежал, куда смотрел. Зовёт герой; слушает текущий мир.</summary>
    public static System.Action<Vector3, float>? Отлежали;

    private readonly Queue<(MeshInstance3D след, double когда)> _отпечатки = new();
    private StandardMaterial3D[]? _отпечаток_мат;
    private const float ОТПЕЧАТОК_ВПЕРЁД = 0.6f;   // лёг навзничь: глаза у места, тело — перед ними

    private void Отпечаток(Vector3 где, float рыск)
    {
        if (!IsInsideTree() || !Во_дворе(где))
            return;
        _отпечаток_мат ??= new[] { Мат_отпечатка(0.5f), Мат_отпечатка(0.3f), Мат_отпечатка(0.13f) };
        var вперёд = new Vector3(-Mathf.Sin(рыск), 0, -Mathf.Cos(рыск));
        var след = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(0.75f, 1.8f) },
            MaterialOverride = _отпечаток_мат[0],
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = где + вперёд * ОТПЕЧАТОК_ВПЕРЁД + new Vector3(0, 0.017f, 0),
            RotationDegrees = new Vector3(-90, Mathf.RadToDeg(рыск), 0),
            Name = "отпечаток",
        };
        AddChild(след);
        _отпечатки.Enqueue((след, _часы_следов));
        while (_отпечатки.Count > 12)
        {
            var (старый, _) = _отпечатки.Dequeue();
            if (IsInstanceValid(старый))
                старый.QueueFree();
        }
    }

    // вмятина в снегу: та же синеватая тень, что у следов, мягкая по краям
    private static StandardMaterial3D Мат_отпечатка(float сила) => new()
    {
        AlbedoColor = new Color(0.32f, 0.36f, 0.44f, сила),
        AlbedoTexture = Пятно(),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        Roughness = 1f,
    };

    /// <summary>Заносит отпечатки: раз в пару секунд (из `Следы_кадр`), сроки — следов.</summary>
    private void Отпечатки_кадр()
    {
        if (_отпечаток_мат is null)
            return;
        while (_отпечатки.Count > 0 && _часы_следов - _отпечатки.Peek().когда > ЗАНЕСЛО)
        {
            var (старый, _) = _отпечатки.Dequeue();
            if (IsInstanceValid(старый))
                старый.QueueFree();
        }
        foreach (var (след, когда) in _отпечатки)
        {
            if (!IsInstanceValid(след))
                continue;
            double возраст = _часы_следов - когда;
            след.MaterialOverride = возраст < СВЕЖИЙ ? _отпечаток_мат[0] : возраст < ЗАНОСИТ ? _отпечаток_мат[1] : _отпечаток_мат[2];
        }
    }

    // Надпись пальцем на снегу (вечер 02.12): лежит перед тем, кто писал, читается
    // оттуда, где он стоял; заносит теми же сроками, что следы.
    private readonly Queue<(Label3D надпись, double когда)> _надписи = new();

    public void Надпись_на_снегу(Vector3 где, float рыск, string текст)
    {
        if (!IsInsideTree() || !Во_дворе(где) || string.IsNullOrWhiteSpace(текст))
            return;
        var л = new Label3D
        {
            Text = текст,
            FontSize = 64,
            PixelSize = 0.004f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
            DoubleSided = false,
            Modulate = new Color(0.30f, 0.34f, 0.42f, 0.85f),
            OutlineSize = 0,
            Position = где + new Vector3(0, 0.02f, 0),
            RotationDegrees = new Vector3(-90, Mathf.RadToDeg(рыск), 0),
            Name = "надпись",
        };
        AddChild(л);
        _надписи.Enqueue((л, _часы_следов));
        while (_надписи.Count > 6)
        {
            var (старая, _) = _надписи.Dequeue();
            if (IsInstanceValid(старая))
                старая.QueueFree();
        }
    }

    /// <summary>Заносит надписи: раз в пару секунд (из `Следы_кадр`), сроки — следов.</summary>
    private void Надписи_кадр()
    {
        while (_надписи.Count > 0 && _часы_следов - _надписи.Peek().когда > ЗАНЕСЛО)
        {
            var (старая, _) = _надписи.Dequeue();
            if (IsInstanceValid(старая))
                старая.QueueFree();
        }
        foreach (var (л, когда) in _надписи)
        {
            if (!IsInstanceValid(л))
                continue;
            double возраст = _часы_следов - когда;
            л.Modulate = л.Modulate with { A = возраст < СВЕЖИЙ ? 0.85f : возраст < ЗАНОСИТ ? 0.5f : 0.2f };
        }
    }

    /// <summary>Сколько надписей на снегу и последняя (проба).</summary>
    public (int сколько, string? текст, Vector3? где) Надписи
        => _надписи.Count == 0 || !IsInstanceValid(_надписи.Last().надпись) ? (_надписи.Count, null, null)
         : (_надписи.Count, _надписи.Last().надпись.Text, _надписи.Last().надпись.GlobalPosition);

    /// <summary>Сколько отпечатков в снегу и где последний (проба).</summary>
    public (int сколько, Vector3? где) Отпечатки
        => (_отпечатки.Count, _отпечатки.Count == 0 || !IsInstanceValid(_отпечатки.Last().след) ? null : _отпечатки.Last().след.GlobalPosition);

    /// <summary>Заносит: раз в пару секунд следы стареют на ступень и пропадают.</summary>
    private void Следы_кадр(double delta)
    {
        _часы_следов += delta;
        if (_часы_следов - _следы_проверены < 2.0)
            return;
        _следы_проверены = _часы_следов;
        Мокрые_кадр();
        Отпечатки_кадр();
        Надписи_кадр();
        if (_след_мат is null)
            return;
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

    // Мокрые следы в подъезде (блок 45): кто вошёл со снега, тот несколько шагов
    // несёт его на подошвах — тёмные мокрые отпечатки на полу первого этажа,
    // которые сохнут за полторы минуты. Видно, что кто-то только что пришёл
    // с улицы, — не кто. На ступенях не ложатся: ходят там по пандусу,
    // и след повис бы в воздухе.

    /// <summary>Мокрый шаг по полу дома: где, рыск, нога. Зовут герой и соседи.</summary>
    public static System.Action<Vector3, float, int>? Наследили;

    /// <summary>Сколько шагов после снега подошвы ещё мокрые.</summary>
    public const int МОКРЫХ_ШАГОВ = 7;
    private const double МОКРЫЙ = 30, ПОДСЫХАЕТ = 60, ВЫСОХ = 90;   // секунды
    private readonly Queue<(MeshInstance3D след, double когда)> _мокрые = new();
    private StandardMaterial3D[]? _мокрый_мат;

    private void Мокрый_след(Vector3 где, float рыск, int нога)
    {
        if (!IsInsideTree() || !В_секции(где) || где.Y > 0.12f || где.Y < -0.12f)
            return;
        _след_меш ??= new QuadMesh { Size = new Vector2(0.11f, 0.27f) };
        _мокрый_мат ??= new[] { Мат_мокрого(0.55f), Мат_мокрого(0.32f), Мат_мокрого(0.14f) };
        var вбок = new Vector3(Mathf.Cos(рыск), 0, -Mathf.Sin(рыск)) * (нога == 0 ? -0.1f : 0.1f);
        var след = new MeshInstance3D
        {
            Mesh = _след_меш,
            MaterialOverride = _мокрый_мат[0],
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3(где.X, 0.006f, где.Z) + вбок,
            RotationDegrees = new Vector3(-90, Mathf.RadToDeg(рыск), 0),
            Name = "мокрый_след",
        };
        AddChild(след);
        _мокрые.Enqueue((след, _часы_следов));
        while (_мокрые.Count > 80)
        {
            var (старый, _) = _мокрые.Dequeue();
            if (IsInstanceValid(старый))
                старый.QueueFree();
        }
    }

    // тёмная вода на плитке: темнее и глянцевее пола
    private static StandardMaterial3D Мат_мокрого(float сила) => new()
    {
        AlbedoColor = new Color(0.10f, 0.09f, 0.08f, сила),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        Roughness = 0.15f,
    };

    /// <summary>Сохнут: раз в пару секунд (из `Следы_кадр`).</summary>
    private void Мокрые_кадр()
    {
        if (_мокрый_мат is null)
            return;
        while (_мокрые.Count > 0 && _часы_следов - _мокрые.Peek().когда > ВЫСОХ)
        {
            var (старый, _) = _мокрые.Dequeue();
            if (IsInstanceValid(старый))
                старый.QueueFree();
        }
        foreach (var (след, когда) in _мокрые)
        {
            if (!IsInstanceValid(след))
                continue;
            double возраст = _часы_следов - когда;
            след.MaterialOverride = возраст < МОКРЫЙ ? _мокрый_мат[0] : возраст < ПОДСЫХАЕТ ? _мокрый_мат[1] : _мокрый_мат[2];
        }
    }

    /// <summary>Сколько мокрых следов на полу (проба).</summary>
    public int Мокрых => _мокрые.Count;

    public override void _EnterTree()
    {
        Наступили = След;
        Наследили = Мокрый_след;
        Отлежали = Отпечаток;
    }

    public override void _ExitTree()
    {
        if (Наступили == След)
            Наступили = null;
        if (Наследили == Мокрый_след)
            Наследили = null;
        if (Отлежали == Отпечаток)
            Отлежали = null;
        Заготовки_вон();                 // фигуры вне дерева — сразу, без утечки на выходе
    }

    public override void _Process(double delta)
    {
        Следы_кадр(delta);
        Окна_кадр(delta);                // телевизор в окнах (`Мир.Окна.cs`)
        Силуэты_кадр(delta);             // человек в окне (`Мир.Силуэты.cs`)
        Эфир_кадр(delta);                // радио за дверями (`Мир.Эфир.cs`)
        Мигание_кадр(delta);             // свет гаснет — лампы мигают (`Мир.Мигание.cs`)
        Магазин_кадр(delta);             // трубка у ленты в магазине (`Мир.Магазин.cs`)
        Покупатели_кадр(delta);          // покупатели ходят по залу (`Мир.Покупатели.cs`)
        Качели_кадр(delta);              // ветер качает качели (`Мир.ДворМодели.cs`)
        Провода_кадр(delta);             // сквозняк — лампочки (`Мир.Подъезд.cs`)
        Створки_кадр(delta);             // двери соседей закрываются за вышедшим (`Мир.Створки.cs`)
        Гости_кадр(delta);               // постучал — впустили (`Мир.Гости.cs`)
        Заготовки_кадр();                // фигура соседа заранее, одна за кадр (`Мир.Заготовки.cs`)
        Прихожие_заранее_кадр();         // прихожая за дверью соседа заранее, в другой кадр (`Мир.Прихожая.cs`)
    }

    /// <summary>Сколько следов на снегу (проба).</summary>
    public int Следов => _следы.Count;
}
