// Мебель на дрова (план ночи 30.11.2026, блок 15; `Дом.Ядро/Петля/Дрова.cs`).
// Стол, стул, табурет, шкаф и тумба своей квартиры — под прицелом: подсказка
// и дело по клавише действия решает узел (`ДомУзел.Дрова.cs`), мир только
// ставит область вокруг вещи и прячет разобранное — вместе с твёрдостью;
// посуда с разобранного стола ложится на пол. Новая жизнь — всё на месте.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly Dictionary<string, (Node3D опора, List<(Node3D что, Vector3 было)> посуда, Предмет п)> _на_дрова
        = new(StringComparer.Ordinal);

    /// <summary>Подсказка у вещи — от узла (id вещи → текст).</summary>
    public System.Func<string, string>? Подсказка_дров { get; set; }

    /// <summary>Дело у вещи по клавише действия — у узла (id вещи).</summary>
    public System.Action<string>? Разобрать_дрова { get; set; }

    /// <summary>Колесо вещи (вечер 02.12: «присесть» у стула и табурета) — у узла.</summary>
    public System.Func<string, Предмет, IReadOnlyList<КолесоUI.Дело>>? Колесо_дров { get; set; }

    /// <summary>Вещь своей квартиры, которую можно разобрать: область вокруг
    /// неё (в осях опоры — поворот вещи учтён сам) и посуда на ней.</summary>
    private void На_дрова(string id, Node3D опора, Aabb рамка, List<Node3D>? посуда = null)
    {
        var местная = new Aabb(new Vector3(-рамка.Size.X / 2, 0, -рамка.Size.Z / 2), рамка.Size);
        var п = Предмет.Вокруг(опора, местная, 0.1f, $"дрова_{id}");
        п.Подсказка = () => Подсказка_дров?.Invoke(id) ?? "";
        п.Действие = () => Разобрать_дрова?.Invoke(id);
        п.Колесо = () => Колесо_дров is { } к ? к(id, п) : new List<КолесоUI.Дело>();
        _на_дрова[id] = (опора, (посуда ?? new()).Select(н => (н, н.Position)).ToList(), п);
    }

    /// <summary>Вещь на дрова по id (пробы песочницы) — или null.</summary>
    public Node3D? Опора_дров(string id) => _на_дрова.TryGetValue(id, out var в) ? в.опора : null;

    /// <summary>Пустил ли герой кого-нибудь к себе (`ОбстановкаГероя.Живёт_вдвоём`) — от узла.</summary>
    public bool Живут_вдвоём { get; set; }

    /// <summary>Показать квартиру без разобранного.</summary>
    public void Разобранное(IReadOnlyCollection<string> что)
    {
        Ковёр_снят(что.Contains(Дом.Ядро.Ковёр.ID));     // ковёр — в том же списке (блок 40)
        Шкаф_разобран(что.Contains(Дом.Экран.ШкафСОдеждой.ID));   // одежда из него — кучей на полу
        Тумба_разобрана(что.Contains("тумба"));          // книги из неё — на полу
        Обстановка_разобрана(что, Живут_вдвоём);          // стеллаж, диван (`Мир.ОбстановкаГероя.cs`)
        foreach (var (id, (опора, посуда, п)) in _на_дрова)
        {
            if (!GodotObject.IsInstanceValid(опора))
                continue;
            bool нет = что.Contains(id);
            опора.Visible = !нет;
            п.Активен = !нет;
            foreach (var н in опора.FindChildren("*", "StaticBody3D", true, false))
                ((StaticBody3D)н).CollisionLayer = нет ? 0u : Хранилище.СЛОЙ_МЕБЕЛИ;
            // посуда со стола — на пол, у его ножек
            foreach (var (н, было) in посуда)
                if (GodotObject.IsInstanceValid(н))
                    н.Position = нет ? было with { Y = опора.Position.Y } : было;
        }
    }
}
