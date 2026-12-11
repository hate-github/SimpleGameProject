// Холодильник на кухне (план ночи 02.12.2026, блок 29): маленький «Саратов»
// под окном кухни ближней однушки — эмаль, ручка, решётка сзади — и гудит,
// пока в квартире есть ток. Свет пропал — гул смолкает: ещё один звук того,
// что электричества больше нет. В дальней двушке — у стены к санузлу, сразу
// за дверью кухни (09.12.2026).
//
// Дверца на петле (ночь 11.12): в прологе «открыть холодильник» и «убрать
// в холодильник» показывали только мысль, а дверца стояла. Теперь она
// распахивается, внутри лампочка (если есть ток), полки, колбаса и три яйца —
// то, о чём мысль; через несколько секунд закрывается (`Холодильник_открыть`).
// Что внутри — по ходу пролога (`Сценарий.Запас_холодильника`): утром колбаса
// и три яйца, после яичницы пусто, после магазина — колбаса, яйца, молоко
// и газировка.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    // под окном кухни ближней: у стены кладовки, ниже подоконника
    private const float ХОЛОДИЛЬНИК_LX = 4.22f, ХОЛОДИЛЬНИК_Z = -5.54f + 0.3f;
    // в дальней: спиной к стене санузла (лицо 3.163), лицом в кухню (+z)
    private const float ХОЛОДИЛЬНИК_ДАЛЬНЯЯ_LX = 1.26f, ХОЛОДИЛЬНИК_ДАЛЬНЯЯ_Z = 3.163f + 0.3f;

    private AudioStreamPlayer3D? _гул_холодильника;
    private Node3D? _дверца_петля, _нутро, _запас_утро, _запас_покупки;
    private OmniLight3D? _лампочка_холодильника;
    private float _дверца_знак = 1f;
    private Tween? _дверца_ход;
    private bool _холодильник_ток = true;

    /// <summary>Середина лица холодильника (к комнате) — пробе: встать перед ним.</summary>
    public Vector3? Холодильник_лицо => _нутро is { } н && IsInstanceValid(н) ? н.GlobalPosition + new Vector3(0, 0.45f, 0.3f) : null;

    /// <summary>Что видно в холодильнике: «утро», «покупки» или «пусто» — пробе.</summary>
    public string Запас_виден => _запас_утро is { Visible: true } ? "утро" : _запас_покупки is { Visible: true } ? "покупки" : "пусто";

    /// <summary>Насколько распахнута дверца, градусов — пробе и сторожам.</summary>
    public float Дверца_холодильника => _дверца_петля is { } п && IsInstanceValid(п) ? Mathf.Abs(Mathf.RadToDeg(п.Rotation.Y)) : 0f;

    /// <summary>Дверца распахивается на <see cref="ДВЕРЦА_ГРАДУСОВ"/> за 0.35 с, держится
    /// <paramref name="секунд"/> и закрывается; внутри лампочка — если в доме ток.</summary>
    public const float ДВЕРЦА_ГРАДУСОВ = 105f;

    /// <summary>Холодильник под прицелом — только для пролога по сценарию
    /// (`ДомУзел.Сценарий.cs` включает и подписывает): в игре он лишь гудит,
    /// и выключенная область не заслоняет окна над ним.</summary>
    public Предмет? Холодильник_предмет { get; private set; }

    private void Холодильник(float с, float y, bool дальняя)
    {
        _гул_холодильника = null;
        Холодильник_предмет = null;
        var эмаль = Материал(new Color("#e9e4d6"), 0.35f);
        var (lx, z) = дальняя ? По_автору("холодильник", ХОЛОДИЛЬНИК_ДАЛЬНЯЯ_LX, ХОЛОДИЛЬНИК_ДАЛЬНЯЯ_Z)
                              : По_автору("холодильник", ХОЛОДИЛЬНИК_LX, ХОЛОДИЛЬНИК_Z);   // `Мир.Расстановка.cs`
        var место = Точка(с, lx, y, z);
        var тело = Коробка(эмаль, new Vector3(0.52f, 0.82f, 0.56f), место + new Vector3(0, 0.41f, 0));
        тело.Name = "холодильник";
        Холодильник_предмет = Предмет.Вокруг(this, new Aabb(место + new Vector3(-0.26f, 0, -0.28f), new Vector3(0.52f, 0.82f, 0.56f)),
                                             0.05f, "холодильник_дверца");
        Холодильник_предмет.Активен = false;
        // нутро — на лице корпуса (к комнате, +z), под дверцей: светлая стенка, две полки,
        // колбаса и три яйца на верхней (мысль пролога: «колбаса и три яйца»)
        _нутро = new Node3D { Name = "нутро_саратова", Position = место, Visible = false };
        AddChild(_нутро);
        var стенка = Материал(new Color("#dfe6ea"), 0.4f);
        _нутро.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.46f, 0.74f, 0.004f) }, MaterialOverride = стенка, Position = new Vector3(0, 0.42f, 0.2825f) });
        foreach (float h in new[] { 0.32f, 0.56f })
            _нутро.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.44f, 0.008f, 0.05f) }, MaterialOverride = Материал(new Color("#c8d2d8"), 0.2f), Position = new Vector3(0, h, 0.305f) });
        var колбаса = Материал(new Color("#a35b4f"), 0.6f);
        var скорлупа = Материал(new Color("#efe6d6"), 0.5f);
        MeshInstance3D Колбаса() => new()
        {
            Mesh = new CylinderMesh { TopRadius = 0.024f, BottomRadius = 0.024f, Height = 0.17f, RadialSegments = 10 },
            MaterialOverride = колбаса,
            Position = new Vector3(-0.09f * с, 0.59f, 0.305f),
            RotationDegrees = new Vector3(0, 0, 90),
        };
        MeshInstance3D Яйцо(float x) => new()
        {
            Mesh = new SphereMesh { Radius = 0.021f, Height = 0.052f, RadialSegments = 10, Rings = 6 },
            MaterialOverride = скорлупа,
            Position = new Vector3(x * с, 0.588f, 0.305f),
        };
        // утро: колбаса и три яйца на верхней полке
        _запас_утро = new Node3D { Name = "запас_утро" };
        _нутро.AddChild(_запас_утро);
        _запас_утро.AddChild(Колбаса());
        for (int i = 0; i < 3; i++)
            _запас_утро.AddChild(Яйцо(0.06f + 0.05f * i));
        // после магазина: колбаса и четыре яйца наверху, молоко и газировка на средней
        _запас_покупки = new Node3D { Name = "запас_покупки", Visible = false };
        _нутро.AddChild(_запас_покупки);
        _запас_покупки.AddChild(Колбаса());
        for (int i = 0; i < 4; i++)
            _запас_покупки.AddChild(Яйцо(0.04f + 0.05f * i));
        _запас_покупки.AddChild(new MeshInstance3D       // пакет молока: белый, синяя полоса
        {
            Mesh = new BoxMesh { Size = new Vector3(0.07f, 0.19f, 0.046f) },
            MaterialOverride = Материал(new Color("#f1f0ea"), 0.5f),
            Position = new Vector3(-0.1f * с, 0.324f + 0.095f, 0.305f),
        });
        _запас_покупки.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.072f, 0.045f, 0.048f) },
            MaterialOverride = Материал(new Color("#3b67b0"), 0.5f),
            Position = new Vector3(-0.1f * с, 0.324f + 0.11f, 0.305f),
        });
        var бутылка = Материал(new Color("#4e9a63"), 0.15f);
        _запас_покупки.AddChild(new MeshInstance3D       // газировка: зелёная бутылка с горлышком и красной пробкой
        {
            Mesh = new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 0.15f, RadialSegments = 12 },
            MaterialOverride = бутылка,
            Position = new Vector3(0.09f * с, 0.324f + 0.075f, 0.305f),
        });
        _запас_покупки.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.013f, BottomRadius = 0.03f, Height = 0.05f, RadialSegments = 12 },
            MaterialOverride = бутылка,
            Position = new Vector3(0.09f * с, 0.324f + 0.175f, 0.305f),
        });
        _запас_покупки.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.014f, BottomRadius = 0.014f, Height = 0.02f, RadialSegments = 10 },
            MaterialOverride = Материал(new Color("#c0392b"), 0.4f),
            Position = new Vector3(0.09f * с, 0.324f + 0.21f, 0.305f),
        });
        _лампочка_холодильника = new OmniLight3D
        {
            Name = "лампочка_саратова", Position = new Vector3(0, 0.66f, 0.34f), Visible = false,
            OmniRange = 0.9f, LightEnergy = 0.7f, LightColor = new Color("#fff4dc"),
        };
        _нутро.AddChild(_лампочка_холодильника);
        // дверца на петле — с той стороны, где нет ручки; ручка и стык — на дверце
        _дверца_знак = с;
        _дверца_петля = new Node3D { Name = "петля_саратова", Position = место + new Vector3(-с * 0.26f, 0, 0.295f) };
        AddChild(_дверца_петля);
        _дверца_петля.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.52f, 0.8f, 0.03f) }, MaterialOverride = эмаль,
            Position = new Vector3(с * 0.26f, 0.41f, 0),
        });
        _дверца_петля.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.22f, 0.03f) }, MaterialOverride = Материал(new Color("#b8b4a8"), 0.3f),
            Position = new Vector3(с * 0.44f, 0.55f, 0.03f),
        });
        _дверца_петля.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.012f, 0.005f) }, MaterialOverride = Материал(new Color("#9a968c"), 0.5f),
            Position = new Vector3(с * 0.26f, 0.62f, 0.016f),
        });
        _гул_холодильника = Звуки.Точка(this, "холодильник", место + new Vector3(0, 0.5f, 0),
                                       громкость: -22f, размер: 0.8f, дальше_не: 7f, петля: true);
    }

    /// <summary>Открыть дверцу холодильника (пролог: «открыть холодильник», «убрать
    /// в холодильник») на <paramref name="секунд"/> и закрыть; лампочка горит, если ток;
    /// внутри — <paramref name="запас"/>: «утро», «покупки» или «пусто».</summary>
    public void Холодильник_открыть(string запас = "утро", float секунд = 3.5f)
    {
        if (_дверца_петля is not { } петля || !IsInstanceValid(петля) || _нутро is null)
            return;
        _дверца_ход?.Kill();
        _нутро.Visible = true;
        if (_запас_утро is { } у)
            у.Visible = запас == "утро";
        if (_запас_покупки is { } пк)
            пк.Visible = запас == "покупки";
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
