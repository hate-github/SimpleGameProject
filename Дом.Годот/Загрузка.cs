// Экран загрузки: ходики в метели, пока строится мир (`Дом.Экран.ВремяНазад`; 27.12, F2 № 41).
//
// Мир строится одним кадром узла, и резать его на кадры нельзя: полмира стоит без жильцов, а
// ввод и часы уже идут. Поэтому кадры рисуются изнутри постройки — `RenderingServer.ForceDraw`,
// когда в мир входит очередной узел: сам мир про загрузку не знает. Отсюда два правила этого файла:
//  • лист — прямо на сервере рисования, а не узлом: `_Draw` узла движок зовёт только между кадрами,
//    и показанный в начале постройки узел остался бы пустым;
//  • трёхмерное на это время не рисуется (`Disable3D`): за листом его не видно, а мир — на полпути.

using System.Diagnostics;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Загрузка : CanvasLayer
{
    /// <summary>Выше всего, что игра рисует сама, но под окном замечаний (120).</summary>
    public const int СЛОЙ = 110;

    private readonly Stopwatch _часы = new();
    private ShaderMaterial _краска = null!;
    private Rid _лист;
    private bool _назад;
    private int _шаг;
    private double _рисовано_мс, _было_с, _доля;
    private double? _кончено_с;

    /// <summary>Столько шагов было в прошлой постройке — по ним и сходит сугроб.</summary>
    private static int _шагов = 2500;

    /// <summary>Мир построен, а утро ещё не наступило: первый вопрос дома красит все двери разом и
    /// сам стоит до секунды (F2 27.12 вечером, № 1). Пока так — стрелки идут.</summary>
    public System.Func<bool>? Рано;
    private double _построен_с = -1;

    /// <summary>Чьими глазами откроется мир: этим местом видеокарту и греют, пока лист закрыт (`Прогрев.cs`).</summary>
    public System.Func<Camera3D?>? Глаза;

    /// <summary>Что ещё прочесть с диска, пока лист закрыт: музыка к месту.</summary>
    public System.Action? Впрок;
    private Прогрев? _прогрев;
    private double _прогрет_с = -1;
    private int _ровных;
    /// <summary>Лист уходит, когда столько кадров подряд ровные, — но не дольше стольких секунд.</summary>
    private const int РОВНЫХ = 4;
    private const double РОВНЫЙ_С = 0.05, ЖДУ_РОВНЫХ = 2.0;

    /// <summary>Проба: кадр внутри постройки снаружи не снять — отдаётся сюда.</summary>
    public System.Action<int>? Нарисовано;

    public int Кадров { get; private set; }
    public double Дольше_всего_мс { get; private set; }
    public int Шагов => _шаг;
    /// <summary>Сколько из этого рисовали сами часы, мс.</summary>
    public double Рисовал_мс { get; private set; }
    private double _мусор_был, _мусор_до;

    public override void _Ready()
    {
        Layer = СЛОЙ;
        ProcessMode = ProcessModeEnum.Always;
        _краска = new ShaderMaterial { Shader = new Shader { Code = КОД } };
        _лист = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(_лист, GetCanvas());
        RenderingServer.CanvasItemSetMaterial(_лист, _краска.GetRid());
        RenderingServer.CanvasItemSetVisible(_лист, false);
        SetProcess(false);
    }

    public override void _ExitTree()
    {
        if (_лист.IsValid)
            RenderingServer.FreeRid(_лист);
        _лист = default;
    }

    /// <summary>`using`: закрыт, пока идёт постройка, — и отпущен, чем бы она ни кончилась.</summary>
    public System.IDisposable Закрыть(Node строится, bool назад)
    {
        Начать(назад);
        return new Отпустить(this, строится);
    }

    private sealed class Отпустить : System.IDisposable
    {
        private readonly Загрузка _чья;
        private readonly Node _строится;
        private readonly Node.ChildEnteredTreeEventHandler _шаг;

        public Отпустить(Загрузка чья, Node строится)
        {
            (_чья, _строится, _шаг) = (чья, строится, у => чья.Шаг(у.Name));
            строится.ChildEnteredTree += _шаг;
            _идёт = чья;
        }

        public void Dispose()
        {
            _строится.ChildEnteredTree -= _шаг;
            if (IsInstanceValid(_строится))
                _чья.Надписи(_строится);
            _чья.Кончить();
        }
    }

    /// <summary>Закрыть экран. <paramref name="назад"/> — время отматывают: жизнь не первая.</summary>
    private void Начать(bool назад)
    {
        _назад = назад;
        (_шаг, _рисовано_мс, _было_с, _доля, _кончено_с, Кадров, Дольше_всего_мс) = (0, 0, 0, 0, null, 0, 0);
        Рисовал_мс = 0;
        _мусор_был = _мусор_до = Миги.Пауз_мс;
        _часы.Restart();
        var размер = GetViewport().GetVisibleRect().Size;
        RenderingServer.CanvasItemClear(_лист);
        RenderingServer.CanvasItemAddRect(_лист, new Rect2(Vector2.Zero, размер), Colors.White);
        RenderingServer.CanvasItemSetVisible(_лист, true);
        _краска.SetShaderParameter("wide", размер.X / Mathf.Max(размер.Y, 1f));
        _краска.SetShaderParameter("back", назад ? 1f : 0f);
        Нарисовать();
    }

    // буквы, которые движок уже нарисовал: у кегля и обводки они свои и живут до выхода из игры
    private static readonly HashSet<(Rid, int, int, string)> _буквы = new();

    /// <summary>
    /// Надписи мира — по одной, пока идут часы. Сам движок рисует буквы нового кегля в конце кадра и все
    /// разом: полторы сотни надписей стояли четыреста миллисекунд — стрелки на это время замирали.
    /// </summary>
    private void Надписи(Node мир)
    {
        var холст = RenderingServer.CanvasItemCreate();          // ни к чему не привязан: на экране его нет
        foreach (var у in мир.FindChildren("*", nameof(Label3D), true, false))
        {
            if (у is not Label3D л || л.Text.Length == 0)
                continue;
            var шрифт = л.Font ?? ThemeDB.FallbackFont;
            if (!_буквы.Add((шрифт.GetRid(), л.FontSize, л.OutlineSize, л.Text)))
                continue;
            foreach (string строка in л.Text.Split('\n'))
            {
                if (л.OutlineSize > 0)
                    шрифт.DrawStringOutline(холст, Vector2.Zero, строка, fontSize: л.FontSize, size: л.OutlineSize);
                шрифт.DrawString(холст, Vector2.Zero, строка, fontSize: л.FontSize);
            }
            Пульс("надпись");
        }
        RenderingServer.FreeRid(холст);
    }

    private static Загрузка? _идёт;

    /// <summary>
    /// Внутри долгого куска постройки: кадр, если пора (F2 27.12, № 1: «во время загрузки часики подвисают слегка»).
    /// Узел входит в мир уже собранным, и пока он собирался, стрелки стояли. Когда ничего не грузится, стоит одной проверки.
    /// </summary>
    public static void Пульс(string что = "")
    {
        if (_идёт is not { } з || OS.GetThreadCallerId() != OS.GetMainThreadId())
            return;
        з._шаг--;                              // счёт шагов — по узлам: по нему сходит сугроб
        з.Шаг(что);
    }

    /// <summary>Шаг постройки позади — кадр, если пора.</summary>
    private void Шаг(string что)
    {
        if (!_часы.IsRunning || _кончено_с is not null)
            return;
        _шаг++;
        double прошло = _часы.Elapsed.TotalMilliseconds - _рисовано_мс;
        if (прошло > 70 && Пути.Песочница)
            GD.Print($"[загрузка] {прошло:0} мс до «{что}», из них мусор {Миги.Пауз_мс - _мусор_до:0}");
        _мусор_до = Миги.Пауз_мс;
        Дольше_всего_мс = System.Math.Max(Дольше_всего_мс, прошло);
        if (ВремяНазад.Пора(_часы.Elapsed.TotalSeconds, _было_с))
            Нарисовать();
    }

    /// <summary>Мир стоит: стрелки доходят до утра, и лист уходит — уже обычными кадрами.</summary>
    private void Кончить()
    {
        if (!_часы.IsRunning)
            return;
        _шагов = System.Math.Max(_шаг, 1);
        // мир построен, а под часами не видно: запас памяти — на всю дорогу до следующих
        if (Сборщик.Кадр(не_видно: true) is string сказал)
            GD.Print($"[память] {сказал}; часы");
        if (Пути.Песочница)
            GD.Print($"[загрузка] всего {_часы.ElapsedMilliseconds} мс, кадров {Кадров}, на часы ушло {Рисовал_мс:0} мс, на мусор {Миги.Пауз_мс - _мусор_был:0}");
        _кончено_с = null;
        _построен_с = -1;
        (_прогрев, _прогрет_с, _ровных) = (null, -1, 0);
        Куски.Забыть();
        SetProcess(true);
    }

    /// <summary>Идёт ли переход часами (`Пропустить`).</summary>
    public bool Пропуск_идёт => _пропуск is not null;

    /// <summary>Лист на экране: мир ещё строится, доходит до утра или идёт переход часами.</summary>
    public bool Видна => _часы.IsRunning || Пропуск_идёт;
    private (double ушёл, double часов, System.Action потом)? _пропуск;
    private double _пропуск_с;

    /// <summary>
    /// Ушёл и вернулся: те же ходики, стрелки идут от <paramref name="ушёл"/> на <paramref name="часов"/> вперёд
    /// (`Дом.Экран.ПереходЧасами`). Мир на это время стоит; <paramref name="потом"/> — когда лист ушёл.
    /// </summary>
    public void Пропустить(double ушёл, double часов, System.Action потом)
    {
        if (_часы.IsRunning || Пропуск_идёт)
        {
            потом();
            return;
        }
        ProcessMode = ProcessModeEnum.Always;
        (_пропуск, _пропуск_с) = ((ушёл, часов, потом), 0);
        var размер = GetViewport().GetVisibleRect().Size;
        RenderingServer.CanvasItemClear(_лист);
        RenderingServer.CanvasItemAddRect(_лист, new Rect2(Vector2.Zero, размер), Colors.White);
        _краска.SetShaderParameter("wide", размер.X / Mathf.Max(размер.Y, 1f));
        _краска.SetShaderParameter("back", 0f);
        _краска.SetShaderParameter("drift", 0.22f);
        Кадр_пропуска(0);
        RenderingServer.CanvasItemSetVisible(_лист, true);
        GetTree().Paused = true;
        SetProcess(true);
    }

    private void Кадр_пропуска(double delta)
    {
        var (ушёл, часов, потом) = _пропуск!.Value;
        _пропуск_с += System.Math.Min(delta, 0.05);         // долгий кадр не съедает часы
        var (ч, м) = ПереходЧасами.Стрелки(ПереходЧасами.Час(_пропуск_с, ушёл, часов));
        _краска.SetShaderParameter("t", (float)_пропуск_с);
        _краска.SetShaderParameter("hours", (float)ч);
        _краска.SetShaderParameter("mins", (float)м);
        _краска.SetShaderParameter("seen", (float)ПереходЧасами.Виден(_пропуск_с));
        if (_пропуск_с < ПереходЧасами.ВСЕГО)
            return;
        _пропуск = null;
        RenderingServer.CanvasItemSetVisible(_лист, false);
        GetTree().Paused = false;
        SetProcess(false);
        потом();
    }

    public override void _Process(double delta)
    {
        if (_пропуск is not null)
        {
            Кадр_пропуска(delta);
            return;
        }
        double с = _часы.Elapsed.TotalSeconds;
        if (_построен_с < 0)
            _построен_с = с;
        if (_кончено_с is null && с - _построен_с < ВремяНазад.ЖДУТ && Рано?.Invoke() == true)
        {
            Поставить(с, с, 0);
            (_было_с, _рисовано_мс) = (с, _часы.Elapsed.TotalMilliseconds);
            return;
        }
        if (_кончено_с is null && !Согрет(с, delta))
        {
            Поставить(с, с, 0);
            (_было_с, _рисовано_мс) = (с, _часы.Elapsed.TotalMilliseconds);
            return;
        }
        _идёт = null;                           // пульс — до конца первого утра: этот кадр самый долгий
        _кончено_с ??= с;                       // и в счёт не идёт
        double после = с - _кончено_с.Value;
        Поставить(с, _кончено_с.Value, после / ВремяНазад.ДОХОДЯТ);
        double ушло = (после - ВремяНазад.ДОХОДЯТ) / ВремяНазад.УХОДИТ;
        _краска.SetShaderParameter("seen", (float)System.Math.Clamp(1 - ушло, 0, 1));
        if (ушло < 1)
            return;
        RenderingServer.CanvasItemSetVisible(_лист, false);
        _часы.Stop();
        SetProcess(false);
    }

    /// <summary>Огляделся ли прогрев и пошли ли кадры ровно: первые кадры мира — самые долгие, и глазам они ни к чему.</summary>
    private bool Согрет(double с, double delta)
    {
        if (_прогрет_с < 0)
        {
            if (_прогрев is null && Глаза?.Invoke() is { } глаза && IsInstanceValid(глаза) && глаза.IsInsideTree() && !GetTree().Paused)
            {
                Впрок?.Invoke();
                _прогрев = new Прогрев(глаза);
                GetTree().Paused = true;
            }
            if (_прогрев?.Кадр() == true)
                return false;
            if (_прогрев is not null)
                GetTree().Paused = false;
            _прогрев = null;
            _прогрет_с = с;
            if (Пути.Песочница)
                GD.Print($"[загрузка] прогрев {(с - _построен_с) * 1000:0} мс");
            return false;
        }
        _ровных = delta < РОВНЫЙ_С ? _ровных + 1 : 0;
        return _ровных >= РОВНЫХ || с - _прогрет_с > ЖДУ_РОВНЫХ;
    }

    private void Нарисовать()
    {
        double с = _часы.Elapsed.TotalSeconds;
        Поставить(с, с, 0);
        _краска.SetShaderParameter("seen", 1f);
        var корень = GetViewport();
        bool было = корень.Disable3D;
        корень.Disable3D = true;
        double до = _часы.Elapsed.TotalMilliseconds;
        RenderingServer.ForceDraw(true, System.Math.Max(0.001, с - _было_с));
        Рисовал_мс += _часы.Elapsed.TotalMilliseconds - до;
        корень.Disable3D = было;
        _было_с = с;
        Кадров++;
        Нарисовано?.Invoke(Кадров);
        _рисовано_мс = _часы.Elapsed.TotalMilliseconds;
    }

    private void Поставить(double с, double стрелки_с, double дошли)
    {
        double доля = _кончено_с is null ? ВремяНазад.Доля(_шаг, _шагов) : 1;
        _доля += (доля - _доля) * (1 - System.Math.Exp(-7 * System.Math.Max(0, с - _было_с)));
        if (_кончено_с is not null)
            _было_с = с;
        var (ч, м) = ВремяНазад.Стрелки(ВремяНазад.Минуты(ВремяНазад.Тик(стрелки_с), _назад), _назад, дошли);
        _краска.SetShaderParameter("t", (float)ВремяНазад.Тик(с));
        _краска.SetShaderParameter("hours", (float)ч);
        _краска.SetShaderParameter("mins", (float)м);
        _краска.SetShaderParameter("drift", (float)ВремяНазад.Сугроб(_доля, _назад));
    }

    // имена в шейдере — латиницей: движок других не понимает
    private const string КОД = @"
shader_type canvas_item;
render_mode unshaded;
uniform float t = 0.0;
uniform float wide = 1.78;
uniform float back = 1.0;
uniform float hours = 0.58;
uniform float mins = 0.0;
uniform float drift = 1.0;
uniform float seen = 1.0;

const vec3 INK = vec3(0.075, 0.07, 0.075);
const vec3 PAPER = vec3(0.90, 0.865, 0.765);
const vec3 SNOW = vec3(0.80, 0.845, 0.875);

float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y);
}
// штрих от центра: угол — доля оборота от двенадцати, len — длина, w — толщина у основания
float hand(vec2 p, float turn, float len, float tail, float w) {
	float a = turn * TAU;
	vec2 d = vec2(sin(a), -cos(a));
	float u = dot(p, d), v = abs(dot(p, vec2(-d.y, d.x)));
	float at = clamp((u + tail) / (len + tail), 0.0, 1.0);
	return step(-tail, u) * step(u, len) * step(v, w * mix(1.0, 0.35, at));
}
float flakes(vec2 p, float size, float speed, float seed, float len) {
	float way = mix(1.0, -1.0, back);
	p = vec2(p.x + p.y * 0.35 * way, p.y - way * t * speed);
	p.x += t * speed * 0.55;
	vec2 c = p / vec2(size, size * 2.2);
	vec2 id = floor(c);
	vec2 f = fract(c) - 0.5 - (vec2(h(id + seed), h(id + seed + 7.3)) - 0.5) * 0.6;
	f.x -= f.y * 0.18;
	float r = 0.035 + 0.055 * h(id + seed + 3.1);
	float rough = 1.0 + (n(p * 90.0) - 0.5) * 0.5;         // мазок, а не плашка
	return step(0.62, h(id + seed + 11.0)) * step(length(vec2(f.x / r, f.y / (r * len))) * rough, 1.0);
}
void fragment() {
	vec2 p = (UV - 0.5) * vec2(wide, 1.0);
	float beat = floor(t * 8.0);                       // линия живая: рисунок переснимают восемь раз в секунду
	float shake = (n(p * 26.0 + beat * 5.7) - 0.5) * 0.0045;
	vec2 c = p - vec2(0.0, -0.045);
	float r = length(c) + shake;
	const float R = 0.215;

	// ночь за ходиками: свет от циферблата, дальше — штриховка в чёрное
	float glow = clamp(1.0 - (r - R) / 0.62, 0.0, 1.0);
	float hatch = step(0.5, fract((p.x + p.y) * 46.0 + shake * 60.0));
	vec3 col = mix(vec3(0.035, 0.038, 0.05), vec3(0.115, 0.125, 0.155), glow * glow);
	col = mix(col, INK * 0.5, hatch * step(glow, 0.62) * 0.75);
	col = mix(col, SNOW * 0.42, flakes(p, 0.050, 0.55, 1.0, 2.4));
	col = mix(col, SNOW * 0.62, flakes(p, 0.080, 0.85, 5.0, 2.8));

	// ходики
	float rim = step(r, R + 0.034);
	col = mix(col, INK, step(r, R + 0.044));
	col = mix(col, mix(vec3(0.42, 0.13, 0.09), vec3(0.62, 0.22, 0.14), step(c.x + c.y, -0.05)), rim);
	col = mix(col, INK, step(r, R + 0.008));
	vec3 face = PAPER;
	float shade = smoothstep(0.02, 0.26, (c.x + c.y) * 0.7);
	face = mix(face, PAPER * 0.80, step(0.55 - shade * 0.42, fract((c.x - c.y) * 60.0 + shake * 80.0)) * step(0.12, shade));
	float a = atan(c.x, -c.y) / TAU;
	float five = abs(fract(a * 12.0 + 0.5) - 0.5) / 12.0 * TAU * r;
	float one = abs(fract(a * 60.0 + 0.5) - 0.5) / 60.0 * TAU * r;
	float quarter = step(abs(fract(a * 4.0 + 0.5) - 0.5), 0.06);
	face = mix(face, INK, step(five, mix(0.0032, 0.0062, quarter)) * step(R - mix(0.034, 0.05, quarter), r) * step(r, R - 0.010));
	face = mix(face, INK, step(one, 0.0011) * step(R - 0.020, r) * step(r, R - 0.010));
	vec2 cs = c + shake;
	face = mix(face, INK, hand(cs, hours, 0.118, 0.026, 0.0105));
	face = mix(face, INK, hand(cs, mins, 0.176, 0.034, 0.0072));
	face = mix(face, INK, step(r, 0.0165));
	face = mix(face, vec3(0.62, 0.22, 0.14), step(r, 0.0085));
	col = mix(col, face, step(r, R - 0.004));

	// сугроб — он же полоска загрузки
	float top = mix(0.50, -0.02, drift) - 0.030 * (n(vec2(p.x * 3.1 + 2.0, drift * 2.0)) - 0.5)
	          - 0.012 * n(vec2(p.x * 11.0, 4.0)) + abs(p.x) * 0.05 + shake;
	float deep = p.y - top;
	vec3 heap = mix(SNOW, SNOW * vec3(0.74, 0.79, 0.86), step(0.62, fract((p.x * 0.7 + p.y) * 34.0 + shake * 60.0)) * step(0.52, n(vec2(p.x * 5.0 + p.y * 9.0, p.y * 3.0 + 7.0)) + deep * 0.5) * smoothstep(0.03, 0.12, deep));
	heap = mix(heap, vec3(0.93, 0.95, 0.96), step(deep, 0.016));
	col = mix(col, INK, step(-0.007, deep));
	col = mix(col, heap, step(0.0, deep));

	// и снег перед стеклом
	col = mix(col, vec3(0.90, 0.93, 0.95), flakes(p + 3.0, 0.125, 1.35, 9.0, 3.2));
	COLOR = vec4(col, seen);
}
";
}
