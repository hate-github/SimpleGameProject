// Куда герою первой жизни идти ещё рано (F2 31.12.2026, № 36: «зачем игроку идти в школу сейчас? Сделай в первой жизни,
// чтобы он в школу мог пойти там на 4–5 дни»). Рано — в списке за воротами этого места нет вовсе
// (`ДомУзел.Куда_пойти`); со второй жизни он знает, что там, — и ходит когда хочет.

namespace Дом.Экран;

public static class ПервыеВылазки
{
    /// <summary>Поход → с какого дня метели туда идут в первой жизни.</summary>
    public static readonly IReadOnlyDictionary<string, int> С_ДНЯ = new Dictionary<string, int>(StringComparer.Ordinal) { ["школа"] = 4 };

    public static bool Рано(string поход, int жизнь, int день)
        => жизнь <= 1 && С_ДНЯ.TryGetValue(поход, out int с) && день < с;
}
