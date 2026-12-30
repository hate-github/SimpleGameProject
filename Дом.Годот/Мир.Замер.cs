// Мир встал (23.12.2026, черновик сюжета автора: «Снег висит в воздухе.
// Соседи стоят, кто как стоял… Старик в окне единственный поворачивает голову.
// И кивает»). Мир встаёт весь: кадра у него нет, тела — остаются твёрдыми,
// снежинки висят, где висели. Живых двое — герой и тот, кто в окне: он здесь
// тоже чужой. Зовёт его `ДомУзел.Замер.cs`. Мир можно и отпустить: герой лёг обратно.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Мир стоит.</summary>
    public bool Замер { get; private set; }

    private readonly List<CollisionObject3D> _замер_тела = new();
    private readonly List<GeometryInstance3D> _замер_частицы = new();
    private Node3D? _замер_своё;            // снег, прохожий, старик: только пока мир стоит
    private Node3D? _старик;
    private Взгляд3D? _старик_взгляд;
    private float _старик_рыск, _старик_повернул = -1f, _старик_кивнул = -1f;

    /// <summary>Кого метель застала во дворе: где стоит — пока мир стоит.</summary>
    public Vector3? Замерший { get; private set; }
    /// <summary>Лицо старика в окне — туда и смотрит герой.</summary>
    public Vector3? Старик_в_окне { get; private set; }

    public void Замереть(string? прохожий, string старик, int кв_старика)
    {
        if (Замер)
            return;
        Замер = true;
        // без хода тело выходит и из физики — герой провалился бы сквозь пол
        foreach (var т in Все_под<CollisionObject3D>(this))
            if (т.DisableMode == CollisionObject3D.DisableModeEnum.Remove)
            {
                т.DisableMode = CollisionObject3D.DisableModeEnum.KeepActive;
                _замер_тела.Add(т);
            }
        foreach (var ч in Все_под<GeometryInstance3D>(this))
            if (ч is GpuParticles3D or CpuParticles3D && ч.Visible)
            {
                ч.Visible = false;          // хлопья, дым и пар: вместо них — висящие
                _замер_частицы.Add(ч);
            }
        ProcessMode = ProcessModeEnum.Disabled;
        AddChild(_замер_своё = new Node3D { Name = "замерло", ProcessMode = ProcessModeEnum.Always });
        Висящий_снег(_замер_своё);
        if (прохожий is not null)
            Застать(прохожий, _замер_своё);
        Старик_к_окну(старик, кв_старика, _замер_своё);
    }

    public void Отмереть()
    {
        if (!Замер)
            return;
        Замер = false;
        foreach (var т in _замер_тела)
            if (IsInstanceValid(т))
                т.DisableMode = CollisionObject3D.DisableModeEnum.Remove;
        foreach (var ч in _замер_частицы)
            if (IsInstanceValid(ч))
                ч.Visible = true;
        _замер_тела.Clear();
        _замер_частицы.Clear();
        _замер_своё?.QueueFree();
        _замер_своё = _старик = null;
        _старик_взгляд = null;
        (Замерший, Старик_в_окне) = (null, null);
        _старик_повернул = _старик_кивнул = -1f;
        ProcessMode = ProcessModeEnum.Inherit;
        _комнаты_было.Clear();              // окно старика — снова как у всех
    }

    private static IEnumerable<T> Все_под<T>(Node узел) where T : Node
    {
        foreach (var р in узел.GetChildren())
        {
            if (р is T т)
                yield return т;
            foreach (var в in Все_под<T>(р))
                yield return в;
        }
    }

    /// <summary>Снежинки висят по всему двору перед домом: сквозь них идут, а они ни с места.</summary>
    private void Висящий_снег(Node3D куда)
    {
        const int СКОЛЬКО = 5200;
        var случай = new System.Random(12);
        var вещество = new StandardMaterial3D
        {
            AlbedoColor = new Color("#f4f8fb"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,       // в глубину не пишет — тушью не обводится
        };
        var много = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new SphereMesh { Radius = 0.014f, Height = 0.028f, RadialSegments = 5, Rings = 3, Material = вещество },
            InstanceCount = СКОЛЬКО,
        };
        float Х(float от, float до) => от + (float)случай.NextDouble() * (до - от);
        for (int i = 0; i < СКОЛЬКО; i++)
        {
            float мера = Х(0.6f, 1.5f);
            много.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * мера),
                                                          new Vector3(Х(-17, 17), Х(0.15f, 7.5f), -ГЛУБИНА - Х(0.25f, 19f))));
        }
        куда.AddChild(new MultiMeshInstance3D { Multimesh = много, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Name = "снег_висит" });
    }

    /// <summary>Во дворе — тот, кого застало посреди шага: нога над снегом.</summary>
    private void Застать(string id, Node3D куда)
    {
        if (Люди.Собрать(Люди.Цвета_соседа(id, Пальто(id), new Color("#c9a58c"))) is not { } м)
            return;
        var устье = new Vector3(6.45f, 0.1f, -9.5f);
        var к_двери = new Vector3(Проём_подъезда is Vector3 п ? Mathf.Sign(п.X - устье.X) : 1f, 0, 0);
        var где = устье + к_двери * 3.4f + new Vector3(0, 0, -2.2f);
        где.Y = 0.02f;
        var у = new Node3D { Position = где, Rotation = new(0, Mathf.Atan2(-к_двери.X, -к_двери.Z), 0) };
        куда.AddChild(у);
        у.AddChild(м.корень);
        const string клип = "Walk";
        if (м.проигрыватель.HasAnimation(клип))
        {
            м.проигрыватель.Play(клип);
            м.проигрыватель.Seek(м.проигрыватель.CurrentAnimationLength * 0.36, true);
            м.проигрыватель.Pause();
        }
        Замерший = где + Vector3.Up * 1.4f;
    }

    /// <summary>
    /// Старик у своего окна: комната за стеклом рисуется шейдером, и человеку
    /// в ней места нет — он в своём маленьком мире, а на стекле его видно.
    /// </summary>
    private void Старик_к_окну(string id, int кв, Node3D куда)
    {
        if (!_стёкла_квартир.TryGetValue(кв, out var стекло) || !IsInstanceValid(стекло) || Стекло_во_двор(стекло) is not Стекло с)
        {
            GD.PrintErr($"[ячейка] у кв.{кв} нет окна во двор — кивнуть некому");
            return;
        }
        _окно_старика_цело = false;             // здесь он в своём маленьком мире, а не в логове
        if (_силуэты_во_двор.TryGetValue(кв, out var тень) && IsInstanceValid(тень))
            тень.Visible = false;
        if (_силуэты.TryGetValue(кв, out тень) && IsInstanceValid(тень))
            тень.Visible = false;
        Vector3 В(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
        var (вдоль, наружу, середина) = (В(с.вдоль), В(с.наружу), В(с.середина));
        if (_комнаты.TryGetValue(кв, out var плоскости))
            foreach (var (пл, _) in плоскости)
                if (IsInstanceValid(пл))
                    пл.Visible = false;
        // своя комната — светлая, шторы настежь
        if (_прихожие_окон.TryGetValue(кв, out var прихожая))
            foreach (var (пл, мат) in Комнаты_у(кв, стекло, прихожая))
            {
                пл.Reparent(куда);
                пл.Visible = true;
                мат.SetShaderParameter("shown", 1f);
                мат.SetShaderParameter("light_col", new Color("#ffcf8a"));
                мат.SetShaderParameter("veil", 0f);
                мат.SetShaderParameter("drawn", 0f);
            }
        var вид = new SubViewport
        {
            OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(Mathf.RoundToInt(с.ширина * 300), Mathf.RoundToInt(с.высота * 300)),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        куда.AddChild(вид);
        вид.AddChild(new WorldEnvironment { Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0, 0, 0, 0),
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#9a9496"), AmbientLightEnergy = 0.5f,
        } });
        вид.AddChild(new OmniLight3D { Position = new(0.7f, 2.2f, 0.9f), LightColor = new Color("#ffc27a"), LightEnergy = 0.8f, OmniRange = 5f });
        вид.AddChild(new OmniLight3D { Position = new(-0.8f, 1.9f, -1.5f), LightColor = new Color("#cfe0f0"), LightEnergy = 0.35f, OmniRange = 5f });
        if (Люди.Собрать(Люди.Цвета_соседа(id, Пальто(id), new Color("#c9a58c"))) is { } м)
        {
            // стоит вполоборота: смотрел в комнату, а не во двор; лицо — мимо переплёта
            _старик = new Node3D { Position = new(0.2f, 0, 0.25f), Rotation = new(0, СТАРИК_БОКОМ, 0) };
            вид.AddChild(_старик);
            _старик.AddChild(м.корень);
            Сосед3D.Без_шапки(м.корень);            // он дома
            if (м.проигрыватель.HasAnimation("Idle"))
                м.проигрыватель.Play("Idle");
            if (Взгляд3D.Можно(м.скелет))
                м.скелет.AddChild(_старик_взгляд = new Взгляд3D());
        }
        // камера — глазами двора: стекло вписано в кадр ровно
        const float ДАЛЬ = 3.2f;
        float низ = Дом.Экран.Комнаты.ПОДОКОННИК, над = низ + с.высота / 2;
        var глаз = new Camera3D
        {
            Position = new(0, над, -ДАЛЬ), RotationDegrees = new(0, 180, 0), Current = true,
            Fov = Mathf.RadToDeg(2f * Mathf.Atan(с.высота / 2 / (ДАЛЬ - 0.1f))),
        };
        вид.AddChild(глаз);
        var лист = new MeshInstance3D
        {
            Name = "старик_в_окне", Mesh = new QuadMesh { Size = new Vector2(с.ширина, с.высота) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoTexture = вид.GetTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha, TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
            },
        };
        куда.AddChild(лист);
        лист.GlobalTransform = new Transform3D(new Basis(вдоль, Vector3.Up, наружу), середина + наружу * 0.012f);
        Старик_в_окне = середина + Vector3.Up * (1.58f - над);
    }

    private const float СТАРИК_БОКОМ = 1.25f;

    /// <summary>Окно квартиры во двор — ближнее к устью подвала.</summary>
    private Стекло? Стекло_во_двор(MeshInstance3D стекло)
    {
        if (стекло.Mesh is not { } меш)
            return null;
        var т = стекло.GlobalTransform;
        var углы = new List<System.Numerics.Vector3>();
        foreach (var v in меш.GetFaces())
        {
            var в = т * v;
            углы.Add(new(в.X, в.Y, в.Z));
        }
        var устье = new Vector3(6.45f, 0.1f, -9.5f);
        return Дом.Экран.Комнаты.Стёкла(углы, System.Numerics.Vector3.Zero)
            .Where(с => с.наружу.Z < -0.5f).OrderBy(с => Mathf.Abs(с.середина.X - устье.X)).Cast<Стекло?>().FirstOrDefault();
    }

    public void Старик_повернуться() => _старик_повернул = 0f;
    public void Старик_кивнуть() => _старик_кивнул = 0f;

    /// <summary>Единственный, кто здесь ещё живёт.</summary>
    public void Замер_кадр(float dt)
    {
        if (_старик is null)
            return;
        if (_старик_повернул >= 0f)
        {
            // сначала голова, за ней — плечи
            _старик_повернул += dt;
            float голова = Mathf.SmoothStep(0.3f, 1.5f, _старик_повернул), плечи = Mathf.SmoothStep(0.9f, 2.5f, _старик_повернул);
            _старик_рыск = СТАРИК_БОКОМ * (1f - 0.75f * плечи);
            _старик.Rotation = new(0, _старик_рыск, 0);
            if (_старик_взгляд is not null)
                _старик_взгляд.Поворот = -_старик_рыск * голова;
        }
        if (_старик_кивнул >= 0f && _старик_взгляд is not null)
        {
            _старик_кивнул += dt;
            _старик_взгляд.Кивок = _старик_кивнул < 1.5f ? 0.34f * Mathf.Sin(Mathf.Pi * _старик_кивнул / 1.5f) : 0f;
        }
    }
}
