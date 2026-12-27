// Ячейка окошка (27.12.2026): картинка вещи на клочке бумаги, под ней имя, в углу — сколько.
// В кармане вне времени клочка нет: вещь висит в темноте и чуть покачивается. Нажал — выбрал,
// зажал и повёл — понёс в другое окошко. Что в ячейке — `Дом.Экран.Вещица`.

using Godot;
using Дом.Экран;
using Дом.Ядро;

namespace Дом.Годот;

public partial class ВещицаUI : Control
{
    public const float ШИРИНА = 90, ВЫСОТА = 104;
    private const float КАРТИНКА = 72;

    // контур тушью и свет ступенями: снимок модели — в том же виде, что и мир за окном
    private const string ТУШЬЮ = @"
shader_type canvas_item;
uniform float ink = 3.0;
void fragment() {
	vec4 c = texture(TEXTURE, UV);
	float a = c.a;
	for (int i = 0; i < 12; i++) {
		float t = float(i) * 0.5235988;
		a = max(a, texture(TEXTURE, UV + vec2(cos(t), sin(t)) * TEXTURE_PIXEL_SIZE * ink).a);
	}
	float l = dot(c.rgb, vec3(0.299, 0.587, 0.114));
	float q = (floor(l * 5.0) + 0.55) / 5.0;
	vec3 col = mix(vec3(l), c.rgb, 1.25) * (q / max(l, 0.03)) * 1.12;
	float hatch = step(0.62, fract((UV.x + UV.y) * 26.0)) * step(l, 0.2) * 0.55;
	col = mix(col, vec3(0.03), hatch);
	COLOR = vec4(mix(vec3(0.03, 0.028, 0.025), col, step(0.5, c.a)), smoothstep(0.35, 0.6, a));
}";
    private static Shader? _шейдер;

    public Вещица в { get; }
    public System.Action<ВещицаUI> Выбрали { get; set; } = _ => { };
    public System.Action<ВещицаUI> Дважды { get; set; } = _ => { };

    private readonly TextureRect? _картинка;
    private readonly IReadOnlyList<string> _имя;
    private readonly bool _темно;
    private Vector2 _место;
    private int _номер;
    private bool _выбрана, _навели;
    private float _t;

    public ВещицаUI() : this(new Вещица(Лежит.ТАРА, РодВещицы.РЕСУРС, "", "", "", "", 0, 0), null) { }

    public ВещицаUI(Вещица в, Texture2D? картинка)
    {
        this.в = в;
        _темно = в.где == Лежит.КАРМАН;
        CustomMinimumSize = Size = new Vector2(ШИРИНА, ВЫСОТА);
        // не держит мышь: колесо листает окошко, а брошенное на соседнюю ячейку ложится в её окошко
        MouseFilter = MouseFilterEnum.Pass;
        _имя = Перенос.Поровну(в.имя, с => ThemeDB.FallbackFont.GetStringSize(с, HorizontalAlignment.Left, -1, 12).X, ШИРИНА - 6).Take(2).ToList();
        float мера = КАРТИНКА - (_имя.Count - 1) * 13;      // имя в две строки — картинка меньше, а не под ним
        if (картинка is not null)
            AddChild(_картинка = new TextureRect
            {
                // сперва «не по картинке», потом размер: иначе снимок в 160 точек держит своё
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = картинка,
                Position = new Vector2((ШИРИНА - мера) / 2, 3), Size = new Vector2(мера, мера), StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore, Material = Материал(),
            });
        MouseEntered += () => Навели(true);
        MouseExited += () => Навели(false);
        SetProcess(_темно);
    }

    /// <summary>Снимок модели тушью — один на все ячейки и карточку.</summary>
    public static ShaderMaterial Материал()
        => _материал ??= new ShaderMaterial { Shader = _шейдер ??= new Shader { Code = ТУШЬЮ } };

    private static ShaderMaterial? _материал;

    public void Поставить(Vector2 место, int номер)
    {
        (_место, _номер) = (место, номер);
        Position = место;
        QueueRedraw();
    }

    public bool Выбрана
    {
        set
        {
            _выбрана = value;
            QueueRedraw();
        }
    }

