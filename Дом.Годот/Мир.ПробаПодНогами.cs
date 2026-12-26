// Пробы песочницы (27.12.2026): по чему ходят внутри построенных зданий и не ушла ли
// распахнутая дверца чужого шкафа в стену. Правила — `Дом.Экран/ПланДвора.cs` (снег)
// и `ПланКвартиры.Распах`; здесь — то же, но лучом и точкой по готовому миру.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>По зданиям походов: сколько раз луч сверху вниз лёг на какую поверхность.</summary>
    public string Полы_внутри()
    {
        var место = GetWorld3D().DirectSpaceState;
        var вышло = new List<string>();
        foreach (var (здание, г) in _внутри_строений)
        {
            var чего = new SortedDictionary<string, int>(StringComparer.Ordinal);
            Vector3? снег = null;
            for (float x = г.Position.X + 0.6f; x < г.End.X - 0.5f; x += 0.45f)
                for (float z = г.Position.Z + 0.6f; z < г.End.Z - 0.5f; z += 0.45f)
                {
                    float y = г.End.Y;
                    for (int раз = 0; раз < 12; раз++)
                    {
                        var л = место.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(x, y, z), new Vector3(x, г.Position.Y - 0.5f, z), 1u));
                        if (л.Count == 0)
                            break;
                        var где = л["position"].AsVector3();
                        string чья = Поверхность.Чья(л["collider"].AsGodotObject());
                        чего[чья] = чего.GetValueOrDefault(чья) + 1;
                        if (чья == Поверхность.СНЕГ)
                            снег ??= где;
                        y = где.Y - 0.3f;
                    }
                }
            вышло.Add($"{здание}: {string.Join(", ", чего.Select(п => $"{п.Key} {п.Value}"))}{(снег is { } с ? $" (снег в {с:0.0})" : "")}");
        }
        return string.Join("; ", вышло);
    }

    /// <summary>Распахнуть все дверцы чужих квартир и найти те, что вошли в стену или в вещь.</summary>
    public string Дверцы_в_стене()
    {
        var место = GetWorld3D().DirectSpaceState;
        var беды = new List<string>();
        int всего = 0;
        foreach (var (ключ, дверцы) in _дверцы_города)
            foreach (var (узел, закрыто, открыто) in дверцы)
            {
                var сетки = узел.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToList();
                if (узел is MeshInstance3D сам)
                    сетки.Add(сам);
                if (сетки.Count == 0 || Math.Abs(открыто.X) > 1f)          // крышка ящика — вверх
                    continue;
                всего++;
                var рамка = сетки.Select(м => м == узел ? м.GetAabb() : м.Transform * м.GetAabb()).Aggregate((а, б) => а.Merge(б));
                float край = Math.Abs(рамка.End.X) > Math.Abs(рамка.Position.X) ? рамка.End.X : рамка.Position.X;
                узел.RotationDegrees = открыто;
                for (float доля = 0.15f; доля <= 1.001f; доля += 0.17f)
                {
                    var т = узел.GlobalTransform * new Vector3(край * доля, рамка.GetCenter().Y, 0.01f);
                    var попал = место.IntersectPoint(new PhysicsPointQueryParameters3D { Position = т, CollisionMask = 1u }, 1);
                    if (попал.Count == 0)
                        continue;
                    беды.Add($"{ключ} ({открыто.Y:0}°)");
                    break;
                }
                узел.RotationDegrees = закрыто;
            }
        return $"дверец {всего}, в стене или в вещи {беды.Count}{(беды.Count > 0 ? ": " + string.Join(", ", беды.Take(8)) : "")}";
    }
}
