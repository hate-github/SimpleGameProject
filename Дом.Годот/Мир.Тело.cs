// Тело в одеяле (25.12.2026, пересмотр мини-игр, раздел 4): в квартире героя, на площадке у его двери
// и под его окном во дворе. Кто и где лежит — `Дом.Ядро.Убитые`, дела — `ДомУзел.Тело.cs`, модели —
// `конвейер/тело_кодом.py`. Место на полу ищется само: ближайшее к двери, где тело ложится целиком, —
// мимо мебели, стен, проёмов и ступеней. Стенок у тела нет: пройти над ним можно, застрять на нём — нет.

using Godot;
using Дом.Ядро;

namespace Дом.Годот;

public partial class Мир
{
    private const string ТЕЛА = "res://модели/тело/";
    private const float ТЕЛО_ДЛИНА = 1.84f, ТЕЛО_ШИРЕ = 0.56f, ТЕЛО_ВЫСОТА = 0.24f;

    private readonly Dictionary<ГдеТело, (string id, Node3D узел, Предмет предмет)> _тела = new();

    /// <summary>Предмет у тела, что лежит здесь, — подсказку и дело ставит узел.</summary>
    public Предмет? Тело_предмет(ГдеТело где)
        => _тела.TryGetValue(где, out var т) && IsInstanceValid(т.предмет) ? т.предмет : null;

    /// <summary>Положить здесь это тело — или убрать (null). Вернёт, легло ли новое: дела надо поставить.</summary>
    public bool Тело_лежит(ГдеТело где, string? id)
    {
        if (_тела.TryGetValue(где, out var было) && IsInstanceValid(было.узел))
        {
            if (было.id == id)
                return false;
            было.узел.QueueFree();
        }
        _тела.Remove(где);
        string файл = ТЕЛА + (где == ГдеТело.ДВОР ? "BodySnow.glb" : "BodyWrap.glb");
        if (id is null || !ResourceLoader.Exists(файл) || Тело_место(где) is not { } место
            || GD.Load<PackedScene>(файл)?.Instantiate() is not Node3D узел)
            return false;
        узел.Name = "body_" + (int)где;
        AddChild(узел);
        узел.GlobalTransform = место;
        if (где == ГдеТело.ДВОР)
            foreach (var н in узел.FindChildren("*", "MeshInstance3D", true, false))
                Снег_двором((MeshInstance3D)н);
        var предмет = Предмет.Вокруг(узел, new Aabb(new Vector3(-0.92f, 0f, -0.25f), new Vector3(1.84f, 0.3f, 0.5f)), 0.08f, "тело_" + (int)где);
        _тела[где] = (id, узел, предмет);
        return true;
    }

    /// <summary>Сугроб вокруг тела — тем же снегом, что двор.</summary>
    private void Снег_двором(MeshInstance3D м)
    {
        for (int i = 0; м.Mesh is { } сетка && i < сетка.GetSurfaceCount(); i++)
            if (сетка.SurfaceGetMaterial(i)?.ResourceName.Contains("snow", System.StringComparison.Ordinal) == true)
                м.SetSurfaceOverrideMaterial(i, Триплан("res://модели/двор/car_snow_snow.jpg", 1.5f, 1.0f));
    }

    private Transform3D? Тело_место(ГдеТело где)
    {
        if (GetWorld3D()?.DirectSpaceState is not { } простр)
            return null;
        if (где == ГдеТело.ДВОР)
            return Тело_под_окном(простр);
        if (_двери.FirstOrDefault(д => д.квартира == _своя) is not { } дверь)
            return null;
        float пол = _своя_проём.Y - 1.05f;
        // в квартиру — в глубь от проёма, на площадку — наружу, сбоку от двери, а не поперёк неё
        bool дома = где == ГдеТело.ДОМА;
        var проём = _своя_проём with { Y = пол };
        (Vector3 середина, float рыск, float цена)? лучшее = null;
        float до = дома ? 6.2f : 2.6f;
        for (float x = -до; x <= до; x += 0.15f)
            for (float z = -до; z <= до; z += 0.15f)
            {
                var т = проём + new Vector3(x, 0, z);
                float от_проёма = new Vector2(x, z).Length();
                if (от_проёма < 1.0f || от_проёма > до || ДомаЛи(т + Vector3.Up) != дома || !дома && Mathf.Sign(x) != Mathf.Sign(дверь.в_дом))
                    continue;
                foreach (float рыск in new[] { 0f, 90f })
                {
                    float цена = от_проёма + (Mathf.Abs(z) < ТЕЛО_ДЛИНА / 2 && !дома ? 0.4f : 0f);
                    if (лучшее is { } л && л.цена <= цена || !Тело_ляжет(простр, т, рыск, дома))
                        continue;
                    лучшее = (т, рыск, цена);
                }
            }
        return лучшее is not { } м ? null
            : new Transform3D(Basis.FromEuler(new Vector3(0, Mathf.DegToRad(м.рыск + (дома ? 4f : -3f)), 0)), м.середина);
    }

