// Коврики у дверей (план ночи 02.12.2026, блок 18). Площадка хрущёвки без
// ковриков — как выставочный зал: у живых дверей всегда что-то лежит —
// резиновый, плетёный, тряпка. У каждой своей двери свой коврик, у части —
// нет вовсе; какой — по номеру квартиры (постоянно: подъезд один и тот же
// в каждой жизни). Лежит на площадке перед створкой, на полметра от неё.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private static readonly string[] КОВРИКИ = { "#3a3a3c", "#6b3a2a", "#4a5a3a", "#7a6a50", "#2e3646" };

    private void Коврики()
    {
        foreach (var д in _двери)
        {
            // какой коврик — одно правило со словами у двери (`ВидДвери.Коврик`)
            int к = Дом.Экран.ВидДвери.Коврик(д.квартира);
            if (!GodotObject.IsInstanceValid(д.узел) || к < 0)
                continue;                   // у трёх дверей из десяти — без коврика
            var цвет = new Color(КОВРИКИ[к]);
            var низ = д.перед with { X = д.перед.X - д.в_дом * 0.9f + д.в_дом * 0.3f };
            AddChild(new MeshInstance3D
            {
                Name = $"коврик{д.квартира}",
                Mesh = new BoxMesh { Size = new Vector3(0.38f, 0.012f, 0.6f) },
                Position = низ + new Vector3(0, 0.008f, 0),
                RotationDegrees = new Vector3(0, (д.квартира % 3 - 1) * 3f, 0),   // лежит чуть косо
                MaterialOverride = Материал(цвет, 1.0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }
}
