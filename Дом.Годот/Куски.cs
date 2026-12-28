using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Дом.Годот;

/// <summary>
/// Замер кусков кадра и памяти (ночь 09.12, план «плавность»): сколько стоит
/// каждый кусок узла и сколько мусора кадр оставляет сборщику. Включает его
/// проба песочницы (`ДомУзел.Проба_куски`); в игре флаг не ставит никто.
///
/// Без пробы остаётся свидетель (27.12.2026, F2 вечером № 31, 55, 58): помнит пять самых
/// дорогих кусков кадра, и кадр дольше `Просадки.СТОЯЛ` пишет их в журнал строкой «[рывок]».
/// У автора кадр стоял секунду, а повторить её здесь не вышло ни разу: пусть говорит сама игра.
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

    // свидетель: самые дорогие куски кадра — без словаря и без мусора
    private const int ПОМНИТ = 5;
    private static readonly string[] _чей = new string[ПОМНИТ];
    private static readonly long[] _сколько = new long[ПОМНИТ];
    private static long _кадр_от;
    private static double _пауз_было;
    private static int _поток;                 // дом считает на своём и кадра не держит

    private static long _граница;

    // сколько раз видеокарта собирала краску (шейдер под новый случай): первый показ вещи — рывок именно этим
    private static readonly Godot.Performance.Monitor[] КРАСКИ =
    {
        Godot.Performance.Monitor.PipelineCompilationsCanvas, Godot.Performance.Monitor.PipelineCompilationsMesh,
        Godot.Performance.Monitor.PipelineCompilationsSurface, Godot.Performance.Monitor.PipelineCompilationsDraw,
        Godot.Performance.Monitor.PipelineCompilationsSpecialization,
    };
    private static readonly string[] КРАСКИ_ИМЯ = { "холст", "сетка", "поверхность", "рисунок", "уточнение" };
    private static readonly double[] _красок_было = new double[5];

    /// <summary>Сколько красок собрано с прошлого кадра — «краски: рисунок 12»; ни одной — пусто.</summary>
    private static string Краски(bool сказать)
    {
        string @out = "";
        for (int i = 0; i < КРАСКИ.Length; i++)
        {
            double стало = Godot.Performance.GetMonitor(КРАСКИ[i]);
            if (сказать && стало > _красок_было[i])
                @out += (@out.Length == 0 ? "; краски: " : ", ") + КРАСКИ_ИМЯ[i] + " " + (стало - _красок_было[i]);
            _красок_было[i] = стало;
        }
        return @out;
    }

    /// <summary>Границы самого кадра движка: физика с вводом, код всех узлов, рисование — чтобы долгий кадр
    /// не остался без хозяина, когда держал его не узел игры.</summary>
    internal static void Следить(Godot.SceneTree дерево)
    {
        _граница = Stopwatch.GetTimestamp();
        дерево.PhysicsFrame += () => Граница("= ввод и сервер физики");
        дерево.ProcessFrame += () => Граница("= физика узлов");
        Godot.RenderingServer.FramePreDraw += () => Граница("= код узлов");
        Godot.RenderingServer.FramePostDraw += () => Граница("= рисование");
    }

    /// <summary>Мир построен: своё время постройка сказала сама, дальше считать заново.</summary>
    internal static void Забыть()
    {
        System.Array.Clear(_сколько);
        _граница = Stopwatch.GetTimestamp();
        Godot.Callable.From(() => Граница("= отложенное постройкой")).CallDeferred();
    }

    private static void Граница(string имя)
    {
        long сейчас = Stopwatch.GetTimestamp();
        Запомнить(имя, сейчас - _граница);
        _граница = сейчас;
    }

    private static void Запомнить(string имя, long т)
    {
        if (System.Environment.CurrentManagedThreadId != _поток)
            return;
        for (int i = 0; i < ПОМНИТ; i++)
            if (т > _сколько[i])
            {
                for (int k = ПОМНИТ - 1; k > i; k--)
                    (_чей[k], _сколько[k]) = (_чей[k - 1], _сколько[k - 1]);
                (_чей[i], _сколько[i]) = (имя, т);
                return;
            }
    }

    /// <summary>Кадр кончился: стоял — чем был занят. Иначе null. Куски вложены: внешний идёт вместе со своим нутром.</summary>
    internal static string? Рывок()
    {
        _поток = System.Environment.CurrentManagedThreadId;
        long сейчас = Stopwatch.GetTimestamp();
        double мс = Stopwatch.Frequency / 1000.0, шёл = _кадр_от == 0 ? 0 : (сейчас - _кадр_от) / мс;
        double пауз = Миги.Пауз_мс, мусор = пауз - _пауз_было;
        (_кадр_от, _пауз_было) = (сейчас, пауз);
        string? сказал = null;
        // идёт замер кадров — подписать и малый рывок, прямо в ряд
        bool стоял = Дом.Экран.Просадки.Стоял(шёл);
        if (стоял || (Миги.Идёт is not null && шёл > 48))
        {
            сказал = System.FormattableString.Invariant($"{шёл:0} мс, мусор {мусор:0}");
            for (int i = 0; i < ПОМНИТ && _сколько[i] > 0; i++)
                сказал += System.FormattableString.Invariant($"; {_чей[i]} {_сколько[i] / мс:0}");
        }
        сказал += Краски(сказал is not null) is { Length: > 0 } краски ? краски : null;
        System.Array.Clear(_сколько);
        if (!стоял)
        {
            if (сказал is not null)
                Миги.Метка(сказал);
            return null;
        }
        return сказал;
    }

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

    /// <summary>Метка начала куска.</summary>
    internal static long Начать()
    {
        if (Мерить)
            _байт_от = System.GC.GetAllocatedBytesForCurrentThread();
        return Stopwatch.GetTimestamp();
    }

    /// <summary>
    /// Кусок от <paramref name="от"/> до сейчас — под именем; и новая метка
    /// для следующего куска (цепочкой: `т = Куски.Отметить(т, "видно")`).
    /// </summary>
    internal static long Отметить(long от, string имя)
    {
        long сейчас = Stopwatch.GetTimestamp();
        Запомнить(имя, сейчас - от);
        Загрузка.Пульс(имя);                  // первый кадр жизни длинный: стрелки не стоят и в нём
        if (!Мерить)
            return сейчас;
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

    /// <summary>Кусок на весь метод, сколько бы в нём ни было выходов: `using var _ = Куски.Весь("…")`.</summary>
    internal static Метод Весь(string имя) => new(Начать(), имя);

    internal readonly record struct Метод(long от, string имя) : System.IDisposable
    {
        public void Dispose() => Отметить(от, имя);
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
