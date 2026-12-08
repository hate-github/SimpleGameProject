// Газовая плита на кухне своей квартиры (план ночи 05.12, п. 3; автор 04.12:
// «сделал плиту на кухне не как просто сковородку, а как газовую конфорку
// с духовкой»). Модель — кодом в Blender (`конвейер/плита_кодом.py` →
// `модели/кухня/GasStove.glb`): четыре конфорки с рассекателями, решётки,
// ручки кранов, духовка с дверцей на петле внизу, газ сзади. Стоит в ближней
// однушке (своя кв.11) в углу кухни: у стены к комнате, слева от проёма,
// задом к стене — между корпусом и стеной идёт труба. Плитки на табурете
// на месте печи там больше нет (`Плитка_и_сковорода`); сковорода — на передней
// правой конфорке, пока буржуйки нет. Дальняя двушка — как была: плитка.
//
// Что горит — решает узел (`ДомУзел.Плита.cs`): `Плита_зажечь(конфорка,
// секунд)`. Мир только показывает: синее пламя кольцом из прорезей
// рассекателя, ручка повёрнута, поджиг и ровный гул газа точкой у плиты
// (звуки кодом «поджиг», «газ»). Дверца духовки — `Плита_духовка`, ходом.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string КУХНЯ = "res://модели/кухня/";
    // место в осях заготовки ближней: по lx — у стены прихожей (лицо 2.26)
    // с зазором; лицо стены к комнате — z −3.763; корпус отстоит от неё
    // на трубу газа с краном (сзади на 4.8 см)
    public const float ПЛИТА_LX = 2.55f, ПЛИТА_СТЕНА_Z = -3.763f, ПЛИТА_ОТ_СТЕНЫ = 0.055f;
    // корпус в осях модели (Godot): ширина, высота с бортиком, глубина;
    // середина корпуса — ноль модели по X и Z, зад — −Z (`плита_кодом.py`)
    public static readonly Vector3 ПЛИТА_КОРПУС = new(0.5f, 0.96f, 0.56f);
    // конфорки в осях модели — `КОНФОРКИ` конвейера (x, −y Blender, радиус
    // рассекателя): задняя левая, передняя левая, передняя правая, задняя
    // правая — в том же порядке, что ручки Knob0…Knob3
    public static readonly (float x, float z, float r)[] КОНФОРКИ =
        { (-0.115f, -0.12f, 0.045f), (-0.115f, 0.11f, 0.036f), (0.115f, 0.11f, 0.045f), (0.115f, -0.12f, 0.052f) };
    public const float ПРОРЕЗИ_Y = 0.879f, РЕШЁТКА_Y = 0.906f;
    public const int ПРОРЕЗЕЙ = 12;
    public const int СКОВОРОДА_НА = 2;                // передняя правая
    // ручка сковороды: +X модели повёрнут на рыск — вперёд (−Z мира) и наружу (−X)
    public const float СКОВОРОДА_РЫСК = 105f, СКОВОРОДА_ЧАША = 0.085f;
    public const float РУЧКА_ОТКРЫТ = 90f;            // ручка крана: риска вверх — закрыт, влево — газ
    public const float ДУХОВКА_ОТКРЫТА = 80f;         // дверца откинута на себя
    private const float ПЛАМЯ_НАРАСТАЕТ = 5f, РУЧКА_ХОД = 6f, ДВЕРЦА_ХОД = 2.2f;

    /// <summary>Плита под прицелом — подсказку и колесо ставит узел. Нет — в этой
    /// квартире плиты нет (дальняя, или нет файла модели).</summary>
    public Предмет? Плита_предмет { get; private set; }

    private Node3D? _плита_сцена;                    // корень модели — в его осях пламя
    private Transform3D _плита_в_мир;                // оси модели → оси мира
    private readonly Node3D?[] _пламя = new Node3D?[4];
    private readonly Node3D?[] _ручки = new Node3D?[5];
    private Node3D? _дверца;
    private readonly double[] _горит_до = new double[4];
    private readonly float[] _уровень = new float[4];
    private float _дверца_угол, _дверца_цель;
    private OmniLight3D? _свет_плиты;
    private AudioStreamPlayer3D? _гул_газа, _поджиг;

    /// <summary>Будет ли в этой квартире газовая плита (тогда плитки на месте печи нет).</summary>
    private static bool Плита_будет(bool дальняя)
        => !дальняя && ResourceLoader.Exists(КУХНЯ + "GasStove.glb");

    private void Газовая_плита(float с, float y, bool дальняя)
    {
        Плита_предмет = null;
        _плита_сцена = null;
        _дверца = null;
        _свет_плиты = null;
        _гул_газа = _поджиг = null;
        System.Array.Clear(_пламя);
        System.Array.Clear(_ручки);
        System.Array.Clear(_горит_до);
        System.Array.Clear(_уровень);
        _дверца_угол = _дверца_цель = 0f;
        if (!Плита_будет(дальняя))
            return;
        // зад корпуса — у стены с зазором под трубу; лицом в кухню (−Z мира):
        // лицо модели — её +Z, поворот 180°; сторона дома зеркалит только X
        // автор сдвинул или повернул плиту (`Мир.Расстановка.cs`) — его место
        // и рыск, зеркально стороне; без файла — у стены, лицом в кухню
        var по_автору = _расстановка.Где(_расстановка_дальняя, "плита");
        var где = по_автору is { } р ? Точка(с, р.lx, y, р.z)
                : Точка(с, ПЛИТА_LX, y, ПЛИТА_СТЕНА_Z - ПЛИТА_ОТ_СТЕНЫ - ПЛИТА_КОРПУС.Z / 2);
        float рыск_плиты = по_автору is { } р2 ? с * р2.рыск : 180f;
        if (Мебель_в_мир("GasStove", null, где, рыск_плиты, твёрдо: false, папка: КУХНЯ) is not { } рамка)
            return;
        var опора = _последняя_мебель!;
        var держатель = (Node3D)опора.GetChild(0);
        var сцена = (Node3D)держатель.GetChild(0);
        // `Мебель_в_мир` ставит середину рамки — а рамку тянут ручка дверцы
        // спереди и труба сзади; ставим середину корпуса (ноль модели)
        сцена.Position = new Vector3(0, -рамка.Position.Y, 0);
        _плита_сцена = сцена;
        _плита_в_мир = опора.Transform * держатель.Transform * сцена.Transform;
        // твёрдость — корпусом, без трубы и ручки дверцы
        var тело = new StaticBody3D { CollisionLayer = Хранилище.СЛОЙ_МЕБЕЛИ, Position = new Vector3(0, ПЛИТА_КОРПУС.Y / 2, 0) };
        тело.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = ПЛИТА_КОРПУС } });
        Поверхность.Пометить(тело, Поверхность.ДЕРЕВО);
        опора.AddChild(тело);

        _дверца = сцена.FindChild("OvenDoor", true, false) as Node3D;
        for (int i = 0; i < _ручки.Length; i++)
            _ручки[i] = сцена.FindChild("Knob" + i, true, false) as Node3D;
        var синий = Пламя_материал(new Color(0.22f, 0.42f, 1.0f, 0.85f));
        var светлый = Пламя_материал(new Color(0.55f, 0.78f, 1.0f, 0.7f));
        for (int i = 0; i < КОНФОРКИ.Length; i++)
            _пламя[i] = Пламя(сцена, i, синий, светлый);
        _свет_плиты = new OmniLight3D
        {
            Name = "свет_плиты",
            Position = new Vector3(0, ПРОРЕЗИ_Y + 0.08f, 0),
            LightColor = new Color(0.45f, 0.6f, 1.0f),
            LightEnergy = 0f,
            OmniRange = 1.2f,
            Visible = false,
        };
        сцена.AddChild(_свет_плиты);

        // область под прицелом — весь корпус и чуть над конфорками
        var низ = _плита_в_мир * new Vector3(-ПЛИТА_КОРПУС.X / 2, 0, -ПЛИТА_КОРПУС.Z / 2);
        var верх = _плита_в_мир * new Vector3(ПЛИТА_КОРПУС.X / 2, ПЛИТА_КОРПУС.Y, ПЛИТА_КОРПУС.Z / 2);
        var от = new Vector3(Mathf.Min(низ.X, верх.X), низ.Y, Mathf.Min(низ.Z, верх.Z));
        var до = new Vector3(Mathf.Max(низ.X, верх.X), верх.Y, Mathf.Max(низ.Z, верх.Z));
        Плита_предмет = Предмет.Вокруг(this, new Aabb(от, до - от), 0.08f, "плита");

        var над = Плита_конфорка_где(0) with { X = где.X, Z = где.Z };
        _гул_газа = Звуки.Точка(this, "газ", над, громкость: -20f, размер: 0.8f, дальше_не: 7f, петля: true);
        _поджиг = Звуки.Точка(this, "поджиг", над, громкость: -12f, размер: 0.9f, дальше_не: 9f);

        // сковорода — на передней правой конфорке, ручкой вперёд и наружу,
        // пока буржуйки нет (есть — она на буржуйке, `Плитка_и_сковорода`).
        // Модель сковороды: чаша в −X от середины рамки на 0.085, ручка в +X;
        // `Мебель_в_мир` ставит середину рамки — сдвигаем, чтобы на конфорке
        // была чаша
        var рыск = Mathf.DegToRad(СКОВОРОДА_РЫСК);
        var ручкой = new Vector3(Mathf.Cos(рыск), 0, -Mathf.Sin(рыск));
        if (Мебель_в_мир("pan", null, Плита_конфорка_где(СКОВОРОДА_НА) + ручкой * СКОВОРОДА_ЧАША,
                         СКОВОРОДА_РЫСК, твёрдо: false) is not null)
            _построено.Add((_последняя_мебель!, к => !к.печь));
    }

    private static StandardMaterial3D Пламя_материал(Color цвет) => new()
    {
        AlbedoColor = цвет,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        NoDepthTest = false,
    };

    /// <summary>Пламя конфорки — кольцо язычков из прорезей рассекателя:
    /// синий наружу и вверх, светлее и короче — внутри; в осях модели.</summary>
    private static Node3D Пламя(Node3D сцена, int i, Material синий, Material светлый)
    {
        var (x, z, r) = КОНФОРКИ[i];
        var кольцо = new Node3D { Name = $"пламя{i}", Position = new Vector3(x, ПРОРЕЗИ_Y, z), Visible = false };
        сцена.AddChild(кольцо);
        var язык = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.0055f, Height = 0.024f, RadialSegments = 6, Rings = 1 };
        var сердце = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.004f, Height = 0.011f, RadialSegments = 6, Rings = 1 };
        const float НАКЛОН = 0.85f;                    // от отвеса наружу, рад
        for (int k = 0; k < ПРОРЕЗЕЙ; k++)
        {
            // прорезь в Blender — (r·cos a, r·sin a); в Godot (x, −y) → наружу (cos a, 0, −sin a),
            // это ось +X опоры, повёрнутой на a вокруг Y
            float a = Mathf.Tau * k / ПРОРЕЗЕЙ;
            var опора = new Node3D { Rotation = new Vector3(0, a, 0) };
            кольцо.AddChild(опора);
            foreach (var (меш, мат, h) in new[] { (язык, синий, 0.024f), (сердце, светлый, 0.011f) })
                опора.AddChild(new MeshInstance3D
                {
                    Mesh = меш,
                    MaterialOverride = мат,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Rotation = new Vector3(0, 0, -НАКЛОН),
                    Position = new Vector3(r + 0.002f + h / 2 * Mathf.Sin(НАКЛОН), h / 2 * Mathf.Cos(НАКЛОН), 0),
                });
        }
        return кольцо;
    }

    /// <summary>Где конфорка в осях мира (над решёткой — там стоит посуда).</summary>
    public Vector3 Плита_конфорка_где(int i)
        => _плита_в_мир * new Vector3(КОНФОРКИ[i].x, РЕШЁТКА_Y, КОНФОРКИ[i].z);

    /// <summary>Герой у плиты: на кухне (по ту сторону стены к комнате), на этаже
    /// плиты, ближе 1.6 м по полу — печь в комнате за стеной не в счёт.</summary>
    public bool Плита_рядом(Vector3 герой)
    {
        if (!Плита_есть)
            return false;
        var г = _плита_в_мир.Origin;
        return Mathf.Abs(герой.Y - г.Y) < 2.2f && герой.Z < ПЛИТА_СТЕНА_Z
               && new Vector2(герой.X - г.X, герой.Z - г.Z).Length() < 1.6f;
    }

    /// <summary>Есть ли газовая плита в этой квартире.</summary>
    public bool Плита_есть => _плита_сцена is not null && IsInstanceValid(_плита_сцена);

    /// <summary>Зажечь конфорку на столько секунд (продлевает горящую). Первая
    /// зажжённая — поджиг: шипение, чирк, хлопок; дальше гул, пока горит хоть одна.</summary>
    public void Плита_зажечь(int i, double секунд)
    {
        if (!Плита_есть || i < 0 || i >= _горит_до.Length)
            return;
        double сейчас = Time.GetTicksMsec() / 1000.0;
        bool горела = _горит_до[i] > сейчас;
        _горит_до[i] = System.Math.Max(_горит_до[i], сейчас + секунд);
        if (!горела && _поджиг is not null && IsInstanceValid(_поджиг))
            _поджиг.Play();
    }

    /// <summary>Погасить все конфорки.</summary>
    public void Плита_погасить() => System.Array.Clear(_горит_до);

    /// <summary>Горит ли конфорка сейчас (проба и слова).</summary>
    public bool Плита_горит(int i) => Плита_есть && i >= 0 && i < _горит_до.Length && _горит_до[i] > Time.GetTicksMsec() / 1000.0;

    /// <summary>Открыть или закрыть духовку — дверца идёт ходом.</summary>
    public void Плита_духовка(bool открыть)
    {
        if (!Плита_есть)
            return;
        _дверца_цель = открыть ? ДУХОВКА_ОТКРЫТА : 0f;
        Звуки.Сыграть(this, "стук_металл", открыть ? -24f : -18f, 0.6f);
    }

    /// <summary>Открыта ли духовка (или открывается).</summary>
    public bool Плита_духовка_открыта => _дверца_цель > 0f;

    /// <summary>Каждый кадр: пламя нарастает и гаснет, дрожит; ручки идут
    /// за пламенем; дверца — к цели; гул — пока горит хоть одна.</summary>
    public void Плита_кадр(double dt)
    {
        if (!Плита_есть)
            return;
        float д = (float)dt;
        double сейчас = Time.GetTicksMsec() / 1000.0;
        float всего = 0f;
        for (int i = 0; i < _уровень.Length; i++)
        {
            float цель = _горит_до[i] > сейчас ? 1f : 0f;
            _уровень[i] = Mathf.MoveToward(_уровень[i], цель, ПЛАМЯ_НАРАСТАЕТ * д);
            всего += _уровень[i];
            if (_пламя[i] is { } п && IsInstanceValid(п))
            {
                п.Visible = _уровень[i] > 0.01f;
                // дрожь пламени — двумя синусами с фазой от номера: вид, не исход
                float дрожь = 0.88f + 0.08f * Mathf.Sin((float)сейчас * 23f + i * 1.7f) + 0.05f * Mathf.Sin((float)сейчас * 41f + i * 0.9f);
                п.Scale = new Vector3(0.9f + 0.1f * _уровень[i], Mathf.Max(0.05f, _уровень[i] * дрожь), 0.9f + 0.1f * _уровень[i]);
            }
            if (_ручки[i] is { } р && IsInstanceValid(р))
            {
                float угол = Mathf.MoveToward(Mathf.RadToDeg(р.Rotation.Z), цель * РУЧКА_ОТКРЫТ, РУЧКА_ХОД * 60f * д);
                р.Rotation = р.Rotation with { Z = Mathf.DegToRad(угол) };
            }
        }
        if (_свет_плиты is { } св && IsInstanceValid(св))
        {
            св.Visible = всего > 0.01f;
            св.LightEnergy = 0.18f * всего * (0.92f + 0.08f * Mathf.Sin((float)сейчас * 31f));
        }
        if (_гул_газа is { } г && IsInstanceValid(г))
        {
            if (всего > 0.3f && !г.Playing)
                г.Play();
            else if (всего <= 0.3f && г.Playing)
                г.Stop();
        }
        if (_дверца is { } дв && IsInstanceValid(дв) && !Mathf.IsEqualApprox(_дверца_угол, _дверца_цель))
        {
            // ход замедляется к концу: дверцу кладут, а не роняют
            float шаг = ДВЕРЦА_ХОД * 60f * д * (0.35f + 0.65f * Mathf.Abs(_дверца_цель - _дверца_угол) / ДУХОВКА_ОТКРЫТА);
            _дверца_угол = Mathf.MoveToward(_дверца_угол, _дверца_цель, шаг);
            дв.Rotation = дв.Rotation with { X = Mathf.DegToRad(_дверца_угол) };
        }
    }

    /// <summary>Проба (песочница): точка мира перед лицом плиты в <paramref name="метров"/>
    /// от передней стенки (высота — пола плиты) и точка, на которую смотреть: на высоте
    /// <paramref name="высота"/> над полом, над серединой корпуса.</summary>
    public (Vector3 где, Vector3 смотреть) Плита_перед(float метров, float высота)
        => (_плита_в_мир * new Vector3(0, 0, ПЛИТА_КОРПУС.Z / 2 + метров),
            _плита_в_мир * new Vector3(0, высота, 0.05f));

    /// <summary>Проба (песочница): что видно у плиты — горят ли конфорки, углы ручек и дверцы.</summary>
    public string Плита_вид()
    {
        if (!Плита_есть)
            return "плиты нет";
        var ч = new System.Collections.Generic.List<string>();
        for (int i = 0; i < 4; i++)
            ч.Add($"к{i}: {(_пламя[i]?.Visible == true ? "горит" : "нет")} {_уровень[i]:0.00} ручка {(_ручки[i] is { } р ? Mathf.RadToDeg(р.Rotation.Z) : -1):0}°");
        ч.Add($"дверца {_дверца_угол:0}° → {_дверца_цель:0}°");
        ч.Add($"гул {(_гул_газа?.Playing == true ? "да" : "нет")}");
        var г = _плита_в_мир.Origin;
        ч.Add($"где ({г.X:0.###}, {г.Y:0.###}, {г.Z:0.###})");
        return string.Join("; ", ч);
    }
}
