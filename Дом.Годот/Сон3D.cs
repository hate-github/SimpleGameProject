// Сон о прошлой смерти (23.12.2026) — немая картина от первого лица, секунд
// восемь: дверь, в которую стучат; стул и старик напротив; снег в комнате…
// Что снится — `Дом.Экран.СныОСмерти`, когда — `ДомУзел.Сон.cs`.
//
// Свой мир в своём окне (`SubViewport.OwnWorld3D`, как у `Стол3D`): дома не
// трогаем, он под сном так и стоит. Поверх — тот же рисованный фильтр, что
// у мира. Любая клавиша действия, Esc или щелчок — проснуться.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Сон3D : Control
{
    private SubViewport _вид = null!;
    private Camera3D _глаза = null!;
    private Godot.Environment _воздух = null!;
    private ColorRect _веки = null!;
    private ПиксельUI _фильтр = null!;
    private Node3D? _сцена;
    private КартинаСна _что;
    private bool _свой, _идёт;
    private float _t, _длится, _проснулся = -1f;
    private readonly HashSet<int> _было = new();
    private readonly List<AudioStreamPlayer> _звучит = new();

    // что двигается в картине
    private Node3D? _створка, _кто, _вещь, _кровля;
    private Люди.Модель? _человек;
    private OmniLight3D? _лампа, _свет2;
    private readonly List<(MeshInstance3D что, OmniLight3D? свет)> _окна = new();
    private StandardMaterial3D? _дым, _жар;
    private CpuParticles3D? _снег;
    private ShaderMaterial? _глаз;
    private Node3D? _белый;                         // потолок, каким он станет

    /// <summary>Снится сейчас — и пока открываются глаза.</summary>
    public bool Идёт => _идёт;

    /// <summary>Глаза ещё закрыты: мира не видно.</summary>
    public bool Во_весь_экран => _идёт && _проснулся < 0f;

    public const float ПРОСЫПАЕТСЯ = 1.1f;

    public override void _Ready()
    {
        Name = "сон";
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        var окно = new SubViewportContainer { Stretch = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(окно);
        окно.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _вид = new SubViewport { OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible, HandleInputLocally = false };
        окно.AddChild(_вид);
        _воздух = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, AmbientLightSource = Godot.Environment.AmbientSource.Color,
            FogEnabled = true, TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        _вид.AddChild(new WorldEnvironment { Environment = _воздух });
        _глаза = new Camera3D { Fov = 72, Far = 60, Current = true };
        _вид.AddChild(_глаза);
        _глаза.AddChild(new Тушь3D());
        _фильтр = new ПиксельUI { Комиксом = true };
        AddChild(_фильтр);
        _веки = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_веки);
        _веки.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public void Начать(СонОСмерти сон)
    {
        Прервать();
        _что = сон.картина;
        _свой = сон.свой;
        _длится = (float)СныОСмерти.Длится(сон.картина);
        _t = 0f;
        _проснулся = -1f;
        _было.Clear();
        _идёт = true;
        _сцена = new Node3D { Name = "картина" };
        _вид.AddChild(_сцена);
        Воздух("#060505", "#3a3630", 0.8f, 0.05f);
        Построить();
        Веки(Colors.Black, 1f);
        Visible = true;
        Кадр(0);
    }

    /// <summary>Снесли жизнь или вышли в меню — без пробуждения.</summary>
    public void Прервать()
    {
        _идёт = false;
        Visible = false;
        _сцена?.QueueFree();
        _сцена = null;
        _створка = _кто = _вещь = _кровля = null;
        _человек = null;
        _лампа = _свет2 = null;
        _дым = _жар = null;
        _снег = null;
        _глаз = null;
        _белый = null;
        _окна.Clear();
        foreach (var п in _звучит)
            if (IsInstanceValid(п))
                п.QueueFree();
        _звучит.Clear();
    }

    /// <summary>Под сном игра ввода не видит; действие, Esc, пробел и щелчок будят.</summary>
    public override void _Input(InputEvent e)
    {
        if (!_идёт)
            return;
        if (_проснулся < 0f && _t > 0.6f
            && (Управление.Нажато(e, Клавиши.ДЕЙСТВИЕ) || e is InputEventMouseButton { Pressed: true }
                || e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.Space or Key.Enter }))  // клавиша: проснуться — любой из «дальше»
            Проснуться();
        GetViewport().SetInputAsHandled();
    }

    private void Проснуться()
    {
        _проснулся = 0f;
        Веки(Colors.Black, 1f);
        _сцена?.QueueFree();
        _сцена = null;
        _человек = null;
        _фильтр.Visible = false;
        _вид.GetParent<Control>().Visible = false;
        foreach (var п in _звучит)
            if (IsInstanceValid(п))
                п.Stop();
    }

    private void Веки(Color цвет, float сколько) => _веки.Color = цвет with { A = Mathf.Clamp(сколько, 0f, 1f) };

    /// <summary>Кадр сна; false — кончился этим кадром.</summary>
    public bool Кадр(double delta)
    {
        if (!_идёт)
            return false;
        if (_проснулся >= 0f)
        {
            // глаза открываются: сон уже ушёл, под веками — утро
            _проснулся += (float)delta;
            Веки(Colors.Black, 1f - Mathf.SmoothStep(0.15f, ПРОСЫПАЕТСЯ, _проснулся));
            if (_проснулся < ПРОСЫПАЕТСЯ)
                return true;
            Прервать();
            return false;
        }
        _фильтр.Visible = true;
        _вид.GetParent<Control>().Visible = true;
        // кадр подгрузки — не полсекунды сна
        _t += Mathf.Min((float)delta, 0.05f);
        Картина(_t);
        bool белым = _что is КартинаСна.СНЕГ or КартинаСна.ЗА_ДВЕРЬЮ or КартинаСна.БЕЛОЕ or КартинаСна.СТЕНА;
        float гаснет = _что is КартинаСна.ДВЕРЬ or КартинаСна.СТУЛ ? 0.06f : 1.4f;
        float темно = Mathf.Max(1f - Mathf.SmoothStep(0f, 0.9f, _t), Mathf.SmoothStep(_длится - гаснет, _длится, _t));
        Веки(белым && _t > 1f ? new Color("#dfe4e8") : Colors.Black, темно);
        if (_t >= _длится + 0.7f)
            Проснуться();
        return true;
    }

    /// <summary>Раз за сон, как настало время.</summary>
    private bool Раз(int что, float когда) => _t >= когда && _было.Add(что);

    // -------------------------------------------------------------- звук

    private AudioStreamPlayer? Звук(string имя, float дб, bool петля = false, float высота = 1f)
    {
        if (Звуки.Взять(имя, петля: петля) is not { } поток)
            return null;
        var п = new AudioStreamPlayer { Stream = поток, VolumeDb = дб, PitchScale = высота, Bus = Шины.ШАГИ };
        AddChild(п);
        п.Play();
        _звучит.Add(п);
        return п;
    }

    // ------------------------------------------------------------- кирпичи

    private void Воздух(string фон, string свет, float сила, float туман)
    {
        _воздух.BackgroundColor = new Color(фон);
        _воздух.AmbientLightColor = new Color(свет);
        _воздух.AmbientLightEnergy = сила;
        _воздух.FogLightColor = new Color(фон);
        _воздух.FogDensity = туман;
    }

    private static StandardMaterial3D Краска(string цвет, float светит = 0f)
        => new()
        {
            AlbedoColor = new Color(цвет), Roughness = 1f,
            EmissionEnabled = светит > 0f, Emission = new Color(цвет), EmissionEnergyMultiplier = светит,
        };

    private MeshInstance3D Брус(Vector3 размер, Vector3 где, string цвет, float светит = 0f, Node3D? куда = null)
    {
        var м = new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = Краска(цвет, светит) };
        (куда ?? _сцена!).AddChild(м);
        return м;
    }

    private OmniLight3D Свет(Vector3 где, string цвет, float сила, float дальше)
    {
        var л = new OmniLight3D { Position = где, LightColor = new Color(цвет), LightEnergy = сила, OmniRange = дальше, ShadowEnabled = true };
        _сцена!.AddChild(л);
        return л;
    }

    /// <summary>Комната: пол, потолок, стены; спереди — стена, если не нужна дверь.</summary>
    private void Комната(float ширина, float от, float до, float высота, string стены, string пол, bool глухая = true)
    {
        float z = (от + до) / 2, д = Mathf.Abs(до - от);
        Брус(new(ширина, 0.1f, д), new(0, -0.05f, z), пол);
        Брус(new(ширина, 0.1f, д), new(0, высота + 0.05f, z), "#8f887a");
        Брус(new(0.1f, высота, д), new(-ширина / 2 - 0.05f, высота / 2, z), стены);
        Брус(new(0.1f, высота, д), new(ширина / 2 + 0.05f, высота / 2, z), стены);
        if (глухая)
            Брус(new(ширина, высота, 0.1f), new(0, высота / 2, до - 0.05f), стены);
    }

    /// <summary>Дверь в стене поперёк: косяки, стена вокруг, створка на петле слева.</summary>
    private void Дверь(float z, float ширина, float высота, string стены, string цвет)
    {
        float бок = (ширина - 0.9f) / 2;
        if (бок > 0.01f)
            foreach (int с in new[] { -1, 1 })
                Брус(new(бок, высота, 0.12f), new(с * (0.45f + бок / 2), высота / 2, z), стены);
        Брус(new(0.9f, высота - 2.05f, 0.12f), new(0, (высота + 2.05f) / 2, z), стены);
        foreach (int с in new[] { -1, 1 })
            Брус(new(0.07f, 2.1f, 0.18f), new(с * 0.47f, 1.05f, z), "#3a2a1e");
        Брус(new(1.01f, 0.07f, 0.18f), new(0, 2.08f, z), "#3a2a1e");
        _створка = new Node3D { Position = new(-0.44f, 0, z) };
        _сцена!.AddChild(_створка);
        Брус(new(0.88f, 2.02f, 0.05f), new(0.44f, 1.03f, 0), цвет, куда: _створка);
        Брус(new(0.62f, 0.7f, 0.02f), new(0.44f, 1.5f, 0.03f), "#4a2c1c", куда: _створка);
        Брус(new(0.62f, 0.7f, 0.02f), new(0.44f, 0.6f, 0.03f), "#4a2c1c", куда: _створка);
        Брус(new(0.12f, 0.03f, 0.06f), new(0.78f, 1.02f, 0.06f), "#b8a878", куда: _створка);
    }

    /// <summary>Человек в картине: тёмный — лица не видно, только кто-то.</summary>
    private void Человек(Vector3 где, string пальто, bool тёмный, string? вещь = null)
    {
        _кто = new Node3D { Position = где };
        _сцена!.AddChild(_кто);
        var цвета = Люди.Цвета_соседа("сон", new Color(пальто), new Color("#c9a58c"));
        if (тёмный)
            цвета = new Люди.Цвета(цвета.краски.ToDictionary(к => к.Key, _ => new Color("#0b0a0a")));
        _человек = Люди.Собрать(цвета);
        if (_человек is { } м)
            _кто.AddChild(м.корень);
        if (вещь is not null && Руки3D.Модель(вещь) is { } в)
        {
            _вещь = в;
            _сцена.AddChild(в);
        }
        Играет("Idle");
    }

    private void Играет(string клип, float скорость = 1f)
    {
        if (_человек is { } м && м.проигрыватель.HasAnimation(клип) && м.проигрыватель.CurrentAnimation != клип)
            м.проигрыватель.Play(клип, 0.25, скорость);
    }

    /// <summary>Идёт к глазам: вперёд — −Z фигуры.</summary>
    private void Подходит(float z, float шаг, float не_ближе)
    {
        if (_кто is not { } к)
            return;
        к.Position = к.Position with { Z = Mathf.Min(z + шаг, не_ближе) };
        к.RotationDegrees = new(0, 180, 0);
    }

    /// <summary>Вещь — в кулаке: ствол в глаза, прочее торчит вверх и вперёд.</summary>
    private void В_руке(bool ствол)
    {
        if (_вещь is not { } в || _человек is not { } м)
            return;
        var рука = м.кисть.GlobalPosition;
        var к = ствол ? _глаза.GlobalPosition - new Vector3(0, 0.05f, 0) : рука + new Vector3(0, 1f, 0.45f);
        if (рука.DistanceTo(к) > 0.05f)
            в.LookAtFromPosition(рука, к, ствол ? Vector3.Up : Vector3.Back);
    }

    private CpuParticles3D Снег(Vector3 где, Vector3 размах, int сколько, float падает, float вбок)
    {
        var м = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("#e9eef2"),
        };
        var ч = new CpuParticles3D
        {
            Amount = сколько, Lifetime = 5, Preprocess = 5, Position = где,
            Mesh = new SphereMesh { Radius = 0.013f, Height = 0.026f, RadialSegments = 6, Rings = 3, Material = м },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = размах,
            Direction = new Vector3(вбок, -падает, 0).Normalized(), Spread = 12, Gravity = Vector3.Zero,
            InitialVelocityMin = 0.7f * new Vector2(вбок, падает).Length(), InitialVelocityMax = 1.3f * new Vector2(вбок, падает).Length(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _сцена!.AddChild(ч);
        return ч;
    }

    private void Номер(Vector3 где, float точка, string цвет)
        => _сцена!.AddChild(new Label3D
        {
            Text = "12", FontSize = 96, PixelSize = точка, Position = где, Modulate = new Color(цвет), OutlineSize = 0, DoubleSided = false,
        });

    /// <summary>Коридор, которого в доме нет: жёлтые обои, двери через шаг, лампа
    /// за лампой — от <paramref name="z"/> вглубь.</summary>
    private void Жёлтый_коридор(float z, float ширина = 2.2f)
    {
        const float ДЛИНА = 15f;
        float с = z - ДЛИНА / 2;
        Брус(new(ширина, 0.1f, ДЛИНА), new(0, -0.06f, с), "#7a5a3a");
        Брус(new(ширина, 0.1f, ДЛИНА), new(0, 2.55f, с), "#b9ab84");
        foreach (int б in new[] { -1, 1 })
        {
            Брус(new(0.1f, 2.6f, ДЛИНА), new(б * (ширина / 2 + 0.05f), 1.3f, с), "#c9a545");
            for (int i = 0; i < 6; i++)
            {
                Брус(new(0.06f, 2.0f, 0.86f), new(б * ширина / 2, 1.0f, z - 1.6f - i * 2.4f), "#6b3d28");
                for (int п = 0; п < 3; п++)      // полоски на обоях
                    Брус(new(0.012f, 2.5f, 0.07f), new(б * (ширина / 2 - 0.006f), 1.25f, z - 0.4f - i * 2.4f - п * 0.3f), "#a8842e");
            }
        }
        Брус(new(ширина, 2.6f, 0.1f), new(0, 1.3f, z - ДЛИНА), "#c9a545");
        for (int i = 0; i < 6; i++)
            Брус(new(0.34f, 0.05f, 0.9f), new(0, 2.48f, z - 1.2f - i * 2.4f), "#fff0b8", 3.5f);
    }

    private void Смотреть(Vector3 откуда, float рыск, float тангаж, float крен = 0f)
    {
        _глаза.Position = откуда;
        _глаза.RotationDegrees = new(тангаж, рыск, крен);
    }

    private static float Доля(float t, float от, float до) => Mathf.SmoothStep(от, до, t);

    // ------------------------------------------------------------ картины

    private void Построить()
    {
        switch (_что)
        {
            case КартинаСна.ДВЕРЬ:
                Комната(1.9f, 1.5f, -5f, 2.5f, "#5d6b4e", "#5a4632", глухая: false);
                Дверь(-5f, 1.9f, 2.5f, "#5d6b4e", "#6b3d28");
                Жёлтый_коридор(-5.1f);          // а должна быть площадка
                _лампа = Свет(new(0, 1.9f, -7.6f), "#ffd890", 0f, 9f);
                Свет(new(0, 2.2f, 0.2f), "#8a90a0", 1.8f, 7f);
                Человек(new(0, 0, -6.6f), "#33373d", тёмный: !_свой, _свой ? null : "Axe");
                _кто!.RotationDegrees = new(0, 180, 0);
                break;
            case КартинаСна.СТУЛ:
                Комната(4.4f, 2.5f, -5.2f, 2.6f, "#4b4438", "#3a2c20");
                _лампа = Свет(new(0, 2.1f, -1.9f), "#ffcf8a", 2.6f, 6f);
                _кровля = Брус(new(0.09f, 0.13f, 0.09f), new(0, 2.15f, -1.9f), "#ffe6b0", 3f);
                ((MeshInstance3D)_кровля).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                Брус(new(1.1f, 1.9f, 0.4f), new(-1.5f, 0.95f, -4.9f), "#4a3020");
                // фотографии над тумбой: чужие — и одна своя, с номером
                foreach (var (x, y, своя) in new[] { (-0.55f, 1.72f, false), (-0.12f, 1.55f, false), (0.98f, 1.62f, true), (1.45f, 1.78f, false) })
                {
                    Брус(new(0.36f, 0.46f, 0.03f), new(x, y, -5.12f), "#2a1c12");
                    Брус(new(0.30f, 0.40f, 0.03f), new(x, y, -5.11f), своя ? "#cfc6ae" : "#8f866e", своя ? 0.35f : 0f);
                    Брус(new(0.10f, 0.13f, 0.03f), new(x, y + 0.05f, -5.10f), "#4b4438");
                    Брус(new(0.19f, 0.10f, 0.03f), new(x, y - 0.08f, -5.10f), "#4b4438");
                    if (своя)
                        Номер(new(x, y - 0.165f, -5.08f), 0.0011f, "#8a1c10");
                }
                Человек(new(0.3f, 0, -4.1f), "#5b4a36", тёмный: false, "Shotgun");
                break;
            case КартинаСна.ПОСТЕЛЬ:
                Комната(3.4f, 1.6f, -4.2f, 2.5f, "#46525c", "#3a3028", глухая: false);
                Дверь(-4.2f, 3.4f, 2.5f, "#46525c", "#54606a");
                Брус(new(1.5f, 0.35f, 2.2f), new(0, 0.42f, -1.1f), "#6f6a78");   // одеяло и ноги под ним
                Брус(new(0.2f, 0.16f, 0.4f), new(-0.16f, 0.66f, -1.8f), "#6f6a78");
                Брус(new(0.2f, 0.16f, 0.4f), new(0.16f, 0.66f, -1.8f), "#6f6a78");
                Жёлтый_коридор(-4.3f);          // а должна быть прихожая
                _лампа = Свет(new(0.2f, 1.8f, -5.6f), "#ffdf9c", 0f, 7f);
                Свет(new(1.2f, 2f, 0.4f), "#6f86a8", 1.3f, 6f);
                Человек(new(0, 0, -5.6f), "#222222", тёмный: true, "Crowbar");
                _кто!.RotationDegrees = new(0, 180, 0);
                break;
            case КартинаСна.СНЕГ:
                Воздух("#0a0d12", "#5d7088", 0.9f, 0.04f);
                Комната(4.2f, 2f, -4.4f, 2.5f, "#6c7a86", "#5a4a3c");
                Брус(new(1.1f, 1.2f, 0.06f), new(0.9f, 1.45f, -4.38f), "#a8c4dc", 0.7f);
                Брус(new(0.06f, 1.2f, 0.1f), new(0.9f, 1.45f, -4.34f), "#d8d2c4");
                Брус(new(0.7f, 0.75f, 0.6f), new(-1.1f, 0.5f, -3.4f), "#2c2a2a");
                Брус(new(0.14f, 1.8f, 0.14f), new(-1.1f, 1.7f, -3.5f), "#2c2a2a");
                var щель = Брус(new(0.34f, 0.22f, 0.02f), new(-1.1f, 0.5f, -3.08f), "#ff7a22", 3f);
                _жар = (StandardMaterial3D)щель.MaterialOverride;
                _лампа = Свет(new(-1.1f, 0.6f, -2.6f), "#ff8a3c", 2.4f, 4.5f);
                Свет(new(0.9f, 1.6f, -3.4f), "#9fc0e0", 1.1f, 5f);
                _снег = Снег(new(0, 2.5f, -1.5f), new(2f, 0.1f, 2.6f), 420, 0.55f, 0.08f);
                _кровля = Брус(new(4.2f, 1f, 6.4f), new(0, -0.5f, -1.2f), "#dfe8f0");   // намело — поднимается
                break;
            case КартинаСна.СТОЛ:
                Комната(2.6f, 2f, -30f, 2.5f, "#6e6248", "#4a3a2a");
                for (int i = 0; i < 9; i++)
                    foreach (int с in new[] { -1, 1 })
                    {
                        // шкафы вдоль стен — дверцы настежь, полки пустые
                        float z = -1.5f - i * 2.2f;
                        Брус(new(0.32f, 0.8f, 0.9f), new(с * 1.12f, 1.75f, z), "#1a1410");
                        Брус(new(0.04f, 0.8f, 0.42f), new(с * 0.86f, 1.75f, z + 0.66f), "#b8a98a");
                        Брус(new(0.34f, 0.03f, 0.9f), new(с * 1.11f, 1.75f, z), "#b8a98a");
                        if (с == 1 && i == 1)
                        {
                            // холодильник: дверца настежь, пусто — и в нём горит свет
                            Брус(new(0.5f, 1.35f, 0.62f), new(1.05f, 0.68f, z), "#dfe3e0");
                            Брус(new(0.03f, 1.1f, 0.5f), new(0.79f, 0.74f, z), "#f4fbff", 2.6f);
                            foreach (float п in new[] { 0.5f, 0.85f })
                                Брус(new(0.05f, 0.02f, 0.5f), new(0.785f, п, z), "#8fa0a8");
                            Брус(new(0.5f, 1.25f, 0.05f), new(0.56f, 0.72f, z - 0.36f), "#e8ece9");
                            Свет(new(0.45f, 0.9f, z + 0.1f), "#d8f0ff", 1.6f, 3f);
                        }
                    }
                _кто = new Node3D();
                _сцена!.AddChild(_кто);
                Брус(new(1.2f, 0.06f, 0.8f), new(0, 0.76f, 0), "#8a5a34", куда: _кто);
                foreach (int с in new[] { -1, 1 })
                    Брус(new(0.07f, 0.74f, 0.6f), new(с * 0.52f, 0.37f, 0), "#5a3820", куда: _кто);
                Брус(new(0.34f, 0.05f, 0.34f), new(0, 0.82f, 0), "#e8e2d2", куда: _кто);
                Брус(new(0.2f, 0.12f, 0.15f), new(0, 0.9f, 0), "#c98a3c", куда: _кто);
                _лампа = new OmniLight3D { Position = new(0, 1.9f, 0.2f), LightColor = new Color("#ffd890"), LightEnergy = 3f, OmniRange = 4.5f };
                _кто.AddChild(_лампа);
                break;
            case КартинаСна.КРАН:
                Комната(3f, 1.5f, -1.4f, 2.5f, "#7f8f8a", "#5a5a52");
                Брус(new(0.07f, 1.1f, 0.07f), new(0.32f, 1.9f, -1.3f), "#8d9296");
                Брус(new(0.4f, 0.07f, 0.07f), new(0.14f, 1.4f, -1.3f), "#8d9296");
                Брус(new(0.08f, 0.09f, 0.42f), new(0, 1.42f, -1.1f), "#b9bfc4");
                Брус(new(0.07f, 0.14f, 0.07f), new(0, 1.36f, -0.92f), "#b9bfc4");
                Брус(new(0.24f, 0.05f, 0.05f), new(0, 1.52f, -1.12f), "#4a78b0");
                Брус(new(0.9f, 0.08f, 0.6f), new(0, 0.72f, -1.05f), "#d8dad4");
                Брус(new(0.9f, 0.16f, 0.06f), new(0, 0.82f, -0.74f), "#d8dad4");
                _вещь = new Node3D { Position = new(0, 1.27f, -0.92f) };
                _сцена!.AddChild(_вещь);
                _вещь.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.022f, Height = 0.06f }, MaterialOverride = Краска("#8fd0ff", 0.8f) });
                Свет(new(0.7f, 1.9f, 0.2f), "#dfeaf0", 1.6f, 4f);
                // бирка на вентиле — клеёнка на нитке, как вещи в больнице
                Брус(new(0.006f, 0.12f, 0.006f), new(-0.10f, 1.45f, -1.06f), "#d8d2c0");
                Брус(new(0.17f, 0.10f, 0.008f), new(-0.10f, 1.35f, -1.06f), "#d9a24a", 0.25f);
                Номер(new(-0.10f, 1.35f, -1.05f), 0.0008f, "#241408");
                break;
            case КартинаСна.ПОТОЛОК:
                Комната(3f, 1.8f, -1.8f, 6f, "#6d6a58", "#3a3028");
                _кровля = new Node3D { Position = new(0, 2.6f, 0) };
                _сцена!.AddChild(_кровля);
                Брус(new(3f, 0.1f, 3.6f), new(0, 0.05f, 0), "#a8a08c", куда: _кровля);
                Брус(new(0.03f, 0.35f, 0.03f), new(0, -0.17f, -0.3f), "#2a2622", куда: _кровля);
                Брус(new(0.10f, 0.15f, 0.10f), new(0, -0.42f, -0.3f), "#ffe6b0", 3f, _кровля);
                // трещины — чтобы видеть, как он близко
                foreach (var (x, z, д, у) in new[] { (-0.7f, -0.6f, 0.9f, 25f), (-0.35f, -0.95f, 0.5f, -50f), (0.8f, 0.2f, 1.1f, 65f), (0.5f, -1.1f, 0.6f, 10f) })
                    Брус(new(д, 0.012f, 0.02f), new(x, -0.004f, z), "#2f2a22", куда: _кровля).RotationDegrees = new(0, у, 0);
                _лампа = new OmniLight3D { Position = new(0, -0.6f, -0.3f), LightColor = new Color("#ffcf8a"), LightEnergy = 1.8f, OmniRange = 5f };
                _кровля.AddChild(_лампа);
                // под ним проступит другой: белый, в плитку, с лампами в ряд
                _белый = new Node3D { Position = new(0, -0.02f, 0), Visible = false };
                _кровля.AddChild(_белый);
                Брус(new(3f, 0.02f, 3.6f), new(0, 0, 0), "#e6ebe8", 0.5f, _белый);
                for (int i = -2; i <= 2; i++)
                {
                    Брус(new(3f, 0.024f, 0.014f), new(0, -0.002f, i * 0.6f), "#93a09c", 0f, _белый);
                    Брус(new(0.014f, 0.024f, 3.6f), new(i * 0.6f, -0.002f, 0), "#93a09c", 0f, _белый);
                }
                foreach (int с in new[] { -1, 1 })
                    Брус(new(0.26f, 0.05f, 3.2f), new(с * 0.6f, -0.01f, 0), "#ffffff", 4f, _белый);
                break;
            case КартинаСна.ДЫМ:
                Комната(4f, 2f, -4f, 2.5f, "#6e5e48", "#4a3826");
                Брус(new(0.9f, 0.95f, 0.7f), new(0, 0.55f, -3.3f), "#2c2a2a");
                Брус(new(0.16f, 1.6f, 0.16f), new(0, 1.8f, -3.4f), "#2c2a2a");
                Брус(new(0.44f, 0.3f, 0.02f), new(0, 0.6f, -2.94f), "#ff8a2a", 3f);
                _лампа = Свет(new(0, 0.7f, -2.4f), "#ff8f45", 3f, 5.5f);
                _дым = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.40f, 0.37f, 0.34f, 0.24f),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                };
                _кровля = new Node3D { Position = new(0, 2.6f, 0) };
                _сцена!.AddChild(_кровля);
                for (int i = 0; i < 9; i++)
                    _кровля.AddChild(new MeshInstance3D
                    {
                        Mesh = new PlaneMesh { Size = new(4f, 6f) }, MaterialOverride = _дым, Position = new(0, i * 0.13f, -1f),
                        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    });
                break;
            case КартинаСна.ЗА_ДВЕРЬЮ:
                Воздух("#1a222c", "#64788e", 0.9f, 0.055f);
                Брус(new(40, 0.2f, 40), new(0, -0.1f, 0), "#d5dee8");
                Брус(new(14, 12, 0.4f), new(0, 6, -6.4f), "#7d6a5a");
                Дверь(-6.1f, 1.0f, 2.2f, "#5a4c42", "#54371f");
                Брус(new(0.86f, 2f, 0.1f), new(0, 1.02f, -6.18f), "#ffd890", 1.6f);
                Брус(new(1.8f, 0.14f, 1.1f), new(0, 2.4f, -5.7f), "#4a443e");
                _лампа = Свет(new(0, 1.3f, -5.3f), "#ffd08a", 3f, 5f);
                foreach (var (x, y) in new[] { (-2.6f, 1.6f), (2.6f, 1.6f), (-2.6f, 4.3f), (0f, 4.3f), (2.6f, 4.3f), (-1.3f, 7f), (2.6f, 7f) })
                {
                    Брус(new(1.3f, 1.5f, 0.1f), new(x, y, -6.18f), "#cfc8ba");
                    _окна.Add((Брус(new(1.1f, 1.3f, 0.12f), new(x, y, -6.15f), "#ffd27a", 1.5f), null));
                }
                // последнее не погаснет: в нём не лампа
                _глаз = Зал3D.Глаз_краска(Настроение.ИНТЕРЕС);
                _глаз.SetShaderParameter("lid", 0f);
                _сцена!.AddChild(new MeshInstance3D
                {
                    Mesh = new QuadMesh { Size = Vector2.One * 1.7f }, MaterialOverride = _глаз, Position = new(2.6f, 7f, -6.02f),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
                Снег(new(0, 4f, -2f), new(7f, 4f, 5f), 900, 1.2f, 3.2f);
                break;
            default:
                Воздух("#b9c2ca", "#dfe6ec", 1.0f, 0.06f);
                Брус(new(80, 0.2f, 80), new(0, -0.1f, 0), "#dfe6ec");
                Дверь(-7f, 0.9f, 2.06f, "#dfe6ec", "#6b3d28");
                // за дверью — кафель до плеча и лампы в ряд
                foreach (int б in new[] { -1, 1 })
                {
                    Брус(new(0.1f, 1.5f, 9f), new(б * 1.0f, 0.75f, -11.7f), "#9fc4b8", 0.35f);
                    Брус(new(0.1f, 1.1f, 9f), new(б * 1.0f, 2.05f, -11.7f), "#eef2ee", 0.35f);
                    for (int i = 0; i < 14; i++)
                        Брус(new(0.012f, 1.5f, 0.02f), new(б * 0.945f, 0.75f, -7.5f - i * 0.6f), "#5e7f76");
                }
                Брус(new(2f, 0.05f, 9f), new(0, 0.01f, -11.7f), "#b8a890");
                Брус(new(2f, 0.05f, 9f), new(0, 2.6f, -11.7f), "#e8ece8", 0.3f);
                Брус(new(2f, 2.6f, 0.1f), new(0, 1.3f, -16.2f), "#dfe6e2", 0.4f);
                for (int i = 0; i < 5; i++)
                    Брус(new(0.3f, 0.06f, 1.1f), new(0, 2.54f, -8f - i * 1.8f), "#ffffff", 4f);
                Свет(new(1.5f, 3f, -4f), "#ffffff", 0.8f, 9f);
                Снег(new(0, 3f, -3f), new(6f, 3f, 5f), 500, 0.8f, 1.0f);
                break;
            case КартинаСна.СТЕНА:
                // двор, каким он бывает в метель; ворота; за ними бело и ровно
                Воздух("#aab6c0", "#c8d4dc", 0.62f, 0.045f);
                Брус(new(90, 0.2f, 120), new(0, -0.1f, -30), "#dfe6ec");
                foreach (int б in new[] { -1, 1 })
                {
                    Брус(new(9f, 1.9f, 0.18f), new(б * 6.6f, 0.95f, -8f), "#8f969a");      // забор, плитами
                    for (int i = 0; i < 4; i++)
                        Брус(new(0.10f, 2.0f, 0.26f), new(б * (2.3f + i * 2.9f), 1.0f, -8f), "#7a8186");
                    Брус(new(0.24f, 2.5f, 0.24f), new(б * 1.95f, 1.25f, -8f), "#6a7075");
                    // створки настежь: прут за прутом
                    for (int i = 0; i < 8; i++)
                        Брус(new(0.04f, 1.8f, 0.04f), new(б * 1.9f, 1.0f, -8.3f - i * 0.22f), "#3c4348");
                    foreach (float y in new[] { 0.25f, 1.75f })
                        Брус(new(0.05f, 0.06f, 1.8f), new(б * 1.9f, y, -9.1f), "#3c4348");
                }
                // стена: ни снега на ней, ни конца — и прямая щель света
                Брус(new(80, 30, 0.3f), new(0, 15, -36f), "#eef3f4", 0.35f);
                _кровля = Брус(new(0.10f, 2.3f, 0.05f), new(0, 1.15f, -35.8f), "#ffc23c", 0.9f);
                _лампа = Свет(new(0, 1.3f, -34f), "#ffe9a0", 1.6f, 9f);
                _снег = Снег(new(0, 4f, -8f), new(9f, 4f, 9f), 900, 1.0f, 2.4f);
                break;
        }
    }

    private void Картина(float t)
    {
        float дышит = 0.012f * Mathf.Sin(t * 2.1f);
        switch (_что)
        {
            case КартинаСна.ДВЕРЬ:
                if (Раз(0, 0f)) Звук("сердце", -10f, петля: true);
                if (Раз(1, 0.8f)) Звук("стук_дерево", -2f);
                if (Раз(2, 2.3f)) Звук("стук_дерево", 2f, высота: 0.9f);
                Смотреть(new(0.05f * Mathf.Sin(t), 1.6f + дышит, 0.9f - 1.6f * Доля(t, 0.6f, 4f)), 0, -2, Mathf.Sin(t * 0.8f));
                _створка!.RotationDegrees = new(0, 100f * Доля(t, 3.5f, 4.1f), 0);
                _лампа!.LightEnergy = 0.4f + 3f * Доля(t, 3.5f, 4.0f);
                if (Раз(3, 3.5f)) Звук("дверь_открыть", 0f);
                if (Раз(4, 3.7f)) Звук("напряжение", -4f);
                if (_свой)
                {
                    // он не бьёт: стоит, здоровается — и свет гаснет
                    if (Раз(5, 4.4f)) Играет("Greet");
                    if (t > 5.9f) Играет("Walk");
                    Подходит(-6.6f, 1.5f * Mathf.Max(0f, t - 5.9f), -2.4f);
                }
                else
                {
                    if (t > 6.3f) Играет("Attack_Axe", 1.4f);
                    else if (t > 4.2f) Играет("Walk");
                    Подходит(-6.6f, 2.0f * Mathf.Max(0f, t - 4.2f), -2.1f);
                    В_руке(ствол: false);
                }
                if (Раз(6, _длится - 0.1f)) Звук("удар", 2f);
                break;
            case КартинаСна.СТУЛ:
                if (Раз(0, 0f)) { Звук("сердце", -8f, петля: true); Звук("лампа", -14f, петля: true); }
                if (Раз(1, 1.6f)) Звук("шаги_скрип", -4f);
                // сидишь: низко, и встать нельзя — только качаешься
                Смотреть(new(0.10f * Mathf.Sin(t * 1.7f), 1.12f + дышит, 0.6f), 3f * Mathf.Sin(t * 0.9f), 3f, 2.5f * Mathf.Sin(t * 1.7f));
                float качает = 0.35f * Mathf.Sin(t * 1.9f);
                _лампа!.Position = new(качает, 2.05f, -1.9f);
                _кровля!.Position = new(качает, 2.15f, -1.9f);
                Подходит(-4.1f, 0.85f * Mathf.Clamp(t - 2.6f, 0f, 2.4f), -1.9f);
                _кто!.RotationDegrees = new(0, 180f * Доля(t, 1.4f, 2.4f), 0);
                if (t > 5.2f) Играет("Attack_Shotgun");
                else if (t > 5.0f) Играет("Idle");
                else if (t > 2.6f) Играет("Walk", 0.7f);
                if (Раз(2, 5.2f)) Звук("напряжение", -5f);
                if (Раз(3, 5.7f)) Звук("перезарядка_дробовик", -2f);
                if (t > 1.9f) В_руке(ствол: t > 5.3f);
                if (_вещь is { } в) в.Visible = t > 1.9f;
                if (Раз(4, _длится - 0.12f)) Звук("выстрел_дробовик", 2f);
                break;
            case КартинаСна.ПОСТЕЛЬ:
                if (Раз(0, 0f)) { Звук("тиканье", -6f, петля: true); Звук("сердце", -14f, петля: true); }
                if (Раз(1, 1.8f)) Звук("дверь_открыть", -6f, высота: 0.7f);
                if (Раз(2, 3.9f)) Звук("шаги_скрип", -3f);
                if (Раз(3, 5.6f)) Звук("напряжение", -5f);
                // лежишь: голова на подушке, видно свои ноги и дверь за ними
                Смотреть(new(0, 0.98f + дышит, 0.35f), 0, 2f, 4f);
                _створка!.RotationDegrees = new(0, 85f * Доля(t, 1.8f, 4.2f), 0);
                _лампа!.LightEnergy = 0.2f + 3.4f * Доля(t, 1.8f, 3.6f);
                if (t > 6.9f) Играет("Attack_Crowbar", 0.8f);
                else if (t > 6.6f) Играет("Idle");
                else if (t > 4f) Играет("Walk", 0.6f);
                Подходит(-5.6f, 1.35f * Mathf.Max(0f, t - 4f), -2.3f);
                В_руке(ствол: false);
                break;
            case КартинаСна.СНЕГ:
                if (Раз(0, 0f)) { Звук("ветер_в_окне", -6f, петля: true); Звук("тление", -8f, петля: true); }
                if (Раз(1, 1.5f)) Звук("зубы", -8f);
                float стынет = 1f - Доля(t, 1.2f, 6f);
                _жар!.EmissionEnergyMultiplier = 3f * стынет;
                _лампа!.LightEnergy = 2.4f * стынет * (0.85f + 0.15f * Mathf.Sin(t * 13f));
                _кровля!.Position = new(0, -0.5f + 0.72f * Доля(t, 0.5f, 8f), -1.2f);
                // и вдруг не падает: висит, как был
                if (Раз(2, 6.1f))
                {
                    _снег!.SpeedScale = 0f;
                    foreach (var п in _звучит)
                        if (IsInstanceValid(п))
                            п.Stop();
                }
                Смотреть(new(0, 1.35f - 0.4f * Доля(t, 2f, 8f) + дышит, 1.5f), 6f - 8f * Доля(t, 0f, 7f), -6f, 5f * Доля(t, 3f, 8f));
                break;
            case КартинаСна.СТОЛ:
                if (Раз(0, 1.0f)) Звук("живот", 0f);
                if (Раз(1, 4.6f)) Звук("живот", 2f, высота: 0.85f);
                if (Раз(2, 0f)) Звук("сердце", -14f, петля: true);
                // идёшь к столу, а он дальше: шаг твой — два его
                float иду = 0.85f * t;
                Смотреть(new(0.04f * Mathf.Sin(t * 5f), 1.6f + 0.025f * Mathf.Abs(Mathf.Sin(t * 5f)), 1.4f - иду), 0, -7);
                _кто!.Position = new(0, 0, -1.4f - 1.1f * t - 0.32f * t * t);
                _лампа!.LightEnergy = 3f * (1f - Доля(t, 6.6f, 7.4f));
                break;
            case КартинаСна.КРАН:
                if (Раз(0, 0f)) Звук("трубы_трещат", -8f);
                // первая капля падает, вторая копится — и застывает
                float д = t < 2.4f ? t / 2.4f : Mathf.Min((t - 2.4f) / 3f, 1f);
                float падает = t is > 1.9f and < 2.4f ? 4.9f * (t - 1.9f) * (t - 1.9f) : 0f;
                _вещь!.Position = new(0, 1.27f - Mathf.Min(падает, 0.5f), -0.92f);
                _вещь.Scale = Vector3.One * Mathf.Max(0.05f, д);
                if (Раз(1, 2.25f)) Звук("чпок", -4f, высота: 1.3f);
                if (Раз(2, 5.4f)) Звук("снег_в_стекло", -2f);
                if (Раз(3, 3f)) Звук("сердце", -10f, петля: true);
                if (t > 5.4f && _вещь.GetChild(0) is MeshInstance3D { MaterialOverride: StandardMaterial3D лёд })
                {
                    лёд.AlbedoColor = лёд.Emission = new Color("#ffffff");
                    _вещь.Scale = new(0.8f, 1f + 2.4f * Доля(t, 5.4f, 6.6f), 0.8f);
                }
                Смотреть(new(0.02f * Mathf.Sin(t), 1.36f, 0.62f - 0.85f * Доля(t, 0.5f, 7f)), 0, -4);
                break;
            case КартинаСна.ПОТОЛОК:
                if (Раз(0, 0f)) Звук("сердце", -4f, петля: true);
                if (Раз(1, 1.8f)) Звук("кашель_м_1", -8f);
                // пульс редеет — лампа с ним
                if (_звучит.Count > 0 && IsInstanceValid(_звучит[0]))
                    _звучит[0].PitchScale = 1f - 0.45f * Доля(t, 2f, 8f);
                _кровля!.Position = new(0, 2.6f - 1.45f * Доля(t, 0.6f, 8.2f), 0);
                _лампа!.LightEnergy = 1.8f * (1f - 0.75f * Доля(t, 3f, 8f)) * (0.8f + 0.2f * Mathf.Sin(t * 6f));
                Смотреть(new(0, 0.5f + дышит, 0.75f), 0, 62f, 7f * Mathf.Sin(t * 0.6f));
                // мигнуло — и потолок не тот
                _белый!.Visible = t is > 5.0f and < 5.12f or > 5.5f and < 5.7f or > 6.2f;
                if (_белый.Visible)
                    _лампа.LightEnergy = 0.5f;
                if (Раз(2, 5.0f)) Звук("пик", -8f);
                if (Раз(3, 6.2f)) Звук("голос_трубка", -9f);
                if (Раз(4, 6.4f)) Звук("пик", -6f);
                if (Раз(5, 7.4f)) Звук("пик", -6f);
                break;
            case КартинаСна.ДЫМ:
                if (Раз(0, 0f)) { Звук("тление", 0f, петля: true); Звук("сердце", -16f, петля: true, высота: 0.8f); }
                _лампа!.LightEnergy = 3f * (0.85f + 0.15f * Mathf.Sin(t * 9f + Mathf.Sin(t * 4f)));
                _кровля!.Position = new(0, 2.6f - 1.75f * Доля(t, 0.4f, 7.6f), 0);
                if (Раз(1, 3.2f)) Звук("шорох", -3f, высота: 1.2f);
                if (Раз(2, 4.9f)) Звук("шорох", -2f, высота: 1.05f);
                if (Раз(3, 5.8f)) Звук("кашель_м_1", -9f, высота: 0.9f);
                if (Раз(4, 6.9f)) Звук("шорох", -1f, высота: 1.15f);
                Смотреть(new(0, 1.15f - 0.25f * Доля(t, 4f, 8f) + дышит, 0.9f), 0, -4, 6f * Доля(t, 4f, 8f));
                break;
            case КартинаСна.ЗА_ДВЕРЬЮ:
                if (Раз(0, 0f)) Звук("вьюга", -6f, петля: true);
                Смотреть(new(0.05f * Mathf.Sin(t), 1.6f + дышит, -2.6f + 2.4f * Доля(t, 1.6f, 9f)), 0, 9f + 8f * Доля(t, 2f, 7f));
                float закрыта = Доля(t, 1.0f, 1.5f);
                _створка!.RotationDegrees = new(0, -85f * (1f - закрыта), 0);
                _лампа!.LightEnergy = 3f * (1f - закрыта);
                if (Раз(1, 1.45f)) Звук("дверь_закрыть", 0f);
                float смотрит = Доля(t, 6.6f, 7.4f);
                _глаз!.SetShaderParameter("lid", смотрит);
                _глаз.SetShaderParameter("t", t);
                _глаз.SetShaderParameter("gaze", new Vector2(-0.10f, -0.16f));   // вниз, на того, кто у двери
                if (Раз(2, 6.6f)) Звук("напряжение", -8f);
                for (int i = 0; i < _окна.Count; i++)
                    if (Раз(10 + i, 2.8f + 0.62f * i))
                    {
                        _окна[i].что.MaterialOverride = Краска("#15181d");
                        Звук("выключатель", -6f);
                    }
                break;
            case КартинаСна.СТЕНА:
                if (Раз(0, 0f)) Звук("вьюга", -5f, петля: true);
                // идёшь через ворота и дальше, прямо; снег стихает раньше, чем кончается
                float дошёл = 38f * Доля(t, 0f, 14.6f);
                Смотреть(new(0.04f * Mathf.Sin(t * 5f), 1.6f + 0.025f * Mathf.Abs(Mathf.Sin(t * 5f)), 4f - дошёл), 0, 1);
                if (_звучит.Count > 0 && IsInstanceValid(_звучит[0]))
                    _звучит[0].VolumeDb = -5f - 45f * Доля(t, 7.5f, 9.5f);
                _снег!.Emitting = t < 7.0f;
                _воздух.FogDensity = 0.045f - 0.03f * Доля(t, 7f, 11f);
                if (Раз(1, 10f)) Звук("лампа", -10f, петля: true);
                _лампа!.LightEnergy = 1.6f + 1.2f * Доля(t, 10f, 14f);
                break;
            default:
                if (Раз(0, 0f)) Звук("вьюга", -12f, петля: true);
                if (Раз(1, 5.6f)) Звук("дверь_открыть", -4f, высота: 0.8f);
                Смотреть(new(0.05f * Mathf.Sin(t * 4f), 1.6f + 0.02f * Mathf.Abs(Mathf.Sin(t * 4f)), 1f - 6.6f * Доля(t, 0f, 9f)), 0, -2);
                _створка!.RotationDegrees = new(0, -95f * Доля(t, 5.6f, 7.4f), 0);
                break;
        }
    }

    /// <summary>Проба: что снится и на какой секунде.</summary>
    public string Сейчас() => System.FormattableString.Invariant(
        $"{(_идёт ? _что.ToString() : "не снится")}, t {_t:0.00} из {_длится:0.0}, веки {_веки.Color.A:0.00}, просыпается {_проснулся:0.00}, звуков {_звучит.Count}, человек {(_человек is null ? "нет" : _человек.проигрыватель.CurrentAnimation.ToString())}");
}
