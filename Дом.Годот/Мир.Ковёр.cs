// Ковёр на своих местах (24.12.2026, пересмотр мини-игр, 3.5): висит над кроватью;
// прибит к той же стене — видно шляпки гвоздей по краям; закрывает выбитое окно
// комнаты; сорван — лежит под ним. Где он, говорит дом (`Комната.ковёр`,
// `Дом.Ядро/Петля/Ковёр.cs`), мир только показывает. Выбитое окно — без стекла.
// Труба буржуйки выведена в ближнее к печи окно, под верх (`Дом.Экран/ТрубаПечи.cs`):
// печь у окна — коленом, стоит далеко — под потолком; `Мир.Дым.cs` ставит уличное
// колено туда же. Это окно комнаты и на нём ковёр — в нём дырка под трубу, повесили
// его раньше печи или позже — всё равно; окно другое — дырки нет.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const float ТРУБА_R = 0.06f;

    private (У_окна стена, float y, float ширина)? _окно_ковра;
    private readonly List<MeshInstance3D> _стёкла_окна = new();      // стёкла последнего поставленного окна
    private readonly List<MeshInstance3D> _стёкла_комнаты = new();
    private readonly List<MeshInstance3D> _доски_комнаты = new();
    private Node3D? _ковёр_окно, _ковёр_пол, _ковёр_гвозди, _ковёр_дырка;
    private bool _ковра_нет, _труба_есть, _труба_рядом;
    private float _печь_вдоль;                                       // печь от середины своего окна, вдоль стены
    private (У_окна стена, float y, float ширина)? _окно_трубы;
    private string _ковёр_где = "";

    /// <summary>Середина трубы в стекле своего окна и куда от неё улица — или null: окна нет.</summary>
    private (Vector3 где, Vector3 наружу)? _труба_окна;

    /// <summary>Труба выходит в то окно, на которое вешают ковёр: в нём нужна дырка.</summary>
    public bool Труба_сквозь_ковёр => _ковёр_дырка is not null && IsInstanceValid(_ковёр_дырка);

    private void Ковёр_сначала()
    {
        (_окно_ковра, _окно_трубы) = (null, null);
        _стёкла_окна.Clear();
        _стёкла_комнаты.Clear();
        _доски_комнаты.Clear();
        (_ковёр_окно, _ковёр_пол, _ковёр_гвозди, _ковёр_дырка) = (null, null, null, null);
        (_ковра_нет, _ковёр_где, _труба_окна) = (false, "", null);
        (_печь_старая, _печь_своя, _печь_кладовки, _дым_комнаты, Печь_кладовки) = (null, null, null, null, null);
        (_форточка, _снег_в_форточку) = (null, null);
    }

    /// <summary>Окно печи: где в нём труба. Шторы (<paramref name="место"/> — простенки) есть только у окна комнаты.</summary>
    private void Окно_трубы(У_окна стена, float y, float ширина, (float от, float до)? место)
    {
        _окно_трубы = (стена, y, ширина);
        var внутрь = (стена.Точка(1f, y, 0f) - стена.Точка(0f, y, 0f)).Normalized();
        // под верхом окна, с той стороны, где печь; стоит далеко — справа, если смотреть из комнаты (как
        // в сценке). И мимо шторы: где её полотнище заходит на стекло — ближе к середине или в другую створку
        var вдоль = (стена.Точка(0f, y, 1f) - стена.Точка(0f, y, 0f)).Normalized();
        int вправо = _труба_рядом ? (_печь_вдоль > 0 ? 1 : -1) : вдоль.Dot((-внутрь).Cross(Vector3.Up)) > 0 ? 1 : -1;
        const float ОТ_КРАЯ = Дом.Экран.ТрубаПечи.ОТ_КРАЯ;
        float От_шторы(int знак) => место is { } м ? знак * Край_полотна(знак, ширина, м) - ПОЛОТНО_ПОЛОВИНА - 0.14f : ширина / 2;
        int куда = _труба_рядом || От_шторы(вправо) >= ширина / 2 - ОТ_КРАЯ || От_шторы(вправо) >= От_шторы(-вправо) ? вправо : -вправо;
        _труба_окна = (стена.Точка(0f, y + Дом.Экран.ТрубаПечи.ВЫСОТА, куда * Mathf.Min(ширина / 2 - ОТ_КРАЯ, От_шторы(куда))), -внутрь);
    }

    /// <summary>Окно комнаты: ковёр на нём и под ним. Зовут сразу после `Окно` и `Окно_трубы`.</summary>
    private void Окно_под_ковёр(У_окна стена, float y, float ширина)
    {
        _окно_ковра = (стена, y, ширина);
        _стёкла_комнаты.AddRange(_стёкла_окна);
        _доски_комнаты.AddRange(_доски!.TakeLast(3));
        var внутрь = (стена.Точка(1f, y, 0f) - стена.Точка(0f, y, 0f)).Normalized();
        // на окне: шире и выше проёма, край — на стене
        float ш = ширина + 0.3f, высота = ПЕРЕМЫЧКА - ПОДОКОННИК + 0.16f;
        if (Ковёр_автора(ш, out float в) is not { } на_окне)
            return;
        var лицом = Basis.LookingAt(-внутрь, Vector3.Up);
        на_окне.Name = "ковёр_на_окне";
        на_окне.Transform = new Transform3D(лицом * Basis.FromScale(new Vector3(1, высота / в, 1)),
                                            стена.Точка(0.155f, y + (ПОДОКОННИК + ПЕРЕМЫЧКА) / 2, 0f));
        AddChild(на_окне);
        Гвозди_по_краю(на_окне, ш, в);
        _ковёр_окно = на_окне;

        Ковёр_с_дыркой(стена, внутрь, лицом);

        // сорван: лежит узором вверх под окном, криво
        if (Ковёр_автора(ш, out _) is { } на_полу)
        {
            на_полу.Name = "ковёр_на_полу";
            на_полу.Transform = new Transform3D(new Basis(Vector3.Up, 0.22f) * лицом * new Basis(Vector3.Right, -Mathf.Pi / 2),
                                                стена.Точка(1.0f, y + 0.012f, 0.1f));
            AddChild(на_полу);
            _ковёр_пол = на_полу;
        }
        Ковёр_показать();
    }

    /// <summary>Дырка в ковре на окне: тёмный обрез и нитки вокруг трубы. Труба в другом окне — её нет.</summary>
    private void Ковёр_с_дыркой(У_окна стена, Vector3 внутрь, Basis лицом)
    {
        if (_труба_окна is not { } труба || _окно_трубы is not { } о || !о.стена.Equals(стена))
            return;
        var дырка = new Node3D { Name = "дырка_под_трубу" };
        AddChild(дырка);
        дырка.Transform = new Transform3D(лицом, труба.где + внутрь * 0.168f);
        дырка.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = ТРУБА_R - 0.005f, OuterRadius = ТРУБА_R + 0.016f, Rings = 20, RingSegments = 6 },
            MaterialOverride = Материал(new Color("#140d0a"), 1f),
            RotationDegrees = new Vector3(90, 0, 0),
            Scale = new Vector3(1, 0.4f, 1),
        });
        var нитка = Материал(new Color("#5a1f1c"), 1f);
        for (int i = 0; i < 14; i++)
        {
            float а = i * Mathf.Tau / 14 + 0.17f * (i % 3), длина = 0.014f + 0.006f * (i * 5 % 4);
            дырка.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.004f, длина, 0.004f) },
                MaterialOverride = нитка,
                Position = new Vector3(Mathf.Cos(а), Mathf.Sin(а), 0) * (ТРУБА_R + 0.018f) + new Vector3(0, 0, 0.004f),
                RotationDegrees = new Vector3(0, 0, Mathf.RadToDeg(а) - 90 + 20 * (i % 3 - 1)),
            });
        }
        _ковёр_дырка = дырка;
    }

    /// <summary>Шляпки по краям листа (оси `Ковёр_автора`: X вдоль, Y вверх, +Z — лицо).</summary>
    private Node3D Гвозди_по_краю(Node3D ковёр, float ширина, float высота)
    {
        var все = new Node3D { Name = "гвозди" };
        var сталь = new StandardMaterial3D { AlbedoColor = new Color("#a3a7aa"), Metallic = 0.7f, Roughness = 0.4f };
        foreach (int бок in new[] { -1, 1 })
            foreach (float доля in new[] { -1f, 0f, 1f })
                все.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.009f, BottomRadius = 0.009f, Height = 0.005f, RadialSegments = 10 },
                    MaterialOverride = сталь,
                    Position = new Vector3(доля * (ширина / 2 - 0.05f), бок * (высота / 2 - 0.05f), 0.016f),
                    RotationDegrees = new Vector3(90, 0, 0),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
        ковёр.AddChild(все);
        return все;
    }

    /// <summary>Труба от буржуйки к окну: печь у окна — от её трубы вбок и в стекло; далеко — под потолком
    /// вдоль стен, вниз и в стекло. Зовут, когда стоят и печь, и окно; видна, пока есть печь.</summary>
    private void Труба_к_окну()
    {
        if (_труба_окна is not { } окно || _печь is null || _окно_трубы is not { } о)
            return;
        var модель = _печь.GetChildren().OfType<Node3D>().FirstOrDefault(н => н is not MeshInstance3D and not CollisionShape3D);
        if (модель is null)
            return;
        var от = _печь.Position + модель.Basis * new Vector3(Дом.Экран.ТрубаПечи.ОСЬ_X, 0, Дом.Экран.ТрубаПечи.ОСЬ_Z);
        float верх = о.y + ПОТОЛОК - 0.1f;
        от.Y = верх;
        var внутрь = -окно.наружу;
        var колено = окно.где + внутрь * 0.32f;
        var над = колено with { Y = верх };
        // сперва от печи к стене с окном, потом вдоль неё
        var угол = о.стена.вдоль_z ? new Vector3(над.X, верх, от.Z) : new Vector3(от.X, верх, над.Z);
        var труба = new Node3D { Name = "труба_печи" };
        AddChild(труба);
        var железо = Мат_трубы() ?? (_труба_мат ??= Материал(new Color("#2a2622"), 0.8f));
        var точки = new[] { от, угол, над, колено, окно.где };
        if (_труба_рядом)
        {
            от.Y = окно.где.Y;
            var у_стекла = о.стена.вдоль_z ? new Vector3(от.X, от.Y, окно.где.Z) : new Vector3(окно.где.X, от.Y, от.Z);
            точки = new[] { от, от, у_стекла, окно.где };       // дважды «от»: на повороте — шар колена
        }
        for (int i = 0; i + 1 < точки.Length; i++)
        {
            var д = точки[i + 1] - точки[i];
            if (д.Length() < 0.001f)
                continue;
            var ось = д.Normalized();
            труба.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = ТРУБА_R, BottomRadius = ТРУБА_R, Height = д.Length(), RadialSegments = 12 },
                MaterialOverride = железо,
                Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, ось)), (точки[i] + точки[i + 1]) / 2),
            });
            if (i > 0)
                труба.AddChild(new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = ТРУБА_R, Height = 2 * ТРУБА_R, RadialSegments = 12, Rings = 6 },
                    MaterialOverride = железо,
                    Position = точки[i],
                });
        }
        _построено.Add((труба, к => к.печь && к.печка?.труба != false));
    }

    /// <summary>Что стало с окном и ковром — на вопросе дома.</summary>
    private void Ковёр_дома(Дом.Экран.Комната к)
    {
        _ковёр_где = к.ковёр;
        foreach (var с in _стёкла_комнаты)
            if (IsInstanceValid(с))
                с.Visible = !к.окно_выбито;
        // доски — заплата на прочих проломах (стена, потолок) у окна комнаты; само выбитое
        // окно стоит открытым, пока не застеклят или не забьют ковром; на кухне окно цело
        foreach (var д in _доски ?? new List<MeshInstance3D>())
            if (IsInstanceValid(д))
                д.Visible = к.дыр > 0 && !к.окно_выбито && _доски_комнаты.Contains(д);
        _труба_есть = к.печь && к.печка?.труба != false;
        Ковёр_показать();
    }

    private void Ковёр_показать()
    {
        bool стена = !_ковра_нет && (_ковёр_где is "" or "стена");
        Видно(_ковёр, стена);
        Видно(_ковёр_гвозди, _ковёр_где == "стена");
        Видно(_ковёр_окно, !_ковра_нет && _ковёр_где == "окно");
        Видно(_ковёр_пол, !_ковра_нет && _ковёр_где == "сорван");
        Видно(_ковёр_дырка, !_ковра_нет && _ковёр_где == "окно" && _труба_есть);
        if (Ковёр_предмет is not null && IsInstanceValid(Ковёр_предмет))
            Ковёр_предмет.Активен = стена;

        static void Видно(Node3D? что, bool да)
        {
            if (что is not null && IsInstanceValid(что))
                что.Visible = да;
        }
    }

    /// <summary>Пробе: где ковёр, цело ли стекло, есть ли дырка и труба.</summary>
    public string Ковёр_пробе()
        => $"ковёр «{_ковёр_где}», стена {_ковёр?.Visible}, гвозди {_ковёр_гвозди?.Visible}, окно {_ковёр_окно?.Visible}, "
           + $"пол {_ковёр_пол?.Visible}, дырка {_ковёр_дырка?.Visible}, стёкол {_стёкла_комнаты.Count(с => с.Visible)} из {_стёкла_комнаты.Count}, "
           + $"досок {_доски_комнаты.Count(д => д.Visible)}, окно {_окно_ковра?.стена.Точка(0, _окно_ковра.Value.y, 0)}, труба {_труба_окна?.где}";
}
