// Пузырь у головы собеседника (24.12.2026, выбор автора из двух макетов).
//
// Бумага с неровным краем и толстой чёрной обводкой, хвост — острым углом
// к голове. Где встать и что в нём написано, решает `Дом.Экран.Пузырь`; здесь —
// размер по словам и рисунок. Размер берётся сразу по всей реплике: она
// печатается по буквам, а пузырь при этом не растёт, и строки её посчитаны
// сразу (`Дом.Экран.Перенос`): слово не начинается в одной и не перескакивает
// в другую (26.12, замечание автора № 70). Голова кивает — хвост
// идёт за ней, а сам пузырь стоит: слова на ходу не прочесть.

using System.Linq;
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

    // неровный край по кругу: доля размера и сколько отступить внутрь — в точках, а не
    // в долях: у большого пузыря доля съедала поле, и нижняя строка упиралась в край
    private static readonly (Vector2 доля, Vector2 внутрь)[] КРАЙ =
    {
        (new(0f, 0f), new(3, 4)), (new(0.42f, 0f), new(0, 0)), (new(1f, 0f), new(-9, 3)), (new(1f, 0f), new(0, 13)),
        (new(1f, 1f), new(-3, -12)), (new(1f, 1f), new(-11, -2)), (new(0.5f, 1f), new(0, 0)), (new(0f, 1f), new(9, -3)), (new(0f, 1f), new(0, -12)),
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
        _слова = new Label { MouseFilter = MouseFilterEnum.Ignore };
        _слова.AddThemeColorOverride("font_color", Стиль.ЧЕРНИЛА);
        _слова.AddThemeConstantOverride("line_spacing", 0);   // `Измерить` считает строки без зазора
        _слова.AddThemeFontOverride("font", new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.35f });
        AddChild(_слова);
    }

    /// <summary>Новая реплика; <paramref name="кто"/> — подпись, когда говорящего
    /// не видно (трубка, дверь). Слов нет — пузыря нет.</summary>
    public void Сказать(string слова, string кто)
    {
        _реплика = _слова.Text = слова;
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

    /// <summary>Сверху и снизу — на глаз столько же: у строки свой воздух над буквами и под ними.</summary>
    private float ПолеY => Поле * 0.78f;

    /// <summary>Размер по словам: коротко — в строку, длинно — шире и мельче.</summary>
    private void Измерить()
    {
        _для_высоты = Size.Y;
        var шрифт = _слова.GetThemeFont("font");
        float шире_не = Size.X * Пузырь.ШИРЕ_НЕ - 2 * Поле;
        int кегль = 0;
        var т = Vector2.Zero;
        System.Collections.Generic.IReadOnlyList<string> строки = System.Array.Empty<string>();
        foreach (float доля in new[] { 0.029f, 0.025f, 0.021f })
        {
            кегль = Mathf.Max(14, Mathf.RoundToInt(Size.Y * доля));
            foreach (float ш in new[] { 0.6f, 0.8f, 1f })
            {
                float Ширина(string с) => шрифт.GetStringSize(с, HorizontalAlignment.Left, -1, кегль).X;
                строки = Перенос.Поровну(_реплика, Ширина, шире_не * ш);
                т = new Vector2(строки.Max(Ширина), строки.Count * шрифт.GetHeight(кегль));
                if (строки.Count <= 3)
                    break;                     // до трёх строк — уже хорошо
            }
            if (т.Y <= Size.Y * 0.3f)
                break;
        }
        _слова.AddThemeFontSizeOverride("font_size", кегль);
        _слова.Text = string.Join("\n", строки);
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
        _размер = new Vector2(т.X + 2 * Поле, т.Y + имя + 2 * ПолеY);
        _имя = имя;
        // над буквами в строке воздуха больше, чем под ними: на глаз поля равны так
        _подъём = кегль * 0.16f;
    }

    private float _имя, _подъём;
    private string _реплика = "";              // слова как сказаны, без переводов строк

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
        _кто.Position = _где + new Vector2(Поле, ПолеY);
        _слова.Position = _где + new Vector2(Поле, ПолеY + _имя - _подъём);
        _появился = Mathf.Min(1f, _появился + (float)delta * 9f);
        PivotOffset = _хвост ?? _где + _размер / 2;
        Scale = Vector2.One * Mathf.Lerp(0.86f, 1f, _появился);
        QueueRedraw();
    }

    /// <summary>Проба: где стоит, какого размера и куда хвост.</summary>
    public string Проба() => Visible ? $"«{_реплика}» {_где:0} {_размер:0}, хвост {(_хвост is Vector2 х ? $"{х:0}" : "нет")}" : "нет";

    public override void _Draw()
    {
        if (_размер == Vector2.Zero)
            return;
        float обводка = Mathf.Max(3f, Size.Y * 0.0062f);
        var бумага = new Vector2[КРАЙ.Length];
        for (int i = 0; i < КРАЙ.Length; i++)
        {
            // у каждой реплики край чуть свой
            float дрожь = ((_зерно * (i + 3) * 37) % 100 / 100f - 0.5f) * 4f;
            бумага[i] = _где + КРАЙ[i].доля * _размер + КРАЙ[i].внутрь + new Vector2(0, дрожь);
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
