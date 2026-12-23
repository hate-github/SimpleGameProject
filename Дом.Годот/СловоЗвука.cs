// Слово у звука в мире (22.12.2026) — правило `Дом.Экран.Звукопись`: у двери
// «ТУК-ТУК», у окна «ДЗЫНЬ!». Ставит его `Звуки.Точка` вместе со звуком
// и только в рисованном виде.

using System.Collections.Generic;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class СловоЗвука : Label3D
{
    /// <summary>Рисовать ли слова (`ДомУзел.Вид_поставить`).</summary>
    public static bool Рисовать { get; set; }

    private static readonly List<СловоЗвука> _живые = new();
    private static readonly Dictionary<string, (Vector3 где, ulong когда)> _было = new(System.StringComparer.Ordinal);
    private static FontVariation? _шрифт;

    /// <summary>Проба: слово не тает, пока его снимают.</summary>
    public static bool Держать { get; set; }

    /// <summary>Где рисовать слово звука: у своей двери — с той стороны, где герой;
    /// за стеной — нигде, null (автор 24.12: «надписи видны сквозь стены»). Ставит узел.</summary>
    public static System.Func<Vector3, Vector3, Vector3?>? Место { get; set; }

    /// <summary>Видно ли точку глазам: слово гаснет, как только его закрыла стена.</summary>
    public static System.Func<Vector3, Vector3, bool>? Не_за_стеной { get; set; }

    private float _t;
    private float _размер;

    /// <summary>Поставить слово записи в точку мира, если оно есть и его видно.</summary>
    public static void Показать(Node3D источник, string запись, float дб)
    {
        if (!Рисовать || Звукопись.Для(запись) is not { } с || !источник.IsInsideTree()
            || источник.GetViewport()?.GetCamera3D() is not { } глаза)
            return;
        var где = источник.GlobalPosition;
        if (Место is { } место)
        {
            if (место(глаза.GlobalPosition, где) is not Vector3 тут)
                return;
            где = тут;
        }
        var к = где - глаза.GlobalPosition;
        float по_полу = new Vector2(к.X, к.Z).Length();
        if (!Звукопись.Видно(по_полу, к.Y, дб))
            return;
        _живые.RemoveAll(ж => !IsInstanceValid(ж));
        ulong сейчас = Time.GetTicksMsec();
        if (_живые.Count >= Звукопись.РАЗОМ
            || _было.TryGetValue(с.слово, out var б) && б.где.DistanceTo(где) < 1.5f && сейчас - б.когда < Звукопись.СНОВА * 1000)
            return;
        _было[с.слово] = (где, сейчас);
        var ф = new СловоЗвука
        {
            Name = "слово", Text = с.слово, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Font = Шрифт(), FontSize = 96, OutlineSize = 34, PixelSize = 0.0022f, Shaded = false,
            NoDepthTest = true, RenderPriority = 20, OutlineRenderPriority = 19,
            Modulate = с.громкое ? new Color("#e8432a") : new Color("#f2e6b8"), OutlineModulate = new Color("#060507"),
            // вдали слово не мельчает до точки: крупнее с расстоянием, но слабее, чем убывает
            _размер = с.размер * Mathf.Lerp(0.55f, 1.6f, Mathf.Clamp(к.Length() / Звукопись.ДАЛЬШЕ_НЕ, 0f, 1f)),
            Scale = Vector3.One * 0.01f,
        };
        // прямо перед стеной, а не в ней: к глазам на ладонь
        источник.GetTree().CurrentScene.AddChild(ф);
        ф.GlobalPosition = где - к.Normalized() * Mathf.Min(0.25f, к.Length() * 0.3f)
                           + new Vector3((float)GD.RandRange(-0.12, 0.12), (float)GD.RandRange(0.08, 0.22), (float)GD.RandRange(-0.12, 0.12));
        _живые.Add(ф);
    }

    /// <summary>Жирный и с наклоном — слово нарисовано, а не напечатано.</summary>
    private static FontVariation Шрифт() => _шрифт ??= new FontVariation
    {
        BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 1.3f,
        VariationTransform = new Transform2D(new Vector2(1f, 0.12f), new Vector2(0.18f, 1f), Vector2.Zero),
    };

    public override void _Process(double delta)
    {
        _t = Держать ? Mathf.Min(_t + (float)delta, 0.4f) : _t + (float)delta;
        if (_t >= Звукопись.ЖИВЁТ)
        {
            QueueFree();
            return;
        }
        if (Не_за_стеной is { } видно && GetViewport()?.GetCamera3D() is { } глаза)
            Visible = видно(глаза.GlobalPosition, GlobalPosition);
        Scale = Vector3.One * Mathf.Max(0.01f, _размер * Звукопись.Размах(_t));
        float а = Звукопись.Видность(_t);
        Modulate = Modulate with { A = а };
        OutlineModulate = OutlineModulate with { A = а };
    }
}
