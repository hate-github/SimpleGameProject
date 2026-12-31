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
    private sealed class Облачко
    {
        public required ПузырьUI пузырь;
        public required Слоги слоги;
        public string слова = "";
        public double осталось;
        public float видно;
    }

    private readonly Dictionary<Сосед3D, Облачко> _облачка = new();

    /// <summary>Знаков в секунду: слова на ходу короткие, печатаются быстрее реплик окна.</summary>
    private const float ЗНАКОВ = 48f, ГРОМКОСТЬ = -10f;

    /// <summary>Тон говорящего (`РечьСоседа`); нет — облачко молча.</summary>
    public System.Func<string, Тембр?>? Тембр_дай { get; init; }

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
            _облачка[чей] = о = new Облачко { пузырь = new ПузырьUI(), слоги = new Слоги(ГРОМКОСТЬ) };
            AddChild(о.пузырь);
            о.пузырь.AddChild(о.слоги);
        }
        if (о.слова != слова)
        {
            о.видно = 0;
            о.слоги.Сначала();
        }
        о.слова = слова;
        о.пузырь.Сказать(слова, "");
        о.осталось = слова.Length == 0 ? 0 : секунд;
    }

    /// <summary>Чьи-то слова сейчас над головой.</summary>
    public bool Есть => _облачка.Count > 0;

    /// <summary>С кем открыто окно: там его слова в своём пузыре, облачко им мешало бы.</summary>
    public System.Func<Сосед3D?>? В_окне { get; init; }

    public void Убрать_все()
    {
        foreach (var о in _облачка.Values)
            о.пузырь.QueueFree();
        _облачка.Clear();
    }

    /// <summary>Проба: что сказано и видно ли.</summary>
    public string Проба() => _облачка.Count == 0 ? "нет" : string.Join("; ", _облачка.Values.Select(о => о.пузырь.Проба()));

    public override void _Process(double delta)
    {
        if (_облачка.Count == 0)
            return;
        var в_окне = В_окне?.Invoke();
        foreach (var (чей, о) in _облачка.ToList())
        {
            var пузырь = о.пузырь;
            if (о.осталось <= delta || !IsInstanceValid(чей) || чей == в_окне)
            {
                пузырь.QueueFree();
                _облачка.Remove(чей);
                continue;
            }
            о.осталось -= delta;
            if (о.видно < о.слова.Length)
            {
                о.видно += (float)delta * ЗНАКОВ;
                if (Тембр_дай?.Invoke(чей.id) is { } тембр)
                    о.слоги.Кадр(о.слова, (int)о.видно, тембр, delta);
                пузырь.Печать(о.видно < о.слова.Length ? Mathf.Max((int)о.видно, 1) : -1);
            }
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
