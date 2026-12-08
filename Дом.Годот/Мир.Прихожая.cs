// Прихожая за открытой дверью соседа (ночь 05.12.2026; автор: «проработал
// квартиры у npc»). Прежде за распахнутой створкой стоял тёмный короб: хозяин
// в проёме был виден, за ним — чернота. Теперь там прихожая хрущёвки моделью
// кодом (`конвейер/прихожая_кодом.py` → `модели/квартиры/прихожая.glb`):
// стены, пол, лампа и вещи — частями одного файла, и какие показать, решает
// `Дом.Экран.Прихожие` по тем, кто прописан (уклад), а не по шкафу.
//
// Ставится там же, где стоял короб: ноль модели — на полу посередине проёма,
// по внутренней плоскости стены шахты (`ПРИХОЖАЯ_ОТ` от гнезда двери: середина
// стены глубже на `СвояДверь.В_СТЕНУ`, толщина `СТЕНА`); вглубь модели (−Z)
// — в квартиру. Под стеной проёма пола нет (`Мир.Створки.cs`), и в открытую
// дверь была видна щель — порог закрывает её.
//
// Порог держит героя: в распахнутую дверь соседа не войти (чужая квартира —
// чужая правда, а за прихожей ничего не построено). Держит тело на своём
// слое (`СЛОЙ_ПЕРИЛ`, как перила в щели маршей): тело героя в него упирается,
// соседи — нет (выходят и входят), лучи прицела его не видят. Пока дверь
// закрыта — слоя нет: спрятанное тело Godot всё равно считает телом.
//
// Лампа горит тем же правилом, что окно со двора (свет есть — включили);
// светит только прихожей (свой слой рисования), чтобы не отнимать у площадки
// её лампы: Mobile берёт на сетку не больше восьми точечных. Где горело —
// копоть поверх всего. Нет файла — тёмный короб, как было.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string ПРИХОЖАЯ_ФАЙЛ = "res://модели/квартиры/прихожая.glb";

    /// <summary>Внутренняя плоскость стены шахты — на столько глубже гнезда двери.</summary>
    public const float ПРИХОЖАЯ_ОТ = Дом.Экран.СвояДверь.В_СТЕНУ + Дом.Экран.СвояДверь.СТЕНА / 2;

    /// <summary>Над полом квартиры — чтобы пол прихожей не мерцал с полом дома.</summary>
    private const float ПРИХОЖАЯ_НАД = 0.006f;

    /// <summary>Слой рисования прихожей (13-й): её лампа светит только ей.</summary>
    public const uint СЛОЙ_ВИДА_ПРИХОЖЕЙ = 1u << 12;

    /// <summary>Порог, который держит героя: ширина проёма, высота, толщина.</summary>
    public static readonly Vector3 ПОРОГ_ДЕРЖИТ = new(Дом.Экран.СвояДверь.ПРОЁМ, 2.1f, 0.1f);

    /// <summary>Где лампа в осях модели (`ЛАМПА` конвейера: x, глубина, высота
    /// подвеса; лампочка и абажур ниже подвеса).</summary>
    private static readonly Vector3 ЛАМПА_ПРИХОЖЕЙ = new(0f, 1.98f, -0.85f);

    private PackedScene? _прихожая_файл;
    private bool _прихожей_файла_нет;

    /// <summary>
    /// Части файла прихожей: имя → сетка и место в осях модели. Читаются один
    /// раз (`Прихожая_файл`), и прихожая ставит только части своего уклада
    /// (ночь 09.12, замер `Куски`: файл в двадцать две части входил в дерево
    /// целиком, а видно из них шесть — прочие прятались; постройка 2.0 мс
    /// в среднем, до 5.9). Те же сетки, те же места — та же прихожая.
    /// </summary>
    private readonly Dictionary<string, (Mesh сетка, Transform3D где)> _части_прихожей = new(StringComparer.Ordinal);

    /// <summary>Светящиеся материалы ламп — по сетке и поверхности, один на все прихожие.</summary>
    private readonly Dictionary<(Mesh, int), Material> _свет_ламп = new();

    /// <summary>Какая прихожая за какой дверью — из `Обновить` (правило — `Прихожие`).</summary>
    private readonly Dictionary<int, Дом.Экран.Прихожая> _прихожие = new();

    private StandardMaterial3D? _копоть_прихожей;

    /// <summary>
    /// Готовые прихожие (ночь 09.12, замер `Куски`): постройка — 1.6–3 мс
    /// (файл в тридцать частей, три луча вглубь), и строилась она заново
    /// всякий раз, как сосед выходил из своей двери или входил в неё, а дверь
    /// закрылась — выбрасывалась. Теперь закрывшаяся прячется и ждёт здесь
    /// (`Прихожая_вернуть`), и та же дверь при том же укладе берёт её готовой.
    /// Уклад сменился (погас свет, горело, умер прописанный) — строится
    /// заново, как прежде: что за дверью, решает правило, а не запас.
    /// </summary>
    private readonly Dictionary<int, Node3D> _прихожие_готовы = new();

    /// <summary>По какому укладу построена прихожая — сверять, годится ли готовая.</summary>
    private readonly Dictionary<Node3D, Дом.Экран.Прихожая> _прихожая_по = new();

    /// <summary>
    /// Прихожая за дверью <paramref name="д"/>, гнездо которой —
    /// <paramref name="место"/> (исходное, у закрытой створки): узел с моделью
    /// по укладу, порогом и лампой — спрятан; показывает `Прихожая_видна`.
    /// </summary>
    private Node3D Прихожая_за(ДверьКвартиры д, Vector3 место, string имя)
    {
        long т = Куски.Начать();
        float пол = место.Y - 1.05f;
        var какая = _прихожие.TryGetValue(д.квартира, out var п)
            ? п
            : Дом.Экран.Прихожие.Какая(Дом.Экран.Прихожие.ПУСТО, д.квартира, свет: false, горело: false);
        // готовая с прошлого раза — та же дверь, тот же уклад, на том же месте
        if (_прихожие_готовы.Remove(д.квартира, out var готова))
        {
            var где_быть = new Vector3(место.X - д.в_дом * ПРИХОЖАЯ_ОТ, пол + ПРИХОЖАЯ_НАД, место.Z);
            if (GodotObject.IsInstanceValid(готова) && готова.IsInsideTree() && готова.GetParent() == this
                && _прихожая_по.TryGetValue(готова, out var была)
                && была == какая && готова.Position.DistanceTo(где_быть) < 0.01f)
            {
                Куски.Отметить(т, "прихожая: готовая");
                return готова;
            }
            Прихожая_выбросить(готова);
        }
        var корень = new Node3D
        {
            Name = имя,
            Visible = false,
            Position = new Vector3(место.X - д.в_дом * ПРИХОЖАЯ_ОТ, пол + ПРИХОЖАЯ_НАД, место.Z),
            // −Z модели — в квартиру (−в_дом по X мира)
            RotationDegrees = new Vector3(0, 90f * д.в_дом, 0),
        };
        AddChild(корень);
        _прихожая_по[корень] = какая;
        корень.SetMeta("uklad", какая.уклад);
        if (!Прихожая_моделью(корень, какая))
        {
            // нет файла — тёмный короб, видный изнутри, как было
            корень.AddChild(new MeshInstance3D
            {
                Name = "темно",
                Mesh = new BoxMesh { Size = new Vector3(1.3f, 2.2f, 1.6f) },
                MaterialOverride = Темно(),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(0, 1.1f, ПРИХОЖАЯ_ОТ - 0.07f - 0.8f),
            });
        }
        // порог в проёме: щель под стеной закрыта доской
        корень.AddChild(new MeshInstance3D
        {
            Name = "порожек",
            Mesh = new BoxMesh { Size = new Vector3(ПОРОГ_ДЕРЖИТ.X, 0.025f, Дом.Экран.СвояДверь.СТЕНА + 0.02f) },
            MaterialOverride = Материал(new Color(0.30f, 0.20f, 0.12f), 0.7f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3(0, 0.0125f - ПРИХОЖАЯ_НАД, Дом.Экран.СвояДверь.СТЕНА / 2),
        });
        // и держит героя — тело в проёме на слое перил, пока дверь открыта
        var держит = new StaticBody3D
        {
            Name = "порог_держит",
            CollisionLayer = 0,
            CollisionMask = 0,
            Position = new Vector3(0, ПОРОГ_ДЕРЖИТ.Y / 2, Дом.Экран.СвояДверь.СТЕНА / 2),
        };
        держит.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = ПОРОГ_ДЕРЖИТ } });
        корень.AddChild(держит);
        Куски.Отметить(т, "прихожая: построить");
        return корень;
    }

    /// <summary>Части модели по укладу: показать названные, спрятать прочие;
    /// лампа — светится, если свет есть; копоть — поверх. false — файла нет.</summary>
    private bool Прихожая_моделью(Node3D корень, Дом.Экран.Прихожая какая)
    {
        if (!Прихожая_файл())
            return false;
        // только части уклада — прочих в дереве нет вовсе (прежде входили и прятались)
        var модель = new Node3D { Name = "модель" };
        foreach (var имя in какая.Части)
        {
            if (!_части_прихожей.TryGetValue(имя, out var часть) || модель.HasNode(имя))
                continue;
            var м = new MeshInstance3D { Name = имя, Mesh = часть.сетка, Transform = часть.где };
            модель.AddChild(м);
            м.Layers = СЛОЙ_ВИДА_ПРИХОЖЕЙ;
            м.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            if (какая.копоть)
                м.MaterialOverlay = _копоть_прихожей ??= new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.03f, 0.025f, 0.02f, 0.62f),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                };
            if (какая.свет && имя.StartsWith("лампа_", StringComparison.Ordinal))
                Лампа_светится(м);
        }
        корень.AddChild(модель);
        // у дальних квартир за проёмом в 1.2 м — стена ближней: прихожая короче
        float вглубь = Дом.Экран.Прихожие.Вглубь(Прихожей_свободно(корень));
        модель.Scale = new Vector3(1f, 1f, вглубь);
        корень.SetMeta("vglub", вглубь);
        if (какая.свет)
            модель.AddChild(new OmniLight3D
            {
                Name = "свет_прихожей",
                Position = ЛАМПА_ПРИХОЖЕЙ,
                LightColor = new Color(1f, 0.83f, 0.60f),
                LightEnergy = какая.копоть ? 0.6f : 1.1f,
                OmniRange = 2.9f,
                OmniAttenuation = 1.2f,
                LightCullMask = СЛОЙ_ВИДА_ПРИХОЖЕЙ,
                ShadowEnabled = false,
            });
        return true;
    }

    /// <summary>
    /// Файл прихожей — прочитан ли (и прочитать, если нет). Зовёт и постройка
    /// мира (`Построить`): прежде файл читался, когда первый сосед открывал
    /// свою дверь, — 37 мс посреди кадра (замер 09.12, `Куски`), рывок
    /// на глазах у героя. Нет файла — тёмный короб, как было.
    /// </summary>
    private bool Прихожая_файл()
    {
        if (_прихожей_файла_нет)
            return false;
        if (_прихожая_файл is not null)
            return true;
        if (!ResourceLoader.Exists(ПРИХОЖАЯ_ФАЙЛ) || GD.Load<PackedScene>(ПРИХОЖАЯ_ФАЙЛ) is not { } файл)
        {
            _прихожей_файла_нет = true;
            return false;
        }
        _прихожая_файл = файл;
        // части — один раз; место части — в осях корня файла (вложенные — через родителей)
        var весь = файл.Instantiate<Node3D>();
        foreach (var узел in весь.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (узел is not MeshInstance3D { Mesh: { } сетка } м)
                continue;
            var где = м.Transform;
            for (var р = м.GetParent() as Node3D; р is not null && р != весь; р = р.GetParent() as Node3D)
                где = р.Transform * где;
            _части_прихожей[м.Name.ToString()] = (сетка, где);
        }
        весь.Free();
        return true;
    }

    /// <summary>Сколько свободно за проёмом вглубь квартиры, м: три луча по твёрдому
    /// дома (слой 1) на высоте груди — посередине и у боков прохода.</summary>
    private float Прихожей_свободно(Node3D корень)
    {
        float дальше = Дом.Экран.Прихожие.ГЛУБИНА + 0.4f;
        if (GetWorld3D()?.DirectSpaceState is not { } простр)
            return дальше;
        float меньше = дальше;
        foreach (float x in new[] { -0.45f, 0f, 0.45f })
        {
            var от = корень.ToGlobal(new Vector3(x, 1.2f, -0.02f));
            var до = корень.ToGlobal(new Vector3(x, 1.2f, -дальше));
            var r = простр.IntersectRay(PhysicsRayQueryParameters3D.Create(от, до, 1));
            if (r.Count > 0)
                меньше = Mathf.Min(меньше, от.DistanceTo((Vector3)r["position"]) + 0.02f);
        }
        return меньше;
    }

    /// <summary>Лампочка, плафон и абажур светятся сами (свет — у узла лампы).
    /// Светящийся материал — один на все прихожие (`_свет_ламп`).</summary>
    private void Лампа_светится(MeshInstance3D м)
    {
        if (м.Mesh is not { } сетка)
            return;
        for (int i = 0; i < сетка.GetSurfaceCount(); i++)
        {
            string мат = сетка.SurfaceGetMaterial(i)?.ResourceName ?? "";
            float сила = мат.Contains("лампочка") ? 4f : мат.Contains("плафон") ? 1.6f : мат.Contains("абажур") ? 0.5f : 0f;
            if (сила <= 0f)
                continue;
            if (!_свет_ламп.TryGetValue((сетка, i), out var свет))
            {
                var свой = (сетка.SurfaceGetMaterial(i) as BaseMaterial3D)?.Duplicate() as BaseMaterial3D
                           ?? new StandardMaterial3D();
                свой.EmissionEnabled = true;
                свой.Emission = new Color(1f, 0.86f, 0.62f);
                свой.EmissionEnergyMultiplier = сила;
                _свет_ламп[(сетка, i)] = свет = свой;
            }
            м.SetSurfaceOverrideMaterial(i, свет);
        }
    }

    /// <summary>Дверь закрылась: прихожую спрятать и оставить готовой для той же
    /// двери (`_прихожие_готовы`); прежняя готовая у этой двери — выбросить.</summary>
    private void Прихожая_вернуть(int кв, Node3D прихожая)
    {
        if (!GodotObject.IsInstanceValid(прихожая))
            return;
        Прихожая_видна(прихожая, false);
        if (_прихожие_готовы.Remove(кв, out var прежняя) && прежняя != прихожая)
            Прихожая_выбросить(прежняя);
        _прихожие_готовы[кв] = прихожая;
    }

    /// <summary>Выбросить прихожую сразу из дерева: новая той же двери встанет
    /// под тем же именем (одноимённый узел Godot переименовал бы).</summary>
    private void Прихожая_выбросить(Node3D прихожая)
    {
        _прихожая_по.Remove(прихожая);
        if (!GodotObject.IsInstanceValid(прихожая))
            return;
        if (прихожая.GetParent() is { } р)
            р.RemoveChild(прихожая);
        прихожая.QueueFree();
    }

    /// <summary>Показать или спрятать прихожую; порог держит, пока видна.</summary>
    private static void Прихожая_видна(Node3D? прихожая, bool да)
    {
        if (прихожая is null || !GodotObject.IsInstanceValid(прихожая))
            return;
        прихожая.Visible = да;
        if (прихожая.GetNodeOrNull<StaticBody3D>("порог_держит") is { } держит)
            держит.CollisionLayer = да ? СЛОЙ_ПЕРИЛ : 0u;
    }

    /// <summary>Какая прихожая за какой дверью — правилом `Прихожие` по виду двери.
    /// Зовут `Обновить` (на вопросе дома) и пролог: до метели дом не идёт
    /// и вопросов нет — двери по нему при каждом освежении (`ДомУзел`).</summary>
    public void Прихожие_знать(IEnumerable<Дом.Экран.ДверьСнаружи> двери)
    {
        foreach (var с in двери)
            _прихожие[с.квартира] = Дом.Экран.Прихожие.Какая(с);
    }

    /// <summary>Проба (песочница): распахнуть створку квартиры без соседа — прихожая
    /// и порог, как при выходе; «кто» не ждут, закроется сроком.</summary>
    public string Проба_распах(int кв, Vector3 герой)
    {
        if (Распах_открыть(кв, герой) is not { } р)
            return "не распахнуть";
        р.входит = true;
        return $"распахнута {кв}";
    }

    /// <summary>Проба: за какими дверями сейчас прихожая — уклад, видна ли,
    /// держит ли порог, какие части модели видны.</summary>
    public string Прихожие_вид()
    {
        var строки = new List<string>();
        foreach (var узел in FindChildren("прихожая*", "Node3D", false, false))
        {
            var п = (Node3D)узел;
            if (_прихожие_готовы.ContainsValue(п))
                continue;
            var видно = п.GetNodeOrNull<Node3D>("модель") is { } м
                ? string.Join(",", м.FindChildren("*", "MeshInstance3D", true, false)
                    .Cast<MeshInstance3D>().Where(x => x.Visible).Select(x => x.Name.ToString()))
                : "короб";
            uint слой = п.GetNodeOrNull<StaticBody3D>("порог_держит")?.CollisionLayer ?? 0;
            строки.Add($"{п.Name}: {п.GetMeta("uklad", "?")} вглубь {(float)п.GetMeta("vglub", 1f):0.00} видна {п.Visible} держит {слой == СЛОЙ_ПЕРИЛ} [{видно}]");
        }
        return строки.Count == 0 ? "прихожих нет" : string.Join(" | ", строки);
    }
}
