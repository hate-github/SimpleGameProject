// Память наперёд: чем и зачем — `Дом.Экран.ЗапасПамяти`. Здесь — разговор со сборщиком.

using System;
using System.Runtime;
using Дом.Экран;

namespace Дом.Годот;

public static class Сборщик
{
    private const long МБ = 1L << 20;
    private static long _взято_при;
    private static ulong _когда, _отказ;

    /// <summary>Цел ли запас: сборка его снимает сама, без спроса.</summary>
    public static bool Есть => GCSettings.LatencyMode == GCLatencyMode.NoGCRegion;

    /// <summary>Сколько игра набрала с тех пор, как взяла запас, МБ.</summary>
    public static double Истрачено => (GC.GetTotalAllocatedBytes() - _взято_при) / (double)МБ;

    /// <summary>Кадр: кончился — взять заново, не видно — пополнить. Строка для журнала или null.</summary>
    public static string? Кадр(bool не_видно)
    {
        bool есть = Есть;
        ulong сейчас = Godot.Time.GetTicksMsec();
        if (!ЗапасПамяти.Пора(есть, Истрачено, не_видно, _отказ == 0 ? double.PositiveInfinity : (сейчас - _отказ) / 1000.0))
            return null;
        double истрачено = Истрачено, прожил = _когда == 0 ? 0.0 : (сейчас - _когда) / 1000.0;
        string сняло = есть ? "пополнен впрок" : "сняла сборка: " + Миги.Сборка();
        long т = System.Diagnostics.Stopwatch.GetTimestamp();
        bool дали = Взять(есть, не_видно);
        _отказ = дали ? 0 : сейчас;
        (_взято_при, _когда) = (GC.GetTotalAllocatedBytes(), сейчас);
        return FormattableString.Invariant(
            $"{(дали ? "запас взят" : "запаса не дали")}: прошлый прожил {прожил:0} с и {истрачено:0} МБ, {сняло}; взяли за {System.Diagnostics.Stopwatch.GetElapsedTime(т).TotalMilliseconds:0} мс");
    }

    /// <summary>Взять запас. Кадра не видно — сперва собрать всё старое: после постройки мира в нём полсотни
    /// тысяч мёртвых обёрток движка, и посреди игры они встали бы в 50–80 мс.</summary>
    private static bool Взять(bool есть, bool не_видно)
    {
        try
        {
            if (есть)
                GC.EndNoGCRegion();
        }
        catch (InvalidOperationException)
        {
            // сборка успела снять его между проверкой и этой строкой
        }
        if (не_видно)
        {
            GC.Collect(2, GCCollectionMode.Forced, blocking: true);
            GC.WaitForPendingFinalizers();      // их слова движку — тоже сейчас, а не потом
            GC.Collect(2, GCCollectionMode.Forced, blocking: true);
        }
        try
        {
            return GC.TryStartNoGCRegion(ЗапасПамяти.МБ * МБ, ЗапасПамяти.КРУПНОГО * МБ);
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentOutOfRangeException)
        {
            return false;
        }
    }
}
