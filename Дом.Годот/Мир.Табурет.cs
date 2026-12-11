// Табурет шатается (ночь 11.12): «осмотреть табурет» в прологе давал мысль
// «в табурете не хватает гвоздей», а сам табурет стоял как вкопанный. Теперь его
// качает: пять размахов, всё меньше, — и на место, со скрипом. Подбили — дела
// «осмотреть» больше нет, и не качается.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private Tween? _табурет_ход;

    /// <summary>Первый размах табурета, градусов; дальше — всё меньше.</summary>
    public const float ТАБУРЕТ_ГРАДУСОВ = 4f;

    /// <summary>Насколько табурет сейчас наклонён, градусов — пробе.</summary>
    public float Табурет_наклон
        => _на_дрова.TryGetValue("табурет", out var т) && IsInstanceValid(т.опора) ? Mathf.RadToDeg(т.опора.Rotation.X) : 0f;

    /// <summary>Качнуть табурет своей квартиры (пролог: «осмотреть табурет»). false —
    /// табурета нет или его разобрали.</summary>
    public bool Табурет_качнуть()
    {
        if (!_на_дрова.TryGetValue("табурет", out var т) || !IsInstanceValid(т.опора) || !т.опора.Visible)
            return false;
        var о = т.опора;
        _табурет_ход?.Kill();
        var ровно = о.Rotation with { X = 0 };
        о.Rotation = ровно;
        _табурет_ход = CreateTween();
        foreach (float доля in new[] { 1f, -0.8f, 0.6f, -0.4f, 0.2f, 0f })
            _табурет_ход.TweenProperty(о, "rotation", ровно + new Vector3(Mathf.DegToRad(ТАБУРЕТ_ГРАДУСОВ * доля), 0, 0), 0.12f)
                        .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        var скрип = Звуки.Точка(this, "шаги_скрип", о.GlobalPosition + Vector3.Up * 0.3f, громкость: -12f, размер: 1f, дальше_не: 8f);
        скрип.Finished += скрип.QueueFree;
        скрип.Play();
        return true;
    }
}
