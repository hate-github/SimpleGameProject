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
    /// <summary>Проба (только песочница, утро 10.12): где стоящая (нижняя) стопа
    /// шага <paramref name="клип"/> по доле круга против её места в стойке
    /// <paramref name="стойка"/> — в какой доле вставать, чтобы смешение
    /// в стойку не тащило её по полу (м, по горизонтали).</summary>
    public string Проба_стойка(string клип, string стойка)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (Люди.Собрать(Люди.Цвета_соседа("проба", Colors.Gray, Colors.Bisque)) is not { } модель)
            return "нет модели";
        var корень = new Node3D { Name = "проба_стойка", Position = new Vector3(0, -200, 0) };
        AddChild(корень);
        корень.AddChild(модель.корень);
        var п = модель.проигрыватель;
        п.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        var ск = модель.скелет;
        int л = ск.FindBone("mixamorig_LeftFoot"), пр = ск.FindBone("mixamorig_RightFoot");
        if (!п.HasAnimation(клип) || !п.HasAnimation(стойка) || л < 0 || пр < 0
            || !Люди.Контакт.TryGetValue(клип, out float к))
        {
            корень.QueueFree();
            return "нет клипа, стойки, стоп или контакта";
        }
        Vector3 Где(int кость) => ск.GlobalTransform * ск.GetBoneGlobalPose(кость).Origin;
        // стойка: средние места стоп по четырём мигам петли
        п.Play(стойка, 0);
        double дс = п.GetAnimation(стойка).Length;
        Vector3 сл = default, сп = default;
        for (int i = 0; i < 4; i++)
        {
            п.Seek(дс * i / 4, true);
            сл += Где(л) / 4;
            сп += Где(пр) / 4;
        }
        п.Play(клип, 0);
        double длина = п.GetAnimation(клип).Length;
        var итог = new List<string>
        {
            FormattableString.Invariant($"стойка: л {сл.X:0.00} {сл.Z:0.00}, п {сп.X:0.00} {сп.Z:0.00}; контакт {к:0.000}, длина {длина:0.00}"),
        };
        for (int i = 0; i < 50; i++)
        {
            double доля = i / 50.0;
            п.Seek(Анимации.Время_доли(доля, к, длина), true);
            var а = Где(л);
            var б = Где(пр);
            bool левая = а.Y <= б.Y;
            var стоит = левая ? а : б;
            var место = левая ? сл : сп;
            var другая = левая ? б : а;
            var её_место = левая ? сп : сл;
            float едет = ((стоит - место) with { Y = 0 }).Length();
            float вторая = ((другая - её_место) with { Y = 0 }).Length();
            итог.Add(FormattableString.Invariant(
                $"{доля:0.00}: {(левая ? "л" : "п")} {едет:0.00}, вторая {вторая:0.00} (выше на {Mathf.Abs(а.Y - б.Y):0.00})"));
        }
        корень.QueueFree();
        return string.Join("; ", итог);
    }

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

    private readonly List<string> _выход_след = new();

    /// <summary>Проба (только песочница, Э7): сосед <paramref name="id"/> выходит
    /// из своей квартиры <paramref name="кв"/> к герою со спины (как шаг «подходит»),
    /// и 4 с покадрово пишется: насколько открыта створка, клип, сколько он прошёл
    /// от точки старта и насколько кисти впереди неё по взгляду — дальше
    /// 0.65 + 0.047 при закрытой створке рука прошла бы полотно. Пустой id — итог.</summary>
    public string Проба_выход(int кв, string id, string имя, int этаж)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (id.Length == 0)
            return string.Join(" | ", _выход_след);
        _выход_след.Clear();
        _мир.Подойти_со_спины(id, имя, кв, этаж, _герой.GlobalPosition, _герой.GlobalBasis.Z);
        if (_мир.Все_фигуры.FirstOrDefault(ф => ф.id == id) is not { } ф)
            return "нет фигуры";
        var ск = ф.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault();
        int пр = ск?.FindBone("mixamorig_RightHand") ?? -1, лв = ск?.FindBone("mixamorig_LeftHand") ?? -1;
        var старт = ф.GlobalPosition;
        var взгляд = (-ф.GlobalBasis.Z with { Y = 0 }).Normalized();
        double t0 = Time.GetTicksMsec() / 1000.0, был = -1;
        float рука_закрыта = -9f;
        double створка_пошла = -1, пошёл = -1, толкает = -1;
        float створка_при_шаге = -1f;
        string клип_был = "";
        void Кадр()
        {
            if (!GodotObject.IsInstanceValid(ф))
            {
                GetTree().ProcessFrame -= Кадр;
                return;
            }
            double t = Time.GetTicksMsec() / 1000.0 - t0;
            float створка = _мир.Створка_открыта(кв);
            float рука = -9f;
            if (ск is not null && пр >= 0 && лв >= 0)
                foreach (int к in new[] { пр, лв })
                    рука = Mathf.Max(рука, ((ск.GlobalTransform * ск.GetBoneGlobalPose(к).Origin) - старт).Dot(взгляд));
            float прошёл = (ф.GlobalPosition - старт).Dot(взгляд);
            string клип = ф.аниматор?.Клип_имя ?? "—";
            if (створка < 0.001f)
                рука_закрыта = Mathf.Max(рука_закрыта, рука);
            if (створка_пошла < 0 && створка >= 0.001f)
                створка_пошла = t;
            if (толкает < 0 && клип.StartsWith("Push", System.StringComparison.Ordinal))
                толкает = t;
            if (пошёл < 0 && прошёл > 0.05f)
                (пошёл, створка_при_шаге) = (t, створка);
            if (клип != клип_был || t - был >= 0.15)
            {
                _выход_след.Add(FormattableString.Invariant($"{t:0.00}: {клип} створка {створка:0.00} рука {рука:0.00} прошёл {прошёл:0.00}"));
                (клип_был, был) = (клип, t);
            }
            if (t > 4.0)
            {
                GetTree().ProcessFrame -= Кадр;
                _выход_след.Insert(0, FormattableString.Invariant(
                    $"толкает с {толкает:0.00} с, створка пошла {створка_пошла:0.00} с, шагнул {пошёл:0.00} с (створка {створка_при_шаге:0.00}), рука при закрытой — {рука_закрыта:0.00} м от старта"));
            }
        }
        GetTree().ProcessFrame += Кадр;
        return FormattableString.Invariant($"вышел {id} из кв.{кв}: старт ({старт.X:0.00} {старт.Y:0.00} {старт.Z:0.00}), взгляд ({взгляд.X:0.00} {взгляд.Z:0.00})");
    }

    // ===== рывки в живой игре (ночь 10.12, после Э7) =====

    private sealed class СледФигуры
    {
        public Skeleton3D? ск;
        public int[] кости = System.Array.Empty<int>();
        public int бёдра = -1;
        public Quaternion[] повороты = System.Array.Empty<Quaternion>();
        public float[] ω_было = System.Array.Empty<float>(), ω_ещё = System.Array.Empty<float>();
        public Vector3 б_было, б_ещё, где_было;
        public float vб_было;
        public int кадр;
        public int видел = -9;           // в каком кадре пробы видели последний раз
        public int стопа_л = -1, стопа_п = -1;
        public double стоп_до = -9;      // до какого мига мерить скольжение стоп после остановки
        public Vector3 л0, п0;           // где были стопы в миг остановки
        public float скольж;             // худшее за окно
        public string стоп_пара = "";
        public double доля = -1;         // доля круга шага в последний кадр шага
        public double доля_стоп = -1;    // она же в миг остановки
        public float остаток = -1;       // сколько пути оставалось в последний кадр
        public float угол0, поворот, сдвиг_тела;
        public Vector3 тело0;
        public string клип = "", клип_до = "";
        public double сменился = -9;
        public bool виден;
        public readonly List<(double t, string клип)> смены = new();
        // разворот на месте (ночь 11.12, Н9): стоит и поворачивается — сколько
        // проезжают по полу стопы, что стоят на земле
        public bool разв;
        public float разв_угол0, разв_путь, разв_тихо, разв_рыск = float.NaN;
        public Vector3 разв_л, разв_п;
        public bool разв_л_земля, разв_п_земля;
    }

    private readonly List<string> _рывки_итог = new();

    /// <summary>
    /// Проба (только песочница): <paramref name="секунд"/> секунд живой игры
    /// у всех фигур мира (`Мир.Все_фигуры`) покадрово — рывок основной кости
    /// и бёдер в осях скелета (тот же счёт, что `Проба_анимации`: скорость
    /// кадра против средней у соседних), клип и смена клипа; скачок фигуры
    /// в мире больше 0.6 м за кадр, пока она видна. Итог: по парам «было →
    /// стало» — сколько смен и худший рывок в 0.6 с после смены; по клипам —
    /// худший рывок внутри (дальше 0.6 с от смены); скачки; десять худших
    /// рывков на переходах. Ноль секунд — итог.
    /// </summary>
    public string Проба_рывки_мира(double секунд)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (секунд <= 0)
            return string.Join(" | ", _рывки_итог);
        _рывки_итог.Clear();
        var следы = new Dictionary<Сосед3D, СледФигуры>();
        var пары = new Dictionary<string, (int смен, float рывок, string кость, float бёдра)>(System.StringComparer.Ordinal);
        var внутри = new Dictionary<string, (float рывок, string кость, float бёдра)>(System.StringComparer.Ordinal);
        var худшие = new List<(float рывок, string что)>();
        var скачки = new List<string>();
        var скольжения = new Dictionary<string, List<float>>(System.StringComparer.Ordinal);
        var доля_скольж = new List<(float доля, float скольж)>();
        var доли_стоп = new List<float>();
        var стоп_остаток = new List<string>();
        var быстрые_тройки = new Dictionary<string, int>(System.StringComparer.Ordinal);
        Сосед3D.Замеры = (0, 0);
        var уехали = new List<string>();
        var повороты = new Dictionary<string, List<(float поворот, float тело)>>(System.StringComparer.Ordinal);
        var развороты = new List<(float угол, float путь, string клип)>();
        double t0 = Time.GetTicksMsec() / 1000.0, t_было = 0;
        int кадров = 0, быстрых = 0;
        var виденные = new HashSet<string>(System.StringComparer.Ordinal);
        void Кадр()
        {
            double t = Time.GetTicksMsec() / 1000.0 - t0;
            float dt = (float)(t - t_было);
            t_было = t;
            кадров++;
            if (dt <= 1e-4f)
                return;
            foreach (var ф in _мир.Все_фигуры)
            {
                if (!GodotObject.IsInstanceValid(ф) || ф.аниматор is null)
                    continue;
                if (!следы.TryGetValue(ф, out var с))
                {
                    с = new СледФигуры();
                    с.ск = ф.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault();
                    if (с.ск is not null)
                    {
                        var к = new List<int>();
                        for (int i = 0; i < с.ск.GetBoneCount(); i++)
                            if (Основная(с.ск.GetBoneName(i)))
                                к.Add(i);
                        с.кости = к.ToArray();
                        с.бёдра = с.ск.FindBone("mixamorig_Hips");
                        с.стопа_л = с.ск.FindBone("mixamorig_LeftFoot");
                        с.стопа_п = с.ск.FindBone("mixamorig_RightFoot");
                        с.повороты = new Quaternion[к.Count];
                        с.ω_было = new float[к.Count];
                        с.ω_ещё = new float[к.Count];
                    }
                    следы[ф] = с;
                }
                if (с.ск is null || с.бёдра < 0)
                    continue;
                // выпала из списка (ушла в `_уходят`, вернулась, передумав) — счёт
                // заново: от прежнего места это не скачок, а кадры, которых не видели
                if (с.видел != кадров - 1)
                    с.кадр = 0;
                с.видел = кадров;
                виденные.Add(ф.Name);
                bool виден = ф.IsVisibleInTree();
                string клип = ф.аниматор.Клип_имя ?? "—";
                if (клип != с.клип)
                {
                    if (с.кадр > 0)
                        (с.клип_до, с.сменился) = (с.клип, t);
                    // шаг сменился стоянием — мерить, сколько стопы проедут по полу
                    if (с.кадр > 0 && с.стопа_л >= 0 && с.стопа_п >= 0 && Шаговый(с.клип) && !Шаговый(клип))
                    {
                        if (с.доля >= 0)
                            доли_стоп.Add((float)Анимации.Доли_стойки(с.клип).Min(в => Math.Abs((с.доля - в) - Math.Round(с.доля - в))));
                        стоп_остаток.Add(FormattableString.Invariant($"{с.остаток:0.00}/{с.доля:0.00}"));
                        с.стоп_до = t + 0.6;
                        с.л0 = с.ск.GlobalTransform * с.ск.GetBoneGlobalPose(с.стопа_л).Origin;
                        с.п0 = с.ск.GlobalTransform * с.ск.GetBoneGlobalPose(с.стопа_п).Origin;
                        с.скольж = 0;
                        с.угол0 = ф.GlobalRotation.Y;
                        с.тело0 = ф.GlobalPosition;
                        с.поворот = 0;
                        с.сдвиг_тела = 0;
                        с.стоп_пара = $"{с.клип} → {клип}" + (с.остаток < 0.05f ? " (конец пути)" : " (посреди)");
                        с.доля_стоп = с.доля;
                    }
                    else if (с.стоп_до > t)
                        с.стоп_до = -9;              // снова пошёл — не остановка
                    с.клип = клип;
                    с.смены.Add((t, клип));
                    if (с.смены.Count > 5)
                        с.смены.RemoveAt(0);
                }
                // скачок фигуры в мире, пока видна
                var где = ф.GlobalPosition;
                if (с.кадр > 0 && виден && с.виден && где.DistanceTo(с.где_было) > 0.6f)
                {
                    // в кадре ли (стены не считаются): за кадром мир ставит скачком нарочно
                    var кам = GetViewport().GetCamera3D();
                    bool в_кадре = кам is not null && (кам.IsPositionInFrustum(где) || кам.IsPositionInFrustum(с.где_было));
                    скачки.Add(FormattableString.Invariant(
                        $"{ф.Name} {t:0.00}с {где.DistanceTo(с.где_было):0.00} м ({клип}) {с.где_было.X:0.0},{с.где_было.Y:0.0},{с.где_было.Z:0.0} → {где.X:0.0},{где.Y:0.0},{где.Z:0.0}; смены [{string.Join(" ", с.смены.Select(x => FormattableString.Invariant($"{x.клип}@{x.t - t:0.00}")))}]{(в_кадре ? $" В КАДРЕ, до героя {где.DistanceTo(_герой.GlobalPosition):0.0} м" : "")}"));
                }
                // разворот на месте (ночь 11.12, Н9): стоит (тело не идёт) и поворачивается
                // быстрее 0.6 рад/с — сколько проезжают по полу стопы на земле (не выше
                // другой на 2 см); кончился — поворот 0.3 с тише 0.2 рад/с или пошёл
                if (с.стопа_л >= 0 && с.стопа_п >= 0)
                {
                    float рыск = ф.GlobalRotation.Y;
                    float ω = float.IsNaN(с.разв_рыск) ? 0f : Mathf.Abs(Mathf.AngleDifference(с.разв_рыск, рыск)) / dt;
                    float v = с.кадр > 0 ? ((где - с.где_было) with { Y = 0 }).Length() / dt : 0f;
                    var л = с.ск.GlobalTransform * с.ск.GetBoneGlobalPose(с.стопа_л).Origin;
                    var пр = с.ск.GlobalTransform * с.ск.GetBoneGlobalPose(с.стопа_п).Origin;
                    float низ = Mathf.Min(л.Y, пр.Y);
                    bool л_зем = л.Y <= низ + 0.02f, п_зем = пр.Y <= низ + 0.02f;
                    bool стоит = v < 0.08f && !ф.идёт && с.кадр > 0;
                    if (!с.разв && стоит && ω > 0.6f)
                        (с.разв, с.разв_угол0, с.разв_путь, с.разв_тихо) = (true, с.разв_рыск, 0f, 0f);
                    else if (с.разв)
                    {
                        if (л_зем && с.разв_л_земля)
                            с.разв_путь += ((л - с.разв_л) with { Y = 0 }).Length();
                        if (п_зем && с.разв_п_земля)
                            с.разв_путь += ((пр - с.разв_п) with { Y = 0 }).Length();
                        с.разв_тихо = ω < 0.2f ? с.разв_тихо + dt : 0f;
                        if (!стоит || с.разв_тихо > 0.3f)
                        {
                            float угол = Mathf.Abs(Mathf.RadToDeg(Mathf.AngleDifference(с.разв_угол0, рыск)));
                            if (стоит && угол >= 30f)
                                развороты.Add((угол, с.разв_путь, клип));
                            с.разв = false;
                        }
                    }
                    (с.разв_л, с.разв_п, с.разв_л_земля, с.разв_п_земля, с.разв_рыск) = (л, пр, л_зем, п_зем, рыск);
                }
                с.где_было = где;
                с.виден = виден;
                с.доля = ф.аниматор.Доля_шага ?? с.доля;
                с.остаток = ф.Осталось_пути;
                if (с.стоп_до > -1)
                {
                    var л = с.ск.GlobalTransform * с.ск.GetBoneGlobalPose(с.стопа_л).Origin;
                    var п = с.ск.GlobalTransform * с.ск.GetBoneGlobalPose(с.стопа_п).Origin;
                    // стоящая стопа — та, что ниже в миг остановки: поднятая опускается на своё место, это шаг, а не скольжение
                    float ск = с.л0.Y <= с.п0.Y ? ((л - с.л0) with { Y = 0 }).Length() : ((п - с.п0) with { Y = 0 }).Length();
                    с.скольж = Mathf.Max(с.скольж, ск);
                    с.поворот = Mathf.Max(с.поворот, Mathf.Abs(Mathf.RadToDeg(Mathf.AngleDifference(с.угол0, ф.GlobalRotation.Y))));
                    с.сдвиг_тела = Mathf.Max(с.сдвиг_тела, ((ф.GlobalPosition - с.тело0) with { Y = 0 }).Length());
                    if (t >= с.стоп_до)
                    {
                        if (!скольжения.TryGetValue(с.стоп_пара, out var сп))
                            скольжения[с.стоп_пара] = сп = new List<float>();
                        сп.Add(с.скольж);
                        if (!повороты.TryGetValue(с.стоп_пара, out var пв))
                            повороты[с.стоп_пара] = пв = new List<(float, float)>();
                        пв.Add((с.поворот, с.сдвиг_тела));
                        if (с.стоп_пара.StartsWith("Walk → ", System.StringComparison.Ordinal)
                            && с.стоп_пара.EndsWith("(конец пути)", System.StringComparison.Ordinal) && с.доля_стоп >= 0)
                            доля_скольж.Add(((float)с.доля_стоп, с.скольж));
                        if (с.сдвиг_тела > 0.3f)
                            уехали.Add(FormattableString.Invariant(
                                $"{ф.Name} {t:0.00}с {с.стоп_пара}: тело {с.сдвиг_тела:0.00} м, клип {с.клип}, шагает {ф.идёт}, где {ф.GlobalPosition.X:0.0} {ф.GlobalPosition.Y:0.0} {ф.GlobalPosition.Z:0.0}"));
                        с.стоп_до = -9;
                    }
                }
                float рывок = 0;
                string кость = "";
                for (int i = 0; i < с.кости.Length; i++)
                {
                    var q = с.ск.GetBoneGlobalPose(с.кости[i]).Basis.GetRotationQuaternion().Normalized();
                    float ω = с.кадр == 0 ? 0 : Mathf.RadToDeg(с.повороты[i].AngleTo(q)) / dt;
                    if (с.кадр >= 2)
                    {
                        float р = с.ω_было[i] - 0.5f * (с.ω_ещё[i] + ω);
                        if (р > рывок)
                            (рывок, кость) = (р, с.ск.GetBoneName(с.кости[i]).Replace("mixamorig_", ""));
                    }
                    с.ω_ещё[i] = с.ω_было[i];
                    с.ω_было[i] = ω;
                    с.повороты[i] = q;
                }
                var б = с.ск.GetBoneGlobalPose(с.бёдра).Origin;
                float vб = с.кадр == 0 ? 0 : б.DistanceTo(с.б_было) / dt;
                float б_рывок = с.кадр >= 2 ? с.vб_было - 0.5f * (с.б_ещё.DistanceTo(с.б_было) / dt + vб) : 0;
                (с.б_ещё, с.б_было, с.vб_было) = (с.б_было, б, vб);
                с.кадр++;
                if (с.кадр < 3)
                    continue;
                if (t - с.сменился <= 0.6)
                {
                    string пара = $"{с.клип_до} → {с.клип}";
                    пары.TryGetValue(пара, out var п);
                    if (t - с.сменился < dt * 1.5f)
                        п.смен++;
                    if (рывок > п.рывок)
                        (п.рывок, п.кость) = (рывок, кость);
                    п.бёдра = Mathf.Max(п.бёдра, б_рывок);
                    пары[пара] = п;
                    if (рывок > 250f || б_рывок > 0.4f)
                    {
                        string было = string.Join(" ", с.смены.Select(x => FormattableString.Invariant($"{x.клип}@{x.t - t:0.00}")));
                        float скорость = (float)(ф.аниматор.Проигрыватель?.SpeedScale ?? 0);
                        худшие.Add((Mathf.Max(рывок, б_рывок * 500f), FormattableString.Invariant(
                            $"{ф.Name} {t:0.00}с {пара} +{t - с.сменился:0.00}: {рывок:0} °/с {кость}, бёдра {б_рывок:0.00} м/с; скорость {скорость:0.00}; смены [{было}]")));
                    }
                    if (t - с.сменился < dt * 1.5f && с.смены.Count >= 2 && с.смены[^1].t - с.смены[^2].t < 0.5)
                    {
                        быстрых++;
                        string тройка = с.смены.Count >= 3
                            ? $"{с.смены[^3].клип} → {с.смены[^2].клип} → {с.смены[^1].клип}"
                            : $"? → {с.смены[^2].клип} → {с.смены[^1].клип}";
                        быстрые_тройки[тройка] = быстрые_тройки.GetValueOrDefault(тройка) + 1;
                    }
                }
                else
                {
                    внутри.TryGetValue(клип, out var в);
                    if (рывок > в.рывок)
                        (в.рывок, в.кость) = (рывок, кость);
                    в.бёдра = Mathf.Max(в.бёдра, б_рывок);
                    внутри[клип] = в;
                }
            }
            if (t < секунд)
                return;
            GetTree().ProcessFrame -= Кадр;
            _рывки_итог.Add(FormattableString.Invariant($"{t:0.0} с, кадров {кадров} (средний {t / Mathf.Max(1, кадров) * 1000:0} мс), фигур {виденные.Count}"));
            _рывки_итог.Add("пары (смен; худший рывок в 0.6 с после смены, кость; бёдра):");
            foreach (var (пара, п) in пары.OrderByDescending(x => x.Value.рывок))
                _рывки_итог.Add(FormattableString.Invariant($"  {пара}: {п.смен}; {п.рывок:0} °/с {п.кость}; {п.бёдра:0.00} м/с"));
            _рывки_итог.Add("внутри клипов (худший рывок; бёдра):");
            foreach (var (клип, в) in внутри.OrderByDescending(x => x.Value.рывок))
                _рывки_итог.Add(FormattableString.Invariant($"  {клип}: {в.рывок:0} °/с {в.кость}; {в.бёдра:0.00} м/с"));
            _рывки_итог.Add($"смен клипа через меньше 0.5 с после прежней: {быстрых}");
            _рывки_итог.Add($"замер посреди пути: пошёл дальше — {Сосед3D.Замеры.пошёл}, встал в стойку — {Сосед3D.Замеры.встал}");
            foreach (var (тройка, n) in быстрые_тройки.OrderByDescending(x => x.Value).Take(8))
                _рывки_итог.Add($"  {тройка}: {n}");
            if (доли_стоп.Count > 0)
                _рывки_итог.Add(FormattableString.Invariant(
                    $"встали от доли стойки (`Доли_стойки` клипа, доля круга): в среднем {доли_стоп.Average():0.00}, ближе 0.05 — {доли_стоп.Count(x => x < 0.05f)} из {доли_стоп.Count}"));
            _рывки_итог.Add("остановки (остаток пути, м / доля круга): " + string.Join(" ", стоп_остаток));
            _рывки_итог.Add("стоящая стопа едет после остановки (за 0.6 с; среднее, худшее; остановок):");
            foreach (var (пара, сп) in скольжения.OrderByDescending(x => x.Value.Count))
                _рывки_итог.Add(FormattableString.Invariant(
                    $"  {пара}: {сп.Average():0.00} м, {сп.Max():0.00} м; {сп.Count} (больше 0.15 м — {сп.Count(x => x > 0.15f)}); тело повернулось {повороты[пара].Average(x => x.поворот):0}° (до {повороты[пара].Max(x => x.поворот):0}°), сдвинулось {повороты[пара].Average(x => x.тело):0.00} м"));
            string клипы_разв = string.Join(", ", развороты.GroupBy(р => р.клип).Select(г => $"{г.Key} {г.Count()}"));
            _рывки_итог.Add(развороты.Count == 0 ? "разворот на месте (от 30°): не было"
                : FormattableString.Invariant($"разворот на месте (от 30°): {развороты.Count}, поворот в среднем {развороты.Average(р => р.угол):0}°, стопы на земле проехали в среднем {развороты.Average(р => р.путь):0.00} м, худшее {развороты.Max(р => р.путь):0.00} м, на 90° — {развороты.Sum(р => р.путь) / развороты.Sum(р => р.угол) * 90:0.00} м; клипы в конце: {клипы_разв}"));
            // скольжение по доле, в которой встал (конец пути): где вставать — по замеру в игре
            _рывки_итог.Add("Walk, конец пути, доля круга / стопа едет, м: " + string.Join(" ",
                доля_скольж.OrderBy(x => x.доля).Select(x => FormattableString.Invariant($"{x.доля:0.00}/{x.скольж:0.00}"))));
            _рывки_итог.Add($"тело уехало в стойке больше 0.3 м за 0.6 с ({уехали.Count}):");
            _рывки_итог.AddRange(уехали.Take(10).Select(x => "  " + x));
            _рывки_итог.Add($"скачки фигур ({скачки.Count}):");
            _рывки_итог.AddRange(скачки.Take(15).Select(s => "  " + s));
            var встать = Сосед3D.Скачки_встать ?? new List<string>();
            Сосед3D.Скачки_встать = null;
            _рывки_итог.Add($"«Встать» дальше метра ({встать.Count}):");
            _рывки_итог.AddRange(встать.Take(12).Select(s => "  " + s));
            _рывки_итог.Add("худшие на переходах:");
            _рывки_итог.AddRange(худшие.OrderByDescending(x => x.рывок).Take(12).Select(x => "  " + x.что));
        }
        Сосед3D.Скачки_встать = new List<string>();
        GetTree().ProcessFrame += Кадр;
        return $"пишу {секунд} с";
    }

    /// <summary>Проба (только песочница): шаги соседей по клипу — начать
    /// или кончить со сводкой: сколько шагов каждой ноги и впереди ли
    /// вставшая стопа (у левой «левая впереди» больше нуля, у правой — меньше).</summary>
    public string Проба_шаги(bool начать)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (начать)
        {
            Сосед3D.Шаги_проба = new List<(int, float)>();
            return "шаги: пишу";
        }
        var ш = Сосед3D.Шаги_проба ?? new List<(int нога, float левая_впереди)>();
        Сосед3D.Шаги_проба = null;
        string Нога(int н)
        {
            var эти = ш.Where(x => x.нога == н).Select(x => x.левая_впереди).ToList();
            if (эти.Count == 0)
                return $"{(н == 0 ? "левая" : "правая")}: 0";
            int впереди = эти.Count(x => н == 0 ? x > 0 : x < 0);
            return FormattableString.Invariant(
                $"{(н == 0 ? "левая" : "правая")}: {эти.Count}, впереди {впереди}, левая впереди на {эти.Average():0.00} м (от {эти.Min():0.00} до {эти.Max():0.00})");
        }
        return $"шагов {ш.Count}; {Нога(0)}; {Нога(1)}";
    }

    /// <summary>Клип шага (по имени): после него остановка.</summary>
    private static bool Шаговый(string клип)
        => клип.StartsWith("Walk", StringComparison.Ordinal) || клип.StartsWith("Run", StringComparison.Ordinal)
           || клип.StartsWith("Injured", StringComparison.Ordinal);

    private static Vector3? Бёдра_фигуры(Сосед3D ф)
    {
        if (ф.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault() is not { } ск)
            return null;
        int i = ск.FindBone("mixamorig_Hips");
        return i < 0 ? null : ск.GlobalTransform * ск.GetBoneGlobalPose(i).Origin;
    }

    /// <summary>Проба (только песочница): пробному соседу (`Проба_стоять`) — сделать
    /// жест раз (`Shrug`, `Cough`…).</summary>
    public string Проба_сделать(string id, string что)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (_мир.FindChild($"сосед_{id}", true, false) is not Сосед3D ф || !System.Enum.TryParse<Анимация>(что.Split('_')[0], out var а))
            return $"нет фигуры {id} или жеста {что}";
        ф.Сделать(new Движение(а, что.Contains('_') ? что.Split('_')[1] : null));
        return $"{id}: {что}";
    }
}
