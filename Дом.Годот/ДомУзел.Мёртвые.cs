// Проба: что мир и узел помнят из прошлой жизни (27.12.2026).
//
// Мир строится заново с каждой жизнью в том же узле, а поля у него прежние. Поле, которое
// завели и забыли сбросить в `Мир.Построить`, держит освобождённый узел: вещь в новой жизни
// не ставится (`if (_лента is not null) return;`), а обращение к ней роняет кадр. Так
// третья жизнь подряд не заводилась из-за табло кассы. Глазами этого не найти — считаем
// отражением: `Проба_мёртвые` после двух-трёх жизней обязана ответить «нет».

using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;

namespace Дом.Годот;

public partial class ДомУзел
{
    /// <summary>Поля мира и узла, где лежат освобождённые узлы движка. Только в песочнице.</summary>
    public string Проба_мёртвые()
    {
        if (!Пути.Песочница)
            return "не песочница";
        var нашли = new List<string>();
        foreach (object чьё in new object[] { _мир, this, _герой, _телефон })
            foreach (var поле in чьё.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                int мёртвых = Мёртвых(поле.GetValue(чьё), 0);
                if (мёртвых > 0)
                    нашли.Add($"{чьё.GetType().Name}.{поле.Name}{(мёртвых > 1 ? $" ×{мёртвых}" : "")}");
            }
        return нашли.Count == 0 ? "нет" : string.Join(", ", нашли);
    }

    private static int Мёртвых(object? что, int глубина)
    {
        switch (что)
        {
            case null or string or System.Delegate:
                return 0;
            case GodotObject узел:
                return IsInstanceValid(узел) ? 0 : 1;
            case IDictionary словарь:
                return глубина > 2 ? 0 : словарь.Keys.Cast<object?>().Concat(словарь.Values.Cast<object?>()).Sum(х => Мёртвых(х, глубина + 1));
            case IEnumerable ряд when что.GetType() is var т && (т.IsArray || т.IsGenericType) && глубина <= 2 && ряд is ICollection or IEnumerable<GodotObject>:
                return ряд.Cast<object?>().Sum(х => Мёртвых(х, глубина + 1));
            case ITuple пара:
                int всего = 0;
                for (int i = 0; i < пара.Length; i++)
                    всего += Мёртвых(пара[i], глубина + 1);
                return всего;
            default:
                return 0;
        }
    }
}