    /// <summary>Ляжет ли здесь: коробка тела свободна, под головой, серединой и ногами — пол, и не в проёме.</summary>
    private bool Тело_ляжет(PhysicsDirectSpaceState3D простр, Vector3 где, float рыск, bool дома)
    {
        var вдоль = рыск == 0f ? Vector3.Right : Vector3.Back;
        foreach (var п in _проёмы_комнат)
        {
            var к = п.где - где;
            float по = Mathf.Abs(к.Dot(вдоль)), поперёк = Mathf.Abs(к.Dot(new Vector3(вдоль.Z, 0, вдоль.X)));
            if (дома && Mathf.Abs(п.где.Y - где.Y) < 2.5f && по < ТЕЛО_ДЛИНА / 2 + 0.35f && поперёк < ТЕЛО_ШИРЕ / 2 + 0.35f)
                return false;
        }
        var коробка = new PhysicsShapeQueryParameters3D
        {
            Shape = new BoxShape3D { Size = new Vector3(ТЕЛО_ДЛИНА, 0.5f, ТЕЛО_ШИРЕ) },
            Transform = new Transform3D(Basis.FromEuler(new Vector3(0, Mathf.DegToRad(рыск), 0)), где + new Vector3(0, 0.36f, 0)),
            CollisionMask = 1u | СЛОЙ_ДВЕРЕЙ | СЛОЙ_ПЕРИЛ,
            CollideWithAreas = false,
        };
        if (простр.IntersectShape(коробка, 1).Count > 0)
            return false;
        foreach (float д in new[] { -0.85f, 0f, 0.85f })
        {
            var т = где + вдоль * д;
            var луч = простр.IntersectRay(PhysicsRayQueryParameters3D.Create(т + Vector3.Up * 0.3f, т + Vector3.Down * 0.12f, 1u));
            if (луч.Count == 0)
                return false;
        }
        return true;
    }

    /// <summary>Под своим окном, что смотрит во двор: упало в метре с небольшим от стены, как легло.</summary>
    private Transform3D? Тело_под_окном(PhysicsDirectSpaceState3D простр)
    {
        if (_свои_окна.Count == 0)
            return null;
        // во двор — туда же, куда выход из подъезда (`ЗАД`); нет такого окна — под любое
        var окно = _свои_окна.OrderBy(о => _окна_внутрь[о].Z > 0.5f ? 0 : 1).First();
        var наружу = -_окна_внутрь[окно];
        var по_стене = new Vector3(-наружу.Z, 0, наружу.X);
        foreach (float от in new[] { 1.5f, 1.9f, 2.4f, 3.0f })
            foreach (float вбок in new[] { 0f, 0.6f, -0.6f, 1.2f, -1.2f, 2f, -2f })
            {
                var т = окно + наружу * от + по_стене * вбок;
                var луч = простр.IntersectRay(PhysicsRayQueryParameters3D.Create(т with { Y = 1.6f }, т with { Y = -1.5f }, 1u));
                if (луч.Count == 0 || ((Vector3)луч["position"]).Y > 0.35f)
                    continue;
                return new Transform3D(Basis.LookingAt((наружу * 0.35f + по_стене).Normalized(), Vector3.Up), (Vector3)луч["position"]);
            }
        return null;
    }

    /// <summary>Проба: где лежат.</summary>
    public string Тела_пробе()
        => _тела.Count == 0 ? "тел нет" : string.Join("; ", _тела.Select(т => $"{т.Key}: {т.Value.id} {т.Value.узел.GlobalPosition:0.00}, рыск {т.Value.узел.GlobalRotationDegrees.Y:0}"));
}
