// Остров среди жизни (23.12.2026, замысел автора): нашёл последнюю вещь — и сразу
// здесь. Тот же зал (`Зал3D`), но местом за миром: дом спит на вопросе, жизнь
// не кончилась, — из него и открывается дверь в истинную концовку.

using Godot;
using Дом.Экран;
using Дом.Ядро;

namespace Дом.Годот;

public partial class Остров3D : Место3D
{
    private readonly Зал _слова;
    private readonly IReadOnlyList<(string ключ, int место)> _найдены;
    private readonly System.Func<Навык, int> _уровень;

    public Зал3D зал { get; private set; } = null!;
    public override МестоЦвета Цвет => МестоЦвета.Зал;
    public override (Vector3 где, float рыск) Начало => (Зал3D.ГДЕ + new Vector3(0, 0.05f, Зал.НАЧАЛО_Z), 0f);

    public Остров3D(Зал слова, IReadOnlyList<(string, int)> найдены, System.Func<Навык, int> уровень)
        => (Name, _слова, _найдены, _уровень) = ("остров", слова, найдены, уровень);

    public override void Построить()
    {
        AddChild(зал = new Зал3D());
        зал.Построить(_слова, врата: true);
        зал.Уровни(_уровень, сразу: true);
        зал.Вещи(_найдены);
        зал.Врата_поставить();
        Воздух = зал.Воздух;
    }

    public override void Кадр(float dt, Герой герой)
    {
        зал.Кадр(dt, герой.глаза.GlobalPosition);
        var от = герой.GlobalPosition - Зал3D.ГДЕ;
        var (x, z) = Зал.На_острове(от.X, от.Z);
        if (x != от.X || z != от.Z)
            герой.GlobalPosition = Зал3D.ГДЕ + new Vector3(x, от.Y, z);
    }
}
