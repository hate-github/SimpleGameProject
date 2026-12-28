// Подвал изнутри (25.12.2026): вещи по таблице `Дом.Экран.Подвал`. Коробку даёт сцена, клетушки —
// `Погреб`, ячейку героя — `Мир.Ячейка.cs`, лампы — `Мир.Лампы`.
using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private void Подвал_обжить()
    {
        foreach (var в in Подвал.Вещи(_погреба.Count))
            if (Вещь_склада(в, Vector3.Zero) is { } узел && в.файл.EndsWith("/Puddle", StringComparison.Ordinal))
                foreach (var м in узел.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                    м.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        const float ЗАПАС = 0.06f, ПОЛ = Подвал.СТОЛБ / 2 + ЗАПАС;
        Тушь3D.Без_контура(Подвал.СТОЛБЫ_X.Select(sx => new Aabb(new Vector3(sx - ПОЛ, Подвал.ПОЛ - ЗАПАС, Подвал.СТОЛБЫ_Z - ПОЛ),
                                                          new Vector3(ПОЛ * 2, 2.26f + ЗАПАС, ПОЛ * 2))).ToArray());
        var (x, y, z) = Подвал.Капает;
        Звуки.Точка(this, "капель", new Vector3(x, y, z), громкость: -19f, размер: 1.2f, дальше_не: 9f, петля: true).Play();
    }
}