    private void Навели(bool да)
    {
        _навели = да;
        if (!_темно)
            Position = _место + (да ? new Vector2(0, -3) : Vector2.Zero);
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        Position = _место + new Vector2(Mathf.Sin(_t * 0.31f + _номер * 2.1f), Mathf.Sin(_t * 0.47f + _номер * 1.3f)) * 2.6f;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: true })
        {
            AcceptEvent();                   // до дела: переложенная ячейка из окна уже ушла
            Дважды(this);
            return;
        }
        // выбор — по отпусканию: с нажатия вещь ещё могут понести
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } && new Rect2(Vector2.Zero, Size).HasPoint(GetLocalMousePosition()))
        {
            Выбрали(this);
            AcceptEvent();
        }
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (в.род == РодВещицы.КЛЮЧ)
            return default;
        Выбрали(this);
        var под_рукой = new Control { MouseFilter = MouseFilterEnum.Ignore };
        if (_картинка is { } к)
            под_рукой.AddChild(new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = к.Texture, Material = Материал(),
                Position = new Vector2(-44, -44), Size = new Vector2(88, 88), StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore,
            });
        SetDragPreview(под_рукой);
        return this;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) => false;     // решает окошко

    public override void _Draw()
    {
        var тушь = new Color("#0b0a09");
        float д = КрайТуши.Рвань(_номер * 3.7f, 5) * 5 - 2.5f;      // клочки не по линейке
        var т = new[]
        {
            new Vector2(1, 3 + д * 0.4f), new Vector2(ШИРИНА * 0.6f, 1), new Vector2(ШИРИНА - 1, 2 - д * 0.4f),
            new Vector2(ШИРИНА - 2, ВЫСОТА - 3 + д * 0.3f), new Vector2(ШИРИНА * 0.4f, ВЫСОТА - 1), new Vector2(2, ВЫСОТА - 2 - д * 0.3f),
        };
        if (_темно)
        {
            if (_навели || _выбрана)
                DrawColoredPolygon(т, new Color("#a9c2ff") with { A = _выбрана ? 0.20f : 0.10f });
            DrawPolyline(т.Append(т[0]).ToArray(), new Color("#a9c2ff") with { A = _выбрана ? 0.95f : 0.28f }, _выбрана ? 2.6f : 1.2f, true);
        }
        else
        {
            DrawColoredPolygon(т.Select(p => p + new Vector2(3, 4)).ToArray(), new Color(0, 0, 0, 0.35f));
            DrawColoredPolygon(т, _навели || _выбрана ? new Color("#f3ecd6") : Стиль.БУМАГА);
            if (в.испорчена)                        // пятно, а не слово: испортилось — видно
                DrawCircle(new Vector2(ШИРИНА * 0.70f, 52), 24, new Color("#7b7a3a") with { A = 0.42f });
            DrawPolyline(т.Append(т[0]).ToArray(), _выбрана ? Стиль.КРАСНОЕ : тушь, _выбрана ? 4.5f : 2.6f, true);
        }
        var цвет = _темно ? new Color("#dbe5ff") : в.испорчена ? Стиль.КРАСНОЕ : Стиль.ЧЕРНИЛА;
        var ф = ThemeDB.FallbackFont;
        if (_картинка is null)                      // модели нет — первая буква крупно
            DrawString(Стиль.Буквы, new Vector2(0, 56), в.имя[..Mathf.Min(1, в.имя.Length)].ToUpperInvariant(), HorizontalAlignment.Center, ШИРИНА, 44, цвет);
        float y = ВЫСОТА - 8 - (_имя.Count - 1) * 13;
        for (int i = 0; i < _имя.Count; i++, y += 13)
            DrawString(ф, new Vector2(3, y), _имя[i], HorizontalAlignment.Center, ШИРИНА - 6, 12, цвет);
        string угол = в.в_руке ? "в руках" : в.счёт;
        if (угол.Length == 0)
            return;
        var б = Стиль.Буквы;
        float ш = б.GetStringSize(угол, HorizontalAlignment.Left, -1, 17).X + 12;
        var клякса = new[] { new Vector2(ШИРИНА - ш - 1, -4), new Vector2(ШИРИНА + 4, -6), new Vector2(ШИРИНА + 3, 17), new Vector2(ШИРИНА - ш + 2, 19) };
        DrawColoredPolygon(клякса, в.в_руке ? Стиль.КРАСНОЕ : _темно ? new Color("#2a3a66") : тушь);
        DrawString(б, new Vector2(ШИРИНА - ш + 6, 13), угол, HorizontalAlignment.Left, -1, 17, new Color("#fff6df"));
    }
}
