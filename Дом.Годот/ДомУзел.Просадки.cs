// Игра замечает свои просадки (`Дом.Экран.Просадки`; F2 № 47, 26.12.2026):
// где, что шло и на чём стоял кадр — видеокарта, код или физика. Всё трое малы,
// а кадр долгий — машину занял кто-то другой: так и вышло с № 47 — соседняя
// работа гоняла тесты в шестнадцать потоков, пока автор играл. Обычному
// кадру это стоит одного сложения; движок спрашивают, только когда просело.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ДомУзел
{
    private readonly Просадки _просадки = new();
    private ulong _кадр_был;
    private bool _просело;
    private string _просело_где = "";
    private double _видеокарта, _код, _физика;

    private void Просадки_кадр()
    {
        ulong сейчас = Time.GetTicksUsec();
        double мс = _кадр_был == 0 ? 0.0 : (сейчас - _кадр_был) / 1000.0;
        _кадр_был = сейчас;
        if (мс <= 0.0)
            return;
        // свёрнутому или заслонённому окну кадры режет сама система: это не просадка игры
        if (!GetWindow().HasFocus() && !Пути.Песочница)
            мс = Просадки.ПЕРЕРЫВ + 1.0;
        bool кончилась = _просадки.Кадр(мс);
        if (_просадки.Идёт)
        {
            var окно = GetViewport().GetViewportRid();
            if (!_просело)
            {
                _просело = true;
                _просело_где = Что_идёт();
                (_видеокарта, _код, _физика) = (0, 0, 0);
                RenderingServer.ViewportSetMeasureRenderTime(окно, true);
            }
            _видеокарта = System.Math.Max(_видеокарта, RenderingServer.ViewportGetMeasuredRenderTimeGpu(окно));
            _код = System.Math.Max(_код, Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0);
            _физика = System.Math.Max(_физика, Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0);
            return;
        }
        if (!_просело)
            return;
        _просело = false;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), false);
        if (кончилась)
            GD.Print("[просадка] " + _просадки.Записать(
                System.FormattableString.Invariant($"видеокарта {_видеокарта:0}, код {_код:0}, физика {_физика:0}; {_просело_где}")));
    }

    /// <summary>Что было, когда просело: место, дело, экран, шаг сценария.</summary>
    private string Что_идёт()
        => (_в_зале ? "зал" : _герой is null || _партия is null ? "меню" : Где_герой())
           + (_дело.занят ? ", дело идёт" : "")
           + (Экраны_сейчас() is { Count: > 0 } э ? ", " + string.Join(", ", э) : "")
           + (_сценарий is { } ш ? $", шаг {ш.номер}" : "");

    /// <summary>Проба (только песочница): держать каждый кадр столько мс — просадка нарочно.</summary>
    public string Проба_просадка(int мс, double секунд)
    {
        if (!Пути.Песочница)
            return "нельзя";
        if (мс <= 0)
            return $"идёт {_просадки.Идёт}, просело {_просело}, кадр {_просадки.Сейчас:0.0}, свежие «{_просадки.Свежие()}», где «{_просело_где}»";
        ulong до = Time.GetTicksMsec() + (ulong)(секунд * 1000);
        void Держать()
        {
            OS.DelayMsec(мс);
            if (Time.GetTicksMsec() > до)
                GetTree().ProcessFrame -= Держать;
        }
        GetTree().ProcessFrame += Держать;
        return "держу";
    }
}
