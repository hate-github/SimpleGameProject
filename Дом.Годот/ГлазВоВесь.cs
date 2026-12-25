// Глаз на весь экран (23.12.2026, автор: «появляется резко глаз на весь экран»):
// двадцать минут игрок ничего не делал. Тот же глаз, что в зале, — только без
// зала: темнота и он. Правило — `Дом.Экран.Бездействие`, ход — `ДомУзел.Бездействие.cs`,
// слова — `data/тридцатый.json`.
//
// Здесь же ловится, шевельнулся ли игрок: узел слышит ввод первым и до глаза,
// и при нём.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ГлазВоВесь : Диорама
{
    private const float ДАЛЬ = 3f;
    /// <summary>Рисунок — на столько: разлом от края до края экрана.</summary>
    private const float РАЗМЕР = 12f;

    private ShaderMaterial? _глаз;
    private readonly float[] _лицо = ЛицоГлаза.У(Настроение.УДИВЛЕНИЕ).Числа();
    private Настроение _какое = Настроение.УДИВЛЕНИЕ;
    private Input.MouseModeEnum _мышь;
    private double _мышь_сменилась = 1;
    private bool _шевельнулся;

    public bool Идёт { get; private set; }

    /// <summary>Клавиша действия, пока он говорит, — поторопить.</summary>
    public System.Action? Поторопить;

    public override void _Ready()
    {
        Name = "глаз_во_весь_экран";
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Окно_в_картину();
        _мышь = Input.MouseMode;
    }

    /// <summary>Сразу и целиком: ни темноты перед ним, ни век.</summary>
    public void Показать()
    {
        Убрать();
        Идёт = true;
        _t = 0f;
        _какое = Настроение.УДИВЛЕНИЕ;
        ЛицоГлаза.У(_какое).Числа().CopyTo(_лицо, 0);
        _сцена = new Node3D { Name = "глаз" };
        _вид.AddChild(_сцена);
        Воздух("#050303", "#2a1a12", 0.6f, 0f);
        _глаз = Зал3D.Глаз_краска(_какое);
        _сцена.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = Vector2.One * РАЗМЕР }, MaterialOverride = _глаз, Position = new(0, 0, -ДАЛЬ),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        Смотреть(Vector3.Zero, 0f, 0f);
        Visible = true;
        _фильтр.Visible = true;
        Звук("напряжение", -3f);
        Звук("разгорается", -5f);
        Звук("бездна", -14f, петля: true);
        Кадр(0, false);
    }

    public void Убрать()
    {
        Идёт = false;
        Visible = false;
        _шевельнулся = false;
        _сцена?.QueueFree();
        _сцена = null;
        _глаз = null;
        Стихло();
    }

    public void Лицо(Настроение н) => _какое = н;

    /// <summary>Тронул ли игрок что-нибудь с прошлого вопроса.</summary>
    public bool Шевельнулся()
    {
        bool да = _шевельнулся;
        _шевельнулся = false;
        return да;
    }

    public void Кадр(double delta, bool говорит)
    {
        if (!Идёт || _глаз is null)
            return;
        float dt = Mathf.Min((float)delta, 0.05f);
        _t += dt;
        var цель = ЛицоГлаза.У(_какое).Числа();
        float к = 1f - Mathf.Exp(-dt * 6f);
        for (int i = 0; i < _лицо.Length; i++)
            _лицо[i] = Mathf.Lerp(_лицо[i], цель[i], к);
        Зал3D.Глаз_лицом(_глаз, ЛицоГлаза.Из(_лицо));
        _глаз.SetShaderParameter("t", _t);
        _глаз.SetShaderParameter("lid", 1f);
        // раскрылся рывком: первые доли секунды — один зрачок
        float рывок = 1f + 1.4f * Mathf.Exp(-_t * 5f);
        float дышит = говорит ? 1f + 0.10f * Mathf.Sin(_t * 17f) : 1f + 0.03f * Mathf.Sin(_t * 1.9f);
        _глаз.SetShaderParameter("pupil", Mathf.Min(ЛицоГлаза.Из(_лицо).зрачок * рывок * дышит, 0.9f));
    }

    /// <summary>Мышь сменила хозяина (открылся или закрылся экран) — движок сам двигает
    /// курсор, и рука тут ни при чём.</summary>
    public override void _Process(double delta)
    {
        if (Input.MouseMode != _мышь)
        {
            _мышь = Input.MouseMode;
            _мышь_сменилась = 0;
        }
        _мышь_сменилась += delta;
    }

    public override void _Input(InputEvent e)
    {
        bool мышь_сама = Input.MouseMode != _мышь || _мышь_сменилась < 0.5;
        if (e is InputEventMouseMotion д ? !мышь_сама && д.Relative.Length() > Бездействие.РУКА : e.IsPressed())
            _шевельнулся = true;
        if (!Идёт)
            return;
        if (_t > 0.6f && (Управление.Нажато(e, Клавиши.ДЕЙСТВИЕ) || ЗалUI.Торопят(e)))
            Поторопить?.Invoke();
        GetViewport().SetInputAsHandled();
    }
}
