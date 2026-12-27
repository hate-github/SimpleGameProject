// Проба (песочница): кадры подряд, мс, — чтобы увидеть, на каком миге рывок. В игре не ставится.

using System.Diagnostics;
using Godot;

namespace Дом.Годот;

internal partial class Миги : Node
{
    private readonly Stopwatch _ч = Stopwatch.StartNew();
    private readonly System.Text.StringBuilder _запись = new();
    private double _было, _мусор;
    public double Секунд = 3;

    /// <summary>Отметка между кадрами: что случилось и сколько стоило.</summary>
    public static Миги? Идёт;
    public static void Метка(string что) => Идёт?._запись.Append(" [").Append(что).Append("] ");

    public override void _Ready() => (Идёт, _было, _мусор) = (this, _ч.Elapsed.TotalMilliseconds, Пауз_мс);

    /// <summary>Сколько всего игра стояла на сборке мусора с запуска, мс: стоят все потоки разом.</summary>
    public static double Пауз_мс => System.GC.GetTotalPauseDuration().TotalMilliseconds;

    /// <summary>Какой была последняя сборка: поколение (2 — вся память), своя память игры, МБ, и сколько стояли.</summary>
    public static string Сборка()
    {
        var с = System.GC.GetGCMemoryInfo(System.GCKind.Any);
        double мс = 0;
        foreach (var п in с.PauseDurations)
            мс += п.TotalMilliseconds;
        return System.FormattableString.Invariant($"поколение {с.Generation}{(с.Concurrent ? " фоном" : "")}{(с.Compacted ? " сдвигом" : "")}, {мс:0} мс, памяти {с.HeapSizeBytes / 1048576.0:0} МБ, выделено {с.TotalCommittedBytes / 1048576.0:0}, выжило {с.PromotedBytes / 1048576.0:0.0}, на очереди {с.FinalizationPendingCount}, прибито {с.PinnedObjectsCount}; всего сборок {System.GC.CollectionCount(0)}/{System.GC.CollectionCount(1)}/{System.GC.CollectionCount(2)}");
    }

    public override void _Process(double delta)
    {
        double т = _ч.Elapsed.TotalMilliseconds;
        _запись.Append((т - _было).ToString("0", System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
        _было = т;
        double мусор = Пауз_мс;
        if (мусор - _мусор >= 3)
            _запись.Append("(мусор ").Append((мусор - _мусор).ToString("0", System.Globalization.CultureInfo.InvariantCulture)).Append(", ").Append(Сборка()).Append(") ");
        _мусор = мусор;
        if (т < Секунд * 1000)
            return;
        GD.Print("[миги] " + _запись);
        Идёт = null;
        QueueFree();
    }
}
