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
            отчёт.Append($"{н.имя} | {н.пер:0} ({с.пер:0}) {н.кость} @{н.когда:0.00} | {н.клип:0} | {н.б_пер:0.00} ({с.б_пер:0.00}) @{н.б_когда:0.00} | {н.б_клип:0.00}\n");
        }
        отчёт.Append("смена клипов:\n").Append(смены);
        return отчёт.ToString();
    }

    private sealed record ЗамерОтрезка(string имя, float пер, string кость, float клип, float б_пер, float б_клип,
                                       double когда = 0, double б_когда = 0);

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
        double след_с = -1, след_до = -1;
        foreach (string ч in последовательность.Split(';'))
            if (ч.StartsWith("след=", System.StringComparison.Ordinal) && ч[5..].Split('-') is { Length: 2 } сд)
            {
                след_с = double.Parse(сд[0], System.Globalization.CultureInfo.InvariantCulture);
                след_до = double.Parse(сд[1], System.Globalization.CultureInfo.InvariantCulture);
            }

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
            if (!старое && t >= след_с && t <= след_до)
            {
                var лб = ск.GetBoneGlobalPose(бёдра).Origin;
                ход.Append($"    след {t:0.000}: бёдра {лб.X:0.000} {лб.Y:0.000} {лб.Z:0.000} v {vб:0.00} {п.CurrentAnimation}@{п.CurrentAnimationPosition:0.000}\n");
            }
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
            double когда = 0, б_когда = 0;   // когда рывок (прошлого кадра)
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
                    if (р > пер) { пер = р; к_пер = кость; когда = t - dt; }
                    if (бр > б_пер) { б_пер = бр; б_когда = t - dt; }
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
            итог.Add(new ЗамерОтрезка($"{д}{(раз ? "!" : "")}", пер, к_пер, клип, б_пер, б_клип, когда, б_когда));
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

    /// <summary>Проба (только песочница, Э6): где в разовом клипе касание —
    /// у каждой кисти и стопы миг, когда она дальше всего от бёдер по полу
    /// («дотянулся»), и миг, когда ниже всего («опустил»). Клип играется
    /// покадрово (1/60 с) на пробной фигуре вне мира, как у `Проба_анимации`. Звук и дело ставятся по этим мигам.</summary>
    public string Проба_касание(string клипы)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (Люди.Собрать(Люди.Цвета_соседа("проба", Colors.Gray, Colors.Bisque)) is not { } модель)
            return "нет модели";
        var корень = new Node3D { Name = "проба_касание", Position = new Vector3(0, -200, 0) };
        AddChild(корень);
        корень.AddChild(модель.корень);
        var п = модель.проигрыватель;
        п.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        var ск = модель.скелет;
        int бёдра = ск.FindBone("mixamorig_Hips");
        var кости = new[] { "RightHand", "LeftHand", "RightFoot", "LeftFoot" };
        var итог = new List<string>();
        foreach (string клип in клипы.Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries))
        {
            if (!п.HasAnimation(клип))
            {
                итог.Add($"{клип}: нет");
                continue;
            }
            double длина = п.GetAnimation(клип).Length;
            п.Play(клип, 0);
            var дальше = new double[кости.Length];
            var дальше_м = new float[кости.Length];
            var ниже = new double[кости.Length];
            var ниже_м = new float[кости.Length];
            System.Array.Fill(ниже_м, float.MaxValue);
            for (double t = 0; t <= длина + 1e-6; t += 1.0 / 60)
            {
                п.Seek(t, true);
                var б = ск.GetBoneGlobalPose(бёдра).Origin;
                for (int k = 0; k < кости.Length; k++)
                {
                    int i = ск.FindBone("mixamorig_" + кости[k]);
                    if (i < 0)
                        continue;
                    var к = ск.GetBoneGlobalPose(i).Origin;
                    float по_полу = new Vector2(к.X - б.X, к.Z - б.Z).Length();
                    if (по_полу > дальше_м[k])
                        (дальше[k], дальше_м[k]) = (t, по_полу);
                    if (к.Y < ниже_м[k])
                        (ниже[k], ниже_м[k]) = (t, к.Y);
                }
            }
            // где бёдра и кисти в начале, в середине и в конце (от бёдер покоя в начале)
            string Поза(double t)
            {
                п.Seek(t, true);
                var б = ск.GetBoneGlobalPose(бёдра).Origin;
                var л = ск.GetBoneGlobalPose(ск.FindBone("mixamorig_LeftHand")).Origin - б;
                var пр = ск.GetBoneGlobalPose(ск.FindBone("mixamorig_RightHand")).Origin - б;
                return $"б({б.X:0.00} {б.Y:0.00} {б.Z:0.00}) Л({л.X:0.00} {л.Y:0.00} {л.Z:0.00}) П({пр.X:0.00} {пр.Y:0.00} {пр.Z:0.00})";
            }
            итог.Add($"{клип} поза 0: {Поза(0)}; 0.3: {Поза(System.Math.Min(0.3, длина))}; конец: {Поза(длина)}");
            итог.Add($"{клип} {длина:0.00} с: " + string.Join(", ", кости.Select((к, k) =>
                $"{к} дальше {дальше[k]:0.00} ({дальше_м[k]:0.00} м) ниже {ниже[k]:0.00} ({ниже_м[k]:0.00})")));
        }
        корень.QueueFree();
        return string.Join(" | ", итог);
    }

    /// <summary>Проба (только песочница, Э6): кто в <paramref name="радиус"/> м
    /// от героя (или под узлом мира <paramref name="узел"/>, если он задан) —
    /// клип, занят ли делом, что звучит у его двери (звонок или стук).</summary>
    public string Проба_клипы(float радиус, string узел)
    {
        if (!Пути.Песочница)
            return "не песочница";
        IEnumerable<Сосед3D> кто = узел.Length > 0
            ? (_мир.FindChild(узел, true, false) as Node)?.FindChildren("*", "", true, false).OfType<Сосед3D>()
              ?? Enumerable.Empty<Сосед3D>()
            : _мир.Все_фигуры
                .Where(ф => ф.Visible && ф.GlobalPosition.DistanceTo(_герой.GlobalPosition) < радиус);
        var звонок = Звуки.Взять("звонок");
        var стук = Звуки.Взять("стук_дерево");
        var итог = кто.Select(ф =>
        {
            string звук = ф.GetNodeOrNull<AudioStreamPlayer3D>("стук") is { Playing: true } з
                ? з.Stream == звонок ? " звонит" : з.Stream == стук ? " стучит" : " звук" : "";
            return $"{ф.Name} {ф.аниматор?.Клип_имя ?? "—"}{(ф.Делает ? " делает" : "")}{звук}";
        }).ToList();
        return итог.Count == 0 ? "никого" : string.Join("; ", итог);
    }

    /// <summary>Проба (только песочница, Э6): кость <paramref name="кость"/>
    /// в клипе от <paramref name="с"/> до <paramref name="до"/> с шагом 1/30 с —
    /// поворот (углы YXZ, °) и место от бёдер: где в клипе рывок.</summary>
    public string Проба_кадры(string клип, string кость, double с, double до, double шаг)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (Люди.Собрать(Люди.Цвета_соседа("проба", Colors.Gray, Colors.Bisque)) is not { } модель)
            return "нет модели";
        var корень = new Node3D { Name = "проба_кадры", Position = new Vector3(0, -200, 0) };
        AddChild(корень);
        корень.AddChild(модель.корень);
        var п = модель.проигрыватель;
        п.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        var ск = модель.скелет;
        int к = ск.FindBone("mixamorig_" + кость), б = ск.FindBone("mixamorig_Hips");
        if (!п.HasAnimation(клип) || к < 0)
        {
            корень.QueueFree();
            return "нет клипа или кости";
        }
        п.Play(клип, 0);
        var итог = new List<string>();
        if (до <= 0)
            до = п.GetAnimation(клип).Length;
        итог.Add($"длина {п.GetAnimation(клип).Length:0.00}");
        for (double t = с; t <= до + 1e-6; t += шаг > 0 ? шаг : 1.0 / 30)
        {
            п.Seek(t, true);
            var гп = ск.GetBoneGlobalPose(к);
            var у = гп.Basis.GetEuler(EulerOrder.Yxz) * (180f / Mathf.Pi);
            var м = к == б ? гп.Origin : гп.Origin - ск.GetBoneGlobalPose(б).Origin;
            итог.Add($"{t:0.00}: {у.X:0} {у.Y:0} {у.Z:0} / {м.X:0.00} {м.Y:0.00} {м.Z:0.00}");
        }
        корень.QueueFree();
        return string.Join("; ", итог);
    }

    /// <summary>Проба (только песочница, Э6): дорожки клипов — сколько
    /// поворотов, мест и масштабов и у каких костей места; смешивает ли
    /// проигрыватель детерминированно. Дорожка, которой у следующего клипа
    /// нет, при недетерминированном смешении держит кость, пока старый клип
    /// в смешении, и бросает её в покой, когда он ушёл.</summary>
    public string Проба_дорожки(string клипы)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (Люди.Собрать(Люди.Цвета_соседа("проба", Colors.Gray, Colors.Bisque)) is not { } модель)
            return "нет модели";
        var п = модель.проигрыватель;
        var итог = new List<string> { $"детерминированно: {п.Deterministic}" };
        foreach (string клип in клипы.Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries))
        {
            if (п.GetAnimation(клип) is not { } а)
            {
                итог.Add($"{клип}: нет");
                continue;
            }
            int пов = 0, мест = 0, масш = 0, прочих = 0;
            var места = new List<string>();
            for (int i = 0; i < а.GetTrackCount(); i++)
            {
                switch (а.TrackGetType(i))
                {
                    case Animation.TrackType.Rotation3D: пов++; break;
                    case Animation.TrackType.Position3D:
                        мест++;
                        места.Add(а.TrackGetPath(i).GetConcatenatedSubNames().Replace("mixamorig_", ""));
                        break;
                    case Animation.TrackType.Scale3D: масш++; break;
                    default: прочих++; break;
                }
            }
            итог.Add($"{клип}: повороты {пов}, места {мест} ({string.Join(",", места)}), масштабы {масш}, прочие {прочих}");
        }
        модель.корень.QueueFree();
        return string.Join(" | ", итог);
    }

    /// <summary>Проба (только песочница, Э6): где в файле клипа
    /// <paramref name="файл"/> между <paramref name="с"/> и <paramref name="до"/>
    /// петля длиной не меньше <paramref name="мин"/> сходится лучше всего —
    /// пары точек через 0.05 с с наименьшим расхождением поворотов основных
    /// костей (без пальцев), и бёдра. Петля, сведённая на 75°, дёргает руку
    /// на каждом круге.</summary>
    public string Проба_петля(string файл, double с, double до, double мин)
    {
        if (!Пути.Песочница)
            return "не песочница";
        string путь = $"{Люди.КЛИПЫ}/{файл}.fbx";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь) is not { } сцена)
            return "нет файла";
        var узел = сцена.Instantiate<Node3D>();
        var игрок = узел.FindChildren("*", "AnimationPlayer", true, false).Cast<AnimationPlayer>().FirstOrDefault();
        if (игрок?.GetAnimation(игрок.GetAnimationList()[0]) is not { } клип)
        {
            узел.Free();
            return "нет клипа";
        }
        var пов = new List<int>();
        int бёдра = -1;
        for (int т = 0; т < клип.GetTrackCount(); т++)
        {
            string кость = клип.TrackGetPath(т).GetConcatenatedSubNames();
            if (клип.TrackGetType(т) == Animation.TrackType.Rotation3D && Основная(кость))
                пов.Add(т);
            else if (клип.TrackGetType(т) == Animation.TrackType.Position3D && кость.EndsWith("Hips", System.StringComparison.Ordinal))
                бёдра = т;
        }
        const double ШАГ = 0.05;
        var t = new List<double>();
        for (double x = с; x <= до + 1e-6; x += ШАГ)
            t.Add(x);
        var q = t.Select(x => пов.Select(т => клип.RotationTrackInterpolate(т, x).Normalized()).ToArray()).ToArray();
        var лучшие = new List<(double а, double б, float угол, string кость, float бёдра)>();
        for (int i = 0; i < t.Count; i++)
            for (int j = i + 1; j < t.Count; j++)
            {
                if (t[j] - t[i] < мин)
                    continue;
                float худший = 0;
                int какая = 0;
                for (int k = 0; k < пов.Count; k++)
                {
                    float у = Mathf.RadToDeg(q[i][k].AngleTo(q[j][k]));
                    if (у > худший)
                        (худший, какая) = (у, k);
                }
                float сдв = бёдра >= 0 ? клип.PositionTrackInterpolate(бёдра, t[i]).DistanceTo(клип.PositionTrackInterpolate(бёдра, t[j])) : 0;
                лучшие.Add((t[i], t[j], худший, клип.TrackGetPath(пов[какая]).GetConcatenatedSubNames().Replace("mixamorig_", "").Replace("mixamorig:", ""), сдв));
            }
        // как есть: от с до до
        float как_есть = 0;
        for (int k = 0; k < пов.Count; k++)
            как_есть = Mathf.Max(как_есть, Mathf.RadToDeg(q[0][k].AngleTo(q[^1][k])));
        узел.Free();
        var топ = лучшие.OrderBy(л => л.угол).Take(8)
            .Select(л => $"{л.а:0.00}–{л.б:0.00} ({л.б - л.а:0.0} с): {л.угол:0.0}° {л.кость}, бёдра {л.бёдра:0.000}");
        return $"длина {клип.Length:0.00}; {с}–{до} как есть: {как_есть:0.0}°; лучшие: " + string.Join("; ", топ);
    }

    private static Vector3? Бёдра_фигуры(Сосед3D ф)
    {
        if (ф.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault() is not { } ск)
            return null;
        int i = ск.FindBone("mixamorig_Hips");
        return i < 0 ? null : ск.GlobalTransform * ск.GetBoneGlobalPose(i).Origin;
    }
}
