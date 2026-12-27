// Стена, пол и потолок, которые ломают (26.12.2026, docs/ПЛАН_НАЛЁТЫ.md, Э4): трещина, осыпавшаяся до кирпича
// штукатурка, дыра с обломками на полу; заделали — доски поверх. Где и как — `Дом.Экран/Проломы.cs`,
// когда — `ДомУзел.Караул.cs`. Стена в заготовке цельная: дыра — чёрная глубина поверх неё, за которой
// стоит тот, кто лезет, — он и выходит из неё, как из прохода.

using Godot;
using Дом.Экран;
using Дом.Ядро;

namespace Дом.Годот;

public partial class Мир
{
    private sealed class Пробоина
    {
        public required МестоПролома место;
        public required Node3D узел;                    // начало — середина дыры, +Z — в комнату
        public required Node3D кирпич, дыра, заделка;
        public readonly List<(MeshInstance3D м, double с)> трещины = new();
        public double доля;
    }

    private readonly Dictionary<Лаз, Пробоина> _пробоины = new();
    private StandardMaterial3D? _мат_кладки, _мат_бетона_лома;

    /// <summary>Новая жизнь: стены и окно целы.</summary>
    public void Проломы_сначала()
    {
        Окном_сначала();                                // `Мир.Окном.cs`
        foreach (var п in _пробоины.Values)
            if (IsInstanceValid(п.узел))
                п.узел.QueueFree();
        _пробоины.Clear();
    }

    private Vector3 Пролома(МестоПролома м) => Точка(Сторона(_своя), м.вглубь, ЭТАЖ * (Этаж(_своя) - 1) + м.y, м.z);

    private Vector3 Из_пролома(МестоПролома м) => new Vector3(Сторона(_своя) * м.нВглубь, м.нВверх, м.нZ);

    /// <summary>Свободно ли перед местом: человеку выйти и чтобы дыру было видно.</summary>
    private bool Пролому_место(МестоПролома м)
    {
        if (GetWorld3D()?.DirectSpaceState is not { } простр)
            return true;
        var где = Пролома(м);
        var внутрь = Из_пролома(м);
        float пол = ЭТАЖ * (Этаж(_своя) - 1);
        var середина = м.На_стене ? где + внутрь * 0.36f : где with { Y = пол + 0.9f };
        var размер = м.На_стене ? new Vector3(внутрь.X != 0 ? 0.56f : 0.8f, 1.3f, внутрь.X != 0 ? 0.8f : 0.56f) : new Vector3(0.8f, 1.3f, 0.8f);
        var запрос = new PhysicsShapeQueryParameters3D
        {
            Shape = new BoxShape3D { Size = размер }, Transform = new Transform3D(Basis.Identity, середина with { Y = пол + 0.95f }),
            CollisionMask = 1u | Хранилище.СЛОЙ_МЕБЕЛИ, CollideWithAreas = false,
        };
        return !простр.IntersectShape(запрос, 6).Any(с => с["collider"].As<GodotObject>() is not (Герой or Сосед3D));
    }

    private readonly Dictionary<Лаз, МестоПролома?> _места_лазов = new();

    /// <summary>Где здесь проломят — одно на всю жизнь: туда же герой ставит железо (`Мир.Укрепления.cs`)
    /// и там же его призрак по плану. null — отсюда не лезут.</summary>
    public МестоПролома? Место_лаза(Лаз л)
    {
        if (!_места_лазов.TryGetValue(л, out var м))
        {
            var места = Проломы.Места(л, СвояДверь.Дальняя(_своя));
            _места_лазов[л] = м = места.FirstOrDefault(Пролому_место) ?? места.FirstOrDefault();
        }
        return м;
    }

    /// <summary>Оси места: начало — середина будущей дыры, +Z — в комнату, +Y — вверх (на полу и потолке — вдоль дома).</summary>
    private Transform3D Оси_места(МестоПролома м)
    {
        var н = Из_пролома(м);
        var вверх = м.На_стене ? Vector3.Up : Vector3.Forward;
        return new Transform3D(new Basis(вверх.Cross(н), вверх, н), Пролома(м));
    }

    /// <summary>Узел, на котором строят укрепления места.</summary>
    private Node3D? Узел_места(Лаз л)
    {
        if (Место_лаза(л) is not { } м)
            return null;
        var узел = new Node3D { Name = "place_" + (int)л, Transform = Оси_места(м) };
        AddChild(узел);
        return узел;
    }

