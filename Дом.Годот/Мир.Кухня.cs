// Раковина с краном на кухне (вечер 02.12.2026, `Дом.Ядро/Петля/Кран.cs`):
// тумба, эмалированная мойка, смеситель — под окном кухни ближней однушки,
// слева от батареи; в дальней двушке — у стены к санузлу, в углу у стены
// к комнате, справа от газовой плиты (09.12.2026: герой живёт в двушке,
// кухня в ней прежде стояла пустой). Модель — `модели/сантехника/KitchenSink.glb`
// (25.12.2026), прежние бруски — если файла нет. Без твёрдости: кухня узкая, и мойка не должна запирать
// проход к двери; ходят мимо, а не сквозь — она стоит у стены.
// Течёт ли вода, решает узел (`ДомУзел.Кран`); мир держит вещь, области
// прицела, струю со звуком (26.12.2026, F2 № 7: «должна быть анимация, что вода
// течёт») и дверцы под раковиной: за ними ведро с запасом воды (№ 11).

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    // под окном кухни ближней: левее батареи, к стене с окном; в дальней —
    // спиной к стене санузла (лицо 3.163), лицом в кухню, как и в ближней (+z)
    private const float РАКОВИНА_LX = 2.62f, РАКОВИНА_Z = -5.54f + 0.24f;
    private const float РАКОВИНА_ДАЛЬНЯЯ_LX = 2.55f, РАКОВИНА_ДАЛЬНЯЯ_Z = 3.163f + 0.24f;

    private AudioStreamPlayer3D? _струя;
    private ShaderMaterial? _вода_струи, _вода_в_чаше;
    private MeshInstance3D? _столб_воды, _круги_воды;
    private Tween? _ход_струи, _ход_дверец;
    private readonly List<(Node3D узел, float открыта)> _дверцы_мойки = new();
    private static readonly (string имя, float угол)[] ДВЕРЦЫ_МОЙКИ = { ("KitchenSinkDoorL", -108f), ("KitchenSinkDoorR", 104f) };

    // излив и дно чаши модели `KitchenSink` в её осях: откуда и докуда падает вода
    private const float ИЗЛИВ_Y = 1.028f, ДНО_ЧАШИ_Y = 0.712f, ИЗЛИВ_Z = -0.024f, ДНО_ТУМБЫ = 0.09f;

    /// <summary>Дверцы под раковиной: прицел и колесо ставит узел.</summary>
    public Предмет? Под_раковиной { get; private set; }

    /// <summary>Распахнуты ли дверцы под раковиной — видно ведро.</summary>
    public bool Под_раковиной_открыто { get; private set; }

    /// <summary>Кран под прицелом — подсказку и колесо ставит узел. Нет — в этой
    /// квартире раковины нет.</summary>
    public Предмет? Кран { get; private set; }

    private void Раковина(float с, float y, bool дальняя)
    {
        Кран = Под_раковиной = null;
        _струя = null;
        _столб_воды = _круги_воды = null;
        _дверцы_мойки.Clear();
        Под_раковиной_открыто = false;
        var (lx, z) = дальняя ? По_автору("раковина", РАКОВИНА_ДАЛЬНЯЯ_LX, РАКОВИНА_ДАЛЬНЯЯ_Z)
                              : По_автору("раковина", РАКОВИНА_LX, РАКОВИНА_Z);    // `Мир.Расстановка.cs`
        var место = Точка(с, lx, y, z);
        var у_стены = место + new Vector3(0, 0.85f, -0.18f * 1f);
        var мойка = new Node3D { Name = "раковина", Position = место };
        AddChild(мойка);
        if (Сантехника(мойка, "KitchenSink"))
        {
            // в ближней мойка стоит под окном — спинка встала бы поперёк стекла
            if (дальняя)
                Сантехника(мойка, "SinkBack");
            foreach (var (имя, угол) in ДВЕРЦЫ_МОЙКИ)
                if (мойка.FindChild(имя, true, false) is Node3D дверца)
                    _дверцы_мойки.Add((дверца, угол));
            Ведро(место + new Vector3(0, ДНО_ТУМБЫ, 0));
            Под_раковиной = Предмет.Вокруг(this, new Aabb(место + new Vector3(-0.23f, 0.1f, -0.2f), new Vector3(0.46f, 0.6f, 0.4f)), 0.04f, "под_раковиной");
        }
        else
        {
            var тумба = Материал(new Color("#d8d0bc"), 0.55f);
            var эмаль = Материал(new Color("#eeeae0"), 0.25f);
            var металл = Материал(new Color("#a9adb0"), 0.2f);
            металл.Metallic = 0.7f;
            var тёмный = Материал(new Color("#3a3632"), 0.6f);
            // тумба с дверцей и столешница-мойка
            Меш(тумба, new Vector3(0.48f, 0.8f, 0.44f), место + new Vector3(0, 0.4f, 0));
            Меш(тёмный, new Vector3(0.005f, 0.6f, 0.005f), место + new Vector3(0, 0.42f, 0.222f));     // стык дверец
            Меш(эмаль, new Vector3(0.5f, 0.05f, 0.46f), место + new Vector3(0, 0.825f, 0));
            // чаша: тёмное дно и борта, утопленные в столешницу
            Меш(тёмный, new Vector3(0.36f, 0.006f, 0.3f), место + new Vector3(0, 0.852f, 0.02f));
            // смеситель: стойка, излив и два вентиля у стены
            Меш(металл, new Vector3(0.025f, 0.22f, 0.025f), у_стены + new Vector3(0, 0.11f, 0));
            Меш(металл, new Vector3(0.022f, 0.022f, 0.16f), у_стены + new Vector3(0, 0.21f, 0.08f));
            Меш(металл, new Vector3(0.02f, 0.05f, 0.02f), у_стены + new Vector3(0, 0.185f, 0.16f));
            foreach (int знак in new[] { -1, 1 })
                Меш(эмаль, new Vector3(0.04f, 0.03f, 0.04f), у_стены + new Vector3(знак * 0.07f, 0.12f, 0));
        }
        Кран = Предмет.Вокруг(this, new Aabb(место + new Vector3(-0.25f, 0.8f, -0.23f), new Vector3(0.5f, 0.3f, 0.46f)),
                              0.12f, "кран");
        _струя = Звуки.Точка(this, "кран", у_стены + new Vector3(0, 0.15f, 0.16f), громкость: -14f, размер: 0.8f, дальше_не: 8f);
        Вода_крана(мойка);
    }

    /// <summary>Распахнуть или прикрыть дверцы под раковиной.</summary>
    public void Дверцы_под_раковиной(bool открыть)
    {
        if (Под_раковиной_открыто == открыть || _дверцы_мойки.Count == 0)
            return;
        Под_раковиной_открыто = открыть;
        _ход_дверец?.Kill();
        _ход_дверец = CreateTween().SetParallel();
        foreach (var (узел, открыта) in _дверцы_мойки)
            _ход_дверец.TweenProperty(узел, "rotation_degrees:y", открыть ? открыта : 0f, открыть ? 0.45f : 0.35f)
                       .SetTrans(Tween.TransitionType.Sine).SetEase(открыть ? Tween.EaseType.Out : Tween.EaseType.In);
        Звуки.Сыграть(this, открыть ? "дверь_открыть" : "дверь_закрыть", -24f, 3f, 0.06f);
    }

    // Струя — столбик воды от излива до дна чаши: рябь бежит вниз, у дна — круги к сливу.
    // `head` — докуда вода уже упала, `tail` — откуда ещё льётся (кран закрыт — хвост догоняет).
    // Край обведён тушью здесь же: обводка кадра прозрачного не видит, и бледная вода терялась
    // в белой чаше.
    private const string ВОДА_ПАДАЕТ = """
shader_type spatial;
render_mode cull_disabled, shadows_disabled, depth_draw_never;
uniform float head = 0.0;
uniform float tail = 0.0;
uniform float tall = 0.316;
varying float k;
void vertex() {
	k = 0.5 - VERTEX.y / tall;
	VERTEX.xz *= 1.0 + 0.20 * sin(k * 30.0 - TIME * 40.0);
	VERTEX.x += 0.0014 * k * sin(k * 11.0 - TIME * 27.0);
}
void fragment() {
	float g = 0.5 + 0.5 * sin(k * 44.0 - TIME * 52.0 + UV.x * 12.566);
	float ink = smoothstep(0.50, 0.66, 1.0 - abs(dot(NORMAL, VIEW)));
	ALBEDO = mix(mix(vec3(0.26, 0.47, 0.60), vec3(0.93, 0.98, 1.0), smoothstep(0.35, 0.75, g)), vec3(0.03, 0.06, 0.09), ink);
	ROUGHNESS = 0.2;
	ALPHA = step(tail, k) * step(k, head) * max(ink, 0.90);
}
""";
    private const string ВОДА_КРУГАМИ = """
shader_type spatial;
render_mode cull_disabled, shadows_disabled, depth_draw_never;
uniform float amount = 0.0;
void fragment() {
	vec2 c = UV * 2.0 - 1.0;
	float r = length(c * vec2(1.0, 1.25));
	float w = 0.5 + 0.5 * sin(r * 17.0 - TIME * 21.0 + 1.5 * sin(atan(c.y, c.x) * 5.0 + TIME * 9.0));
	float edge = 0.82 + 0.07 * sin(atan(c.y, c.x) * 7.0 + TIME * 6.0);
	float ink = smoothstep(edge - 0.10, edge - 0.05, r);
	ALBEDO = mix(mix(vec3(0.30, 0.50, 0.62), vec3(0.93, 0.98, 1.0), smoothstep(0.45, 0.80, w)), vec3(0.03, 0.06, 0.09), ink);
	ROUGHNESS = 0.2;
	ALPHA = amount * (1.0 - smoothstep(edge - 0.02, edge, r)) * mix(0.80, 0.9, ink);
}
""";

    private void Вода_крана(Node3D мойка)
    {
        const float высота = ИЗЛИВ_Y - ДНО_ЧАШИ_Y;
        _вода_струи = new ShaderMaterial { Shader = new Shader { Code = ВОДА_ПАДАЕТ } };
        _вода_струи.SetShaderParameter("tall", высота);
        _вода_в_чаше = new ShaderMaterial { Shader = new Shader { Code = ВОДА_КРУГАМИ } };
        мойка.AddChild(_столб_воды = new MeshInstance3D
        {
            Name = "струя", Visible = false, MaterialOverride = _вода_струи, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new CylinderMesh { TopRadius = 0.0115f, BottomRadius = 0.009f, Height = высота, RadialSegments = 14, Rings = 24, CapTop = false, CapBottom = false },
            Position = new Vector3(0, (ИЗЛИВ_Y + ДНО_ЧАШИ_Y) / 2, ИЗЛИВ_Z),
        });
        мойка.AddChild(_круги_воды = new MeshInstance3D
        {
            Name = "круги_воды", Visible = false, MaterialOverride = _вода_в_чаше, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new PlaneMesh { Size = new Vector2(0.15f, 0.13f) }, Position = new Vector3(0, ДНО_ЧАШИ_Y + 0.003f, ИЗЛИВ_Z + 0.012f),
        });
    }

    /// <summary>Пустить воду на столько секунд: видно и слышно.</summary>
    public void Струя(float секунд = 2.6f)
    {
        if (_струя is null || !IsInstanceValid(_струя))
            return;
        _струя.Play();
        if (_столб_воды is not { } столб || _круги_воды is not { } круги || !IsInstanceValid(столб))
            return;
        _ход_струи?.Kill();
        столб.Visible = круги.Visible = true;
        _вода_струи!.SetShaderParameter("head", 0f);
        _вода_струи.SetShaderParameter("tail", 0f);
        _вода_в_чаше!.SetShaderParameter("amount", 0f);
        _ход_струи = CreateTween();
        _ход_струи.TweenProperty(_вода_струи, "shader_parameter/head", 1.01f, 0.14f).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        _ход_струи.TweenProperty(_вода_в_чаше, "shader_parameter/amount", 1f, 0.25f);
        // запись струи короче долгого набора — пускается ещё раз, пока льётся
        const float ЗАПИСЬ = 2.4f;
        float ждать = секунд - 0.39f;
        for (; ждать > ЗАПИСЬ; ждать -= ЗАПИСЬ)
        {
            _ход_струи.TweenInterval(ЗАПИСЬ);
            _ход_струи.TweenCallback(Callable.From(() => _струя?.Play()));
        }
        _ход_струи.TweenInterval(Mathf.Max(0.1f, ждать));
        Струя_кончается(_ход_струи, столб, круги);
    }

    /// <summary>Закрыть кран рукой: хвост струи догоняет чашу, шум кончается с ним.</summary>
    public void Закрыть_кран()
    {
        if (!Вода_льётся || _столб_воды is not { } столб || _круги_воды is not { } круги)
            return;
        _ход_струи?.Kill();
        _струя?.Stop();
        _вода_струи!.SetShaderParameter("head", 1.01f);
        _ход_струи = CreateTween();
        Струя_кончается(_ход_струи, столб, круги);
    }

    private void Струя_кончается(Tween ход, Node3D столб, Node3D круги)
    {
        ход.TweenProperty(_вода_струи, "shader_parameter/tail", 1.01f, 0.16f).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        ход.TweenProperty(_вода_в_чаше, "shader_parameter/amount", 0f, 0.5f);
        ход.TweenCallback(Callable.From(() =>
        {
            if (IsInstanceValid(столб))
                столб.Visible = круги.Visible = false;
        }));
    }

    /// <summary>Льётся ли сейчас вода — пробе и сторожам.</summary>
    public bool Вода_льётся => _столб_воды is { Visible: true };
}
