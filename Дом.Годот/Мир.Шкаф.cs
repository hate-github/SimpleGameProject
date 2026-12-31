// Шкаф с одеждой в своей квартире (25.12.2026, слово автора; правило — `Дом.Экран.ШкафСОдеждой`,
// модели — `конвейер/шкаф_кодом.py`). Стоит на гнезде «шкаф» вместо `closet.glb` автора: короб и дверцы — его,
// внутри — вешалки. Разобрали на дрова (`Мир.Дрова.cs`) — на его месте та же одежда кучей.
// Дверцы закрываются сами (`Шкаф_кадр`), твёрдость у них — только пока открыты.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private Node3D? _шкаф, _шкаф_куча;
    private Предмет? _куча_предмет;

    /// <summary>Дела у кучи одежды на полу (шкаф разобран) — у узла: надеть куртку, снять.</summary>
    public System.Func<IReadOnlyList<КолесоUI.Дело>>? Колесо_кучи { get; set; }
    private readonly List<(Node3D петля, int знак, CollisionShape3D форма)> _шкаф_дверцы = new();
    private readonly List<Node3D> _шкаф_нутро = new();
    private readonly Dictionary<string, (Node3D? висит, Node3D? лежит)> _шкаф_сменное = new(StringComparer.Ordinal);
    private IReadOnlyList<string> _шкаф_висит = ШкафСОдеждой.Висит(0);
    private Tween? _шкаф_ход;
    private double _шкаф_отвернулся;

    /// <summary>Открыты ли дверцы (или открываются).</summary>
    public bool Шкаф_открыт { get; private set; }

    private void Шкаф_поставить(Vector3 где, float угол)
    {
        _шкаф_дверцы.Clear();
        _шкаф_нутро.Clear();
        _шкаф_сменное.Clear();
        Шкаф_открыт = false;
        if (Мебель_в_мир("Wardrobe", null, где, угол) is not { } рамка)
            return;
        _шкаф = _последняя_мебель!;
        foreach (var (узел, знак) in ШкафСОдеждой.ДВЕРЦЫ)
        {
            if (_шкаф.FindChild(узел, true, false) is not Node3D петля)
                continue;
            // лист — от петли к середине шкафа; закрытая створка лежит в коробе шкафа, он твёрдый сам
            var форма = new CollisionShape3D
            {
                Shape = new BoxShape3D { Size = new Vector3(ШкафСОдеждой.ТОЛЩИНА, рамка.Size.Y, ШкафСОдеждой.СТВОРКА) },
                Position = new Vector3(ШкафСОдеждой.ТОЛЩИНА / 2, рамка.Size.Y / 2, знак * ШкафСОдеждой.СТВОРКА / 2),
                Disabled = true,
            };
            var тело = new StaticBody3D { CollisionLayer = Хранилище.СЛОЙ_МЕБЕЛИ };
            тело.AddChild(форма);
            петля.AddChild(тело);
            _шкаф_дверцы.Add((петля, знак, форма));
        }
        foreach (string узел in ШкафСОдеждой.НУТРО)
            if (_шкаф.FindChild(узел, true, false) is Node3D н)
                _шкаф_нутро.Add(н);
        // куча — рядом опорой: сам шкаф разобранным прячется целиком
        _шкаф_куча = Мебель_в_мир("ClothesPile", null, где, угол, твёрдо: false) is null ? null : _последняя_мебель;
        if (_шкаф_куча is { } куча)
        {
            // кучу `Мебель_в_мир` поставила бы серединой рамки — а она лежит в осях шкафа
            ((Node3D)куча.GetChild(0).GetChild(0)).Position = ((Node3D)_шкаф.GetChild(0).GetChild(0)).Position;
            куча.Visible = false;
            _куча_предмет = Предмет.Вокруг(куча, new Aabb(new Vector3(-0.2f, 0, -0.6f), new Vector3(0.8f, 0.4f, 1.2f)), 0.1f, "куча_одежды");
            _куча_предмет.Подсказка = () => "одежда";
            _куча_предмет.Колесо = () => Колесо_кучи?.Invoke() ?? System.Array.Empty<КолесоUI.Дело>();
            _куча_предмет.Активен = false;
        }
        foreach (string узел in ШкафСОдеждой.СМЕННОЕ)
            _шкаф_сменное[узел] = (_шкаф.FindChild(узел, true, false) as Node3D, _шкаф_куча?.FindChild(узел, true, false) as Node3D);
        Шкаф_показать();
        На_дрова("шкаф", _шкаф, рамка);
    }

    /// <summary>Одежда героя — в шкаф (или в кучу): узлы из `ШкафСОдеждой.Висит`.</summary>
    public void Одежда_в_шкафу(IReadOnlyList<string> висит)
    {
        _шкаф_висит = висит;
        Шкаф_показать();
    }

    private void Шкаф_показать()
    {
        bool видно = Шкаф_открыт || _шкаф_ход is { } т && т.IsValid();
        foreach (var н in _шкаф_нутро)
            if (IsInstanceValid(н))
                н.Visible = видно && !(_шкаф_настежь && ШкафСОдеждой.ОДЕЖДА.Contains(н.Name.ToString()));
        foreach (var (узел, (висит, лежит)) in _шкаф_сменное)
        {
            bool есть = _шкаф_висит.Contains(узел);
            if (висит is not null && IsInstanceValid(висит))
                висит.Visible = видно && есть && !_шкаф_настежь;
            if (лежит is not null && IsInstanceValid(лежит))
                лежит.Visible = есть;
        }
    }

    /// <summary>Разобран — на полу куча; цел — кучи нет.</summary>
    private void Шкаф_разобран(bool да)
    {
        if (_шкаф_куча is { } к && IsInstanceValid(к))
            к.Visible = да;
        if (_куча_предмет is { } п && IsInstanceValid(п))
            п.Активен = да;
        if (да && Шкаф_открыт)
            Шкаф_дверцы(false, тихо: true);
    }

    /// <summary>Распахнуть или закрыть обе дверцы.</summary>
    public void Шкаф_дверцы(bool открыть, bool тихо = false)
    {
        if (_шкаф is null || !IsInstanceValid(_шкаф) || Шкаф_открыт == открыть)
            return;
        Шкаф_открыт = открыть;
        _шкаф_настежь = false;                           // закрыл сам — одежда с пола уже внутри (`Мир.Обнесли.cs`)
        if (_шкаф_куча is { } к && IsInstanceValid(к) && _шкаф.Visible)
            к.Visible = false;
        _шкаф_отвернулся = 0;
        _шкаф_ход?.Kill();
        _шкаф_ход = null;
        foreach (var (_, _, форма) in _шкаф_дверцы)
            форма.Disabled = true;                       // на ходу не толкает
        if (!тихо)
            Звуки.Сыграть(this, открыть ? "дверь_открыть" : "дверь_закрыть", -21f, 2f, 0.06f);
        _шкаф_ход = CreateTween().SetParallel();
        foreach (var (петля, знак, _) in _шкаф_дверцы)
            _шкаф_ход.TweenProperty(петля, "rotation:y", открыть ? знак * Mathf.DegToRad(ШкафСОдеждой.ОТКРЫТА) : 0f, ШкафСОдеждой.ХОД)
                     .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _шкаф_ход.Chain().TweenCallback(Callable.From(() =>
        {
            _шкаф_ход = null;
            Шкаф_показать();                             // закрылся — нутра не рисовать
        }));
        Шкаф_показать();
    }

    /// <summary>Проба: в метре перед дверцами, и рыск лицом к ним.</summary>
    public (Vector3 где, float рыск)? Перед_шкафом
        => _шкаф is { } ш && IsInstanceValid(ш) ? (ш.GlobalTransform * new Vector3(1.2f, 0.02f, 0), Mathf.RadToDeg(Mathf.Atan2(ш.GlobalBasis.X.X, ш.GlobalBasis.X.Z))) : null;

    /// <summary>Куда отступить от шкафа, чтобы дверцы не прошли сквозь стоящего у него, — или null.</summary>
    public Vector3? От_шкафа(Vector3 герой)
    {
        if (_шкаф is null || !IsInstanceValid(_шкаф))
            return null;
        var м = _шкаф.GlobalTransform.AffineInverse() * герой;
        return Mathf.Abs(м.Y) < 1.5f && ШкафСОдеждой.Отойти(м.X, м.Z) is { } т
            ? (_шкаф.GlobalTransform * new Vector3(т.вперёд, м.Y, т.вбок)) with { Y = герой.Y } : null;
    }

    /// <summary>Каждый кадр, пока открыт: держать ли дверцы и твёрдые ли они сейчас
    /// (ведомому сценой — нет: он идёт по своему пути, а не мимо дверец).</summary>
    public void Шкаф_кадр(Vector3 герой, Vector3 взгляд, double delta, bool ведут = false)
    {
        if (!Шкаф_открыт || _шкаф_настежь || _шкаф is null || !IsInstanceValid(_шкаф))
            return;
        // оси шкафа: вперёд — к дверцам (+X опоры), вбок — +Z
        var м = _шкаф.GlobalTransform.AffineInverse() * герой;
        var в = _шкаф.GlobalBasis.Inverse() * взгляд;
        bool тут = Mathf.Abs(м.Y) < 1.5f && ШкафСОдеждой.Держать(м.X, м.Z, в.X, в.Z);
        _шкаф_отвернулся = тут ? 0 : _шкаф_отвернулся + delta;
        if (_шкаф_отвернулся > ШкафСОдеждой.ТЕРПИТ)
        {
            Шкаф_дверцы(false);
            return;
        }
        bool мягко = _шкаф_ход is not null || ШкафСОдеждой.В_створке(м.X, м.Z) || ведут;
        foreach (var (_, _, форма) in _шкаф_дверцы)
            if (форма.Disabled != мягко)
                форма.Disabled = мягко;
    }
}
