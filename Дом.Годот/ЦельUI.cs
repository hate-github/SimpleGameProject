// Цель — бугром верхней рамки (26.12.2026, замечание автора № 14: «как выпуклость из стиля
// ободка по экрану… расширять бугорком верхнюю полосу под свою форму, цель пропадает —
// доп. расширение полосы исчезает»). Плашки и слова «цель:» нет: место и форма говорят сами.
// Форму края считает `Дом.Экран.КрайТуши`. Полоса прогулки — в том же бугре, под словами.
//
// Пишут сюда по-прежнему `Text` («цель: …») — его читают сценарий, зал и пробы.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ЦельUI : Control
{
    private const float ВЫРАСТАЕТ = 0.45f;          // секунд от рамки до бугра
    private string _текст = "", _показан = "";
    private Label _слова = null!;
    private float _рост, _буквы, _полширины, _глубина;
    private Vector2 _для;                           // под какой экран посчитано
    private float? _доля;
    private float _доля_видно;

    public string Text
    {
        get => _текст;
        set
        {
            if (string.Equals(_текст, value, System.StringComparison.Ordinal))
                return;
            _текст = value;
            SetProcess(true);
        }
    }

    /// <summary>Сколько дела сделано — чертой под словами; null — черты нет.</summary>
    public float? Доля
    {
        get => _доля;
        set
        {
            if (_доля == value)
                return;
            if (_доля is null != value is null)
                _для = Vector2.Zero;                // бугор глубже на черту
            _доля = value;
            SetProcess(true);
        }
    }

    /// <summary>Низ бугра — ниже него можно ставить свои строки.</summary>
    public float Низ => _рост * _глубина;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _слова = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _слова.AddThemeFontOverride("font", Стиль.Буквы);
        _слова.AddThemeColorOverride("font_color", Стиль.СВЕТЛО);
        _слова.AddThemeConstantOverride("line_spacing", -2);
        AddChild(_слова);
        Resized += () => SetProcess(true);
    }

    /// <summary>Слова без «цель:» — его место в бугре.</summary>
    private static string Словами(string текст)
        => текст.StartsWith("цель: ", System.StringComparison.Ordinal) ? текст[6..] : текст;

    public override void _Process(double delta)
    {
        float д = (float)delta;
        bool есть = _текст.Length > 0;
        // новые слова: прежние гаснут, бугор перетекает под новую ширину
        if (есть && _показан != _текст)
        {
            _буквы = _рост < 0.05f ? 0 : Mathf.MoveToward(_буквы, 0, д * 7f);
            if (_буквы <= 0)
            {
                _показан = _текст;
                _для = Vector2.Zero;
            }
        }
        if (_для != Size && _показан.Length > 0)
            Измерить();
        _рост = Mathf.MoveToward(_рост, есть ? 1 : 0, д / ВЫРАСТАЕТ);
        bool перетёк = Mathf.Abs(_полширины - _полширины_цель) < 0.5f && Mathf.Abs(_глубина - _глубина_цель) < 0.3f;
        if (_рост < 0.05f || перетёк)
            (_полширины, _глубина) = (_полширины_цель, _глубина_цель);
        else
        {
            float к = 1 - Mathf.Exp(-д * 13f);
            _полширины = Mathf.Lerp(_полширины, _полширины_цель, к);
            _глубина = Mathf.Lerp(_глубина, _глубина_цель, к);
        }
        if (_показан == _текст)
            _буквы = Mathf.MoveToward(_буквы, _рост > 0.6f && перетёк ? 1 : 0, д * 6f);
        else if (!есть)
            _буквы = Mathf.MoveToward(_буквы, 0, д * 7f);
        float доля = _доля ?? 0;
        _доля_видно = Mathf.Abs(_доля_видно - доля) > 0.2f ? доля : Mathf.MoveToward(_доля_видно, доля, д);
        _слова.Modulate = new Color(1, 1, 1, _буквы);
        _слова.Visible = _буквы > 0.01f;
        QueueRedraw();
        // встал и не меняется — не рисовать заново каждый кадр
        if (_рост == (есть ? 1 : 0) && (!есть || _буквы >= 1 && _показан == _текст) && перетёк && _доля_видно == доля)
        {
            if (!есть)
                _показан = "";
            SetProcess(false);
        }
    }

    private float _полширины_цель, _глубина_цель, _черта_y;

    private void Измерить()
    {
        _для = Size;
        int кегль = Mathf.Max(16, Mathf.RoundToInt(Size.Y * 0.0265f));
        _слова.AddThemeFontSizeOverride("font_size", кегль);
        float Ширина(string с) => Стиль.Буквы.GetStringSize(с, HorizontalAlignment.Left, -1, кегль).X;
        var строки = Перенос.Поровну(Словами(_показан), Ширина, Size.X * 0.58f);
        _слова.Text = string.Join("\n", строки);
        float ш = 0;
        foreach (string с in строки)
            ш = Mathf.Max(ш, Ширина(с));
        _слова.ResetSize();
        var р = _слова.GetMinimumSize();
        float верх = Size.Y * 0.010f;
        _слова.Size = new Vector2(ш + 8, р.Y);
        _слова.Position = new Vector2((Size.X - ш - 8) / 2, верх);
        _полширины_цель = ш / 2 + кегль * 0.9f;
        _черта_y = верх + р.Y + 3;
        _глубина_цель = верх + р.Y + кегль * 0.38f + (_доля is null ? 0 : 9);
    }

    public override void _Draw()
    {
        if (_рост <= 0)
            return;
        float е = 1 - Mathf.Pow(1 - _рост, 3);           // выпирает быстро, встаёт мягко
        float середина = Size.X / 2, скат = Size.Y * 0.075f, полширины = _полширины * (0.45f + 0.55f * е), глубина = _глубина * е;
        float от = середина - полширины - скат, до = середина + полширины + скат;
        const float ШАГ = 5f;
        int n = Mathf.CeilToInt((до - от) / ШАГ) + 1;
        var т = new Vector2[n + 2];
        for (int i = 0; i < n; i++)
        {
            float x = Mathf.Min(до, от + i * ШАГ);
            т[i] = new Vector2(x, КрайТуши.Низ_полосы(x, середина, полширины, скат, глубина, Size.Y));
        }
        т[n] = new Vector2(до, -2);
        т[n + 1] = new Vector2(от, -2);
        DrawColoredPolygon(т, new Color(0, 0, 0));
        if (_доля is null || _буквы < 0.05f)
            return;
        float ширина = _полширины * 2 - 24;
        DrawRect(new Rect2(середина - ширина / 2, _черта_y, ширина, 3), new Color(1, 1, 1, 0.16f * _буквы));
        DrawRect(new Rect2(середина - ширина / 2, _черта_y, ширина * _доля_видно, 3), Стиль.КРАСНОЕ with { A = _буквы });
    }
}
