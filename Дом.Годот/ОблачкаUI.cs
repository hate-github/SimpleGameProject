// Облачка над головами в мире (26.12.2026, замечание автора № 34: «уже есть система
// облачков над головами, пусть они ими общаются»). Окна нет, герой ходит, а слова —
// в том же бумажном пузыре, что и в беседе (`ПузырьUI`), хвостом к говорящему.
// Лица не видно — облачка нет: чужие слова из-за спины без хозяина читались бы
// мыслью. Видно ли — правило `Пузырь.Облачко_видно`.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ОблачкаUI : Control
{
    private readonly Dictionary<Сосед3D, (ПузырьUI пузырь, double осталось)> _облачка = new();

    /// <summary>Чьими глазами смотрят: герой ставится позже окон и меняется с жизнью.</summary>
    public required System.Func<Camera3D?> Глаза { get; init; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Слова <paramref name="чей"/> — облачком на <paramref name="секунд"/>; пусто — убрать.</summary>
    public void Сказать(Сосед3D чей, string слова, double секунд)
    {
        if (!_облачка.TryGetValue(чей, out var о))
        {
            if (слова.Length == 0)
                return;
            о.пузырь = new ПузырьUI();
            AddChild(о.пузырь);
        }
        о.пузырь.Сказать(слова, "");
        _облачка[чей] = (о.пузырь, слова.Length == 0 ? 0 : секунд);
    }

    /// <summary>Чьи-то слова сейчас над головой.</summary>
    public bool Есть => _облачка.Count > 0;

    /// <summary>С кем открыто окно: там его слова в своём пузыре, облачко им мешало бы.</summary>
    public System.Func<Сосед3D?>? В_окне { get; init; }

    public void Убрать_все()
    {
        foreach (var (пузырь, _) in _облачка.Values)
            пузырь.QueueFree();
        _облачка.Clear();
    }

    /// <summary>Проба: что сказано и видно ли.</summary>
    public string Проба() => _облачка.Count == 0 ? "нет" : string.Join("; ", _облачка.Values.Select(о => о.пузырь.Проба()));

    public override void _Process(double delta)
    {
        if (_облачка.Count == 0)
            return;
        var в_окне = В_окне?.Invoke();
        foreach (var (чей, (пузырь, осталось)) in _облачка.ToList())
        {
            if (осталось <= delta || !IsInstanceValid(чей) || чей == в_окне)
            {
                пузырь.QueueFree();
                _облачка.Remove(чей);
                continue;
            }
            _облачка[чей] = (пузырь, осталось - delta);
            if (Глаза() is not { } глаза || !IsInstanceValid(глаза))
                continue;
            var лицо = чей.Лицо_где;
            var т = глаза.UnprojectPosition(лицо);
            var где = Где(глаза, лицо, т);
            пузырь.Голова = где is not Vector2 г ? null
                : (г, г == т ? т.DistanceTo(глаза.UnprojectPosition(лицо + Vector3.Up * КадрБеседы.ДО_МАКУШКИ)) : 0f);
            пузырь.Visible = где is not null;
        }
    }

    /// <summary>Куда тянуть хвост: к лицу, а оно вплотную сбоку — к краю экрана; далеко и не видно — null.</summary>
    private Vector2? Где(Camera3D глаза, Vector3 лицо, Vector2 т)
        => Пузырь.Облачко_где(глаза.GlobalPosition.DistanceTo(лицо), глаза.IsPositionBehind(лицо),
                              глаза.GlobalBasis.X.Dot(лицо - глаза.GlobalPosition), т.X, т.Y, (Size.X, Size.Y))
           is var (x, y) ? new Vector2(x, y) : null;

    /// <summary>Встанет ли облачко этого человека на экран.</summary>
    public bool Встанет(Сосед3D чей)
        => Глаза() is { } глаза && IsInstanceValid(глаза) && чей.Лицо_где is var лицо
           && Где(глаза, лицо, глаза.UnprojectPosition(лицо)) is not null;
}
