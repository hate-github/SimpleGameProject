// Отдельные коробки одной сетки (26.12.2026). Твердь зала магазина — стеллажи, лари,
// поддоны, касса — пришла из файла одной сеткой; сетке ходьбы надо знать каждую:
// внутри пустой коробки и на её крышке она стелила пол, и покупатель вставал
// по пояс в поддон с водой (замечания № 23, 24, 30, 31).

namespace Дом.Экран;

public static class Коробки
{
    /// <summary>Рамки связных кусков сетки: точки, совпавшие до миллиметра, — одна.</summary>
    public static IReadOnlyList<((float x, float y, float z) от, (float x, float y, float z) до)> Из_сетки(
        IReadOnlyList<(float x, float y, float z)> точки, IReadOnlyList<int> треугольники)
    {
        var номер = new Dictionary<(int, int, int), int>();
        var чей = new List<int>();
        int[] точка = new int[точки.Count];
        for (int i = 0; i < точки.Count; i++)
        {
            var к = ((int)MathF.Round(точки[i].x * 1000), (int)MathF.Round(точки[i].y * 1000), (int)MathF.Round(точки[i].z * 1000));
            if (!номер.TryGetValue(к, out int н))
            {
                номер[к] = н = чей.Count;
                чей.Add(н);
            }
            точка[i] = н;
        }
        int Корень(int а)
        {
            while (чей[а] != а)
                а = чей[а] = чей[чей[а]];
            return а;
        }
        for (int i = 0; i + 2 < треугольники.Count; i += 3)
        {
            int а = Корень(точка[треугольники[i]]);
            чей[Корень(точка[треугольники[i + 1]])] = а;
            чей[Корень(точка[треугольники[i + 2]])] = а;
        }
        var рамки = new SortedDictionary<int, ((float x, float y, float z) от, (float x, float y, float z) до)>();
        for (int i = 0; i < точки.Count; i++)
        {
            var т = точки[i];
            int к = Корень(точка[i]);
            рамки[к] = рамки.TryGetValue(к, out var р)
                ? ((Math.Min(р.от.x, т.x), Math.Min(р.от.y, т.y), Math.Min(р.от.z, т.z)),
                   (Math.Max(р.до.x, т.x), Math.Max(р.до.y, т.y), Math.Max(р.до.z, т.z)))
                : (т, т);
        }
        return рамки.Values.ToList();
    }
}
