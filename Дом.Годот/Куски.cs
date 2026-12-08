using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Дом.Годот;

/// <summary>
/// Замер кусков кадра и памяти (ночь 09.12, план «плавность»): сколько стоит
/// каждый кусок узла и сколько мусора кадр оставляет сборщику. Выключен —
/// стоит одну проверку флага на кусок: `Начать` отдаёт ноль, `Отметить`
/// с нулём не делает ничего. Включает проба песочницы (`ДомУзел.Проба_куски`);
/// в игре флаг не ставит никто.
///
/// Зачем навсегда, а не на одну ночь: рывки кадра в этой игре редкие — раз
/// на вопрос дома, раз на сборку мусора, — и по среднему их не видно. Когда
/// узел вырастет ещё (а он растёт каждую ночь), новый дорогой кусок
/// находится одной пробой, а не бисекцией.
/// </summary>
internal static class Куски
{
    internal static bool Мерить;

    private sealed class Кусок
    {
        public long всего, худший, байт;
        public int раз;
    }

    // мусор куска: от последней метки на главном потоке. Вложенный кусок
    // (путь сетки внутри расстановки) свои байты забирает себе — внешнему
    // остаётся то, что после него: замер грубый, но кто мусорит, видно
    private static long _байт_от;

    private static readonly Dictionary<string, Кусок> _куски = new(System.StringComparer.Ordinal);
    private static readonly List<string> _порядок = new();

    // память: главный поток — от кадра к кадру узла, все потоки — от начала
    private static long _мусор_главного, _мусор_худший, _мусор_прошлый = -1;
    private static int _кадров;
    private static long _всего_от;
    private static int _сборок0_от, _сборок1_от, _сборок2_от;
    private static System.TimeSpan _пауз_от;
    // худшая пауза одной сборки: смотрится, когда сменился счёт сборок
    // (две сборки в одном кадре — видна последняя)
    private static int _сборок_было;
    private static double _пауза_худшая;
    private static int _пауза_поколение;
    private static int _пауз_дольше_4;

    /// <summary>Начать замер — всё с нуля.</summary>
    internal static void Начать_замер()
    {
        _куски.Clear();
        _порядок.Clear();
        _мусор_главного = 0;
        _мусор_худший = 0;
        _мусор_прошлый = -1;
        _кадров = 0;
        _всего_от = System.GC.GetTotalAllocatedBytes(false);
        _сборок0_от = System.GC.CollectionCount(0);
        _сборок1_от = System.GC.CollectionCount(1);
        _сборок2_от = System.GC.CollectionCount(2);
        _пауз_от = System.GC.GetTotalPauseDuration();
        _сборок_было = System.GC.CollectionCount(0);
        _пауза_худшая = 0;
        _пауза_поколение = 0;
        _пауз_дольше_4 = 0;
        Мерить = true;
    }

    /// <summary>Метка начала куска: ноль, если не мерят.</summary>
    internal static long Начать()
    {
        if (!Мерить)
            return 0;
        _байт_от = System.GC.GetAllocatedBytesForCurrentThread();
        return Stopwatch.GetTimestamp();
    }

    /// <summary>
    /// Кусок от <paramref name="от"/> до сейчас — под именем; и новая метка
    /// для следующего куска (цепочкой: `т = Куски.Отметить(т, "видно")`).
    /// </summary>
    internal static long Отметить(long от, string имя)
    {
        if (от == 0 || !Мерить)
            return 0;
        long сейчас = Stopwatch.GetTimestamp();
        if (!_куски.TryGetValue(имя, out var к))
        {
            _куски[имя] = к = new Кусок();
            _порядок.Add(имя);
        }
        long т = сейчас - от;
        long байт = System.GC.GetAllocatedBytesForCurrentThread();
        к.байт += System.Math.Max(0, байт - _байт_от);
        _байт_от = байт;
        к.всего += т;
        к.худший = System.Math.Max(к.худший, т);
        к.раз++;
        return сейчас;
    }

    /// <summary>Кадр узла: сколько главный поток набрал мусора с прошлого.</summary>
    internal static void Кадр()
    {
        if (!Мерить)
            return;
        long сейчас = System.GC.GetAllocatedBytesForCurrentThread();
        if (_мусор_прошлый >= 0)
        {
            long за_кадр = сейчас - _мусор_прошлый;
            _мусор_главного += за_кадр;
            _мусор_худший = System.Math.Max(_мусор_худший, за_кадр);
            _кадров++;
        }
        _мусор_прошлый = сейчас;
        int сборок = System.GC.CollectionCount(0);
        if (сборок != _сборок_было)
        {
            _сборок_было = сборок;
            var и = System.GC.GetGCMemoryInfo(System.GCKind.Any);
            double пауза = 0;
            foreach (var п in и.PauseDurations)
                пауза += п.TotalMilliseconds;
            if (пауза > 4)
                _пауз_дольше_4++;
            if (пауза > _пауза_худшая)
            {
                _пауза_худшая = пауза;
                _пауза_поколение = и.Generation;
            }
        }
    }

    /// <summary>Итог и конец замера.</summary>
    internal static string Итог()
    {
        Мерить = false;
        double мс = Stopwatch.Frequency / 1000.0;
        var строки = _порядок.Select(имя =>
        {
            var к = _куски[имя];
            return System.FormattableString.Invariant(
                $"{имя} ×{к.раз} ср {к.всего / мс / System.Math.Max(1, к.раз):0.000} худш {к.худший / мс:0.000} мусор {к.байт / System.Math.Max(1, к.раз):0} Б");
        });
        long всего = System.GC.GetTotalAllocatedBytes(false) - _всего_от;
        double пауз = (System.GC.GetTotalPauseDuration() - _пауз_от).TotalMilliseconds;
        string память = System.FormattableString.Invariant(
            $"мусор главного {_мусор_главного / 1024.0 / System.Math.Max(1, _кадров):0.0} КБ/кадр (худш {_мусор_худший / 1024.0:0}) за {_кадров} кадров; ") +
            System.FormattableString.Invariant(
            $"всех потоков {всего / 1048576.0:0.0} МБ; сборок {System.GC.CollectionCount(0) - _сборок0_от}/") +
            System.FormattableString.Invariant(
            $"{System.GC.CollectionCount(1) - _сборок1_от}/{System.GC.CollectionCount(2) - _сборок2_от}, пауз {пауз:0.0} мс, ") +
            System.FormattableString.Invariant(
            $"худшая {_пауза_худшая:0.0} мс (поколение {_пауза_поколение}), дольше 4 мс — {_пауз_дольше_4}");
        return память + " | " + string.Join(" | ", строки);
    }
}
