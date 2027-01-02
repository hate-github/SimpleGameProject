// Одна сетка — много упаковок: какие вершины одной вещи (02.01.2027). Упаковки на полках магазина сшиты в одну сетку,
// у коробки шесть граней со своими вершинами, и по номерам они не связаны: вместе — те, чьи точки совпали.

namespace Дом.Экран;

public static class Упаковки
{
    /// <summary>Для каждой вершины — номер первой вершины её вещи. Вещи стоят не ближе 5 мм, совпадение — до 1 мм.</summary>
    public static int[] Разобрать(IReadOnlyList<(float x, float y, float z)> точки, IReadOnlyList<int> углы)
    {
        var старший = new int[точки.Count];
        for (int i = 0; i < старший.Length; i++)
            старший[i] = i;
        int Найти(int i)
        {
            while (старший[i] != i)
                i = старший[i] = старший[старший[i]];
            return i;
        }
        void Вместе(int а, int б)
        {
            (а, б) = (Найти(а), Найти(б));
            if (а != б)
                старший[Math.Max(а, б)] = Math.Min(а, б);
        }
        var тут = new Dictionary<(int, int, int), int>();
        for (int i = 0; i < точки.Count; i++)
        {
            var (x, y, z) = точки[i];
            var к = ((int)MathF.Round(x * 1000), (int)MathF.Round(y * 1000), (int)MathF.Round(z * 1000));
            if (!тут.TryAdd(к, i))
                Вместе(тут[к], i);
        }
        for (int i = 0; i + 2 < углы.Count; i += 3)
        {
            Вместе(углы[i], углы[i + 1]);
            Вместе(углы[i], углы[i + 2]);
        }
        for (int i = 0; i < старший.Length; i++)
            старший[i] = Найти(i);
        return старший;
    }
}
