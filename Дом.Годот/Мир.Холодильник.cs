// Холодильник на кухне (план ночи 02.12.2026, блок 29): «Саратов» — эмаль, рычаг,
// решётка сзади — гудит, пока в квартире есть ток. Свет пропал — гул смолкает.
// В ближней однушке под окном кухни стоит низкий, в дальней двушке — у стены
// к санузлу — в рост (24.12, автор: «выглядит не важно, переделай модель»):
// `модели/кухня/FridgeLow.glb`, `Fridge.glb` (`конвейер/кладовая_кодом.py`) — полость
// с морозилкой и решётками, дверца своим узлом на петле, в ней полки.
//
// Внутри — то, что там лежит: в прологе по сценарию — по его ходу
// (`Сценарий.Запас_холодильника`: утром полпалки колбасы и три яйца, после яичницы —
// четверть палки, после магазина ещё целая, яйца, газировка), дальше — скоропортящееся героя
// (`ВидЕды.холод`, `Еда_в_холодильнике`): на полке припасов его больше нет.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    // в углу кухни, спиной к стене санузла (лицо 3.42); от боковой стены — на толщину дверцы с ручкой: распахнутая
    // стоит вдоль неё, а не в ней (F2 31.12, № 9)
    private const float ХОЛОДИЛЬНИК_LX = 0.35f, ХОЛОДИЛЬНИК_Z = 3.42f + 0.3f;

    private AudioStreamPlayer3D? _гул_холодильника;
    private Node3D? _дверца_петля, _нутро, _запас_утро, _запас_остаток, _запас_покупки, _запас_свой;
    private OmniLight3D? _лампочка_холодильника;
    private float _дверца_знак = 1f;
    private Tween? _дверца_ход;
    private bool _холодильник_ток = true;

    /// <summary>Середина лица холодильника (к комнате) — пробе: встать перед ним.</summary>
    public Vector3? Холодильник_лицо => _нутро is { } н && IsInstanceValid(н) ? н.GlobalPosition + new Vector3(0, 0.45f, 0.3f) : null;

    /// <summary>Что видно в холодильнике: «утро», «покупки» или «пусто» — пробе.</summary>
    public string Запас_виден => _запас_утро is { Visible: true } ? "утро"
        : _запас_остаток is { Visible: true } ? (_запас_покупки is { Visible: true } ? "покупки и остаток" : "остаток") : _запас_покупки is { Visible: true } ? "покупки"
        : _запас_свой is { Visible: true } з && з.GetChildCount() > 0 ? $"своё ({з.GetChildCount()})" : "пусто";

    /// <summary>Насколько распахнута дверца, градусов — пробе и сторожам.</summary>
    public float Дверца_холодильника => _дверца_петля is { } п && IsInstanceValid(п) ? Mathf.Abs(Mathf.RadToDeg(п.Rotation.Y)) : 0f;

    /// <summary>Дверца распахивается на <see cref="ДВЕРЦА_ГРАДУСОВ"/> за 0.35 с, держится
    /// <paramref name="секунд"/> и закрывается; внутри лампочка — если в доме ток.</summary>
    public const float ДВЕРЦА_ГРАДУСОВ = 86f;

    /// <summary>Холодильник под прицелом: открыть, взять, убрать (`ДомУзел.Холодильник.cs`).</summary>
    public Предмет? Холодильник_предмет { get; private set; }

    public const float ВЫСОКИЙ = 1.32f;

    // верх решёток в полости — `ПОЛКИ` конвейера
    private static readonly float[] РЕШЁТКИ_ВЫСОКОГО = { 0.42f, 0.66f, 0.88f };

    private void Холодильник(float с, float y)
    {
        _гул_холодильника = null;
        Холодильник_предмет = null;
        _дверца_петля = _нутро = _запас_утро = _запас_покупки = _запас_свой = null;
        const float рост = ВЫСОКИЙ;
        var (lx, z) = По_автору("холодильник", ХОЛОДИЛЬНИК_LX, ХОЛОДИЛЬНИК_Z);   // `Мир.Расстановка.cs`
        var место = Точка(с, lx, y, z);
        // твёрдость — корпусом с дверцей, без ручки
        var тело = Коробка(Материал(new Color("#e9e4d6"), 0.35f), new Vector3(0.52f, рост, 0.56f), место + new Vector3(0, рост / 2, 0));
        тело.Name = "холодильник";
        Холодильник_предмет = Предмет.Вокруг(this, new Aabb(место + new Vector3(-0.26f, 0, -0.28f), new Vector3(0.52f, рост, 0.56f)),
                                             0.05f, "холодильник_дверца");
        const string файл = "Fridge";
        if (Мебель_в_мир(файл, null, место, 0, твёрдо: false, папка: КУХНЯ) is null)
            return;                                                 // нет модели — остаётся эмалевый короб
        foreach (var к in тело.GetChildren().OfType<MeshInstance3D>())
            к.Visible = false;
        var сцена = (Node3D)_последняя_мебель!.GetChild(0).GetChild(0);
        сцена.Position = Vector3.Zero;                               // ноль модели — середина низа корпуса, а не рамки
        // петля — с той стороны, где нет ручки: сторона дома зеркалит
        _дверца_знак = с;
        if (сцена.FindChild(файл + (с > 0 ? "DoorR" : "DoorL"), true, false) is Node3D чужая)
            чужая.Visible = false;
        _дверца_петля = сцена.FindChild(файл + (с > 0 ? "DoorL" : "DoorR"), true, false) as Node3D;
        _нутро = new Node3D { Name = "нутро_саратова", Position = место, Visible = false };
        AddChild(_нутро);
        float верхняя = РЕШЁТКИ_ВЫСОКОГО[^1];
        // утро: полпалки колбасы и три яйца на верхней полке (мысль пролога)
        _запас_утро = new Node3D { Name = "запас_утро" };
        _нутро.AddChild(_запас_утро);
        Колбасу_в(_запас_утро, "half", new Vector3(-0.1f * с, верхняя, 0.08f), 20f);
        var скорлупа = Материал(new Color("#efe0c8"), 0.5f);
        for (int i = 0; i < 3; i++)
            _запас_утро.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.021f, Height = 0.052f, RadialSegments = 12, Rings = 8 },
                MaterialOverride = скорлупа,
                Position = new Vector3((0.05f + 0.055f * i) * с, верхняя + 0.022f, 0.13f - 0.03f * (i % 2)),
                RotationDegrees = new Vector3(80, 35 * i, 0),
            });
        // после яичницы: полпалки без четверти; после магазина лежит за новой
        _запас_остаток = new Node3D { Name = "запас_остаток", Visible = false };
        _нутро.AddChild(_запас_остаток);
        Колбасу_в(_запас_остаток, "quarter", new Vector3(-0.14f * с, верхняя, 0.05f), 15f);
        // после магазина: колбаса и десяток яиц наверху, газировка — ниже
        _запас_покупки = new Node3D { Name = "запас_покупки", Visible = false };
        _нутро.AddChild(_запас_покупки);
        Положить_в("колбаса", _запас_покупки, new Vector3(-0.1f * с, верхняя, 0.13f), 10f);
        Положить_в("яйца", _запас_покупки, new Vector3(0.08f * с, верхняя, 0.02f), 90f);
        Положить_в("газировка", _запас_покупки, new Vector3(-0.12f * с, РЕШЁТКИ_ВЫСОКОГО[0], 0.02f), 0f);
        _запас_свой = new Node3D { Name = "запас_свой", Visible = false };
        _нутро.AddChild(_запас_свой);
        _лампочка_холодильника = new OmniLight3D
        {
            Name = "лампочка_саратова", Position = new Vector3(0.12f, верхняя + 0.16f, 0.12f), Visible = false,
            OmniRange = 1.1f, LightEnergy = 0.6f, LightColor = new Color("#fff4dc"),
        };
        _нутро.AddChild(_лампочка_холодильника);
        _гул_холодильника = Звуки.Точка(this, "холодильник", место + new Vector3(0, 0.5f, 0),
                                       громкость: -22f, размер: 0.8f, дальше_не: 7f, петля: true);
    }

    /// <summary>Товар моделью — внутрь, на решётку.</summary>
    private void Положить_в(string товар, Node3D куда, Vector3 где, float рыск)
    {
        var вещь = Модель_товара(товар);
        вещь.Position = где;
        вещь.RotationDegrees = new Vector3(0, рыск, 0);
        куда.AddChild(вещь);
    }

    /// <summary>Початая палка колбасы — той же толщины, что целая: «three», «half», «quarter».</summary>
    private static void Колбасу_в(Node3D куда, string часть, Vector3 где, float рыск)
    {
        var (путь, целый, размер, _, _, _) = ЕДА_КОДОМ.First(е => е.путь.EndsWith("/sausage.fbx", StringComparison.Ordinal));
        if (МоделиАвтора.Меш(путь, часть + " fresh") is not { } н)
            return;
        var вещь = new Node3D { Position = где, RotationDegrees = new Vector3(0, рыск, 0) };
        вещь.AddChild(МоделиАвтора.Узел(н, размер, МоделиАвтора.Меш(путь, целый)?.рамка));
        куда.AddChild(вещь);
    }

    /// <summary>
    /// Что герой положил в холодильник — на решётках: по два спереди, потом по два за ними, сверху
    /// вниз; больше — не видно, но на экране холодильника оно есть. Те же вещи —
    /// узлы те же.
    /// </summary>
    public void Еда_в_холодильнике(IReadOnlyList<(string модель, IReadOnlyList<string> меши)> вещи)
    {
        if (_запас_свой is not { } полки || !IsInstanceValid(полки))
            return;
        if (_в_холоде is { } была && Та_же_еда(была, вещи) && _в_холоде_где == полки)
            return;
        _в_холоде = вещи.Select(в => (в.модель, (IReadOnlyList<string>)в.меши.ToArray())).ToList();
        _в_холоде_где = полки;
        foreach (var н in полки.GetChildren())
        {
            полки.RemoveChild(н);
            н.QueueFree();
        }
        var решётки = РЕШЁТКИ_ВЫСОКОГО.Reverse().ToArray();
        for (int i = 0; i < Math.Min(вещи.Count, решётки.Length * 4); i++)
        {
            var (модель, меши) = вещи[i];
            if (МоделиАвтора.Первый(модель, меши) is not { } н)
                continue;
            var е = ЕДА.Concat(ЕДА_КОДОМ).FirstOrDefault(е_ => е_.путь == модель);
            const float просвет = 0.20f;                 // между решётками 0.22 м: больше — ужать
            float размер = е.размер > 0 ? е.размер : 0.22f;
            // початое меряют по целому: огрызок палки — короткий, а не толстый
            var целая = е.меш is null ? null : МоделиАвтора.Меш(модель, е.меш)?.рамка;
            var р = целая ?? н.рамка;
            float больше = Math.Max(р.Size.X, Math.Max(р.Size.Y, р.Size.Z));
            float высота = больше > 1e-6f ? размер * р.Size.Z / больше : размер;
            размер = Math.Min(размер * Math.Min(1f, просвет / Math.Max(высота, 0.01f)), 0.26f);
            var узел = МоделиАвтора.Узел(н, размер, целая);
            int ряд = i / 2 % решётки.Length;
            bool спереди = i / 2 < решётки.Length;
            узел.Position = new Vector3(i % 2 == 0 ? -0.105f : 0.105f, решётки[ряд], спереди ? 0.09f : -0.10f);
            полки.AddChild(узел);
        }
        На_свой_свет(полки);
    }

    private List<(string модель, IReadOnlyList<string> меши)>? _в_холоде;
    private Node3D? _в_холоде_где;

    /// <summary>Открыть дверцу холодильника (пролог: «открыть холодильник», «убрать
    /// в холодильник») на <paramref name="секунд"/> и закрыть; лампочка горит, если ток;
    /// внутри — <paramref name="запас"/>: «утро», «остаток», «покупки», «после ужина» или «своё».</summary>
    public void Холодильник_открыть(string запас = "утро", float секунд = 3.5f)
    {
        if (_дверца_петля is not { } петля || !IsInstanceValid(петля) || _нутро is null)
            return;
        _дверца_ход?.Kill();
        _нутро.Visible = true;
        if (_запас_утро is { } у)
            у.Visible = запас == "утро";
        if (_запас_остаток is { } ос)
            ос.Visible = запас is "остаток" or "покупки";
        if (_запас_покупки is { } пк)
            пк.Visible = запас is "покупки" or "после ужина";
        if (_запас_свой is { } св)
            св.Visible = запас == "своё";
        if (_лампочка_холодильника is { } л)
            л.Visible = _холодильник_ток;
        float открыта = -_дверца_знак * Mathf.DegToRad(ДВЕРЦА_ГРАДУСОВ);
        if (Mathf.Abs(петля.Rotation.Y) < 0.05f)
            Звуки.Сыграть(this, "чпок", -12f, 0f, 0.05f);                // отлипла от уплотнителя
        _дверца_ход = CreateTween();
        _дверца_ход.TweenProperty(петля, "rotation:y", открыта, 0.35f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        _дверца_ход.TweenInterval(секунд);
        _дверца_ход.TweenProperty(петля, "rotation:y", 0f, 0.4f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        _дверца_ход.TweenCallback(Callable.From(() =>
        {
            if (_нутро is { } н && IsInstanceValid(н))
                н.Visible = false;
            Звуки.Сыграть(this, "дверь_закрыть", -22f, 0f, 0.05f);     // глухо прихлопнулась
        }));
    }

    /// <summary>Есть ток — гудит, нет — молчит.</summary>
    private void Холодильник_ток(bool свет)
    {
        _холодильник_ток = свет;
        if (_гул_холодильника is null || !IsInstanceValid(_гул_холодильника))
            return;
        if (свет && !_гул_холодильника.Playing)
            _гул_холодильника.Play();
        else if (!свет && _гул_холодильника.Playing)
            _гул_холодильника.Stop();
    }
}
