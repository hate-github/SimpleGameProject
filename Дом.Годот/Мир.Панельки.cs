// Дальние дома (23.12.2026): вместо коробки с полосами — панелька, школа
// и кирпичная котельная. План окон, балконов и огней — `Дом.Экран.Панелька`,
// здесь — сетки и картинки кодом. Стены, стёкла и огни — отдельными сетками:
// пожар чернит стены и красит окна заревом, ток города гасит огни
// (`Мир.События.cs`, `Мир.ОгниГорода.cs`). Гнёзда: `здание_<место>` — места
// летописи, `дальний_дом<n>` — просто город вокруг.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private static readonly Dictionary<string, (string цвет, string шов)> СТЕНА_ДОМА = new(StringComparer.Ordinal)
    {
        ["панель"] = ("#77756c", "#4c4b46"), ["школа"] = ("#8a7a62", "#6b5e4b"), ["котельная"] = ("#6a4032", "#4a2c23"),
    };
    private static readonly Dictionary<string, ImageTexture> _стены_домов = new(StringComparer.Ordinal);
    private static ImageTexture? _рама_дома;
    private readonly List<(string место, CpuParticles3D дым)> _дым_города = new();

    /// <summary>Место на стороне дома: середина стороны, вдоль и наружу.</summary>
    private static (Vector3 середина, Vector3 вдоль, Vector3 наружу) Сторона_дома(int сторона, Vector3 р) => сторона switch
    {
        0 => (new Vector3(0, 0, р.Z / 2), Vector3.Right, Vector3.Back),
        1 => (new Vector3(0, 0, -р.Z / 2), Vector3.Left, Vector3.Forward),
        2 => (new Vector3(р.X / 2, 0, 0), Vector3.Forward, Vector3.Right),
        _ => (new Vector3(-р.X / 2, 0, 0), Vector3.Back, Vector3.Left),
    };

    /// <summary>Четырёхугольник стены: низ-лево в (u, v), развёртка — от uv0 до uv1.</summary>
    private static void Лист_стены(SurfaceTool ст, Vector3 начало, Vector3 вдоль, Vector3 вверх, float ш, float в, Vector2 uv0, Vector2 uv1, Color? цвет = null)
    {
        var н = вдоль.Cross(вверх).Normalized();
        void В(float x, float y)
        {
            ст.SetNormal(н);
            if (цвет is { } ц)
                ст.SetColor(ц);
            ст.SetUV(new Vector2(Mathf.Lerp(uv0.X, uv1.X, x), Mathf.Lerp(uv1.Y, uv0.Y, y)));
            ст.AddVertex(начало + вдоль * (ш * x) + вверх * (в * y));
        }
        // обход по часовой, если смотреть снаружи: так Godot считает лицо
        В(0, 0); В(0, 1); В(1, 1);
        В(0, 0); В(1, 1); В(1, 0);
    }

    private static void Короб(SurfaceTool ст, Vector3 ц, Vector3 р)
    {
        var т = Vector2.One * 0.5f;
        foreach (int с in new[] { 0, 1, 2, 3 })
        {
            var (сер, вд, нар) = Сторона_дома(с, р);
            float ш = с < 2 ? р.X : р.Z;
            Лист_стены(ст, ц + сер - вд * (ш / 2) + Vector3.Down * (р.Y / 2), вд, Vector3.Up, ш, р.Y, т, т);
        }
        Лист_стены(ст, ц + new Vector3(-р.X / 2, р.Y / 2, р.Z / 2), Vector3.Right, Vector3.Forward, р.X, р.Z, т, т);
        Лист_стены(ст, ц + new Vector3(-р.X / 2, -р.Y / 2, -р.Z / 2), Vector3.Right, Vector3.Back, р.X, р.Z, т, т);
    }

    /// <summary>Картинка одной панели: стена с зерном и швом по краю; у котельной — кирпич.</summary>
    private static ImageTexture Стена_дома(string вид)
    {
        if (_стены_домов.TryGetValue(вид, out var есть))
            return есть;
        const int n = 64;
        var (цвет, шов) = (new Color(СТЕНА_ДОМА[вид].цвет), new Color(СТЕНА_ДОМА[вид].шов));
        var к = Image.CreateEmpty(n, n, true, Image.Format.Rgb8);
        var кость = new System.Random(вид.Length * 7919);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float я = 1f + 0.10f * ((float)кость.NextDouble() - 0.5f) + 0.05f * Mathf.Sin(x * 0.21f + y * 0.13f);
                bool линия = вид == "котельная" ? y % 5 == 0 || (x + (y / 5 % 2) * 5) % 10 == 0 : x == 0 || y == 0 || x == n - 1 || y == n - 1;
                var ц = линия ? шов : цвет;
                // потёки под окном: ржавчина и сырость, как на всякой панельке
                if (вид != "котельная" && y > 40 && (x * 7 % 13) < 3)
                    я *= 0.93f;
                к.SetPixel(x, y, new Color(ц.R * я, ц.G * я, ц.B * я));
            }
        к.GenerateMipmaps();
        return _стены_домов[вид] = ImageTexture.CreateFromImage(к);
    }

    /// <summary>Картинка окна: тёмное стекло, белёная рама с форточкой.</summary>
    private static ImageTexture Рама_дома()
    {
        if (_рама_дома is not null)
            return _рама_дома;
        const int n = 24;
        var к = Image.CreateEmpty(n, n, true, Image.Format.Rgb8);
        var (рама, стекло) = (new Color("#a7a59a"), new Color("#1d2126"));
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                к.SetPixel(x, y, x < 2 || y < 2 || x >= n - 2 || y >= n - 2 || x is 14 or 15 || (y is 7 or 8 && x > 15) ? рама : стекло);
        к.GenerateMipmaps();
        return _рама_дома = ImageTexture.CreateFromImage(к);
    }

    /// <summary>Построить дом размером <paramref name="р"/> в осях узла.
    /// <paramref name="место"/> летописи (или null — просто город) получает стены и окна.</summary>
    private void Дальний_дом(Node3D узел, string имя, Vector3 р, bool в_летописи)
    {
        var вид = Панелька.Какой(имя);
        var (окна, балконы) = Панелька.План(имя, р.X, р.Y, р.Z, ЭТАЖ);
        var стены = new SurfaceTool();
        стены.Begin(Mesh.PrimitiveType.Triangles);
        for (int с = 0; с < 4; с++)
        {
            var (сер, вд, _) = Сторона_дома(с, р);
            float ш = с < 2 ? р.X : р.Z;
            // шов — между окнами: развёртка от середины стороны
            float пол = Панелька.Панелей(вид, ш) / 2f, край = ш / 2 / (float)вид.шаг;
            Лист_стены(стены, сер - вд * (ш / 2), вд, Vector3.Up, ш, р.Y, new Vector2(пол - край, -р.Y / ЭТАЖ), new Vector2(пол + край, 0));
        }
        // парапет и будки выходов на крышу
        Короб(стены, new Vector3(0, р.Y + 0.15f, 0), new Vector3(р.X + 0.3f, 0.3f, р.Z + 0.3f));
        if (имя != "котельная")
            for (float x = -р.X / 2 + 6; x < р.X / 2 - 3; x += 14)
                Короб(стены, new Vector3(x, р.Y + 1.2f, 0.4f), new Vector3(2.4f, 1.8f, 2.8f));
        foreach (var б in балконы)
        {
            var (сер, вд, нар) = Сторона_дома(б.сторона, р);
            var ц = сер + вд * (float)б.u + нар * 0.45f + Vector3.Up * (б.этаж * ЭТАЖ);
            bool вбок = б.сторона >= 2;
            Короб(стены, ц + Vector3.Up * 0.05f, вбок ? new Vector3(0.9f, 0.1f, 2.6f) : new Vector3(2.6f, 0.1f, 0.9f));
            Короб(стены, ц + нар * 0.42f + Vector3.Up * 0.5f, вбок ? new Vector3(0.06f, 0.9f, 2.6f) : new Vector3(2.6f, 0.9f, 0.06f));
        }
        var м = new MeshInstance3D
        {
            Name = "стены",
            Mesh = стены.Commit(),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoTexture = Стена_дома(вид.имя), Roughness = 0.95f,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps,
            },
        };
        узел.AddChild(м);
        // снег на крыше — своей сеткой: огонь его не красит, он просто стает под копотью
        узел.AddChild(new MeshInstance3D
        {
            Name = "снег_крыши",
            Mesh = new BoxMesh { Size = new Vector3(р.X + 0.1f, 0.12f, р.Z + 0.1f) },
            MaterialOverride = Материал(new Color("#b4bcc2"), 1f),
            Position = new Vector3(0, р.Y + 0.33f, 0),
        });
        var стёкла = new SurfaceTool();
        стёкла.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var о in окна)
            Лист_окна(стёкла, вид, о, р, 0.03f, 1f, null);
        var с_меш = new MeshInstance3D
        {
            Name = "стёкла",
            Mesh = стёкла.Commit(),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoTexture = Рама_дома(), Roughness = 0.4f,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps,
            },
        };
        узел.AddChild(с_меш);
        foreach (var этаж in окна.Where(о => о.горит).GroupBy(о => о.этаж).OrderBy(г => г.Key))
            Огни_далёкие(узел, имя, вид, этаж.ToList(), р);           // `Мир.ОгниГорода.cs`
        if (имя == "котельная")
            Труба_котельной(узел, р);
        if (!в_летописи)
            return;
        К_месту(имя, с_меш, окно: true);
        К_месту(имя, м);
        _здания[имя] = узел;
    }

    /// <summary>Одно окно листом: вынос от стены и доля размера (огонь — в стекле, без рамы).</summary>
    private static void Лист_окна(SurfaceTool ст, Панелька.Вид вид, Панелька.Окно о, Vector3 р, float вынос, float доля, Color? цвет)
    {
        var (сер, вд, нар) = Сторона_дома(о.сторона, р);
        float ш = (float)вид.ширина * доля, в = (float)вид.высота * доля;
        var низ = сер + вд * (float)о.u + нар * вынос + Vector3.Up * ((float)(о.v + вид.высота / 2) - в / 2) - вд * (ш / 2);
        Лист_стены(ст, низ, вд, Vector3.Up, ш, в, Vector2.Zero, Vector2.One, цвет);
    }

    private static readonly Color[] ТОНА_ОКОН = { new(1.0f, 0.68f, 0.32f), new(1.0f, 0.52f, 0.22f), new(0.50f, 0.64f, 1.0f) };

    /// <summary>Труба котельной: кирпич, две белые полосы у верха, дым, пока топят.</summary>
    private void Труба_котельной(Node3D узел, Vector3 р)
    {
        float в = р.Y + 13f;
        var где = new Vector3(р.X / 2 - 2.5f, 0, -р.Z / 2 - 1.6f);
        void Кольцо(float от, float до, float r0, float r1, Color цвет)
            => узел.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { BottomRadius = r0, TopRadius = r1, Height = до - от, RadialSegments = 14 },
                MaterialOverride = Материал(цвет, 0.95f), Position = где + Vector3.Up * ((от + до) / 2),
            });
        float R(float y) => Mathf.Lerp(1.15f, 0.75f, y / в);
        Color кирпич = new("#5f3829"), белый = new("#a9a69c");
        Кольцо(0, в - 4.5f, R(0), R(в - 4.5f), кирпич);
        Кольцо(в - 4.5f, в - 3.3f, R(в - 4.5f), R(в - 3.3f), белый);
        Кольцо(в - 3.3f, в - 2.1f, R(в - 3.3f), R(в - 2.1f), кирпич);
        Кольцо(в - 2.1f, в - 0.9f, R(в - 2.1f), R(в - 0.9f), белый);
        Кольцо(в - 0.9f, в, R(в - 0.9f), 0.85f, кирпич);
        var прозрачность = new Gradient();
        прозрачность.SetColor(0, new Color(1, 1, 1, 0.0f));
        прозрачность.SetColor(1, new Color(1, 1, 1, 0f));
        прозрачность.AddPoint(0.12f, new Color(1, 1, 1, 0.55f));
        var рост = new Curve { MaxValue = 4f };
        рост.AddPoint(new Vector2(0, 0.5f));
        рост.AddPoint(new Vector2(1, 3.2f));
        var дым = new CpuParticles3D
        {
            Name = "дым_котельной", Position = где + Vector3.Up * (в + 0.3f), Amount = 26, Lifetime = 11, Preprocess = 11,
            Direction = new Vector3(0.5f, 1, 0), Spread = 8, InitialVelocityMin = 0.9f, InitialVelocityMax = 1.4f,
            Gravity = new Vector3(0.12f, 0.02f, 0), ScaleAmountMin = 0.8f, ScaleAmountMax = 1.3f, ScaleAmountCurve = рост, ColorRamp = прозрачность,
            Mesh = new QuadMesh
            {
                Size = new Vector2(1.9f, 1.9f),
                Material = new StandardMaterial3D
                {
                    AlbedoColor = new Color("#8d9097"), AlbedoTexture = Пятно(), VertexColorUseAsAlbedo = true,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                },
            },
        };
        узел.AddChild(дым);
        _дым_города.Add(("котельная", дым));
    }

    /// <summary>Котельная дымит, пока в городе есть ток и она цела: насосы встали — огонь погасили.</summary>
    private void Дым_города()
    {
        foreach (var (место, дым) in _дым_города)
            if (IsInstanceValid(дым))
                дым.Emitting = _город_со_светом && _места_целы.GetValueOrDefault(место, true);
    }

    /// <summary>Дымит ли котельная (проба).</summary>
    public bool Котельная_дымит() => _дым_города.Any(д => IsInstanceValid(д.дым) && д.дым.Emitting);
}
