// Пузырь у головы собеседника (24.12.2026, выбор автора из двух макетов).
//
// Бумага с неровным краем и толстой чёрной обводкой, хвост — острым углом
// к голове. Где встать и что в нём написано, решает `Дом.Экран.Пузырь`; здесь —
// размер по словам и рисунок. Размер берётся сразу по всей реплике: она
// печатается по буквам, а пузырь при этом не растёт. Голова кивает — хвост
// идёт за ней, а сам пузырь стоит: слова на ходу не прочесть.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ПузырьUI : Control
{
    private Label _слова = null!, _кто = null!;
    private Vector2 _где, _размер;
    private Vector2? _хвост;
    private bool _встал;                       // первый кадр реплики — сразу на место
    private float _появился;                   // 0…1: пузырь вырастает за десятую секунды
    private int _зерно;
    private float _для_высоты;                 // под какой экран посчитан размер

    private const float СТОИТ = 14f;           // голова качнулась меньше этого — пузырь на месте
    private static readonly Color ОБВОДКА = new("#0a0908");

    // неровный край: доли ширины и высоты, по кругу
    private static readonly Vector2[] КРАЙ =
    {
        new(0.01f, 0.05f), new(0.42f, 0f), new(0.945f, 0.03f), new(1f, 0.11f), new(0.985f, 0.84f),
        new(0.96f, 0.97f), new(0.5f, 1f), new(0.04f, 0.96f), new(0f, 0.88f),
    };

    /// <summary>Где на экране лицо собеседника и половина головы, точки; null — не видно.</summary>
    public (Vector2 где, float р)? Голова { get; set; }

    /// <summary>Верх ответов: ниже пузырь слева не опускается.</summary>
    public float Низ { get; set; } = float.MaxValue;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        _кто = new Label { MouseFilter = MouseFilterEnum.Ignore };
        Стиль.Заголовком(_кто, 18);
        _кто.AddThemeColorOverride("font_color", Стиль.КРАСНОЕ);
        AddChild(_кто);
        _слова = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        _слова.AddThemeColorOverride("font_color", Стиль.ЧЕРНИЛА);
        _слова.AddThemeConstantOverride("line_spacing", 0);   // `Измерить` считает строки без зазора
        _слова.AddThemeFontOverride("font", new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.35f });
        AddChild(_слова);
    }

    /// <summary>Новая реплика; <paramref name="кто"/> — подпись, когда говорящего
    /// не видно (трубка, дверь). Слов нет — пузыря нет.</summary>
    public void Сказать(string слова, string кто)
    {
        _слова.Text = слова;
        _кто.Text = кто;
        _встал = false;
        _появился = 0f;
        _для_высоты = 0f;
        _зерно = (int)(GD.Hash(слова) % 1000);
        Visible = false;
    }

    /// <summary>Сколько знаков реплики уже сказано; −1 — вся.</summary>
    public void Печать(int знаков)
    {
        _слова.VisibleCharacters = знаков;
        Visible = _слова.Text.Length > 0 && знаков != 0;
    }

    private float Поле => Size.Y * 0.032f;

    /// <summary>Размер по словам: коротко — в строку, длинно — шире и мельче.</summary>
    private void Измерить()
    {
        _для_высоты = Size.Y;
        var шрифт = _слова.GetThemeFont("font");
        float шире_не = Size.X * Пузырь.ШИРЕ_НЕ - 2 * Поле;
        int кегль = 0;
        var т = Vector2.Zero;
        foreach (float доля in new[] { 0.029f, 0.025f, 0.021f })
        {
            кегль = Mathf.Max(14, Mathf.RoundToInt(Size.Y * доля));
            foreach (float ш in new[] { 0.6f, 0.8f, 1f })
            {
                т = шрифт.GetMultilineStringSize(_слова.Text, HorizontalAlignment.Left, шире_не * ш, кегль);
                if (т.Y <= кегль * 1.45f * 4)
                    break;                     // до четырёх строк — уже хорошо
            }
            if (т.Y <= Size.Y * 0.3f)
                break;
        }
        _слова.AddThemeFontSizeOverride("font_size", кегль);
        _кто.Visible = _кто.Text.Length > 0 && Голова is null;
        float имя = 0f;
        if (_кто.Visible)
        {
            _кто.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(кегль * 0.85f));
            var и = _кто.GetThemeFont("font").GetStringSize(_кто.Text, HorizontalAlignment.Left, -1, Mathf.RoundToInt(кегль * 0.85f));
            имя = и.Y + 2;
            т.X = Mathf.Max(т.X, и.X);
        }
        _слова.Size = new Vector2(т.X + 4, т.Y);
        _размер = new Vector2(т.X + 4 + 2 * Поле, т.Y + имя + 1.5f * Поле);
        _имя = имя;
    }

    private float _имя;

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        if (_для_высоты != Size.Y || _кто.Text.Length > 0 && _кто.Visible != Голова is null)
            Измерить();
        (float, float, float)? голова = Голова is var (г, р) ? (г.X, г.Y, р) : null;
        var м = Пузырь.Встать((Size.X, Size.Y), _размер.X, _размер.Y, голова, Низ);
        var цель = new Vector2(м.x, м.y);
        if (!_встал)
            _где = цель;
        else if (_где.DistanceTo(цель) > СТОИТ)
            _где = _где.Lerp(цель, 1f - Mathf.Exp(-(float)delta * 8f));
        _встал = true;
        _хвост = м.хвост is var (хx, хy) ? new Vector2(хx, хy) : null;
        _кто.Position = _где + new Vector2(Поле, Поле * 0.7f);
        _слова.Position = _где + new Vector2(Поле, Поле * 0.75f + _имя);
        _появился = Mathf.Min(1f, _появился + (float)delta * 9f);
        PivotOffset = _хвост ?? _где + _размер / 2;
        Scale = Vector2.One * Mathf.Lerp(0.86f, 1f, _появился);
        QueueRedraw();
    }

    /// <summary>Проба: где стоит, какого размера и куда хвост.</summary>
    public string Проба() => Visible ? $"«{_слова.Text}» {_где:0} {_размер:0}, хвост {(_хвост is Vector2 х ? $"{х:0}" : "нет")}" : "нет";

    public override void _Draw()
    {
        if (_размер == Vector2.Zero)
            return;
        float обводка = Mathf.Max(3f, Size.Y * 0.0062f);
        var бумага = new Vector2[КРАЙ.Length];
        for (int i = 0; i < КРАЙ.Length; i++)
        {
            // у каждой реплики край чуть свой
            float дрожь = ((_зерно * (i + 3) * 37) % 100 / 100f - 0.5f) * 0.035f;
            бумага[i] = _где + new Vector2(КРАЙ[i].X * _размер.X, (КРАЙ[i].Y + дрожь) * _размер.Y);
        }
        Vector2[]? хвост = null;
        if (_хвост is Vector2 х)
        {
            bool слева = х.X < _где.X + _размер.X / 2;       // хвост с левого края пузыря
            float у_края = слева ? _где.X + обводка * 2 : _где.X + _размер.X - обводка * 2;
            float пол = Mathf.Min(_размер.Y * 0.16f, Size.Y * 0.022f);
            float y = Mathf.Clamp(х.Y, _где.Y + _размер.Y * 0.25f, _где.Y + _размер.Y * 0.75f);
            if (Mathf.Abs(х.X - у_края) > обводка * 3)
                хвост = new[] { х, new Vector2(у_края, y - пол), new Vector2(у_края, y + пол) };
        }
        Обвести(бумага, обводка);
        if (хвост is not null)
            Обвести(хвост, обводка * 0.8f);
        DrawColoredPolygon(бумага, Стиль.БУМАГА);
        if (хвост is not null)
            DrawColoredPolygon(хвост, Стиль.БУМАГА);
    }

    private void Обвести(Vector2[] край, float на)
    {
        foreach (var к in Geometry2D.OffsetPolygon(край, на, Geometry2D.PolyJoinType.Miter))
            DrawColoredPolygon(к, ОБВОДКА);
    }
}
