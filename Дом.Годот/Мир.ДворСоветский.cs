// Советский двор (23.12.2026; автор: «для остального мира должен быть сеттинг
// пост советского пространства»). Двор был снежным полем с гладким валом
// вокруг. Теперь по гнёздам «двор_<вещь><n>» в `локация.tscn` (двигаются мышью,
// как урны) — то, что стояло во всяком дворе пятиэтажки: `конвейер/двор_советский.py`
// → `модели/двор/*.glb`. Забор и теплотрасса — рядами: масштаб гнезда по X —
// сколько плит или секций вправо от него.
//
// Вал — те же коробки «снег_вал…», и твёрдость их: прячется только вид, а поверх
// ложится слепленный снег (`Дом.Экран.ВалСнега`). От подъезда к проезду —
// тропинка и колея к машине; её заметает по дням, как растут сугробы.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Вещь двора: файл, коробки твёрдости (середина и размер в осях модели),
    /// область под прицелом (пусто — декорация, о ней не говорят).</summary>
    public readonly record struct Вещь_двора(string файл, (Vector3 где, Vector3 размер)[] твёрдо, Vector3? область);

    public static readonly IReadOnlyDictionary<string, Вещь_двора> ВЕЩИ_ДВОРА = new Dictionary<string, Вещь_двора>(StringComparer.Ordinal)
    {
        ["ракета"] = new("Rocket", new[] { (new Vector3(0, 1.8f, 0), new Vector3(1.3f, 3.6f, 1.3f)) }, new Vector3(1.6f, 2.6f, 1.6f)),
        ["песочница"] = new("Sandbox", new[]
        {
            (new Vector3(0, 0.17f, -1.1f), new Vector3(2.28f, 0.34f, 0.3f)), (new Vector3(0, 0.17f, 1.1f), new Vector3(2.28f, 0.34f, 0.3f)),
            (new Vector3(-1.1f, 0.17f, 0), new Vector3(0.3f, 0.34f, 2.28f)), (new Vector3(1.1f, 0.17f, 0), new Vector3(0.3f, 0.34f, 2.28f)),
            (new Vector3(0, 1f, 0), new Vector3(0.2f, 2f, 0.2f)),
        }, new Vector3(2.4f, 2.3f, 2.4f)),
        ["ковровыбивалка"] = new("CarpetBar", new[] { (new Vector3(0, 0.95f, 0), new Vector3(2.75f, 1.9f, 0.16f)) }, new Vector3(2.9f, 1.9f, 0.5f)),
        ["верёвки"] = new("DryingLines", new[]
        {
            (new Vector3(-2.5f, 1.03f, 0), new Vector3(0.14f, 2.06f, 0.14f)), (new Vector3(2.5f, 1.03f, 0), new Vector3(0.14f, 2.06f, 0.14f)),
            (new Vector3(-1.05f, 1.25f, 0.68f), new Vector3(1.4f, 1.26f, 0.06f)),
        }, new Vector3(5.2f, 2.1f, 1.6f)),
        ["покрышки"] = new("Tires", new[] { (new Vector3(0, 0.19f, 0), new Vector3(4.72f, 0.38f, 0.26f)) }, new Vector3(4.8f, 0.6f, 0.5f)),
        ["мусорка"] = new("Dumpsters", new[]
        {
            (new Vector3(0, 0.68f, -0.67f), new Vector3(3.4f, 1.36f, 0.12f)),
            (new Vector3(-1.65f, 0.68f, -0.06f), new Vector3(0.12f, 1.36f, 1.12f)), (new Vector3(1.65f, 0.68f, -0.06f), new Vector3(0.12f, 1.36f, 1.12f)),
            (new Vector3(-0.78f, 0.52f, -0.02f), new Vector3(1.26f, 1.04f, 0.84f)), (new Vector3(0.74f, 0.52f, -0.02f), new Vector3(1.26f, 1.04f, 0.84f)),
        }, new Vector3(3.5f, 1.7f, 1.5f)),
        ["таксофон"] = new("PhoneBooth", new[] { (new Vector3(0, 1.12f, 0), new Vector3(0.94f, 2.24f, 0.94f)) }, new Vector3(1.0f, 2.2f, 1.0f)),
        ["голубятня"] = new("Dovecote", new[] { (new Vector3(0, 1.9f, -0.0f), new Vector3(2.0f, 3.8f, 1.8f)) }, new Vector3(2.2f, 3.8f, 2.2f)),
        ["указатель"] = new("TownSign", new[] { (new Vector3(0, 1.2f, 0), new Vector3(0.1f, 2.4f, 0.1f)) }, null),
        ["забор"] = new("FencePanel", Array.Empty<(Vector3, Vector3)>(), null),
        ["теплотрасса"] = new("HeatPipe", Array.Empty<(Vector3, Vector3)>(), null),
        ["арка"] = new("HeatArch", Array.Empty<(Vector3, Vector3)>(), null),
        ["столбы"] = new("PowerLine", Array.Empty<(Vector3, Vector3)>(), null),
    };

    /// <summary>Шаг рядов: плита забора и секция теплотрассы, метров.</summary>
    private const float ПЛИТА_ШАГ = 3.0f, СЕКЦИЯ_ШАГ = 6.0f;

    /// <summary>Вещи двора под прицелом: какая и где.</summary>
    public List<(string вещь, Предмет п)> Двор_предметы { get; } = new();

    private readonly List<Node3D> _двор_вещи = new();
    private MeshInstance3D? _тропинка;

    private void Двор_советский()
    {
        Двор_предметы.Clear();
        _двор_вещи.Clear();
        foreach (var (имя, где) in Гнёзда("двор_"))
        {
            string вещь = имя["двор_".Length..].TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            if (!ВЕЩИ_ДВОРА.TryGetValue(вещь, out var в))
            {
                GD.PrintErr($"локация.tscn: «{имя}» — такой вещи двора нет");
                continue;
            }
            var оси = где.Basis.Orthonormalized();
            float рыск = Mathf.RadToDeg(оси.GetEuler().Y);
            float шаг = вещь == "забор" ? ПЛИТА_ШАГ : вещь == "теплотрасса" ? СЕКЦИЯ_ШАГ : 0f;
            int штук = шаг > 0 ? Math.Max(1, Mathf.RoundToInt(где.Basis.Scale.X)) : 1;
            for (int i = 0; i < штук; i++)
            {
                // пятая плита ряда упала и лежит под снегом, восьмая покосилась
                if (вещь == "забор" && i % 9 == 4)
                    continue;
                if (Мебель_в_мир(в.файл, null, где.Origin + оси.X * (i * шаг), рыск, твёрдо: false, папка: ДВОР_GLB) is not { } р)
                    break;
                var опора = _последняя_мебель!;
                _двор_вещи.Add(опора);
                if (вещь == "забор" && i % 9 == 7)
                    опора.RotationDegrees += new Vector3(7f, 0, 1.5f);
                Твёрдость_вещи(опора, в.твёрдо, вещь);
                if (в.область is { } о)
                    Двор_предметы.Add((вещь, Предмет.Вокруг(опора, new Aabb(new Vector3(-о.X / 2, 0, -о.Z / 2), о), 0.05f, $"двор_{вещь}{Двор_предметы.Count}")));
                if (вещь == "столбы")
                    Провода(опора);
                if (вещь == "указатель")
                    Надпись_указателя(опора);
            }
        }
        Вал_слепить();
        Тропинка_протоптать();
    }

    private static StandardMaterial3D? _провод_мат;

    /// <summary>Провода тоньше точки кадра: тушь обводила каждый кусок, и линия шла
    /// пунктиром. Прозрачное в глубину не пишет — тушь его не видит.</summary>
    private static void Провода(Node3D опора)
    {
        _провод_мат ??= new StandardMaterial3D
        {
            AlbedoColor = new Color(0.09f, 0.09f, 0.11f, 0.8f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        foreach (var м in опора.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            for (int i = 0; i < (м.Mesh?.GetSurfaceCount() ?? 0); i++)
                if ((м.Mesh!.SurfaceGetMaterial(i)?.ResourceName ?? "").Contains("провод", StringComparison.Ordinal))
                    м.SetSurfaceOverrideMaterial(i, _провод_мат);
    }

    private static void Твёрдость_вещи(Node3D опора, (Vector3 где, Vector3 размер)[] коробки, string вещь)
    {
        if (коробки.Length == 0)
            return;
        var тело = new StaticBody3D { Name = "двор_твердь_" + вещь, CollisionLayer = 1 };
        foreach (var (где, размер) in коробки)
            тело.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = размер }, Position = где });
        Поверхность.Пометить(тело, Поверхность.БЕТОН);
        опора.AddChild(тело);
    }

    /// <summary>Слово на щите указателя: щит — стрелой, поэтому на нём одно слово.</summary>
    private static void Надпись_указателя(Node3D опора)
        => опора.AddChild(new Label3D
        {
            Text = "ГОРОД",
            FontSize = 72,
            PixelSize = 0.0036f,
            Modulate = new Color("#e8e6dc"),
            OutlineSize = 0,
            Position = new Vector3(-0.06f, 2.18f, 0.072f),
            Shaded = true,
        });

    // ------------------------------------------------------------ вал

    private const float ВАЛ_КЛЕТКА = 0.4f;

    /// <summary>Слепить вал: коробки «снег_вал…» остаются твёрдостью, их вид —
    /// одна сетка с высотой по `ВалСнега`.</summary>
    private void Вал_слепить()
    {
        var горбы = new List<ВалСнега.Горб>();
        foreach (var тело in GetChildren().OfType<StaticBody3D>().Where(т => т.Name.ToString().StartsWith("снег_вал", StringComparison.Ordinal)))
        {
            if (тело.GetChildOrNull<MeshInstance3D>(0) is not { Mesh: BoxMesh к } меш)
                continue;
            меш.Visible = false;
            горбы.Add(new ВалСнега.Горб(тело.Position.X, тело.Position.Z, к.Size.X / 2, к.Size.Z / 2, тело.Position.Y + к.Size.Y / 2));
        }
        if (горбы.Count == 0)
            return;
        // высоты узлов сетки: каждый горб кладёт свои, выше — остаётся
        var h = new Dictionary<(int, int), double>();
        foreach (var г in горбы)
        {
            double дальше = ВалСнега.НАРУЖУ + ВАЛ_КЛЕТКА;
            for (int i = (int)Math.Floor((г.x - г.hx - дальше) / ВАЛ_КЛЕТКА); i * ВАЛ_КЛЕТКА <= г.x + г.hx + дальше; i++)
                for (int j = (int)Math.Floor((г.z - г.hz - дальше) / ВАЛ_КЛЕТКА); j * ВАЛ_КЛЕТКА <= г.z + г.hz + дальше; j++)
                {
                    double в = ВалСнега.Один(г, i * ВАЛ_КЛЕТКА, j * ВАЛ_КЛЕТКА);
                    if (в > 0 && в > h.GetValueOrDefault((i, j)))
                        h[(i, j)] = в;
                }
        }
        float Y(int i, int j) => h.TryGetValue((i, j), out double в)
            ? (float)(в * ВалСнега.Рябь(i * ВАЛ_КЛЕТКА, j * ВАЛ_КЛЕТКА)) - 0.02f : -0.05f;
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        void Точка_вала(int i, int j)
        {
            ст.SetNormal(new Vector3(Y(i - 1, j) - Y(i + 1, j), 2 * ВАЛ_КЛЕТКА, Y(i, j - 1) - Y(i, j + 1)).Normalized());
            ст.AddVertex(new Vector3(i * ВАЛ_КЛЕТКА, Y(i, j), j * ВАЛ_КЛЕТКА));
        }
        var клетки = new HashSet<(int, int)>();
        foreach (var (i, j) in h.Keys)
            foreach (var к in new[] { (i, j), (i - 1, j), (i, j - 1), (i - 1, j - 1) })
                клетки.Add(к);
        foreach (var (i, j) in клетки)
        {
            Точка_вала(i, j); Точка_вала(i + 1, j); Точка_вала(i + 1, j + 1);
            Точка_вала(i, j); Точка_вала(i + 1, j + 1); Точка_вала(i, j + 1);
        }
        AddChild(new MeshInstance3D { Name = "вал_снега", Mesh = ст.Commit(), MaterialOverride = Материал(new Color("#b4bcc2"), 1.0f) });
    }

    // ------------------------------------------------------------ тропинка

    /// <summary>Тропинка от крыльца к проезду, отвороты к качелям и к гаражу,
    /// колея к машине — мягкой полосой поверх снега.</summary>
    private void Тропинка_протоптать()
    {
        _тропинка = null;
        var г = _дом?.Гнездо("выход_в_город")?.Origin ?? new Vector3(-1, 0, -21.5f);
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        Полоса(ст, 0.55f, 0.8f, new Vector3(-0.4f, 0, -7.9f), new Vector3(-0.1f, 0, -11f), new Vector3(-0.8f, 0, -15.5f), г, г + new Vector3(0, 0, -6f));
        Полоса(ст, 0.35f, 0.55f, new Vector3(-0.3f, 0, -12f), new Vector3(2.2f, 0, -13.2f), new Vector3(5.4f, 0, -13.6f));
        if (_гаражи.Count > 0)
            Полоса(ст, 0.35f, 0.55f, new Vector3(-0.4f, 0, -10.6f), new Vector3(-6f, 0, -10.7f), _гаражи[0].Position with { Y = 0, Z = -11.4f });
        if (_машина_где is { } м)
            foreach (float с in new[] { -0.72f, 0.72f })
                Полоса(ст, 0.16f, 0.7f, г + new Vector3(-0.6f + с, 0, -5f), г + new Vector3(-0.9f + с, 0, 0.6f), new Vector3(-6f, 0, -19.6f + с * 0.8f),
                       new Vector3(-12f, 0, -19.6f + с * 0.8f), new Vector3(м.X + 0.6f + с, 0, м.Z - 4.2f), new Vector3(м.X + с, 0, м.Z - 1.2f));
        var меш = new MeshInstance3D
        {
            Name = "тропинка",
            Mesh = ст.Commit(),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color("#6d7680"),
                AlbedoTexture = Натоптано(),
                TextureFilter = BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps,
                Roughness = 1f,
                VertexColorUseAsAlbedo = true,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(меш);
        _тропинка = меш;
    }

    private static ImageTexture? _натоптано;

    /// <summary>Картинка натоптанного снега: вмятины шагов внахлёст, рваный край.
    /// U — поперёк тропинки (0…1), V — вдоль, картинка на 1.6 м.</summary>
    private static ImageTexture Натоптано()
    {
        if (_натоптано is not null)
            return _натоптано;
        const int ш = 48, в = 64;
        var густо = new float[ш, в];
        var кость = new System.Random(2312);
        for (int i = 0; i < 46; i++)
        {
            // к середине гуще: там ходят чаще
            float x = ш * (0.5f + 0.42f * (float)((кость.NextDouble() + кость.NextDouble()) - 1)), y = в * (float)кость.NextDouble();
            float тон = 0.35f + 0.45f * (float)кость.NextDouble();
            for (int dy = -6; dy <= 6; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    if (dx * dx / 7f + dy * dy / 32f > 1)
                        continue;
                    int px = (int)x + dx, py = (((int)y + dy) % в + в) % в;
                    if (px >= 0 && px < ш)
                        густо[px, py] = Math.Min(1f, густо[px, py] * 0.5f + тон);
                }
        }
        var к = Image.CreateEmpty(ш, в, true, Image.Format.Rgba8);
        for (int y = 0; y < в; y++)
            for (int x = 0; x < ш; x++)
                к.SetPixel(x, y, new Color(1, 1, 1, густо[x, y]));
        к.GenerateMipmaps();
        return _натоптано = ImageTexture.CreateFromImage(к);
    }

    /// <summary>Полоса по ломаной, сглаженной сплайном; вмятины и рваный край — картинкой (`Натоптано`).</summary>
    private static void Полоса(SurfaceTool ст, float пол_ширины, float плотно, params Vector3[] точки)
    {
        var к = new Curve3D();
        for (int i = 0; i < точки.Length; i++)
        {
            var вдоль = (точки[Math.Min(i + 1, точки.Length - 1)] - точки[Math.Max(i - 1, 0)]) / 6f;
            к.AddPoint(точки[i], -вдоль, вдоль);
        }
        float длина = к.GetBakedLength();
        int n = Math.Max(2, (int)(длина / 0.5f));
        var ряды = new List<(Vector3 л, Vector3 п, float плотно, float v)>();
        for (int i = 0; i <= n; i++)
        {
            float s = длина * i / n;
            var т = к.SampleBaked(s);
            var д = (к.SampleBaked(Math.Min(длина, s + 0.2f)) - к.SampleBaked(Math.Max(0, s - 0.2f))) with { Y = 0 };
            var вбок = д.Normalized().Cross(Vector3.Up);
            float ш = пол_ширины * (1 + 0.22f * Mathf.Sin(2.3f * s + т.X) + 0.1f * Mathf.Sin(5.1f * s));
            float конец = Mathf.Clamp(Math.Min(s, длина - s) / 1.2f, 0, 1);
            // чуть над снегом: земля двора — на сантиметр ниже нуля
            ряды.Add((т - вбок * ш + Vector3.Up * 0.005f, т + вбок * ш + Vector3.Up * 0.005f, плотно * конец, s / 1.6f));
        }
        void В(Vector3 т, float u, float v, float a)
        {
            ст.SetNormal(Vector3.Up);
            ст.SetColor(new Color(1, 1, 1, a));
            ст.SetUV(new Vector2(u, v));
            ст.AddVertex(т);
        }
        for (int i = 0; i < n; i++)
        {
            var (а, б) = (ряды[i], ряды[i + 1]);
            В(а.л, 0, а.v, а.плотно); В(б.л, 0, б.v, б.плотно); В(б.п, 1, б.v, б.плотно);
            В(а.л, 0, а.v, а.плотно); В(б.п, 1, б.v, б.плотно); В(а.п, 1, а.v, а.плотно);
        }
    }

    /// <summary>Занесло тропинку настолько, насколько выросли сугробы.</summary>
    private void Тропинка_по_дням(double рост)
    {
        if (_тропинка is null || !IsInstanceValid(_тропинка) || _тропинка.MaterialOverride is not StandardMaterial3D м)
            return;
        float видно = (float)ВалСнега.Тропинка(рост);
        _тропинка.Visible = видно > 0.01f;
        м.AlbedoColor = м.AlbedoColor with { A = видно };
    }

    /// <summary>Что стоит во дворе (проба).</summary>
    public string Двор_что()
        => $"вещей {_двор_вещи.Count(IsInstanceValid)}, под прицелом {string.Join(", ", Двор_предметы.Select(д => $"{д.вещь} {д.п.GlobalPosition.X:0.0} {д.п.GlobalPosition.Z:0.0}"))}; "
           + $"вал {(GetNodeOrNull("вал_снега") is MeshInstance3D в ? в.Mesh.GetFaces().Length / 3 : 0)} треугольников, тропинка {_тропинка?.Visible}";
}
