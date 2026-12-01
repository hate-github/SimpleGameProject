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

    /// <summary>Новый мир — новая жизнь: советы снова с начала (если она первая).</summary>
    private void Первые_шаги_завести()
    {
        _советы_были.Clear();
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
            || _окно.открыт || !_герой.Свободен)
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
        };
        foreach (var (совет, пора) in к_месту)
        {
            if (!пора || _советы_были.Contains(совет))
                continue;
            // первым — телефон: в нём всё остальное, и он нужен с первой минуты
            if (совет != Совет.ТЕЛЕФОН && !_советы_были.Contains(Совет.ТЕЛЕФОН))
                return;
            _советы_были.Add(совет);
            Советовать(ПервыеШаги.Текст(совет, Управление.В_скобках));
            _совет_пауза_до = сейчас + ПервыеШаги.ПАУЗА;
            return;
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

    /// <summary>Проба (только в песочнице): какие советы уже были и что сейчас сверху.</summary>
    public string Проба_советы()
        => !Пути.Песочница ? "не песочница"
           : $"советы: [{string.Join(", ", _советы_были)}] «{_совет?.Text}»";
}
