// Ноутбук на столе своей квартиры и место за ним (критика пролога автором
// 03.12.2026: «я сел работать за ПК стоя… когда сел на стул, работать
// с него не мог»). Ставится на тот край стола, что к стулу, — там, где
// меньше посуды; экраном к стулу. Работают за ним сидя: на стуле, лицом
// к столу (`За_столом`). Разобрали стол — ноутбук ложится на пол вместе
// с посудой (`Мир.Дрова.cs`).

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private Ноутбук? _ноутбук;

    /// <summary>Ноутбук своей квартиры — или null (стола нет, стол разобран).</summary>
    public Ноутбук? Ноутбук_героя
        => _ноутбук is { } н && IsInstanceValid(н) && _на_дрова.TryGetValue("стол", out var с) && с.опора.Visible ? н : null;

    /// <summary>Область стола (для дела: шкала и звук — у него).</summary>
    public Предмет? Стол => _на_дрова.TryGetValue("стол", out var с) && с.опора.Visible ? с.п : null;

    /// <summary>Область вещи на дрова по id — у сидящего на ней луч её не видит.</summary>
    public Предмет? Вещь_дров(string id) => _на_дрова.TryGetValue(id, out var в) ? в.п : null;

    /// <summary>Где сидеть за ноутбуком: середина стула (стул разобран — табурет,
    /// придвинутый на его место), куда смотреть телом и какая вещь — сиденье.
    /// null — ноутбука нет.</summary>
    public (Vector3 сесть, Vector3 лицом, Предмет? сиденье)? За_столом()
    {
        if (Ноутбук_героя is not { } н || !_на_дрова.TryGetValue("стул", out var стул))
            return null;
        var где = стул.опора.GlobalPosition;
        var к = н.GlobalPosition - где;
        к.Y = 0;
        Предмет? сиденье = стул.опора.Visible ? стул.п
                         : _на_дрова.TryGetValue("табурет", out var т) && т.опора.Visible ? т.п : null;
        return (где, к, сиденье);
    }

    /// <summary>
    /// Поставить ноутбук: край стола к стулу, отступив от кромки; вдоль края —
    /// где дальше всего от посуды. Зовётся после всей мебели квартиры.
    /// </summary>
    private void Ноутбук_на_стол()
    {
        _ноутбук = null;
        if (!_на_дрова.TryGetValue("стол", out var стол) || !_на_дрова.TryGetValue("стул", out var стул))
            return;
        // размер стола — по его области (рамка плюс запас 0.1 со всех сторон)
        if (стол.п.GetChildOrNull<CollisionShape3D>(0)?.Shape is not BoxShape3D форма)
            return;
        var размер = форма.Size - Vector3.One * 0.1f;
        var оси = стол.опора.GlobalBasis.Orthonormalized();
        var центр = стол.опора.GlobalPosition;
        var к_стулу = оси.Inverse() * (стул.опора.GlobalPosition - центр);
        bool по_x = Mathf.Abs(к_стулу.X) > Mathf.Abs(к_стулу.Z);
        float знак = Mathf.Sign(по_x ? к_стулу.X : к_стулу.Z);
        float кромка = (по_x ? размер.X : размер.Z) / 2 - Ноутбук.ГЛУБИНА / 2 - 0.04f;
        float вдоль = (по_x ? размер.Z : размер.X) / 2 - Ноутбук.ШИРИНА / 2 - 0.03f;
        var посуда = стол.посуда.Select(п => оси.Inverse() * (п.что.GlobalPosition - центр)).ToList();
        Vector3 лучше = Vector3.Zero;
        float дальше = -1f;
        foreach (float сдвиг in new[] { 0f, -вдоль, вдоль, -вдоль / 2, вдоль / 2 })
        {
            var т = по_x ? new Vector3(знак * кромка, 0, сдвиг) : new Vector3(сдвиг, 0, знак * кромка);
            float ближе = посуда.Count == 0 ? 9f : посуда.Min(п => new Vector2(п.X - т.X, п.Z - т.Z).Length());
            if (ближе > дальше + 0.05f)
            {
                дальше = ближе;
                лучше = т;
            }
        }
        var где = центр + оси * лучше + Vector3.Up * размер.Y;
        var н = new Ноутбук { Name = "ноутбук" };
        AddChild(н);
        // клавиатурой (+Z ноутбука) — к стулу
        var к = стул.опора.GlobalPosition - где;
        н.GlobalPosition = где;
        н.Rotation = new Vector3(0, Mathf.Atan2(к.X, к.Z), 0);
        _ноутбук = н;
        стол.посуда.Add((н, н.Position));
    }
}
