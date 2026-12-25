// Ковёр на своих местах (24.12.2026, пересмотр мини-игр, 3.5): висит над кроватью;
// прибит к той же стене — видно шляпки гвоздей по краям; закрывает выбитое окно
// комнаты; сорван — лежит под ним. Где он, говорит дом (`Комната.ковёр`,
// `Дом.Ядро/Петля/Ковёр.cs`), мир только показывает. Выбитое окно — без стекла.
// Труба буржуйки выведена в то же окно, под верх: от трубы печи под потолком
// к окну и наружу (`Мир.Дым.cs` ставит уличное колено туда же); на окне ковёр —
// в нём дырка под неё, повесили его раньше печи или позже — всё равно.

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
    private bool _ковра_нет, _труба_есть;
    private string _ковёр_где = "";

    /// <summary>Середина трубы в стекле своего окна и куда от неё улица — или null: окна нет.</summary>
    private (Vector3 где, Vector3 наружу)? _труба_окна;

    private void Ковёр_сначала()
    {
        _окно_ковра = null;
        _стёкла_окна.Clear();
        _стёкла_комнаты.Clear();
        _доски_комнаты.Clear();
        (_ковёр_окно, _ковёр_пол, _ковёр_гвозди, _ковёр_дырка) = (null, null, null, null);
        (_ковра_нет, _ковёр_где, _труба_окна) = (false, "", null);
        (_печь_старая, _печь_своя, _печь_кладовки, _дым_комнаты, Печь_кладовки) = (null, null, null, null, null);
        (_форточка, _снег_в_форточку) = (null, null);
    }

    /// <summary>Окно комнаты: ковёр на нём и под ним, и место трубы. Зовут сразу после `Окно`.</summary>
    private void Окно_под_ковёр(У_окна стена, float y, float ширина, (float от, float до) место)
    {
        _окно_ковра = (стена, y, ширина);
        _стёкла_комнаты.AddRange(_стёкла_окна);
        _доски_комнаты.AddRange(_доски!.TakeLast(3));
        var внутрь = (стена.Точка(1f, y, 0f) - стена.Точка(0f, y, 0f)).Normalized();
        // под верхом окна, справа, если смотреть на него из комнаты (как в сценке), и мимо
        // шторы: где её полотнище заходит на стекло (спальня двушки) — в другую створку
        var вдоль = (стена.Точка(0f, y, 1f) - стена.Точка(0f, y, 0f)).Normalized();
        int вправо = вдоль.Dot((-внутрь).Cross(Vector3.Up)) > 0 ? 1 : -1;
        float От_шторы(int знак) => знак * Край_полотна(знак, ширина, место) - ПОЛОТНО_ПОЛОВИНА - 0.14f;
        int куда = От_шторы(вправо) >= ширина / 2 - 0.35f || От_шторы(вправо) >= От_шторы(-вправо) ? вправо : -вправо;
        _труба_окна = (стена.Точка(0f, y + ПЕРЕМЫЧКА - 0.24f, куда * Mathf.Min(ширина / 2 - 0.35f, От_шторы(куда))), -внутрь);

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

        // дырка: тёмный обрез и нитки вокруг трубы
        var дырка = new Node3D { Name = "дырка_под_трубу" };
        AddChild(дырка);
        дырка.Transform = new Transform3D(лицом, _труба_окна.Value.где + внутрь * 0.168f);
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

    /// <summary>Труба от буржуйки к окну: от её трубы под потолком — вдоль стен к окну,
    /// вниз и в стекло. Зовут, когда стоят и печь, и окно; видна, пока есть печь.</summary>
    private void Труба_к_окну()
    {
        if (_труба_окна is not { } окно || _печь is null || _окно_ковра is not { } о)
            return;
        // труба модели печи — в (0.12, −0.10) её осей (`конвейер/подъезд_модели.py`)
        var модель = _печь.GetChildren().OfType<Node3D>().FirstOrDefault(н => н is not MeshInstance3D and not CollisionShape3D);
        if (модель is null)
            return;
        var от = _печь.Position + модель.Basis * new Vector3(0.12f, 0, -0.10f);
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
        for (int i = 0; i + 1 < точки.Length; i++)
        {
            var д = точки[i + 1] - точки[i];
            if (д.Length() < 0.02f)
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
