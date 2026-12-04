// Точки сцен автора (ночь 05.12; правило и имена — `Дом.Экран/Точки.cs`).
//
// `точки.tscn` читается не созданием сцены, а её записью (`SceneState`):
// узел `_локация` — вся локация для глаза в редакторе, и создавать её второй
// раз ради десятка точек незачем; у вложенной сцены запись хранит один узел
// (сам `_локация`), а не её детей — точки локации сюда не попадают. Место
// точки — её `transform`, сложенный с родителями (точки можно класть
// в группы — пустые Node3D).
//
// Читается при каждой постройке мира (новая жизнь): поправил файл в редакторе —
// перезапустил игру. Что прочлось и что не понялось — в журнал строкой
// «[точки] …»: автор видит, взялась ли его точка, не гадая по кадру.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private const string ТОЧКИ_СЦЕНА = "res://" + Точки.ФАЙЛ;

    /// <summary>Точки сцен из `точки.tscn` (пусто — файла нет, всё по-старому).</summary>
    public Точки.Набор Точки_сцен { get; private set; } = new();

    private void Точки_прочитать(ICollection<string> жильцы)
    {
        Точки_сцен = new Точки.Набор();
        if (!ResourceLoader.Exists(ТОЧКИ_СЦЕНА) || GD.Load<PackedScene>(ТОЧКИ_СЦЕНА) is not { } сцена)
        {
            GD.Print($"[точки] {ТОЧКИ_СЦЕНА} нет — сцены как были");
            return;
        }
        var з = сцена.GetState();
        var где = new Dictionary<string, Transform3D>(StringComparer.Ordinal);
        var прочли = new List<Точки.Точка>();
        for (int i = 0; i < з.GetNodeCount(); i++)
        {
            string путь = з.GetNodePath(i).ToString();
            string родитель = i == 0 ? "" : з.GetNodePath(i, forParent: true).ToString();
            var своё = Transform3D.Identity;
            for (int п = 0; п < з.GetNodePropertyCount(i); п++)
                if (з.GetNodePropertyName(i, п) == "transform")
                    своё = з.GetNodePropertyValue(i, п).AsTransform3D();
            var выше = где.TryGetValue(родитель, out var р) ? р : Transform3D.Identity;
            var т = выше * своё;
            где[путь] = т;
            // вложенная сцена (`_локация`) и всё, что не точка, — мимо
            if (i == 0 || з.GetNodeInstance(i) is not null || з.GetNodeType(i) != "Marker3D")
                continue;
            прочли.Add(new Точки.Точка(з.GetNodeName(i).ToString(), т.Origin.X, т.Origin.Y, т.Origin.Z,
                                       Точки.Рыск(т.Basis.Z.X, т.Basis.Z.Z)));
        }
        var ошибки = new List<string>();
        Точки_сцен = Точки.Разобрать(прочли, жильцы, ошибки);
        GD.Print($"[точки] {ТОЧКИ_СЦЕНА}: {Точки_сцен}");
        foreach (var о in ошибки)
            GD.PrintErr($"[точки] {о}");
    }

    /// <summary>Место точки в мире.</summary>
    public static Vector3 Место(Точки.Точка т) => new(т.x, т.y, т.z);

    /// <summary>Рыск точки в градусах — «лицом», как его берёт `Сосед3D.Встать`.</summary>
    public static float Лицом(Точки.Точка т) => Mathf.RadToDeg(т.рыск);

    /// <summary>Точка годится вместо места, которое игра поставила бы сама;
    /// нет — в журнал, почему, и null.</summary>
    public static Точки.Точка? Годная(Точки.Точка? т, Vector3 своё)
    {
        if (т is not { } точка)
            return null;
        if (Точки.Не_годится(точка, своё.X, своё.Y, своё.Z) is { } почему)
        {
            GD.PrintErr($"[точки] «{точка.имя}» не взята: {почему}");
            return null;
        }
        return точка;
    }
}
