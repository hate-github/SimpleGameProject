// Как герой рисует план укреплений (F2 27.12.2026, № 37): тёмная комната, лист под рукой, карандаш идёт по
// клеткам сам. Действие или щелчок — дорисовать сразу, ещё раз — убрать лист на полку. Рука — одна кисть
// (слово автора 24.12), с карандашом в щепоти: снята один раз в своём окне и ходит по листу картинкой.
// Пока рисует — думает (слово автора 28.12): мысль идёт за карандашом (`ПланУкреплений.Мысль`), строкой под листом.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ПланСценкаUI : Control
{
    private const float ПРОЯВИЛСЯ = 0.45f, ЛИСТ_ВЫСОТА = 0.80f, ЛИСТ_СВЕРХУ = 0.015f;   // под листом — место двум строкам слов
    private const int РУКА = 640;
    private const string ДО_ЗАПЯСТЬЯ = @"
shader_type canvas_item;
void fragment() { COLOR = texture(TEXTURE, UV); COLOR.a *= 1.0 - smoothstep(0.50, 0.60, dot(UV - vec2(0.5), vec2(0.80, 0.60)) + 0.17); }";

    private readonly ЛистПланаUI _лист = new();
    private readonly Label _жми = new();
    private readonly Control _стол = new() { MouseFilter = MouseFilterEnum.Ignore };
    private SubViewport? _окно;
    private TextureRect _рука = null!;
    private AudioStreamPlayer _скрип = null!;
    private Vector2 _кончик_в_кадре;                // где на картинке руки остриё
    private Vector2 _где;
    private float _видно, _t;
    private bool _уходит;
    private System.Action? _убрал;
    private System.Action<int>? _подумать;
    private int _мысль;

    public bool открыт { get; private set; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        AddChild(_стол);
        _стол.AddChild(_лист);
        _лист.Приклеен += () => Звуки.Сыграть(this, "листок", -12f, 0f, 0.08f);
        // у запястья рука сходит на нет: рукава в сценках нет (слово автора 24.12)
        _рука = new TextureRect { Material = new ShaderMaterial { Shader = new Shader { Code = ДО_ЗАПЯСТЬЯ } }, MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(РУКА, РУКА), StretchMode = TextureRect.StretchModeEnum.Scale };
        _стол.AddChild(_рука);
        _жми.AddThemeFontOverride("font", Стиль.Буквы);
        _жми.AddThemeFontSizeOverride("font_size", 30);
        _жми.AddThemeColorOverride("font_color", new Color("#fff6df"));
        _жми.AddThemeConstantOverride("outline_size", 8);
        _жми.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        AddChild(_жми);
        _скрип = new AudioStreamPlayer { VolumeDb = -14f, Bus = Шины.ШАГИ };
        AddChild(_скрип);
    }

    /// <summary>Снять руку заранее, пока темно: первая кисть и её шейдеры стоят десятки миллисекунд.</summary>
    public void Прогреть() => Рука_снять();

    private void Рука_снять()
    {
        if (_окно is not null)
            return;
        _окно = new SubViewport
        {
            Size = new Vector2I(РУКА, РУКА), OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        AddChild(_окно);
        var мир = new Node3D();
        _окно.AddChild(мир);
        if (Кисть3D.Создать(false, Кисть.Щепоть(0.008f)) is { } кисть)
        {
            мир.AddChild(кисть);
        }
        // карандаш — в кончиках пальцев, хвостом через ложбину у большого
        const float R = 0.0042f, ДЛИНА = 0.150f, ОСТРИЁ = 0.040f;
        var карандаш = new Node3D { Basis = new Basis(new Quaternion(Vector3.Up, -new Vector3(0.58f, 0.80f, 0.46f).Normalized())) };
        мир.AddChild(карандаш);
        void Цилиндр(float низ, float верх, float от, float до, Color цвет) => карандаш.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { BottomRadius = низ, TopRadius = верх, Height = до - от, RadialSegments = 6, Rings = 1 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = цвет, Roughness = 0.6f },
            Position = new Vector3(0, (от + до) / 2, 0),
        });
        Цилиндр(R, R, ОСТРИЁ - ДЛИНА, ОСТРИЁ - 0.020f, new Color("#3f6b3a"));
        Цилиндр(R, 0.0011f, ОСТРИЁ - 0.020f, ОСТРИЁ - 0.004f, new Color("#d2ab74"));
        Цилиндр(0.0011f, 0.0002f, ОСТРИЁ - 0.004f, ОСТРИЁ, new Color("#2b2b2e"));
        // глядя на свой лист: тыл кисти к глазам, запястье — вправо вниз, остриё — влево
        var к_глазам = new Vector3(0.12f, 0.55f, 0.85f).Normalized();
        var вбок = (Vector3.Right - к_глазам * к_глазам.X).Normalized();
        var вверх = к_глазам.Cross(вбок);
        const float КРЕН = 0.75f;
        var камера = new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal, Size = 0.30f, Near = 0.01f, Far = 2f,
            Transform = new Transform3D(new Basis(вбок * Mathf.Cos(КРЕН) + вверх * Mathf.Sin(КРЕН), вверх * Mathf.Cos(КРЕН) - вбок * Mathf.Sin(КРЕН), к_глазам),
                                        new Vector3(0.045f, 0.012f, 0f) + к_глазам * 0.6f),
        };
        мир.AddChild(камера);
        камера.Current = true;
        var свет = new DirectionalLight3D { LightEnergy = 1.15f, LightColor = new Color("#ffe6c4") };
        мир.AddChild(свет);
        свет.LookAtFromPosition(new Vector3(-0.7f, 1f, 0.7f), Vector3.Zero, Vector3.Up);
        мир.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0, 0, 0, 0),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#b9a88f"), AmbientLightEnergy = 0.75f,
            },
        });
        _кончик_в_кадре = камера.UnprojectPosition(карандаш.Basis * new Vector3(0, ОСТРИЁ, 0));
        _рука.Texture = _окно.GetTexture();
        // первые кадры движок досчитывает шейдеры и рисует пустоту — снимают полсекунды, дальше картинка стоит
        GetTree().CreateTimer(0.8).Timeout += () => { if (IsInstanceValid(_окно)) _окно.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; };
    }

    /// <summary>Сел рисовать. <paramref name="подумать"/> — карандаш дошёл до следующей мысли;
    /// <paramref name="убрал"/> — лист дорисован и лёг на полку.</summary>
    public void Показать(IReadOnlyList<ПодписьПлана> подписи, bool зеркало, System.Action<int> подумать, System.Action убрал)
    {
        Рука_снять();
        _лист.Начать(подписи, зеркало);
        (_убрал, _уходит, _видно, _t, открыт, Visible) = (убрал, false, 0f, 0f, true, true);
        (_подумать, _мысль) = (подумать, -1);
        _где = _лист.Кончик;
        _скрип.Stream = Звуки.Взять("карандаш");
    }

    /// <summary>Действие, щелчок или Esc: дорисовать, а готовый — убрать.</summary>
    public void Нажали()
    {
        if (_уходит || !открыт || _t < ПРОЯВИЛСЯ)
            return;
        if (!_лист.Готов)
        {
            _лист.Дорисовать();
            return;
        }
        _уходит = true;
        Звуки.Сыграть(this, "бумага", -8f);
    }

    /// <summary>Убрать без следа: началось другое.</summary>
    public void Убрать()
    {
        (открыт, Visible, _убрал, _подумать) = (false, false, null, null);
        _скрип.Stop();
    }

    public override void _Process(double delta)
    {
        if (!открыт)
            return;
        float dt = (float)delta;
        _t += dt;
        _видно = Mathf.MoveToward(_видно, _уходит ? 0f : 1f, dt / ПРОЯВИЛСЯ);
        if (_видно >= 1f)
        {
            _лист.Дальше(dt);
            // дорисовал сразу — не додумывает: лист готов, говорить не о чем
            if (!_лист.Готов && ПланУкреплений.Мысль(_лист.Место) is var мысль && мысль != _мысль)
                _подумать?.Invoke(_мысль = мысль);
        }
        var экран = Size;
        float мера = Mathf.Min(экран.X * 0.94f / ЛистПланаUI.РАЗМЕР.X, экран.Y * ЛИСТ_ВЫСОТА / ЛистПланаUI.РАЗМЕР.Y);
        _стол.Scale = Vector2.One * мера * (0.96f + 0.04f * _видно);
        // убирает — лист уходит вниз, к полке
        _стол.Position = new Vector2((экран.X - ЛистПланаUI.РАЗМЕР.X * _стол.Scale.X) / 2,
                                     экран.Y * ЛИСТ_СВЕРХУ + (_уходит ? 1f - _видно : 0f) * экран.Y * 0.35f);
        _стол.Rotation = -0.012f + (_уходит ? 0.05f * (1f - _видно) : 0f);
        Modulate = new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, _видно));

        // рука за кончиком: пишет — ровно, переносит — чуть отстаёт и приподнята
        bool пишет = _лист.Пишет && _видно >= 1f;
        _где = _где.Lerp(_лист.Кончик, 1f - Mathf.Exp(-dt * (пишет ? 60f : 16f)));
        float поднял = пишет ? 0f : 9f;
        _рука.Position = _где - _кончик_в_кадре + new Vector2(поднял * 0.6f, -поднял);
        if (пишет != _скрип.Playing && _скрип.Stream is not null)
        {
            if (пишет)
                _скрип.Play((float)GD.RandRange(0.0, 1.0));
            else
                _скрип.Stop();
        }
        _жми.Visible = _лист.Готов && !_уходит;
        if (_жми.Visible)
        {
            _жми.Text = $"{Управление.В_скобках(Клавиши.ДЕЙСТВИЕ)} на полку";
            _жми.Position = new Vector2((экран.X - _жми.Size.X) / 2, экран.Y - 72);          // под мыслью и над строкой тела
        }
        QueueRedraw();
        if (_уходит && _видно <= 0f)
        {
            var убрал = _убрал;
            Убрать();
            убрал?.Invoke();
        }
    }

    public override void _Draw() => DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.03f, 0.025f, 0.02f, 0.86f));
}
