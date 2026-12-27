// План укреплений в левой руке (F2 27.12.2026, № 37): лист у нижнего левого края, пока по нему смотрят на
// квартиру. Рисунок — тот же лист, что рисовали (`ЛистПланаUI`), одной картинкой: она же лежит на полке.
// Обе картинки снимают один раз, когда лист меняется, а не каждый кадр.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ПланВРукеUI : Control
{
    private const int СТОРОНА = 720, КАДРОВ = 60;

    private readonly ЛистПланаUI _лист = new();
    private SubViewport _рисунок = null!, _рука = null!;
    private TextureRect _кадр = null!;
    private Node3D? _мир;
    private float _поднял;
    private bool _держит;
    private int _снять = -1, _снимать;              // через столько кадров снять руку: рисунок уже готов; сколько кадров ещё снимать

    /// <summary>Лист картинкой — для полки.</summary>
    public Texture2D Рисунок => _рисунок.GetTexture();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _рисунок = new SubViewport
        {
            Size = new Vector2I(960, 640), Size2DOverride = (Vector2I)ЛистПланаUI.РАЗМЕР, Size2DOverrideStretch = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Disable3D = true,
        };
        AddChild(_рисунок);
        _рисунок.AddChild(_лист);
        _рука = new SubViewport
        {
            Size = new Vector2I(СТОРОНА, СТОРОНА), OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
        };
        AddChild(_рука);
        _кадр = new TextureRect
        {
            Texture = _рука.GetTexture(), MouseFilter = MouseFilterEnum.Ignore, Visible = false,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
        };
        AddChild(_кадр);
    }

    /// <summary>Перерисовать лист: что на нём сделано, то вычеркнуто.</summary>
    public void Нарисовать(IReadOnlyList<ПодписьПлана> подписи, bool дальняя, bool зеркало)
    {
        _лист.Начать(подписи, дальняя, зеркало);
        _лист.Дорисовать();
        // не один кадр и не по часам: первые движок рисует пустыми, а в темноте загрузки кадр бывает и в секунду —
        // в новой жизни лист на полке лежал чистым (`Once`)
        _рисунок.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        (_снять, _снимать) = (2, КАДРОВ);
    }

    public void Держать(bool да) => _держит = да;

    private void Рука_собрать()
    {
        _мир = new Node3D();
        _рука.AddChild(_мир);
        // лист лежит на пальцах, большой прижал его слева внизу
        var лист = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(0.30f, 0.20f) },
            MaterialOverride = new StandardMaterial3D { AlbedoTexture = Рисунок, Roughness = 0.95f, CullMode = BaseMaterial3D.CullModeEnum.Disabled, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic },
            Position = new Vector3(0.0f, 0.075f, 0.0f),
        };
        _мир.AddChild(лист);
        if (Кисть3D.Создать(true, Кисть.ЛИСТ) is { } кисть)
        {
            _мир.AddChild(кисть);
            // ладонь — к глазам, пальцы — вверх под листом, запястье — вниз к локтю
            кисть.Transform = new Transform3D(new Basis(new Vector3(0, 0, 1), new Vector3(-1, 0, 0), new Vector3(0, -1, 0)).Rotated(Vector3.Back, -0.42f),
                                              new Vector3(-0.10f, -0.035f, -0.022f));
            кисть.По_кисть();
        }
        var камера = new Camera3D { Projection = Camera3D.ProjectionType.Perspective, Fov = 34f, Near = 0.02f, Far = 3f, Position = new Vector3(0, 0.02f, 0.66f) };
        _мир.AddChild(камера);
        камера.Current = true;
        var свет = new DirectionalLight3D { LightEnergy = 0.9f, LightColor = new Color("#ffe6c4") };
        _мир.AddChild(свет);
        свет.LookAtFromPosition(new Vector3(-0.4f, 1f, 0.9f), Vector3.Zero, Vector3.Up);
        _мир.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0, 0, 0, 0),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#a89c8a"), AmbientLightEnergy = 0.6f,
            },
        });
    }

    public override void _Process(double delta)
    {
        if (_снять >= 0 && _снять-- == 0)
        {
            if (_мир is null)
                Рука_собрать();
            _рука.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        }
        if (_снимать > 0 && --_снимать == 0)
            _рисунок.RenderTargetUpdateMode = _рука.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        _поднял = Mathf.MoveToward(_поднял, _держит ? 1f : 0f, (float)delta * 3.2f);
        bool видно = _поднял > 0.001f;
        if (_кадр.Visible != видно)
            _кадр.Visible = видно;
        if (!видно)
            return;
        float сторона = Size.Y * 0.60f, д = Mathf.SmoothStep(0f, 1f, _поднял);
        float t = Time.GetTicksMsec() * 0.001f;
        _кадр.Size = Vector2.One * сторона;
        _кадр.Position = new Vector2(-сторона * 0.02f, Size.Y - сторона * 0.86f + (1f - д) * сторона * 0.9f)
                         + new Vector2(Mathf.Sin(t * 0.9f) * 1.6f, Mathf.Sin(t * 1.3f) * 2.4f);
        _кадр.Rotation = 0.06f + (1f - д) * 0.25f;
    }
}
