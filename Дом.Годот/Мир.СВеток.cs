// Снег с веток (вечер 02.12.2026): снежок в дерево — с кроны сыплется снежная
// пыль. Деревья — модель без твёрдости, поэтому попадание решает место: у оси
// ствола, от земли до двух третей высоты (`В_дерево`). Пыль — частицы над стволом,
// медленно вниз и вширь; через четыре секунды узел убирается.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly List<(Vector3 где, float высота)> _деревья = new();
    private const float СТВОЛ_ШИРЕ = 0.45f;

    /// <summary>Снежок в точке <paramref name="где"/> — в ствол ли; да — где ствол и какой высоты дерево.</summary>
    public (Vector3 где, float высота)? В_дерево(Vector3 где)
    {
        foreach (var (д, в) in _деревья)
            if (new Vector2(д.X - где.X, д.Z - где.Z).Length() <= СТВОЛ_ШИРЕ && где.Y >= д.Y && где.Y <= д.Y + в * 0.66f)
                return (д, в);
        return null;
    }

    /// <summary>Снег с веток дерева у <paramref name="ствол"/> высотой <paramref name="высота"/>.</summary>
    public void С_веток(Vector3 ствол, float высота)
    {
        var пыль = new CpuParticles3D
        {
            Name = "снег_с_веток",
            OneShot = true,
            Emitting = false,
            Amount = 70,
            Lifetime = 2.6,
            Explosiveness = 0.85f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(1.4f, 0.5f, 1.4f),
            Direction = Vector3.Down,
            Spread = 25,
            InitialVelocityMin = 0.2f,
            InitialVelocityMax = 0.8f,
            Gravity = new Vector3(0, -2.2f, 0),
            ScaleAmountMin = 0.4f,
            ScaleAmountMax = 1.1f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new QuadMesh
            {
                Size = new Vector2(0.06f, 0.06f),
                Material = new StandardMaterial3D
                {
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                    AlbedoColor = new Color(0.93f, 0.95f, 0.97f, 0.85f),
                    AlbedoTexture = Пятно(),
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            },
        };
        AddChild(пыль);
        пыль.GlobalPosition = ствол + Vector3.Up * (высота * 0.75f);
        пыль.Restart();
        GetTree().CreateTimer(4.0).Timeout += () =>
        {
            if (IsInstanceValid(пыль))
                пыль.QueueFree();
        };
    }

    /// <summary>Сколько метёт сейчас (0..1) — ставит узел из погоды каждый кадр.</summary>
    public float Метёт { get; set; }

    /// <summary>С какой силы метели задувает в открытую дверь подъезда.</summary>
    public const float ЗАДУВАЕТ_ОТ = 0.25f;

    /// <summary>
    /// Задуло (ночь 11.12): в метель открылась дверь подъезда — с улицы через порог
    /// влетает горсть снега, низом, внутрь подъезда, и оседает. Сколько — по тому,
    /// как метёт; в тихую погоду и до метели — ничего.
    /// </summary>
    private void Задуло(Vector3 петля)
    {
        if (Метёт < ЗАДУВАЕТ_ОТ)
            return;
        float сила = Mathf.Clamp((Метёт - ЗАДУВАЕТ_ОТ) / (1f - ЗАДУВАЕТ_ОТ), 0f, 1f);
        var снег = new CpuParticles3D
        {
            Name = "задуло",
            OneShot = true,
            Emitting = false,
            Amount = 30 + (int)(90 * сила),
            Lifetime = 1.8,
            Explosiveness = 0.6f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(ПРОЁМ_ШИРИНА * 0.45f, 0.7f, 0.1f),
            Direction = Vector3.Back,                      // внутрь подъезда — от задней стены к лестнице (+Z)
            Spread = 28,
            InitialVelocityMin = 1.2f + 1.5f * сила,
            InitialVelocityMax = 2.4f + 2.6f * сила,
            Gravity = new Vector3(0, -1.6f, 0),
            DampingMin = 0.6f,
            DampingMax = 1.4f,
            ScaleAmountMin = 0.5f,
            ScaleAmountMax = 1.2f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new QuadMesh
            {
                Size = new Vector2(0.05f, 0.05f),
                Material = new StandardMaterial3D
                {
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                    AlbedoColor = new Color(0.93f, 0.95f, 0.97f, 0.8f),
                    AlbedoTexture = Пятно(),
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            },
        };
        AddChild(снег);
        // середина проёма — от петли полпроёма по стене, на высоте пояса, чуть снаружи
        снег.GlobalPosition = new Vector3(петля.X + ПРОЁМ_ШИРИНА / 2, петля.Y + 0.8f, петля.Z - 0.15f);
        снег.Restart();
        GetTree().CreateTimer(3.0).Timeout += () =>
        {
            if (IsInstanceValid(снег))
                снег.QueueFree();
        };
    }

    /// <summary>Снежок в точке <paramref name="где"/> — в стекло ли квартиры (из файла дома,
    /// с запасом на радиус снежка и отскок); да — какая квартира, своя ли и где стекло.
    /// Стекло квартиры — одна сетка на все её окна, и рамка накрывает простенки: рамка —
    /// только отсев, попадание решают треугольники стекла.</summary>
    public (int кв, bool своё, Vector3 стекло)? В_окно(Vector3 где)
    {
        foreach (var (кв, стекло) in _стёкла_квартир)
        {
            if (!GodotObject.IsInstanceValid(стекло) || !стекло.IsInsideTree())
                continue;
            var рамка = (стекло.GlobalTransform * стекло.GetAabb()).Grow(ОКНО_ЗАПАС);
            if (!рамка.HasPoint(где))
                continue;
            var т = стекло.GlobalTransform;
            var грани = Грани_стекла(стекло);
            for (int i = 0; i + 2 < грани.Length; i += 3)
                if (У_треугольника(где, т * грани[i], т * грани[i + 1], т * грани[i + 2], ОКНО_ЗАПАС))
                    return (кв, кв == _своя, (т * грани[i] + т * грани[i + 1] + т * грани[i + 2]) / 3f);
        }
        return null;
    }

    private const float ОКНО_ЗАПАС = 0.25f;
    private readonly Dictionary<MeshInstance3D, Vector3[]> _грани_стёкол = new();

    private Vector3[] Грани_стекла(MeshInstance3D стекло)
    {
        if (!_грани_стёкол.TryGetValue(стекло, out var г))
            _грани_стёкол[стекло] = г = стекло.Mesh?.GetFaces() ?? Array.Empty<Vector3>();
        return г;
    }

    /// <summary>Точка <paramref name="п"/> — не дальше <paramref name="запас"/> от плоскости
    /// треугольника и над ним самим (проекция внутри).</summary>
    private static bool У_треугольника(Vector3 п, Vector3 a, Vector3 b, Vector3 c, float запас)
    {
        var н = (b - a).Cross(c - a);
        if (н.LengthSquared() < 1e-10f)
            return false;
        н = н.Normalized();
        float d = (п - a).Dot(н);
        if (Mathf.Abs(d) > запас)
            return false;
        var q = п - н * d;
        return (b - a).Cross(q - a).Dot(н) >= 0 && (c - b).Cross(q - b).Dot(н) >= 0 && (a - c).Cross(q - c).Dot(н) >= 0;
    }

    /// <summary>Стекло квартиры, ближайшее ко двору на первых двух этажах (проба):
    /// середина первого его треугольника — на стекле, а не в простенке.</summary>
    public (int кв, Vector3 где)? Окно_во_двор
        => _стёкла_квартир.Where(п => GodotObject.IsInstanceValid(п.Value) && п.Value.IsInsideTree() && п.Value.GlobalPosition.Y < 6f
                                       && Грани_стекла(п.Value).Length >= 3)
                          .Select(п => (п.Key, п.Value.GlobalTransform * ((Грани_стекла(п.Value)[0] + Грани_стекла(п.Value)[1] + Грани_стекла(п.Value)[2]) / 3f)))
                          .OrderBy(п => п.Item2.Z).Select(п => ((int, Vector3)?)п).FirstOrDefault();

    /// <summary>Чужие окна: середины кусков стекла по квартирам.</summary>
    public IEnumerable<(int кв, Vector3 где)> Чужие_окна()
    {
        foreach (var (кв, стекло) in _стёкла_квартир)
        {
            if (кв == _своя || !GodotObject.IsInstanceValid(стекло) || !стекло.IsInsideTree())
                continue;
            var т = стекло.GlobalTransform;
            var грани = Грани_стекла(стекло);
            for (int i = 0; i + 2 < грани.Length; i += 3)
                yield return (кв, т * ((грани[i] + грани[i + 1] + грани[i + 2]) / 3f));
        }
    }

    /// <summary>Чужое окно, что ближе всех ко взгляду, и на сколько взгляд мимо (рад).</summary>
    public (int кв, Vector3 где, float от_взгляда)? Чужое_окно_у_взгляда(Vector3 глаз, Vector3 куда)
    {
        (int, Vector3, float)? лучше = null;
        float меньше = float.MaxValue;
        foreach (var (кв, где) in Чужие_окна())
            if (куда.AngleTo(где - глаз) is var угол && угол < меньше)
                (лучше, меньше) = ((кв, где, угол), угол);
        return лучше;
    }

    /// <summary>Своя квартира героя в этом мире.</summary>
    public int Своя_квартира => _своя;

    // Окна своей квартиры: её строит мир, не файл дома (там она пропущена), — середины
    // стёкол запоминает `Окно`.
    private readonly List<Vector3> _свои_окна = new();

    /// <summary>Середина стекла → куда от него комната (ось стены).</summary>
    private readonly Dictionary<Vector3, Vector3> _окна_внутрь = new();

    /// <summary>Середины стёкол своей квартиры.</summary>
    public IReadOnlyList<Vector3> Свои_окна => _свои_окна;

    /// <summary>Своё окно, ближе всех к взгляду из <paramref name="глаз"/> вдоль
    /// <paramref name="куда"/>, и на сколько радиан взгляд от него.</summary>
    public (Vector3 где, float от_взгляда)? Своё_окно_у_взгляда(Vector3 глаз, Vector3 куда)
        => _свои_окна.Count == 0 ? null
         : _свои_окна.Select(о => (о, куда.AngleTo(о - глаз))).MinBy(п => п.Item2);

    /// <summary>Видно ли <paramref name="цель"/> из <paramref name="глаз"/>: луч до неё
    /// (без последних 30 см — самого стекла) ни во что не упёрся.</summary>
    public bool Видно_из(Vector3 глаз, Vector3 цель)
    {
        var к = цель - глаз;
        if (к.Length() < 0.4f)
            return true;
        var луч = PhysicsRayQueryParameters3D.Create(глаз, цель - к.Normalized() * 0.3f);
        return GetWorld3D().DirectSpaceState.IntersectRay(луч).Count == 0;
    }

    /// <summary>Слой того, сквозь что проходят, но не видят: распахнутая чужая дверь.</summary>
    public const uint СЛОЙ_ЗАСЛОНЯЕТ = 1u << 7;

    /// <summary>Видно ли лицо собеседника: стены и двери заслоняют, люди — нет.</summary>
    public bool Лицо_видно(Vector3 глаза, Vector3 лицо)
    {
        var луч = PhysicsRayQueryParameters3D.Create(глаза, лицо, 1u | СЛОЙ_ДВЕРЕЙ | СЛОЙ_ЗАСЛОНЯЕТ);
        return GetWorld3D().DirectSpaceState.IntersectRay(луч).Count == 0;
    }

    /// <summary>Где первое дерево (проба).</summary>
    public (Vector3 где, float высота)? Первое_дерево => _деревья.Count == 0 ? null : _деревья[0];
}
