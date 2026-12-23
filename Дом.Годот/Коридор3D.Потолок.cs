// Глаз над коридором (правка автора 23.12.2026: «когда находишь ключ — чтобы потолок
// отрывался и сверху был глаз, на него зафиксировано внимание, а то непонятно,
// откуда голос»). Потолок клетки, где стоит герой, дрожит, отрывается и уходит
// вверх вместе с лампой; над проёмом — пустота, и в неё смотрит глаз.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Коридор3D
{
    /// <summary>Глаз над полом, его радиус и на сколько он впереди героя, м: прямо
    /// над головой взгляд не навести — рыска там нет.</summary>
    private const float ГЛАЗ_Y = 7.2f, ГЛАЗ_R = 2.7f, ГЛАЗ_ВПЕРЕДИ = 1.9f;
    /// <summary>Дрожит до срыва и летит вверх, с.</summary>
    private const float ДРОЖИТ = 0.7f, СРЫВ = 0.9f;

    private Node3D? _над;
    private ShaderMaterial? _глаз;
    private MeshInstance3D? _глаз_лист;
    private OmniLight3D? _глаз_свет;
    private double _сорван = -1;

    /// <summary>Глаз над проёмом — туда герой и смотрит, пока он говорит.</summary>
    public Vector3? Глаз_где => IsInstanceValid(_глаз_лист) ? _глаз_лист!.GlobalPosition : null;

    /// <summary>Сорвать потолок над героем. Второй раз — в другом месте, если отбежал.</summary>
    public void Потолок(Герой герой)
    {
        var от = герой.GlobalPosition - GlobalPosition;
        var тут = Коридор.Клетка(от.X, от.Z);
        var середина = new Vector3(тут.x * Ш, 0, тут.z * Ш);
        // к середине клетки: там проём шире, а за спиной глаз срезал бы чужой потолок
        var вперёд = (середина - от) with { Y = 0 };
        вперёд = вперёд.Length() > 0.5f ? вперёд.Normalized() : -герой.GlobalBasis.Z;
        if (IsInstanceValid(_над))
            _над!.QueueFree();
        AddChild(_над = new Node3D { Name = "над_потолком" });
        // стоит у границы клеток — рвётся и соседняя
        Сорвать(тут);
        for (int с = 0; с < 4; с++)
            if (Коридор.Открыто(тут.x, тут.z, с) && (от - середина).Dot(ВПЕРЁД[с]) > 1.2f)
                Сорвать((тут.x + Коридор.СТОРОНЫ[с].x, тут.z + Коридор.СТОРОНЫ[с].z));
        // пустота: чёрный лист выше глаза — за проёмом нет ни неба, ни дома
        var тьма = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("#060303"), DisableFog = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        _над.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(90, 90) }, Position = от with { Y = ГЛАЗ_Y + 3.5f }, MaterialOverride = тьма });
        _глаз = Зал3D.Глаз_краска(Настроение.ЗЛОСТЬ);
        _глаз.SetShaderParameter("lid", 0f);
        _глаз_лист = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = Vector2.One * ГЛАЗ_R * 2 * ЛицоГлаза.РИСУНОК }, MaterialOverride = _глаз,
            Position = (от + вперёд * ГЛАЗ_ВПЕРЕДИ) with { Y = ГЛАЗ_Y },
        };
        _над.AddChild(_глаз_лист);
        // лицом — к герою, верхом — от него: так его и видит задравший голову
        var к_герою = (от + Vector3.Up * 1.6f - _глаз_лист.Position).Normalized();
        var вправо = вперёд.Cross(Vector3.Up).Normalized();
        _глаз_лист.Basis = new Basis(вправо, к_герою.Cross(вправо), к_герою);
        _глаз_свет = new OmniLight3D
        {
            Position = (от + вперёд * 0.4f) with { Y = В + 1.4f }, LightColor = new Color("#ff8a4a"), LightEnergy = 0f, OmniRange = 9f, OmniAttenuation = 0.7f,
        };
        _над.AddChild(_глаз_свет);
        _сорван = 0;
        Точка("скрежет", от with { Y = В }, -3f, 8f, 40f, false);
        Точка("бездна", от with { Y = ГЛАЗ_Y }, -6f, 12f, 60f, true, _над);
    }

    private void Сорвать((int x, int z) к)
    {
        if (!_клетки.TryGetValue(к, out var клетка) || клетка.потолок is not { } лист)
            return;
        клетка.потолок = null;
        Гореть(клетка, false);
        var д = лист.CreateTween();
        for (int i = 0; i < 10; i++)
            д.TweenProperty(лист, "position:y", i % 2 == 0 ? 0.035f : 0f, ДРОЖИТ / 10);
        д.TweenProperty(лист, "position:y", 9f, СРЫВ).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        д.Parallel().TweenProperty(лист, "rotation:x", 0.5f, СРЫВ).SetEase(Tween.EaseType.In);
        д.Parallel().TweenProperty(клетка.лампа, "position:y", 11f, СРЫВ).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        д.TweenCallback(Callable.From(() => { лист.QueueFree(); клетка.лампа.Visible = false; }));
        // рваный край и крошка: штукатурка сыплется, пока отрывает
        var жребий = new System.Random(к.x * 31 + к.z * 17 + 5);
        float Раз(float а, float б) => а + (float)жребий.NextDouble() * (б - а);
        for (int с = 0; с < 4; с++)
        {
            var вперёд = ВПЕРЁД[с];
            var вбок = new Vector3(-вперёд.Z, 0, вперёд.X);
            bool открыто = Коридор.Открыто(к.x, к.z, с);
            float даль = открыто ? Ш / 2 : П;
            for (float м = -П + 0.12f; м < П; м += Раз(0.16f, 0.34f))
                Брус(new(Раз(0.10f, 0.30f), Раз(0.03f, 0.12f), Раз(0.10f, 0.26f)), вперёд * (даль - 0.05f) + вбок * м + Vector3.Up * (В - 0.02f), _потолок, клетка.узел)
                    .RotationDegrees = new(Раз(-25, 25), Раз(0, 180), Раз(-25, 25));
        }
        for (int i = 0; i < 16; i++)
        {
            var кусок = Брус(new(Раз(0.04f, 0.16f), Раз(0.02f, 0.05f), Раз(0.04f, 0.14f)), new(Раз(-П, П) * 0.9f, В - 0.05f, Раз(-П, П) * 0.9f), _потолок, клетка.узел);
            var т = кусок.CreateTween();
            т.TweenInterval(Раз(0.1f, ДРОЖИТ + 0.5f));
            т.TweenProperty(кусок, "position:y", 0.02f, 0.62f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            т.Parallel().TweenProperty(кусок, "rotation", new Vector3(Раз(-3, 3), Раз(-3, 3), Раз(-3, 3)), 0.62f);
        }
    }

    public void Лицо(Настроение н)
    {
        if (_глаз is not null)
            Зал3D.Глаз_лицом(_глаз, ЛицоГлаза.У(н));
    }

    /// <summary>Глаза больше нет: погас свет или герой побежал.</summary>
    private void Глаз_убрать()
    {
        if (IsInstanceValid(_над))
            _над!.QueueFree();
        _над = null;
        _глаз = null;
        _глаз_лист = null;
        _глаз_свет = null;
        _сорван = -1;
    }

    private void Глаз_кадр(float dt, Герой герой)
    {
        if (_сорван < 0 || _глаз is null)
            return;
        _сорван += dt;
        // открывается, когда потолок уже ушёл из кадра
        float открыт = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((float)(_сорван - ДРОЖИТ - СРЫВ * 0.7f) / 0.5f, 0f, 1f));
        _глаз.SetShaderParameter("t", (float)_t);
        _глаз.SetShaderParameter("lid", открыт);
        if (_глаз_свет is not null)
            _глаз_свет.LightEnergy = 1.5f * открыт;
    }
}
