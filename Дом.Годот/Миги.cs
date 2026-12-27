// Проба (песочница): кадры подряд, мс, — чтобы увидеть, на каком миге рывок. В игре не ставится.

using System.Diagnostics;
using Godot;

namespace Дом.Годот;

internal partial class Миги : Node
{
    private readonly Stopwatch _ч = Stopwatch.StartNew();
    private readonly System.Text.StringBuilder _запись = new();
    private double _было;
    public double Секунд = 3;

    /// <summary>Отметка между кадрами: что случилось и сколько стоило.</summary>
    public static Миги? Идёт;
    public static void Метка(string что) => Идёт?._запись.Append(" [").Append(что).Append("] ");

    public override void _Ready() => (Идёт, _было) = (this, _ч.Elapsed.TotalMilliseconds);

    public override void _Process(double delta)
    {
        double т = _ч.Elapsed.TotalMilliseconds;
        _запись.Append((т - _было).ToString("0", System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
        _было = т;
        if (т < Секунд * 1000)
            return;
        GD.Print("[миги] " + _запись);
        Идёт = null;
        QueueFree();
    }
}
