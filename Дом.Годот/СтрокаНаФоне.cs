// Подложка под строку поверх мира (просьба автора 02.12.2026: «для мыслей
// добавь задний фон, чтобы текст лучше читался»). Мысль героя, реплика
// на ходу, весть о поступке и подсказка прицела лежали прямо на подъезде —
// на побелке и снеге обводка не спасала. Теперь у строки тёмная плашка
// по размеру самого текста, а не во всю ширину, где строка может лечь.

using Godot;

namespace Дом.Годот;

/// <summary>Строка с плашкой: пустая — не видна (плашка без текста не висит).
/// Строку гасят в десятке мест присваиванием пустого текста — следить за этим
/// проще самой строке, чем каждому месту.</summary>
public partial class СтрокаНаФоне : Label
{
    public override void _Process(double delta)
    {
        bool видно = Text.Length > 0;
        if (Visible != видно)
            Visible = видно;
    }
}

public static class Подложка
{
    /// <summary>Дать строке плашку: тёмную, со скруглением и полями.</summary>
    public static void Дать(Label л, float тёмность = 0.62f)
    {
        var сб = new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.045f, 0.04f, тёмность),
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ContentMarginLeft = 14, ContentMarginRight = 14,
            ContentMarginTop = 6, ContentMarginBottom = 6,
        };
        л.AddThemeStyleboxOverride("normal", сб);
    }

    /// <summary>
    /// Поставить строку по тексту: шириной в текст (не шире <paramref name="макс"/>),
    /// серединой на <paramref name="центр_x"/>, верхом на <paramref name="у"/>
    /// (или низом, если <paramref name="от_низа"/>). Пустая строка — не видна вовсе,
    /// иначе висела бы пустая плашка.
    /// </summary>
    public static void По_тексту(Label л, float макс, float центр_x, float у, bool от_низа = false)
    {
        л.Visible = л.Text.Length > 0;
        if (!л.Visible)
            return;
        var шрифт = л.GetThemeFont("font");
        int размер = л.GetThemeFontSize("font_size");
        var поля = л.GetThemeStylebox("normal").GetMinimumSize();
        float в_строку = макс - поля.X;
        var текст = шрифт.GetMultilineStringSize(л.Text, HorizontalAlignment.Center, в_строку, размер);
        float ш = Mathf.Min(макс, текст.X + поля.X + 2);
        float в = текст.Y + поля.Y;
        // Label сам растёт по высоте, но не сжимается: размер задаём каждый раз.
        // Сперва ширина, потом забыть мерку и только тогда высоту: Label с переносом
        // мерит свою наименьшую высоту по ширине, какая у него сейчас, — новая длинная
        // строка в узкой плашке от прежней короткой давала столбец в слово на строку,
        // и плашка кадр-другой стояла высокой и «въезжала» (замечание автора 02.12:
        // «как будто плавно снизу, но очень быстро»).
        л.Size = new Vector2(ш, л.Size.Y);
        л.UpdateMinimumSize();
        л.Size = new Vector2(ш, в);
        л.Position = new Vector2(центр_x - ш / 2, от_низа ? у - в : у);
    }
}
