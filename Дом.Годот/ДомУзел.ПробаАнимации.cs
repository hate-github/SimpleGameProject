// Проба анимаций (ночь 10.12, только песочница): фигура соседа вне мира,
// проигрыватель вручную с шагом 1/60 с — последовательность движений
// и рывки числом. Рывок — не скорость (рука в ударе быстрая и так), а скачок
// на один кадр: угловая скорость основной кости (без пальцев) против средней
// у соседних кадров, °/с; у бёдер — то же по сдвигу, м/с. В окне перехода
// (0.6 с после смены) рывок не должен быть больше, чем внутри самих клипов.
// Та же последовательность «по-старому» (одно смешение 0.2 с на всё, разовое
// обрывается на 0.35 с) — для сравнения.
// Вызов из пробы MCP: `Дом.call("Проба_анимации", "")` — своя последовательность
// по умолчанию; или «Имя[(ассет)]:секунд[@м/с]» — состояние, «Имя[(ассет)]!» —
// разовое, через «;».

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ДомУзел
{
    public const string ПРОБА_АНИМАЦИЙ =
        "Idle:2;Walk:3@1.4;Run:2@2.6;Walk:1.5@1.4;Walk(Stairs):2@1.2;Walk:1@1.4;Walk(Back):2@1.0;"
        + "Idle:1.5;Talk:14;Argue:3;Idle:1;Wave!;Greet!;Ring!;Interact!;Pick!;Place!;Push!;Kick!;"
        + "Idle(Old):3;Sad:3;Sit:5;Sit(Talk):4;Walk:3@1.4;Injured:4@0.9;Idle:2;"
        + "Talk:2;Attack(Axe):2;Idle:1;Wave!;Attack:1.5;Idle:1";

    /// <summary>Основные кости: пальцы рук и ног дёргаются быстро и сами по себе.</summary>
    private static bool Основная(string кость)
        => !кость.Contains("Hand", System.StringComparison.Ordinal) || кость.EndsWith("Hand", System.StringComparison.Ordinal)
           ? !кость.Contains("Toe", System.StringComparison.Ordinal) && !кость.Contains("_end", System.StringComparison.Ordinal)
             && !кость.Contains("HeadTop", System.StringComparison.Ordinal)
           : false;

    /// <summary>Проба: сыграть последовательность на фигуре вне мира и вернуть замер.</summary>
    public string Проба_анимации(string последовательность)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (string.IsNullOrEmpty(последовательность))
            последовательность = ПРОБА_АНИМАЦИЙ;
        var новое = Прогнать(последовательность, старое: false, out string смены);
        var старое = Прогнать(последовательность, старое: true, out _);
        var отчёт = new System.Text.StringBuilder();
        отчёт.Append("клипы: ");
        foreach (var к in Анимации.ЛЮДИ)
        {
            отчёт.Append(к.клип);
            if (Люди.Шаг.TryGetValue(к.клип, out float шаг))
                отчёт.Append($" шаг {шаг:0.00}м/с контакт {Люди.Контакт.GetValueOrDefault(к.клип):0.00}");
            if (Люди.Стык.TryGetValue(к.клип, out float стык) && стык > 2f)
                отчёт.Append($" стык {стык:0.0}° сведён");
            if (Люди.Поза_сдвиг.TryGetValue(к.клип, out var сдвиг))
                отчёт.Append($" сдвиг {сдвиг.X:0.00},{сдвиг.Z:0.00}");
            отчёт.Append("; ");
        }
        отчёт.Append($"\nсидя бёдра от стоя: {Люди.Сидя_бёдра.X:0.00} {Люди.Сидя_бёдра.Y:0.00} {Люди.Сидя_бёдра.Z:0.00}\n");
        if (новое is null || старое is null)
            return отчёт + "модели нет";
        отчёт.Append("движение | рывок на переходе сейчас (было) °/с, кость | внутри клипа | бёдра на переходе сейчас (было) м/с | внутри\n");
        for (int i = 0; i < новое.Count; i++)
        {
            var н = новое[i];
            var с = старое[i];
            отчёт.Append($"{н.имя} | {н.пер:0} ({с.пер:0}) {н.кость} | {н.клип:0} | {н.б_пер:0.00} ({с.б_пер:0.00}) | {н.б_клип:0.00}\n");
        }
        отчёт.Append("смена клипов:\n").Append(смены);
        return отчёт.ToString();
    }

    private sealed record ЗамерОтрезка(string имя, float пер, string кость, float клип, float б_пер, float б_клип);

    private List<ЗамерОтрезка>? Прогнать(string последовательность, bool старое, out string смены)
    {
        смены = "";
        if (Люди.Собрать(Люди.Цвета_соседа("проба", Colors.Gray, Colors.Bisque)) is not { } модель)
            return null;
        var корень = new Node3D { Name = старое ? "проба_старое" : "проба_новое", Position = new Vector3(0, -200, 0) };
        AddChild(корень);
        корень.AddChild(модель.корень);
        var п = модель.проигрыватель;
        п.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        var а = new Аниматор
        {
            Проигрыватель = п, Шаг_клипа = Люди.Шаг, Контакт_клипа = Люди.Контакт, Кто = "аркадий",
        };
        var ск = модель.скелет;
        int бёдра = ск.FindBone("mixamorig_Hips");
        var кости = Enumerable.Range(0, ск.GetBoneCount()).Where(b => Основная(ск.GetBoneName(b))).ToArray();
        const double dt = 1.0 / 60;
        // «по-старому»: одно смешение на всё, разовое — 0.35 с, все клипы петлёй
        string? Старый_клип(Движение д)
            => Анимации.Клипы(д).FirstOrDefault(и => п.HasAnimation(и)) ?? (п.HasAnimation("Idle") ? "Idle" : null);
        // библиотека клипов одна на всех: режимы вернуть после прогона
        var режимы = new Dictionary<string, Animation.LoopModeEnum>(System.StringComparer.Ordinal);
        if (старое)
        {
            foreach (var к in Анимации.ЛЮДИ)
                if (п.GetAnimation(к.клип) is { } клип)
                {
                    режимы[к.клип] = клип.LoopMode;
                    клип.LoopMode = Animation.LoopModeEnum.Linear;
                }
            п.Play("Idle", 0);
        }
        else
            а._Ready();
        var повороты = new Quaternion[кости.Length];
        var ω_было = new float[кости.Length];
        var ω_ещё = new float[кости.Length];
        Vector3 б_было = default, б_ещё = default;
        float vб_было = 0;
        int кадр = 0;
        string? клип_был = null;
        var ход = new System.Text.StringBuilder();
        double t = 0;
        Движение состояние = new(Анимация.Idle);
        double старое_разово = -1;

        // кадр: проиграть и вернуть рывок предыдущего кадра (нужен следующий, чтобы сравнить)
        (float рывок, string кость, float б_рывок) Кадр(float м_в_с)
        {
            if (старое)
            {
                if (старое_разово >= 0 && t - старое_разово >= 0.35)
                {
                    старое_разово = -1;
                    if (Старый_клип(состояние) is { } с)
                        п.Play(с, 0.2);
                }
                if (м_в_с > 0 && п.CurrentAnimation is { Length: > 0 } ca && Люди.Шаг.TryGetValue(ca, out float свой) && свой > 0.01f)
                    п.SpeedScale = Mathf.Clamp(м_в_с / свой, 0.33f, 1.5f);
                else if (старое_разово < 0)
                    п.SpeedScale = 1f;
            }
            else
            {
                if (м_в_с > 0)
                    а.Скорость(м_в_с);
                а._Process(dt);
            }
            п.Advance(dt);
            t += dt;
            float рывок = 0;
            string кость = "";
            for (int i = 0; i < кости.Length; i++)
            {
                var q = ск.GetBoneGlobalPose(кости[i]).Basis.GetRotationQuaternion().Normalized();
                float ω = кадр == 0 ? 0 : Mathf.RadToDeg(повороты[i].AngleTo(q)) / (float)dt;
                // рывок прошлого кадра: его скорость против соседей с обеих сторон
                if (кадр >= 2)
                {
                    float р = ω_было[i] - 0.5f * (ω_ещё[i] + ω);
                    if (р > рывок)
                    {
                        рывок = р;
                        кость = ск.GetBoneName(кости[i]).Replace("mixamorig_", "");
                    }
                }
                ω_ещё[i] = ω_было[i];
                ω_было[i] = ω;
                повороты[i] = q;
            }
            var гб = (ск.GlobalTransform * ск.GetBoneGlobalPose(бёдра)).Origin;
            float vб = кадр == 0 ? 0 : гб.DistanceTo(б_было) / (float)dt;
            float б_рывок = кадр >= 2 ? vб_было - 0.5f * (б_ещё.DistanceTo(б_было) / (float)dt + vб) : 0;
            б_ещё = б_было;
            б_было = гб;
            vб_было = vб;
            кадр++;
            string? сейчас = старое ? п.CurrentAnimation : а.Клип_имя;
            if (сейчас != клип_был)
            {
                ход.Append($"  {t:0.00}с → {сейчас}\n");
                клип_был = сейчас;
            }
            return (рывок, кость, б_рывок);
        }

        var итог = new List<ЗамерОтрезка>();
        for (int i = 0; i < 30; i++)
            Кадр(0);
        foreach (string часть in последовательность.Split(';', System.StringSplitOptions.RemoveEmptyEntries))
        {
            bool раз = часть.EndsWith('!');
            string тело = раз ? часть[..^1] : часть;
            float секунд = 0, скорость = 0;
            if (!раз)
            {
                var кс = тело.Split(':');
                тело = кс[0];
                var сс = кс.Length > 1 ? кс[1].Split('@') : new[] { "2" };
                секунд = float.Parse(сс[0], System.Globalization.CultureInfo.InvariantCulture);
                if (сс.Length > 1)
                    скорость = float.Parse(сс[1], System.Globalization.CultureInfo.InvariantCulture);
            }
            string? ассет = null;
            int скобка = тело.IndexOf('(');
            if (скобка > 0)
            {
                ассет = тело[(скобка + 1)..^1];
                тело = тело[..скобка];
            }
            if (!System.Enum.TryParse<Анимация>(тело, out var что))
                continue;
            var д = new Движение(что, ассет);
            if (старое)
            {
                if (раз)
                    старое_разово = t;
                else
                    состояние = д;
                if (Старый_клип(д) is { } с)
                    п.Play(с, 0.2);
            }
            else if (раз)
                а.Разово(д);
            else
                а.Играть(д);
            float пер = 0, клип = 0, б_пер = 0, б_клип = 0;
            string к_пер = "";
            // разовое: окно перехода — и вход, и выход (до 0.6 с после конца)
            int кадров = раз ? 60 * 6 : (int)(секунд * 60);
            int конец = -1;
            for (int i = 0; i < кадров; i++)
            {
                var (р, кость, бр) = Кадр(скорость);
                bool окно = i < 36 || конец >= 0 && i - конец < 36;
                if (окно)
                {
                    if (р > пер) { пер = р; к_пер = кость; }
                    б_пер = Mathf.Max(б_пер, бр);
                }
                else
                {
                    клип = Mathf.Max(клип, р);
                    б_клип = Mathf.Max(б_клип, бр);
                }
                if (раз && конец < 0 && i > 1
                    && (старое ? старое_разово < 0 : а.сейчас != д))
                    конец = i;
                if (раз && конец >= 0 && i - конец >= 36)
                    break;
            }
            итог.Add(new ЗамерОтрезка($"{д}{(раз ? "!" : "")}", пер, к_пер, клип, б_пер, б_клип));
        }
        смены = ход.ToString();
        foreach (var (имя, режим) in режимы)
            п.GetAnimation(имя).LoopMode = режим;
        корень.QueueFree();
        return итог;
    }

    /// <summary>Проба (только песочница): что играет каждая фигура мира — клип,
    /// поза, идёт ли; ближние к герою первыми.</summary>
    public string Проба_клипы()
    {
        if (!Пути.Песочница)
            return "не песочница";
        var все = _мир.Все_фигуры.Where(ф => ф.Visible)
            .OrderBy(ф => ф.GlobalPosition.DistanceTo(_герой.GlobalPosition)).Take(6);
        return string.Join("; ", все.Select(ф =>
            $"{ф.id} {ф.GlobalPosition.DistanceTo(_герой.GlobalPosition):0.0}м {ф.аниматор?.Клип_имя ?? "—"}"
            + $"{(ф.идёт ? " идёт" : "")}{(Сосед3D.Старые.Contains(ф.id) ? " старый" : "")}"));
    }

    /// <summary>Проба (только песочница): кивнуть соседу под рукой колесом
    /// («поздороваться» — `Поздороваться_на_ходу`).</summary>
    public string Проба_поздороваться()
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (_герой.Перед_соседом is not string id)
            return "никого под рукой";
        Поздороваться_на_ходу(id);
        return $"кивнул {id}; на ходу: {_на_ходу?.Text ?? ""}";
    }

    /// <summary>Проба (только песочница): небо — на первый час от
    /// <paramref name="с_часа"/>, когда у скамейки двора кто-то есть
    /// (`ПрологБыт.СКАМЕЙКА`).</summary>
    public string Проба_пролог_скамейка(double с_часа)
    {
        if (!Пути.Песочница || _пролог is null || _партия is null)
            return "не песочница или не пролог";
        for (double час = с_часа; час < 21.0; час += 0.02)
        {
            var у = ПрологБыт.Кто_где(_партия.прогон.h, _партия.сеанс.я, _пролог.день, час, Зерно, _магазин?.место)
                .Where(с => с.место == ПрологБыт.СКАМЕЙКА).Select(с => с.id).ToList();
            if (у.Count == 0)
                continue;
            _час_неба = час;
            return $"час {час:0.00}, у скамейки: {string.Join(", ", у)}";
        }
        return "до 21 ч у скамейки никого";
    }

    /// <summary>Проба (только песочница): встать в <paramref name="метров"/>
    /// перед первой скамейкой, лицом к ней, чуть сбоку.</summary>
    public string Проба_к_скамейке(float метров, float сбоку)
    {
        if (!Пути.Песочница || _мир.Скамейки_предметы.Count == 0)
            return "не песочница или нет скамейки";
        var где = _мир.Скамейки_предметы[0].где;
        var вперёд = (-где.Basis.Z with { Y = 0 }).Normalized();
        var вдоль = new Vector3(вперёд.Z, 0, -вперёд.X);
        var к = где.Origin + вперёд * метров + вдоль * сбоку;
        var на = (где.Origin - к) with { Y = 0 };
        float рыск = Mathf.RadToDeg(Mathf.Atan2(-на.X, -на.Z));
        return Проба_встать(к.X, к.Y + 0.1f, к.Z, рыск, -10f);
    }

    /// <summary>Проба (только песочница): кто сидит и как — клип, поза, где бёдра
    /// против сиденья: у скамейки — от её точки вперёд (сиденье — 0.06),
    /// у кассирши — от табурета; высота бёдер над полом фигуры.</summary>
    public string Проба_сидят()
    {
        if (!Пути.Песочница)
            return "не песочница";
        var итог = new List<string>();
        Transform3D? скамейка = _мир.Скамейки_предметы.Count > 0 ? _мир.Скамейки_предметы[0].где : null;
        foreach (var ф in _мир.Все_фигуры.Where(ф => ф.Visible && ф.Name.ToString().StartsWith("двор_", System.StringComparison.Ordinal)))
        {
            if (Бёдра_фигуры(ф) is not Vector3 б || скамейка is not Transform3D т)
                continue;
            var вперёд = (-т.Basis.Z with { Y = 0 }).Normalized();
            итог.Add($"{ф.id} {ф.аниматор?.Клип_имя ?? "—"} {ф.аниматор?.поза}{(ф.Сидит ? " сидит" : "")}{(ф.идёт ? " идёт" : "")}: "
                     + $"бёдра {б.Y - ф.GlobalPosition.Y:0.00} над полом, {(б - т.Origin).Dot(вперёд):0.00} вперёд от скамейки");
        }
        if (_мир.FindChild("продавщица", true, false) is Сосед3D к && Бёдра_фигуры(к) is Vector3 бк)
        {
            var табурет = _мир.FindChildren("*stool*", "Node3D", true, false).OfType<Node3D>()
                .OrderBy(н => н.GlobalPosition.DistanceTo(к.GlobalPosition)).FirstOrDefault();
            string до = табурет is null ? "табурета нет"
                : $"от табурета {((бк - табурет.GlobalPosition) with { Y = 0 }).Length():0.00} м, табурет в {к.GlobalPosition.DistanceTo(табурет.GlobalPosition):0.00} м от фигуры";
            итог.Add($"кассирша {к.аниматор?.Клип_имя ?? "—"} {к.аниматор?.поза}{(к.Сидит ? " сидит" : "")}: бёдра {бк.Y - к.GlobalPosition.Y:0.00} над полом, {до}");
        }
        return итог.Count == 0 ? "никого" : string.Join("; ", итог);
    }

    /// <summary>Проба (только песочница): встать в <paramref name="метров"/> от фигуры
    /// с именем узла <paramref name="имя"/>, под углом <paramref name="угол"/>° от её
    /// «вперёд», и смотреть ей на бёдра.</summary>
    public string Проба_к_фигуре(string имя, float метров, float угол)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (_мир.FindChild(имя, true, false) is not Сосед3D ф)
            return $"нет фигуры {имя}";
        var вперёд = (-ф.GlobalBasis.Z with { Y = 0 }).Normalized().Rotated(Vector3.Up, Mathf.DegToRad(угол));
        var к = ф.GlobalPosition + вперёд * метров;
        var цель = Бёдра_фигуры(ф) ?? ф.GlobalPosition + Vector3.Up;
        var на = цель - (к + Vector3.Up * 1.6f);
        float рыск = Mathf.RadToDeg(Mathf.Atan2(-на.X, -на.Z));
        float тангаж = Mathf.RadToDeg(Mathf.Atan2(на.Y, new Vector2(на.X, на.Z).Length()));
        return Проба_встать(к.X, к.Y + 0.1f, к.Z, рыск, тангаж);
    }

    private static Vector3? Бёдра_фигуры(Сосед3D ф)
    {
        if (ф.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault() is not { } ск)
            return null;
        int i = ск.FindBone("mixamorig_Hips");
        return i < 0 ? null : ск.GlobalTransform * ск.GetBoneGlobalPose(i).Origin;
    }
}
