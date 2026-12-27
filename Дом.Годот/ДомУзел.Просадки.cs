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
    private double _пауз, _пауз_кадром_раньше;     // сборка мусора останавливает все потоки, и дом, и кадр
    private bool _просело;
    private string _просело_где = "";
    private double _видеокарта, _код, _физика, _мусор_был;

    private void Просадки_кадр()
    {
        ulong сейчас = Time.GetTicksUsec();
        double мс = _кадр_был == 0 ? 0.0 : (сейчас - _кадр_был) / 1000.0;
        _кадр_был = сейчас;
        _пауз_кадром_раньше = _пауз;
        _пауз = Миги.Пауз_мс;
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
                _мусор_был = _пауз_кадром_раньше;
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
                System.FormattableString.Invariant($"видеокарта {_видеокарта:0}, код {_код:0}, физика {_физика:0}, мусор {Миги.Пауз_мс - _мусор_был:0}; {_просело_где}")));
    }

    /// <summary>
    /// Запас памяти (`Сборщик`): пока он есть, сборщик не останавливает игру. В меню не держим: там
    /// ещё читают модели впрок. Не видно кадра — темнота перехода, часы загрузки, лист во весь экран.
    /// </summary>
    private void Память_кадр()
    {
        if (_партия is null && !_в_зале)
            return;
        if (Сборщик.Кадр(_переход.Visible || _окно.открыт) is string сказал)
            GD.Print($"[память] {сказал}; {Что_идёт()}");
    }

    /// <summary>Что было, когда просело: место, дело, экран, шаг сценария.</summary>
    private string Что_идёт()
        => (_в_зале ? "зал" : _герой is null || _партия is null ? "меню" : Где_герой())
           + (_дело.занят ? ", дело идёт" : "")
           + (Экраны_сейчас() is { Count: > 0 } э ? ", " + string.Join(", ", э) : "")
           + (_сценарий is { } ш ? $", шаг {ш.номер}" : "");

    /// <summary>Проба (только песочница): какие обёртки движка завелись с прошлого вызова — по виду и
    /// по слову. Они и держат сборщика: у каждой свой конец (`Сборщик`). Список ведёт сам движок.</summary>
    public string Проба_обёртки(int сколько)
    {
        if (!Пути.Песочница)
            return "нельзя";
        var список = typeof(GodotObject).Assembly.GetType("Godot.DisposablesTracker");
        const System.Reflection.BindingFlags ВСЁ = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        var стало = new Dictionary<string, int>(System.StringComparer.Ordinal);
        foreach (var поле in список!.GetFields(ВСЁ))
            if (поле.GetValue(null) is System.Collections.IDictionary все)
                foreach (object ссылка in все.Keys)
                {
                    object?[] цель = { null };
                    if (ссылка.GetType().GetMethod("TryGetTarget")!.Invoke(ссылка, цель) is not true || цель[0] is not { } что)
                        continue;
                    string имя = что.GetType().Name + (что is StringName or NodePath ? " " + что : "");
                    стало[имя] = стало.GetValueOrDefault(имя) + 1;
                }
        var было = _обёртки;
        _обёртки = стало;
        return $"всего {стало.Values.Sum()}; прибыло: " + string.Join(", ", стало
            .Select(п => (п.Key, рост: п.Value - (было?.GetValueOrDefault(п.Key) ?? 0))).Where(п => п.рост > 0)
            .OrderByDescending(п => п.рост).Take(сколько).Select(п => $"{п.Key} {п.рост}"));
    }

    private Dictionary<string, int>? _обёртки;

    /// <summary>Проба (только песочница): что с памятью игры и сколько стоит собрать её всю.</summary>
    public string Проба_память(bool собрать)
    {
        if (!Пути.Песочница)
            return "нельзя";
        string было = System.FormattableString.Invariant($"запас {(Сборщик.Есть ? "цел" : "снят")}, истрачено {Сборщик.Истрачено:0.0} МБ; {Миги.Сборка()}");
        if (!собрать)
            return было;
        var ч = System.Diagnostics.Stopwatch.StartNew();
        System.GC.Collect(2, System.GCCollectionMode.Forced, blocking: true, compacting: false);
        double без = ч.Elapsed.TotalMilliseconds;
        ч.Restart();
        System.GC.Collect(2, System.GCCollectionMode.Forced, blocking: true, compacting: true);
        return $"{было}; вся память без сдвига {без:0} мс, со сдвигом {ч.Elapsed.TotalMilliseconds:0} мс → {Миги.Сборка()}";
    }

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
