// Деньги для игрока — рублями (F2 01.01.2027, № 33: «сделай пояснение типа 500 руб вместо 0.5»).
//
// Дом считает в тысячах (`npcs.json`, `магазин.json`), и так остаётся: меняется только то, что видно. Раньше ценник был
// «0.6», а прилавок объяснял словами «цены в тысячах» — и всё равно приходилось пересчитывать в уме.

using System.Globalization;

namespace Дом.Ядро;

public static class Рубли
{
    /// <summary>0.5 → «500 руб», 12.35 → «12 350 руб»; разряды — неразрывным пробелом: число не рвётся по строкам.</summary>
    public static string Словами(double тысяч) => Число(тысяч) + "\u00a0руб";

    /// <summary>То же без «руб»: табло кассы.</summary>
    public static string Число(double тысяч)
    {
        long рублей = (long)Math.Round(тысяч * 1000, MidpointRounding.AwayFromZero);
        return рублей.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '\u00a0');
    }
}
