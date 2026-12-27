// Баллоны с газом, которые стоят в мире (27.12.2026, автор: «сварку газом, газ надо будет найти
// в баллонах»; правило — `Дом.Ядро/Петля/Газ.cs`). Красный баллон на полу: у стола в клети склада
// у железной дороги, у двери котельной «Вектора», у верстака чужого гаража. Взял — его там нет.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string БАЛЛОН_АССЕТ = "GasBottle";
    /// <summary>От пола до ручки баллона: ручка в модели — в нуле.</summary>
    private const float БАЛЛОН_ВЫСОТА = 0.40f;

    private readonly Dictionary<string, (Предмет предмет, Node3D вид)> _баллоны = new(System.StringComparer.Ordinal);

    /// <summary>Баллоны мира: место («склад», «вектор», «гараж:…») → предмет.</summary>
    public IEnumerable<(string место, Предмет предмет)> Баллоны => _баллоны.Select(п => (п.Key, п.Value.предмет));

    /// <summary>Поставить баллон на пол места; виден ли он — `Баллон_показать`.</summary>
    private void Баллон_поставить(string место, Node3D куда, Vector3 пол, float рыск)
    {
        var вид = new Node3D { Name = "gas_bottle", Position = пол + Vector3.Up * БАЛЛОН_ВЫСОТА, RotationDegrees = new Vector3(0, рыск, 0) };
        вид.AddChild(Руки3D.Модель(БАЛЛОН_АССЕТ) ?? Руки3D.Заглушка(БАЛЛОН_АССЕТ));
        куда.AddChild(вид);
        var предмет = Предмет.Вокруг(куда, new Aabb(пол + new Vector3(-0.1f, 0, -0.1f), new Vector3(0.2f, 0.42f, 0.2f)), 0.12f, "баллон_газа");
        _баллоны[место] = (предмет, вид);
    }

    public void Баллон_показать(string место, bool стоит)
    {
        if (!_баллоны.TryGetValue(место, out var б))
            return;
        б.вид.Visible = стоит;
        б.предмет.Активен = стоит;
    }

    /// <summary>Баллоны у верстаков гаражей: по одному у каждого, стоит — где велит правило.</summary>
    private void Баллоны_гаражей()
    {
        foreach (var г in _гаражи)
            if (г.кладовая?.id is string id && г.У_верстака is { } пол)
                Баллон_поставить(Дом.Ядро.Газ.ГАРАЖ + id, г, пол, 70f);
    }
}
