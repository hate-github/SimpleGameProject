// Вид в глазок своей двери (автор 24.12.2026: «сделай вид через глазок, когда
// дверь не открываю, а говорю через неё, чтобы видеть соседа»). Прежде глазок
// отвечал строкой, а окно с лицом висело над дерматином.
//
// Вторая камера стоит в полотне снаружи и смотрит на площадку; её кадр — в круге
// посреди темноты, выпуклый, как в стекле глазка: шейдер тянет края к середине
// и гасит их. Мир — тот же (своего у `SubViewport` нет), поэтому сосед в круге
// тот самый, что стоит за дверью: дышит, говорит, уходит. Камера работает, только
// пока круг на экране.

using Godot;

namespace Дом.Годот;

public partial class ГлазокUI : Control
{
    /// <summary>Сторона кадра, точек: круг невелик, а мир рисуется второй раз.</summary>
    private const int КАДР = 560;

    /// <summary>Круг — столько от высоты экрана; середина — выше полосы разговора.</summary>
    private const float КРУГ = 0.56f, СЕРЕДИНА = 0.33f;

    private SubViewport _кадр = null!;
    private Camera3D _глаз = null!;
    private ShaderMaterial _стекло = null!;
    private ColorRect _круг = null!;
    private float _виден;                         // 0…1: глаз привыкает
    private bool _показывать;

    public override void _Ready()
    {
        Name = "глазок";
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        _кадр = new SubViewport
        {
            Size = new Vector2I(КАДР, КАДР),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
        };
        AddChild(_кадр);
        _глаз = new Camera3D { Fov = 108f, Near = 0.04f, Far = 30f };
        _кадр.AddChild(_глаз);
        _стекло = new ShaderMaterial { Shader = new Shader { Code = СТЕКЛО } };
        _стекло.SetShaderParameter("view_tex", _кадр.GetTexture());
        _круг = new ColorRect { Material = _стекло, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_круг);
    }

    public bool Виден => _показывать;

    /// <summary>Показать: где глазок и куда он смотрит; null — отвёл глаз.</summary>
    public void Смотреть((Vector3 где, Vector3 куда)? глаз)
    {
        _показывать = глаз is not null;
        if (глаз is not { } г)
            return;
        _глаз.GlobalPosition = г.где;
        if (г.где.DistanceTo(г.куда) > 0.05f)
            _глаз.LookAt(г.куда, Vector3.Up);
        _глаз.Current = true;
    }

    public override void _Process(double delta)
    {
        _виден = Mathf.MoveToward(_виден, _показывать ? 1f : 0f, (float)delta * 4f);
        bool есть = _виден > 0.001f;
        if (Visible != есть)
        {
            Visible = есть;
            _кадр.RenderTargetUpdateMode = есть ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        }
        if (!есть)
            return;
        var экран = GetViewportRect().Size;
        Position = Vector2.Zero;
        Size = экран;
        _круг.Position = Vector2.Zero;
        _круг.Size = экран;
        _стекло.SetShaderParameter("aspect", экран.X / Mathf.Max(1f, экран.Y));
        _стекло.SetShaderParameter("radius", КРУГ / 2f);
        _стекло.SetShaderParameter("middle", СЕРЕДИНА);
        _стекло.SetShaderParameter("open", Mathf.SmoothStep(0f, 1f, _виден));
    }

    /// <summary>Шейдер — латиницей: кириллицу шейдеры Godot не принимают.</summary>
    private const string СТЕКЛО = """
        shader_type canvas_item;
        uniform sampler2D view_tex : source_color, filter_linear, repeat_disable;
        uniform float aspect = 1.6;
        uniform float radius = 0.28;
        uniform float middle = 0.33;
        uniform float open = 1.0;
        void fragment() {
            vec2 d = vec2((UV.x - 0.5) * aspect, UV.y - middle) / radius;
            float r = length(d);
            // выпуклое стекло: середина крупнее, края сжаты
            float bend = r * (0.62 + 0.38 * r * r);
            vec2 from = r > 0.0001 ? d / r * bend : vec2(0.0);
            float split = 0.012 * r * r;
            vec2 uv = vec2(0.5) + from * 0.5;
            vec3 c = vec3(texture(view_tex, uv + from * split).r, texture(view_tex, uv).g, texture(view_tex, uv - from * split).b);
            float grey = dot(c, vec3(0.3, 0.55, 0.15));
            c = mix(c, vec3(grey) * vec3(1.02, 1.0, 0.86), 0.35);
            c *= 1.0 - 0.75 * smoothstep(0.55, 1.0, r);
            float in_glass = 1.0 - smoothstep(0.975, 1.0, r);
            // латунный ободок ловит чуть света
            float rim = smoothstep(1.0, 1.02, r) * (1.0 - smoothstep(1.05, 1.1, r));
            vec3 around = vec3(0.012, 0.010, 0.009) + vec3(0.16, 0.115, 0.05) * rim * (0.55 - 0.45 * d.y);
            COLOR = vec4(mix(around, c, in_glass), open * mix(0.965, 1.0, in_glass));
        }
        """;
}