    private Пробоина? Пробоина_у(Лаз л)
    {
        if (_пробоины.TryGetValue(л, out var была) && IsInstanceValid(была.узел))
            return была;
        if (Место_лаза(л) is not { } м)
            return null;
        var узел = new Node3D { Name = "breach_" + (int)л, Transform = Оси_места(м) };
        AddChild(узел);
        Node3D Слой(string имя)
        {
            var с = new Node3D { Name = имя, Visible = false };
            узел.AddChild(с);
            return с;
        }
        var п = new Пробоина { место = м, узел = узел, кирпич = Слой("bricks"), дыра = Слой("hole"), заделка = Слой("boards") };
        int зерно = _своя * 131 + (int)л * 17;
        var щель = new StandardMaterial3D { AlbedoColor = new Color("#15110e"), Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        foreach (var т in Проломы.Лучи(зерно, м.пш, м.пв))
        {
            var мт = new MeshInstance3D { Mesh = Лентой(т, щель), Position = new Vector3(0, 0, 0.004f), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            узел.AddChild(мт);
            п.трещины.Add((мт, т.с_доли));
        }
        bool кладка = м.На_стене;
        var лом = кладка ? _мат_кладки ??= Двусторонний(Триплан("res://модели/дом/отделка/brick.jpg", 0.65f))
                         : _мат_бетона_лома ??= Двусторонний(Триплан("res://модели/дом/дом_concrete.jpg", 1.2f));
        п.кирпич.AddChild(Рваное(Проломы.Край(зерно + 1, м.пш * 1.12f, м.пв * 1.08f), лом, 0.007f));
        Дыру_собрать(п, зерно, лом);
        Заделку_собрать(п, зерно);
        _пробоины[л] = п;
        return п;
    }

    private static StandardMaterial3D Двусторонний(StandardMaterial3D м)
    {
        м.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        return м;
    }

    /// <summary>Сплошное пятно по краю: веером от середины.</summary>
    private static MeshInstance3D Рваное(IReadOnlyList<(float вбок, float вверх)> край, Material м, float над)
    {
        var с = new SurfaceTool();
        с.Begin(Mesh.PrimitiveType.Triangles);
        с.SetNormal(new Vector3(0, 0, 1));
        for (int i = 0; i < край.Count; i++)
        {
            var (x0, y0) = край[i];
            var (x1, y1) = край[(i + 1) % край.Count];
            с.AddVertex(Vector3.Zero);
            с.AddVertex(new Vector3(x1, y1, 0));
            с.AddVertex(new Vector3(x0, y0, 0));
        }
        с.SetMaterial(м);
        return new MeshInstance3D { Mesh = с.Commit(), Position = new Vector3(0, 0, над), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    private static ArrayMesh Лентой(Трещина т, Material м)
    {
        var с = new SurfaceTool();
        с.Begin(Mesh.PrimitiveType.Triangles);
        с.SetNormal(new Vector3(0, 0, 1));
        for (int i = 1; i < т.точки.Count; i++)
        {
            var a = new Vector3(т.точки[i - 1].вдоль, т.точки[i - 1].вверх, 0);
            var b = new Vector3(т.точки[i].вдоль, т.точки[i].вверх, 0);
            var вбок = (b - a).Cross(Vector3.Back).Normalized();
            float ta = т.толщина * (1f - (i - 1f) / т.точки.Count) / 2, tb = т.толщина * (1f - (float)i / т.точки.Count) / 2;
            foreach (var v in new[] { a - вбок * ta, a + вбок * ta, b + вбок * tb, a - вбок * ta, b + вбок * tb, b - вбок * tb })
                с.AddVertex(v);
        }
        с.SetMaterial(м);
        return с.Commit();
    }

    /// <summary>Дыра: кладка в изломе, темнота, торчащие кирпичи (в перекрытии — арматура), куча на полу.</summary>
    private void Дыру_собрать(Пробоина п, int зерно, StandardMaterial3D лом)
    {
        var м = п.место;
        var р = new System.Random(зерно);
        float Р(float от, float до) => от + (до - от) * (float)р.NextDouble();
        var край = Проломы.Край(зерно, м.пш, м.пв);
        var тень = new StandardMaterial3D { AlbedoColor = new Color("#3a2a22"), Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var тьма = new StandardMaterial3D { AlbedoColor = new Color("#050404"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        п.дыра.AddChild(Рваное(Проломы.Край(зерно + 1, м.пш * 1.3f, м.пв * 1.18f), лом, 0.008f));
        п.дыра.AddChild(Рваное(край, тень, 0.011f));                        // толща стены — в тени
        // глубина видна сбоку: темнота сдвинута вверх и вбок, внизу и слева — излом кладки
        п.дыра.AddChild(Рваное(край.Select(x => (x.вбок * 0.86f + 0.03f, x.вверх * 0.92f + 0.035f)).ToList(), тьма, 0.014f));
        bool кладка = м.На_стене;
        for (int i = 0; i < край.Count; i++)
        {
            if (р.NextDouble() < 0.25)
                continue;
            var (x, y) = край[i];
            var б = Брусок(п.дыра, кладка ? new Vector3(Р(0.1f, 0.2f), 0.065f, Р(0.05f, 0.11f)) : new Vector3(Р(0.08f, 0.17f), Р(0.06f, 0.13f), Р(0.04f, 0.08f)),
                           new Vector3(x * 1.04f, y * 1.02f, 0.02f), лом);
            б.Rotation = new Vector3(Р(-0.12f, 0.12f), Р(-0.25f, 0.25f), кладка ? Р(-0.1f, 0.1f) : Р(-1f, 1f));
        }
        if (!кладка)                        // перекрытие — плита: торчит арматура
            for (int i = 0; i < 4; i++)
            {
                var прут = Брусок(п.дыра, new Vector3(0.012f, Р(0.3f, 0.55f), 0.012f), new Vector3(-м.пш * 0.7f + i * м.пш * 0.47f, м.пв * (i % 2 == 0 ? 0.62f : -0.62f), 0.05f), Мат_железа());
                прут.Rotation = new Vector3((i % 2 == 0 ? -1 : 1) * Р(0.15f, 0.5f), 0, Р(-0.2f, 0.2f));
            }
        // куча: у стены — перед дырой, под потолком — на полу под ней, у пола — вокруг
        var куча = new Node3D { Name = "rubble", TopLevel = true };
        п.дыра.AddChild(куча);
        float пол = ЭТАЖ * (Этаж(_своя) - 1);
        var н = Из_пролома(м);
        куча.GlobalTransform = new Transform3D(Basis.Identity, (Пролома(м) + (кладка ? н * 0.3f : Vector3.Zero)) with { Y = пол });
        var пыль = Материал(new Color("#9b948a"), 1f);
        if (м.нВверх <= 0)
        {
            var холм = new MeshInstance3D { Mesh = Сугроб_сетка(new Vector3(кладка && н.X != 0 ? 0.6f : 1.1f, 0.09f, кладка && н.X == 0 ? 0.6f : 1.1f), false, куча.Position), MaterialOverride = пыль, Position = new Vector3(0, 0.03f, 0) };
            куча.AddChild(холм);
        }
        for (int i = 0; i < 22; i++)
        {
            float угол = Р(0, Mathf.Tau), дальше = м.нВверх > 0 ? Р(м.пш * 1.05f, м.пш * 1.7f) : Р(0.05f, 0.75f);
            var где = new Vector3(Mathf.Cos(угол) * дальше, 0, Mathf.Sin(угол) * дальше);
            if (кладка)                      // не сквозь стену
                где += н * (Mathf.Abs(где.Dot(н)) - где.Dot(н)) * 0.9f;
            float размер = 1.15f - дальше * 0.6f;
            var б = Брусок(куча, кладка ? new Vector3(0.21f, 0.065f, 0.11f) * Р(0.45f, 1f) : new Vector3(0.2f, 0.09f, 0.16f) * Р(0.35f, 1f) * размер,
                           где + Vector3.Up * Р(0.03f, м.нВверх > 0 ? 0.05f : 0.1f * размер + 0.03f), лом);
            б.Rotation = new Vector3(Р(-0.35f, 0.35f), Р(0, Mathf.Tau), Р(-0.35f, 0.35f));
        }
    }

    /// <summary>Заделанная дыра: доски поперёк, внахлёст.</summary>
    private void Заделку_собрать(Пробоина п, int зерно)
    {
        var р = new System.Random(зерно + 5);
        int досок = Mathf.CeilToInt(2 * п.место.пв * 1.15f / 0.2f);
        for (int i = 0; i < досок; i++)
        {
            var д = Брусок(п.заделка, new Vector3(2 * п.место.пш * 1.35f, 0.17f, 0.025f),
                           new Vector3(0, -п.место.пв * 1.05f + 0.1f + i * 0.2f, 0.035f + 0.008f * (i % 2)), Мат_бруса());
            д.Rotation = new Vector3(0, 0, ((float)р.NextDouble() - 0.5f) * 0.1f);
        }
    }

    /// <summary>Ломают: насколько продвинулись (0…1). Другие места, где не доломали, остаются с трещинами.</summary>
    public void Пролом_растёт(Лаз л, double доля)
    {
        if (Пробоина_у(л) is not { } п || п.дыра.Visible || доля <= п.доля && п.доля > 0)
            return;
        п.доля = доля;
        foreach (var (м, с) in п.трещины)
            м.Visible = доля >= с;
        float к = Проломы.Осыпалось(доля);
        п.кирпич.Visible = к > 0;
        if (к > 0)
            п.кирпич.Scale = new Vector3(к, к, 1);
    }

    /// <summary>Что пробито и открыто, что заделано (по правилу дома): прочее, где не доломали, — как было.</summary>
    public void Проломы_показать(IEnumerable<(Лаз лаз, bool открыт)> какие)
    {
        foreach (var (л, открыт) in какие)
        {
            if (Пробоина_у(л) is not { } п)
                continue;
            п.дыра.Visible = открыт;
            п.заделка.Visible = !открыт;
            п.кирпич.Visible = !открыт;
            п.кирпич.Scale = Vector3.One;
            foreach (var (м, _) in п.трещины)
                м.Visible = false;
            п.доля = 0;
        }
    }

    /// <summary>Пробили на глазах: разлетелось. false — такого места в квартире нет.</summary>
    public bool Пробить(Лаз л)
    {
        if (Пробоина_у(л) is not { } п)
            return false;
        Проломы_показать(new[] { (л, true) });
        var н = Из_пролома(п.место);
        bool кладка = п.место.На_стене;
        Осколки(п.узел.GlobalPosition + н * 0.1f, н + Vector3.Up * 0.2f, 34, new Vector3(0.12f, 0.06f, 0.09f), new Color(кладка ? "#8a4a34" : "#86827a"), 4.6f);
        Осколки(п.узел.GlobalPosition + н * 0.1f, н, 60, Vector3.One * 0.025f, new Color("#b9b2a6"), 3.2f);
        return true;
    }

    /// <summary>Удар с той стороны: где он, и с потолка или стены сыплется.</summary>
    public Vector3? Удар_в_пролом(Лаз л)
    {
        if (Пробоина_у(л) is not { } п)
            return null;
        if (п.доля > Проломы.ТРЕСНУЛА)
            Осколки(п.узел.GlobalPosition + Из_пролома(п.место) * 0.05f, Из_пролома(п.место), 5 + (int)(10 * п.доля), Vector3.One * 0.022f, new Color("#b9b2a6"), 1.3f);
        return п.узел.GlobalPosition;
    }

    /// <summary>Как входят через пролом: откуда (за стеной, сверху, снизу), куда ступают и где сама дыра.</summary>
    public (Vector3 откуда, Vector3 ступил, Vector3 дыра)? Вход_пролома(Лаз л)
    {
        if (Пробоина_у(л) is not { } п)
            return null;
        float пол = ЭТАЖ * (Этаж(_своя) - 1);
        var где = Пролома(п.место);
        var н = Из_пролома(п.место);
        if (п.место.На_стене)
            return ((где - н * 0.45f) with { Y = пол }, (где + н * 0.55f) with { Y = пол }, где);
        var на_полу = где with { Y = пол };
        // спрыгнул под дыру; из пола — вылез рядом с ней
        return п.место.нВверх < 0 ? (на_полу + Vector3.Up * (ПОТОЛОК - 0.7f), на_полу, где)
                                  : (на_полу + Vector3.Down * 1.5f, на_полу + new Vector3(0, 0, -п.место.пв - 0.2f), где);
    }

    /// <summary>Что с проломами — для пробы.</summary>
    public string Проломы_строкой()
        => _пробоины.Count == 0 ? "целы" : string.Join("; ", _пробоины.Where(x => IsInstanceValid(x.Value.узел)).Select(x =>
            $"{x.Key} у {x.Value.узел.GlobalPosition:0.00}: {(x.Value.дыра.Visible ? "дыра" : x.Value.заделка.Visible ? "заделано" : $"доля {x.Value.доля:0.00}, трещин {x.Value.трещины.Count(т => т.м.Visible)}")}"));
}
