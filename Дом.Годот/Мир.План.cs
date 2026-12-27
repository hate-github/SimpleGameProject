// Призраки укреплений (F2 27.12.2026, № 37: «когда игрок берёт план с полки, показывается полупрозрачно, как
// будут выглядеть улучшения»). Призрак — копия того же узла, что потом встанет (`Мир.Укрепления.cs`), под
// прозрачной краской: где светится, там и появится (№ 25). Твёрдости у него нет, взгляд ловит его
// по своим коробкам (`План_под`), а не лучом прицела: дверь и окно под ним остаются собой.
//
// На полотне двери места поделены по высоте: внизу доски, посередине засов, сверху железо; полоса у ручки —
// сама дверь, иначе с планом в руке её было бы не открыть.

using Godot;
using Дом.Экран;
using Дом.Ядро;

namespace Дом.Годот;

public partial class Мир
{
    private const string ПРИЗРАК = @"
shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never, shadows_disabled;
uniform vec3 tint : source_color = vec3(0.5, 0.77, 0.91);
uniform float body = 0.07;
uniform float lines = 0.30;
varying vec3 place;
void vertex() { place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	// штриховка наискось, как на листе; край ярче
	float s = (place.x + place.y * 0.9 + place.z) * 14.0;
	float w = fwidth(s);
	float hatch = 1.0 - smoothstep(0.07, 0.07 + w * 1.5, abs(fract(s) - 0.5));
	hatch = mix(hatch, 0.14, clamp(w * 2.5, 0.0, 1.0));
	float rim = pow(1.0 - clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0), 2.0);
	ALBEDO = tint;
	ALPHA = clamp(body + hatch * lines + rim * 0.25, 0.0, 0.92);
}";

    private sealed class Призрак
    {
        public required string id;
        public required string часть;
        public required Node3D узел;
        public required Node3D оси;              // в чьих координатах коробка
        public required Aabb коробка;
        public readonly List<GeometryInstance3D> сетки = new();
    }

    private readonly List<Призрак> _призраки = new();
    private ShaderMaterial? _мат_призрака, _мат_выбран;
    private ulong _построен_кадр;
    private string? _призрак_выбран;
    private MeshInstance3D? _план_на_полке;

    /// <summary>Слева ли квартира от лестницы: на листе её чертят зеркально.</summary>
    public bool Своя_зеркальна => Сторона(_своя) < 0;

    /// <summary>Мир строят заново: прежние призраки и места прорыва — в прежнем мире.</summary>
    private void План_сначала()
    {
        _призраки.Clear();
        _призрак_выбран = null;
        _план_на_полке = null;
        _места_лазов.Clear();
        _места_собраны = false;
        _построен_кадр = Engine.GetPhysicsFrames();
    }

    private ShaderMaterial Мат_призрака(bool выбран)
    {
        ref var м = ref выбран ? ref _мат_выбран : ref _мат_призрака;
        if (м is not null)
            return м;
        м = new ShaderMaterial { Shader = _мат_призрака?.Shader ?? _мат_выбран?.Shader ?? new Shader { Code = ПРИЗРАК } };
        if (выбран)
        {
            м.SetShaderParameter("tint", new Color("#93d8ff"));
            м.SetShaderParameter("body", 0.20f);
            м.SetShaderParameter("lines", 0.50f);
        }
        return м;
    }

    /// <summary>Прогреть краску призрака в темноте: крошкой перед камерой, на несколько кадров.</summary>
    public void План_прогреть(Camera3D камера)
    {
        foreach (bool выбран in new[] { false, true })
        {
            var крошка = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = Vector3.One * 0.004f }, MaterialOverride = Мат_призрака(выбран),
                Position = new Vector3(выбран ? 0.01f : -0.01f, 0, -0.8f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            камера.AddChild(крошка);
            GetTree().CreateTimer(0.6).Timeout += () => { if (IsInstanceValid(крошка)) крошка.QueueFree(); };
        }
    }

    /// <summary>Показать призраки ступеней; те, что уже стоят, — остаются. false — мир ещё не готов, спросить позже.</summary>
    public bool План_показать(IReadOnlyList<СтупеньУкрепления> что)
    {
        if (_своя_створка is null || Engine.GetPhysicsFrames() < _построен_кадр + 3)
            return false;
        Укрепления_мест(null, всё_равно: true);
        for (int i = _призраки.Count - 1; i >= 0; i--)
            if (!что.Any(с => с.id == _призраки[i].id) || !IsInstanceValid(_призраки[i].узел))
            {
                if (IsInstanceValid(_призраки[i].узел))
                    _призраки[i].узел.QueueFree();
                _призраки.RemoveAt(i);
            }
        foreach (var с in что)
            if (_призраки.All(п => п.id != с.id) && Призрак_собрать(с) is { } п)
                _призраки.Add(п);
        return true;
    }

    /// <summary>Лист убрали — и призраков нет.</summary>
    public void План_убрать()
    {
        foreach (var п in _призраки)
            if (IsInstanceValid(п.узел))
                п.узел.QueueFree();
        _призраки.Clear();
        _призрак_выбран = null;
    }

    private Призрак? Призрак_собрать(СтупеньУкрепления с)
    {
        Node3D узел, куда;
        if (с.id is "лист_на_двери" or "обварка")
        {
            // железо на двери строит `Укрепление`: здесь — только сторона квартиры
            if (_двери.FirstOrDefault(д => д.квартира == _своя) is not { } дверь || !IsInstanceValid(дверь.узел))
                return null;
            _железо_двери ??= Железо_листом(false);
            (узел, куда) = (new Node3D(), дверь.узел);
            float в_дом = дверь.в_дом;
            if (с.id == "обварка")
                Обварить(узел, -в_дом * (дверь.лицо + 0.003f), -в_дом, К_ручке(дверь));
            else
                Обшить(узел, -в_дом * дверь.лицо, -в_дом, 0.003f, К_ручке(дверь));
        }
        else
        {
            var образец = _свои_укрепления.FirstOrDefault(у => у.id == с.id && IsInstanceValid(у.что)).что;
            if (образец?.GetParent() is not Node3D родитель)
                return null;
            (узел, куда) = ((Node3D)образец.Duplicate(), родитель);
        }
        узел.Name = "ghost_" + _призраки.Count;
        узел.Visible = true;
        var п = new Призрак { id = с.id, часть = с.часть, узел = узел, оси = куда, коробка = default };
        Aabb? вокруг = null;
        Одеть(узел, Transform3D.Identity);
        void Одеть(Node у, Transform3D т)
        {
            if (у is Node3D три)
                т *= три.Transform;
            foreach (var р in у.GetChildren())
            {
                if (р is CollisionObject3D)
                    р.Free();
                else
                    Одеть(р, т);
            }
            if (у is not GeometryInstance3D г)
                return;
            г.MaterialOverride = Мат_призрака(false);
            г.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            п.сетки.Add(г);
            var край = т * г.GetAabb();
            вокруг = вокруг is { } в ? в.Merge(край) : край;
        }
        if (вокруг is not { } к)
        {
            узел.Free();
            return null;
        }
        куда.AddChild(узел);
        п.коробка = Зона(с, к);
        return п;
    }

    /// <summary>Куда смотреть, чтобы попасть: у двери — полоса полотна по высоте, у прочего — сам призрак с запасом.</summary>
    private static Aabb Зона(СтупеньУкрепления с, Aabb к)
    {
        if (с.id == "распорка" || с.часть is not (Укрепления.ДОСКИ or Укрепления.ДВЕРЬ or Укрепления.ЖЕЛЕЗО))
            return к.Grow(0.07f);
        var (низ, верх) = ПланУкреплений.Полоса(с.часть);
        return new Aabb(new Vector3(к.Position.X - 0.03f, низ, -0.45f), new Vector3(к.Size.X + 0.06f, верх - низ, 0.9f));
    }

    /// <summary>
    /// Что по плану под прицелом: ближняя коробка на луче, если её ничто не загораживает. Каждый кадр,
    /// пока план в руке; луч мира — только когда коробка поймана.
    /// </summary>
    public string? План_под(Vector3 от, Vector3 куда, Rid герой)
    {
        Призрак? какой = null;
        float ближе = ПланУкреплений.ДОСТАТЬ;
        foreach (var п in _призраки)
        {
            if (!IsInstanceValid(п.оси) || !IsInstanceValid(п.узел))
                continue;
            var в = п.оси.GlobalTransform.AffineInverse();
            if (Сквозь(п.коробка, в * от, в.Basis * куда) is { } д && д < ближе)
                (какой, ближе) = (п, д);
        }
        if (какой is null)
            return null;
        _луч_плана ??= new PhysicsRayQueryParameters3D { CollisionMask = 1u | Хранилище.СЛОЙ_МЕБЕЛИ };
        if (!_луч_без_героя)
        {
            _луч_плана.Exclude = new Godot.Collections.Array<Rid> { герой };
            _луч_без_героя = true;
        }
        _луч_плана.From = от;
        _луч_плана.To = от + куда * Mathf.Max(0f, ближе - 0.12f);
        using var попал = GetWorld3D().DirectSpaceState.IntersectRay(_луч_плана);
        return попал.Count > 0 ? null : какой.id;
    }

    private PhysicsRayQueryParameters3D? _луч_плана;
    private bool _луч_без_героя;

    /// <summary>Сколько по лучу до коробки: null — мимо; изнутри — ноль.</summary>
    private static float? Сквозь(Aabb к, Vector3 от, Vector3 куда)
    {
        float ближе = 0f, дальше = float.MaxValue;
        for (int i = 0; i < 3; i++)
        {
            float а = к.Position[i] - от[i], б = а + к.Size[i];
            if (Mathf.Abs(куда[i]) < 1e-6f)
            {
                if (а > 0 || б < 0)
                    return null;
                continue;
            }
            (а, б) = (а / куда[i], б / куда[i]);
            (ближе, дальше) = (Mathf.Max(ближе, Mathf.Min(а, б)), Mathf.Min(дальше, Mathf.Max(а, б)));
        }
        return ближе <= дальше ? ближе : null;
    }

    /// <summary>Подсветить то, на что смотрят; null — ничего.</summary>
    public void План_выбран(string? id)
    {
        if (_призрак_выбран == id)
            return;
        _призрак_выбран = id;
        foreach (var п in _призраки)
            foreach (var г in п.сетки)
                if (IsInstanceValid(г))
                    г.MaterialOverride = Мат_призрака(п.id == id);
    }

    /// <summary>Часть квартиры у призрака и точка, над которой вешать меню.</summary>
    public (string часть, Vector3 над)? План_где(string id)
        => _призраки.FirstOrDefault(п => п.id == id) is { } п && IsInstanceValid(п.оси)
            ? (п.часть, п.оси.GlobalTransform * п.коробка.GetCenter()) : null;

    /// <summary>Проба: какие призраки стоят и где.</summary>
    public string План_видно()
        => string.Join("; ", _призраки.Where(п => IsInstanceValid(п.узел)).Select(п =>
        {
            var г = п.оси.GlobalTransform * п.коробка.GetCenter();
            return $"{п.id} ({г.X:0.00}, {г.Y:0.00}, {г.Z:0.00}){(п.id == _призрак_выбран ? "*" : "")}";
        }));

    // ---------- лист на полке ----------

    /// <summary>Место листа: прислонён к стене на доске с картой, рядом с ней (зовёт `Полка`).</summary>
    private void План_на_полку(Vector3 где, float рыск)
    {
        _план_на_полке = new MeshInstance3D
        {
            Name = "plan_sheet", Mesh = new QuadMesh { Size = new Vector2(0.33f, 0.22f) }, Position = где,
            RotationDegrees = new Vector3(-13, рыск, 0), Visible = false,
        };
        AddChild(_план_на_полке);
    }

    /// <summary>Лежит ли план на полке — и как он нарисован.</summary>
    public void План_лист(bool лежит, Texture2D? рисунок)
    {
        if (_план_на_полке is not { } л || !IsInstanceValid(л))
            return;
        if (лежит && рисунок is not null && л.MaterialOverride is null)
            л.MaterialOverride = new StandardMaterial3D { AlbedoTexture = рисунок, Roughness = 0.95f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        л.Visible = лежит;
    }
}
