// Пакеты, сумка и рюкзак, оставленные дома на полу (27.12.2026, автор, № 14: «он может оставить
// пакет в доме, чтобы потом его разложить»). Что стоит и что внутри — `Дом.Ядро.ТараДома`; здесь —
// куда встаёт перед героем (`Место_тары`) и чем нарисовано: те же модели, что несут в руке.

using Godot;
using Дом.Ядро;

namespace Дом.Годот;

public partial class Мир
{
    private Node3D? _тара_дома;
    private readonly Dictionary<int, Предмет> _тара_на_полу = new();

    /// <summary>Тара на полу — под прицелом: номер и вещь.</summary>
    public IReadOnlyDictionary<int, Предмет> Тара_на_полу => _тара_на_полу;

    // чуть впереди, а занято — в стороны и, наконец, за спину
    private static readonly float[] ТАРА_В_СТОРОНУ = { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 180f };
    private const float ТАРА_ВПЕРЕДИ = 0.75f, ТАРА_ВРОЗЬ = 0.34f;

    /// <summary>Куда поставить тару перед стоящим здесь: на пол, не в стену, не на стол и не на другую. Негде — null.</summary>
    public Vector3? Место_тары(Vector3 где, float курс, Rid герой)
    {
        var простр = GetWorld3D().DirectSpaceState;
        var мимо = new Godot.Collections.Array<Rid> { герой };
        const uint ПРЕГРАДЫ = 1u | Хранилище.СЛОЙ_МЕБЕЛИ;
        foreach (float даль in new[] { ТАРА_ВПЕРЕДИ, 0.55f })
            foreach (float угол in ТАРА_В_СТОРОНУ)
            {
                var вперёд = new Vector3(-Mathf.Sin(курс + Mathf.DegToRad(угол)), 0, -Mathf.Cos(курс + Mathf.DegToRad(угол)));
                var сюда = где + вперёд * даль;
                if (!ДомаЛи(сюда + Vector3.Up * 0.1f) || _тара_на_полу.Values.Any(п => IsInstanceValid(п) && Ровно(п.GlobalPosition).DistanceTo(Ровно(сюда)) < ТАРА_ВРОЗЬ))
                    continue;
                // до стены — с запасом на саму тару
                var стена = PhysicsRayQueryParameters3D.Create(где + Vector3.Up * 0.25f, сюда + вперёд * 0.18f + Vector3.Up * 0.25f, ПРЕГРАДЫ, мимо);
                if (простр.IntersectRay(стена).Count > 0)
                    continue;
                var вниз = PhysicsRayQueryParameters3D.Create(сюда + Vector3.Up * 0.9f, сюда + Vector3.Down * 0.3f, ПРЕГРАДЫ, мимо);
                if (простр.IntersectRay(вниз) is { Count: > 0 } пол && Mathf.Abs(пол["position"].AsVector3().Y - где.Y) < 0.09f)
                    return пол["position"].AsVector3();
            }
        return null;
    }

    private static Vector2 Ровно(Vector3 т) => new(т.X, т.Z);

    /// <summary>Показать, что стоит на полу: новое встаёт, убранное пропадает, прочее не трогается.</summary>
    public void Тара_дома(IReadOnlyList<ТараНаПолу> стоит)
    {
        if (_тара_дома is null || !IsInstanceValid(_тара_дома))
        {
            _тара_на_полу.Clear();                  // дом построен заново
            if (стоит.Count == 0)
                return;
            AddChild(_тара_дома = new Node3D { Name = "bags_at_home" });
        }
        foreach (int н in _тара_на_полу.Keys.Where(н => стоит.All(т => т.номер != н)).ToList())
        {
            _тара_на_полу[н].GetParent().QueueFree();
            _тара_на_полу.Remove(н);
        }
        foreach (var т in стоит)
        {
            if (_тара_на_полу.ContainsKey(т.номер))
                continue;
            var место = new Node3D
            {
                Name = $"bag_{т.номер}", Position = new Vector3((float)т.x, (float)т.y, (float)т.z),
                RotationDegrees = new Vector3(0, (float)т.угол, 0),
            };
            _тара_дома.AddChild(место);
            string ассет = т.вид switch { Тара.ПАКЕТ => "Bag", Тара.СУМКА => "Satchel", _ => "Backpack" };
            var вид = Руки3D.Модель(ассет) ?? Руки3D.Заглушка(ассет);
            var рамка = Рамка_сцены(вид);
            var середина = рамка.GetCenter();
            вид.Position -= new Vector3(середина.X, рамка.Position.Y, середина.Z);     // дном на пол
            место.AddChild(вид);
            На_свой_свет(место);
            _тара_на_полу[т.номер] = Предмет.Вокруг(место, new Aabb(new Vector3(-рамка.Size.X / 2, 0, -рамка.Size.Z / 2), рамка.Size), 0.08f, "тара_на_полу");
        }
    }
}
