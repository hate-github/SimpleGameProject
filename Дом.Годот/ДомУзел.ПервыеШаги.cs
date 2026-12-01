// Первые шаги (план ночи 02.12.2026, блок 5): советы первой жизни — что и
// в каком порядке, `Дом.Экран.ПервыеШаги`; здесь — когда: по тому, где герой
// и что у него под прицелом. Каждый — один раз за жизнь, не чаще раза в
// `ПАУЗА` секунд, строкой сверху посередине; ни одного со второй жизни.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ДомУзел
{
    private readonly HashSet<Совет> _советы_были = new();
    private double _совет_ещё, _совет_пауза_до, _совет_с = -1;
    private Label? _совет;
    private double _градусов_дома = 20.0;    // своя комната — снимок, пока дом спит (`Освежить_видно`)

    /// <summary>Новый мир — новая жизнь: советы снова с начала (если она первая).</summary>
    private void Первые_шаги_завести()
    {
        _советы_были.Clear();
        // что уже советовали в этой игре — из файла (после «Продолжить» не сначала)
        try
        {
            if (_игра is { } игра && System.IO.File.Exists(Пути.Советы)
                && System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(Пути.Советы)) is System.Text.Json.Nodes.JsonObject о
                && о["зерно"]?.GetValue<long>() == игра.зерно && о["были"] is System.Text.Json.Nodes.JsonArray были)
                foreach (var с in были)
                    if (System.Enum.TryParse<Совет>(с?.GetValue<string>(), out var совет))
                        _советы_были.Add(совет);
        }
        catch (System.Exception e)
        {
            GD.Print($"[советы] не прочитаны: {e.Message}");      // не беда: посоветуем ещё раз
        }
        _совет_с = -1;
        _совет_ещё = 0;
        if (_совет is not null)
            _совет.Text = "";
    }

    private void Первые_шаги_кадр(bool на_улице, double delta)
    {
        if (_совет is not null && _совет_ещё > 0)
        {
            _совет_ещё -= delta;
            float ширина = _панели.Size.X * 0.6f;
            _совет.Position = new Vector2((_панели.Size.X - ширина) / 2, 58);
            _совет.Size = new Vector2(ширина, 30);
            _совет.Modulate = new Color(1, 1, 1, (float)System.Math.Clamp(System.Math.Min(_совет_ещё, ПервыеШаги.СЕКУНД - _совет_ещё) * 2, 0, 1));
            if (_совет_ещё <= 0)
                _совет.Text = "";
        }
        if (_партия is null || !ПервыеШаги.Советовать(_наследие.жизней) || !Дом_спит
            || _окно.открыт || _переход.Visible || !_герой.Свободен)
            return;
        double сейчас = Time.GetTicksMsec() / 1000.0;
        if (_совет_с < 0)
            _совет_с = сейчас;
        if (сейчас < _совет_пауза_до)
            return;
        var я = _партия.сеанс.я;
        var п = _герой.Перед_предметом;
        var к_месту = new (Совет, bool)[]
        {
            (Совет.ТЕЛЕФОН, сейчас - _совет_с > 4),
            (Совет.СОСЕД, _герой.Перед_соседом is not null),
            (Совет.ДВЕРЬ, _герой.Перед_дверью is int кв && кв != я.apt),
            (Совет.ДВОР, на_улице),
            (Совет.ПОЛКА, п is not null && п.Name.ToString().StartsWith("вещь_полка", System.StringComparison.Ordinal)),
            (Совет.РАДИО, п is not null && п == _мир.Радио),
            (Совет.ВЕЧЕР, _пролог is not null && _час_радио >= 19.5),
            (Совет.ЖУРНАЛ, _советы_были.Contains(Совет.ТЕЛЕФОН) && сейчас - _совет_с > 240),
            (Совет.МЕТЕЛЬ, _пролог is null),
            (Совет.СТУК, _пролог is null && _на_экране?.вопрос == Дом.Ядро.Вопрос.ОТКРЫТЬ_ДВЕРЬ),
            (Совет.ХОЛОД, _пролог is null && _градусов_дома < 12.0),
            (Совет.ТЕМНО, _пролог is null && !_ток_подъезда && !на_улице && (_час_радио >= 16.5 || _час_радио < 8.0)),
        };
        foreach (var (совет, пора) in к_месту)
        {
            if (!пора || _советы_были.Contains(совет))
                continue;
            // первым — телефон: в нём всё остальное, и он нужен с первой минуты
            if (совет != Совет.ТЕЛЕФОН && !_советы_были.Contains(Совет.ТЕЛЕФОН))
                return;
            _советы_были.Add(совет);
            Советы_запомнить();
            Советовать(ПервыеШаги.Текст(совет, Управление.В_скобках));
            _совет_пауза_до = сейчас + ПервыеШаги.ПАУЗА;
            return;
        }
    }

    private void Советы_запомнить()
    {
        if (_игра is not { } игра)
            return;
        try
        {
            var о = new System.Text.Json.Nodes.JsonObject
            {
                ["зерно"] = игра.зерно,
                ["были"] = new System.Text.Json.Nodes.JsonArray(_советы_были.Select(с => (System.Text.Json.Nodes.JsonNode?)с.ToString()).ToArray()),
            };
            System.IO.File.WriteAllText(Пути.Советы, о.ToJsonString());
        }
        catch (System.Exception e)
        {
            GD.Print($"[советы] не записаны: {e.Message}");
        }
    }

    private void Советовать(string что)
    {
        if (_совет is null)
        {
            _совет = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Name = "совет",
            };
            _совет.AddThemeColorOverride("font_color", new Color("#e6d9a8"));
            _совет.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
            _совет.AddThemeConstantOverride("outline_size", 4);
            _совет.AddThemeFontSizeOverride("font_size", 16);
            _панели.AddChild(_совет);
        }
        _совет.Text = что;
        _совет_ещё = ПервыеШаги.СЕКУНД;
    }

    /// <summary>Проба (только в песочнице): ночь пролога — окно «НОЧЬ», как у кровати.</summary>
    public string Проба_ночь_пролога()
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (_пролог is null)
            return "ночь: пролога нет";
        _окно.Убрать();
        Пролог_ночь();
        return $"ночь: день {_пролог.день}, окно {(_окно.открыт ? "открыто" : "нет")}";
    }

    /// <summary>Проба (только в песочнице): ответить на вопрос, что на экране, —
    /// не вопрос дня, — как ответил бы герой без сознания (`Беспамятство.Ответ`:
    /// не открыл, отказал, отдал), чтобы длинная проба шла дальше.</summary>
    public string Проба_ответ()
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (_партия?.Ждёт() is not { } в || в != _на_экране || в.вопрос == Дом.Ядро.Вопрос.ЧТО_ДЕЛАТЬ || в.варианты.Count == 0)
            return $"ответ: нечего ({_партия?.Ждёт()?.вопрос.ToString() ?? "ничего"})";
        int i = Дом.Экран.Беспамятство.Ответ(в);
        _окно.Убрать();
        Ответить(i, играть: false);
        return $"ответ: {в.вопрос} → {i}";
    }

    /// <summary>Проба (только в песочнице): что на календаре и на ходиках.</summary>
    public string Проба_календарь() => !Пути.Песочница ? "не песочница" : "календарь: " + _мир.Календарь_словами();

    /// <summary>Проба (только в песочнице): какие советы уже были и что сейчас сверху.</summary>
    public string Проба_советы()
        => !Пути.Песочница ? "не песочница"
           : $"советы: [{string.Join(", ", _советы_были)}] «{_совет?.Text}»";
}
