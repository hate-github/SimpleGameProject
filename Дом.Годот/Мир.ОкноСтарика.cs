// Окно старика со двора — в его настоящую комнату (29.12.2026, F2 № 26: «у безумца же уже сделанная квартира,
// так почему до сих пор показывается спрайт обычный, должна быть видна квартира»).
//
// Комната у него одна — логово (`Мир.Логово.cs`), и стоит она далеко от дома. Стекло кв.1 — проём в неё:
// вторая камера стоит перед окном логова так же, как герой перед окном дома, и рама её кадра — ровно стекло
// (сдвинутая пирамида, `Camera3D.SetFrustum`). Подошёл сбоку — видно другой угол комнаты, как в настоящем окне.
// Кого сценарий держит у окна (`Держит_у_окна`), тот стоит за этим окном сам, а не тенью на стекле.
//
// Второе окно кв.1 во двор — под железом: старик заложил его листом изнутри.
// Кадр комнаты считается, только пока герой снаружи, близко и окно в поле зрения; иначе камера стоит.
// Разобрана квартира, выбито или сгорело окно — стекло как у всех (`Окно_снаружи`).

using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private const int ОКНО_СТАРИКА_ТОЧЕК = 384;                 // высота кадра комнаты
    private const float ОКНО_СТАРИКА_ДАЛЬШЕ = 34f;

    /// <summary>Прутья, которых камера окна не видит.</summary>
    private const uint СЛОЙ_ЧАСТОЙ_РЕШЁТКИ = 1u << 15;

    /// <summary>Стекло: комната за ним — ярче, чем её видно изнутри (снаружи день и снег), поверх — отсвет двора.</summary>
    private const string СТЕКЛО_СТАРИКА = """
        shader_type spatial;
        render_mode unshaded, cull_back, shadows_disabled;
        uniform sampler2D room : source_color, filter_linear, repeat_disable;
        uniform float gain = 1.6;
        uniform vec3 sky : source_color = vec3(0.55, 0.66, 0.82);
        void fragment() {
            vec3 c = texture(room, UV).rgb * gain;
            c /= 1.0 + 0.45 * c;            // лампа и белое не выгорают в жёлтое
            float slant = smoothstep(0.35, 0.0, abs(fract((UV.x * 0.8 + UV.y) * 0.9 + 0.1) - 0.5) * 2.0);
            ALBEDO = c + sky * (0.035 + 0.06 * slant);
        }
        """;

    private SubViewport? _комната_старика;
    private Camera3D? _глаз_комнаты;
    private MeshInstance3D? _стекло_старика, _лист_старика;
    private Стекло _окно_старика_где;
    private bool _окно_старика_цело = true;
    private string? _у_окна_стоит;

    private static Vector3 В(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    /// <summary>Квартира, у которой окно — настоящее.</summary>
    private int? _кв_старика;
    private int _квартира_старика, _у_окна_ход;

    /// <summary>Стёкла квартиры поставлены — у старика за ними комната, а не рисунок. Зовётся, когда стекло в дереве.</summary>
    private void Окно_старика_построить(int кв, MeshInstance3D стекло)
    {
        Окно_старика_забыть();
        _кв_старика = кв;
        if (стекло.Mesh is not { } меш || _логово is null)
            return;
        var т = стекло.GlobalTransform;
        var углы = меш.GetFaces().Select(v => т * v).Select(в => new System.Numerics.Vector3(в.X, в.Y, в.Z)).ToList();
        var во_двор = Комнаты.Стёкла(углы, System.Numerics.Vector3.Zero).Where(с => с.наружу.Z < -0.5f).OrderByDescending(с => с.ширина).ToList();
        if (во_двор.Count == 0)
            return;
        var с = _окно_старика_где = во_двор[0];
        _комната_старика = new SubViewport
        {
            Name = "комната_старика", Size = new Vector2I(Mathf.RoundToInt(ОКНО_СТАРИКА_ТОЧЕК * с.ширина / с.высота), ОКНО_СТАРИКА_ТОЧЕК),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Msaa3D = Viewport.Msaa.Disabled, PositionalShadowAtlasSize = 0,
        };
        AddChild(_комната_старика);
        _глаз_комнаты = new Camera3D
        {
            Current = true, CullMask = 0xFFFFF & ~СЛОЙ_ЧАСТОЙ_РЕШЁТКИ,
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black,
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#d8b890"), AmbientLightEnergy = 1.15f,
            },
        };
        _комната_старика.AddChild(_глаз_комнаты);
        MeshInstance3D Лист(Стекло где, Material краска, string имя)
        {
            var л = new MeshInstance3D
            {
                Name = имя, Mesh = new QuadMesh { Size = new Vector2(где.ширина, где.высота) }, MaterialOverride = краска,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(л);
            л.GlobalTransform = new Transform3D(new Basis(В(где.вдоль), Vector3.Up, В(где.наружу)), В(где.середина) + В(где.наружу) * 0.008f);
            return л;
        }
        var стекло_краска = new ShaderMaterial { Shader = new Shader { Code = СТЕКЛО_СТАРИКА } };
        стекло_краска.SetShaderParameter("room", _комната_старика.GetTexture());
        _стекло_старика = Лист(с, стекло_краска, "стекло_старика");
        if (во_двор.Count > 1)
        {
            var железо = Лист_логова("sheet_steel");
            железо.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
            железо.AlbedoColor = new Color("#7d8794");        // за стеклом, в тени стены
            _лист_старика = Лист(во_двор[1], железо, "окно_под_железом");
        }
    }

    private void Окно_старика_забыть()
    {
        foreach (Node? н in new Node?[] { _комната_старика, _стекло_старика, _лист_старика })
            if (н is not null && IsInstanceValid(н))
                н.QueueFree();
        (_комната_старика, _глаз_комнаты, _стекло_старика, _лист_старика) = (null, null, null, null);
        _кв_старика = null;
        _у_окна_стоит = null;
        _окно_старика_цело = true;
    }

    /// <summary>Кадр окна: где глаза героя перед стеклом, там камера перед окном логова.</summary>
    private void Окно_старика_кадр()
    {
        if (_кв_старика is null)
        {
            int кв = _квартира_старика;
            if (кв == 0 || !_стёкла_квартир.TryGetValue(кв, out var стекло) || !IsInstanceValid(стекло) || !стекло.IsInsideTree())
                return;
            Окно_старика_построить(кв, стекло);
        }
        if (_комната_старика is not { } вид || _глаз_комнаты is not { } глаз || _стекло_старика is not { } лист)
            return;
        лист.Visible = _окно_старика_цело;
        if (_лист_старика is { } железо)
            железо.Visible = _окно_старика_цело;
        var с = _окно_старика_где;
        Vector3 середина = В(с.середина), наружу = В(с.наружу), вдоль = В(с.вдоль);
        bool смотрят = false;
        if (_окно_старика_цело && GetViewport().GetCamera3D() is { } герой)
        {
            var к = герой.GlobalPosition - середина;
            float d = к.Dot(наружу);
            if (d > 0.12f && к.Length() < ОКНО_СТАРИКА_ДАЛЬШЕ && Окно_в_кадре(герой, середина, вдоль, с))
            {
                смотрят = true;
                float u = к.Dot(вдоль), v = к.Y;
                // окно логова — в левой стене: наружу −X, «вправо снаружи» — +Z
                var окно = Логово_точка(-Логово.Ш / 2, Логово.ОКНО_Z, (Логово.ОКНО_НИЗ + Логово.ОКНО_ВЕРХ) / 2);
                глаз.GlobalTransform = new Transform3D(Basis.LookingAt(Vector3.Right, Vector3.Up), окно + new Vector3(-d, v, u));
                глаз.SetFrustum(с.высота, new Vector2(-u, -v), d, d + 9f);
            }
        }
        вид.RenderTargetUpdateMode = смотрят ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        Старик_у_окна_кадр(смотрят ? глаз.GlobalPosition : null);
    }

    private static bool Окно_в_кадре(Camera3D герой, Vector3 середина, Vector3 вдоль, Стекло с)
    {
        foreach (float a in new[] { 0f, -0.5f, 0.5f })
            foreach (float b in new[] { 0f, -0.5f, 0.5f })
                if (герой.IsPositionInFrustum(середина + вдоль * (a * с.ширина) + Vector3.Up * (b * с.высота)))
                    return true;
        return false;
    }

    /// <summary>Сценарий держит старика у окна — он стоит в своей комнате у стекла, лицом к тому, кто смотрит.</summary>
    private void Старик_у_окна_кадр(Vector3? смотрит)
    {
        bool надо = _кв_старика is int кв && Держит_у_окна == кв && _окно_старика_цело;
        if (!надо)
        {
            if (_у_окна_стоит is not null)
            {
                _у_окна_стоит = null;
                if (_у_окна_ход == _логово_ход)      // сцена у него дома уже идёт — она хозяйка
                    Логово_сначала();
            }
            return;
        }
        var где = Логово_точка(Логово.У_ОКНА.x, Логово.У_ОКНА.z);
        var лицом = смотрит ?? где + Vector3.Left;
        if (_у_окна_стоит is null)
        {
            _у_окна_стоит = Логово.ХОЗЯИН;
            Логово_сначала();
            Логово_встать(Логово.ХОЗЯИН, "", "сзади", лицом);
            _у_окна_ход = _логово_ход;
        }
        if (Логово_псих is not { } ф)
            return;
        float рыск = Лицом_к(где, лицом);
        if (ф.GlobalPosition.DistanceTo(где) > 0.05f || Mathf.Abs(Mathf.Wrap(Mathf.RadToDeg(ф.Rotation.Y) - рыск, -180f, 180f)) > 14f)
        {
            ф.Position = где;
            ф.Встать(где, рыск, $"сосед_{Логово.ХОЗЯИН}", твёрдый: false);
        }
    }

    /// <summary>Точка на стекле, где его видно, — на неё наводят взгляд; не стоит — null.</summary>
    private Vector3? Старик_на_стекле => _у_окна_стоит is not null && _стекло_старика is { Visible: true }
        ? В(_окно_старика_где.середина) + В(_окно_старика_где.наружу) * 0.02f : null;

    /// <summary>Проба: что за стеклом старика.</summary>
    public string Окно_старика_вид()
        => _кв_старика is null ? "окна старика нет"
           : $"кв.{_кв_старика}: окно {_окно_старика_где.ширина:0.00}×{_окно_старика_где.высота:0.00} у {_окно_старика_где.середина}, цело {_окно_старика_цело}, "
             + $"кадр {_комната_старика?.RenderTargetUpdateMode}, у окна {_у_окна_стоит ?? "никого"} {Логово_псих?.GlobalPosition}, глаз {_глаз_комнаты?.GlobalPosition}";
}
