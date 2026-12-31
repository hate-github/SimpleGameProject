// Макет района под картой похода (автор 01.01.2027: «сделаем ее 3D… чтобы карта не нагружала сам мир»). Лист на столе и
// картонные дома на нём. Мир свой (`OwnWorld3D`), света и теней нет: краска и тень запечены (`Дом.Экран.ДомаКарты`,
// `конвейер/карта_кодом.py`). Снимается, пока развёрнута карта, первые кадры, а дальше стоит картинкой: путь, кружки и
// подписи рисует поверх `КартаПоходаUI`. Большой мир в это время не рисуется вовсе (`ДомУзел.Заслон_кадр`).

using System.Collections.Generic;
using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class МакетКарты : SubViewportContainer
{
    /// <summary>Столько кадров снимает: первый бывает пустым, пока видеокарта собирает краски (`плавность.md`).</summary>
    private const int СНЯТЬ = 40;

    private SubViewport _вид = null!;
    private Camera3D _глаз = null!;
    private MeshInstance3D _дома3д = null!;
    private int _ещё;
    private string _крашено = "—";

    /// <summary>Дома карты — все, что стоят на листе.</summary>
    public IReadOnlyList<ДомКарты> дома { get; private set; } = System.Array.Empty<ДомКарты>();

    /// <summary>Треугольников в последней сетке — для пробы.</summary>
    public int треугольников { get; private set; }

    /// <summary>Снимается ли сейчас — для пробы.</summary>
    public bool снимает => _ещё > 0;

    public override void _Ready()
    {
        Stretch = true;
        MouseFilter = MouseFilterEnum.Ignore;
        ShowBehindParent = true;
        дома = ДомаКарты.Прочитать(Пути.Данные);
        _вид = new SubViewport
        {
            OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, HandleInputLocally = false, GuiDisableInput = true,
            Msaa3D = Viewport.Msaa.Msaa4X, PositionalShadowAtlasSize = 0,
        };
        AddChild(_вид);
        _вид.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = КартаПоходаUI.СТОЛ, TonemapMode = Godot.Environment.ToneMapper.Linear },
        });
        _глаз = new Camera3D { Fov = НаклонКарты.ПОЛЕ, Current = true, Near = 5f };
        _вид.AddChild(_глаз);
        _вид.AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(КартаПохода.ШИРИНА, КартаПохода.ВЫСОТА) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoTexture = С_уменьшениями("res://карта/лист.png"),
                Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor, AlphaScissorThreshold = 0.5f,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            },
        });
        _дома3д = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _вид.AddChild(_дома3д);
        SetProcess(false);
    }

    /// <summary>Лист лежит под углом: без уменьшенных копий дальний край рябит, а импорт их для картинок экрана не делает.</summary>
    private static Texture2D? С_уменьшениями(string путь)
    {
        if (!ResourceLoader.Exists(путь) || GD.Load<Texture2D>(путь).GetImage() is not { } к)
            return null;
        if (к.IsCompressed())
            к.Decompress();
        к.GenerateMipmaps();
        return ImageTexture.CreateFromImage(к);
    }

    /// <summary>Окно на этаж: тёмный проём с крестом, вокруг — чистая стена, краску даёт дом.</summary>
    private static Texture2D Окно()
    {
        const int Т = 32;
        var к = Image.CreateEmpty(Т, Т, true, Image.Format.Rgb8);
        for (int y = 0; y < Т; y++)
            for (int x = 0; x < Т; x++)
            {
                bool проём = x is >= 9 and < 23 && y is >= 8 and < 25, крест = x is 15 or 16 || y is 14 or 15;
                к.SetPixel(x, y, проём && !крест ? new Color(0.45f, 0.45f, 0.48f) : Colors.White);
            }
        к.GenerateMipmaps();
        return ImageTexture.CreateFromImage(к);
    }

    private StandardMaterial3D? _стены, _прочее;

    private static StandardMaterial3D Картон(Texture2D? окно) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, AlbedoTexture = окно,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
    };

    /// <summary>Поставить глаз по <paramref name="н"/>, выкрасить дома и снять. <paramref name="вид"/> — что герой знает о доме
    /// (по «двор/номер») и лежит ли там что-нибудь.</summary>
    public void Снять(НаклонКарты н, System.Func<ДомКарты, (ВидДома? вид, bool лежит)> вид)
    {
        Size = new Vector2(н.ш, н.в);
        float у = Mathf.DegToRad(НаклонКарты.УГОЛ);
        _глаз.Position = new Vector3(0, н.даль * Mathf.Sin(у), н.взгляд - КартаПохода.ВЫСОТА / 2 + н.даль * Mathf.Cos(у));
        _глаз.RotationDegrees = new Vector3(-НаклонКарты.УГОЛ, 0, 0);
        _глаз.Far = н.даль * 1.6f;
        string ключ = string.Join(" ", дома.Where(д => вид(д).вид is not null).Select(д => $"{д.место}{вид(д)}"));
        if (ключ != _крашено)
        {
            _крашено = ключ;
            var (стены, прочее) = ДомаКарты.Собрать(дома, д => вид(д) is var (в, лежит) ? ДомаКарты.Краска(в, лежит) : ДомаКарты.КАРТОН);
            треугольников = стены.треугольников + прочее.треугольников;
            var м = new ArrayMesh();
            Пласт(м, стены, _стены ??= Картон(Окно()));
            Пласт(м, прочее, _прочее ??= Картон(null));
            _дома3д.Mesh = м;
        }
        _ещё = СНЯТЬ;
        _вид.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        SetProcess(true);
    }

    private static void Пласт(ArrayMesh м, СеткаКарты с, Material краска)
    {
        var точки = new Vector3[с.точки.Count / 3];
        var цвет = new Color[точки.Length];
        var развёртка = new Vector2[точки.Length];
        for (int i = 0; i < точки.Length; i++)
        {
            точки[i] = new Vector3(с.точки[i * 3], с.точки[i * 3 + 1], с.точки[i * 3 + 2]);
            цвет[i] = new Color(Mathf.Min(1f, с.цвет[i * 4]), Mathf.Min(1f, с.цвет[i * 4 + 1]), Mathf.Min(1f, с.цвет[i * 4 + 2]));
            развёртка[i] = new Vector2(с.развёртка[i * 2], с.развёртка[i * 2 + 1]);
        }
        var ряды = new Godot.Collections.Array();
        ряды.Resize((int)Mesh.ArrayType.Max);
        ряды[(int)Mesh.ArrayType.Vertex] = точки;
        ряды[(int)Mesh.ArrayType.Color] = цвет;
        ряды[(int)Mesh.ArrayType.TexUV] = развёртка;
        ряды[(int)Mesh.ArrayType.Index] = с.грани.ToArray();
        м.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ряды);
        м.SurfaceSetMaterial(м.GetSurfaceCount() - 1, краска);
    }

    /// <summary>Снято — дальше стоит картинкой, видеокарта её не считает.</summary>
    public override void _Process(double delta)
    {
        if (IsVisibleInTree() && --_ещё > 0)
            return;
        _ещё = 0;
        _вид.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        SetProcess(false);
    }
}
