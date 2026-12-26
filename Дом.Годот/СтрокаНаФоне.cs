// Подложка под строку поверх мира (просьба автора 02.12.2026: «для мыслей
// добавь задний фон, чтобы текст лучше читался»). Мысль героя, реплика
// на ходу, весть о поступке и подсказка прицела лежали прямо на подъезде —
// на побелке и снеге обводка не спасала. Теперь у строки тёмная подложка (с 26.12 —
// тушь, `ТушьUI`) по размеру самого текста, а не во всю ширину, где строка может лечь.

using Godot;

namespace Дом.Годот;

/// <summary>Строка с плашкой: пустая — не видна (плашка без текста не висит).
/// Строку гасят в десятке мест присваиванием пустого текста — следить за этим
/// проще самой строке, чем каждому месту.</summary>
public partial class СтрокаНаФоне : Label
{
    public override void _Process(double delta)
    {
        // пустая ли — по числу знаков у движка, а не по `Text`: тот отдаёт каждый
        // раз новую строку, а строк поверх мира пять, и смотрят их каждый кадр
        // (ночь 09.12, Б11: 0.7 КБ мусора на кадр). Число знаков — та же длина
        // текста: пустая, пробел, перевод строки, кириллица, скрытая, вне дерева
        // (проба `песочница/пробы/шаги_длина_строки.json`)
        bool видно = GetTotalCharacterCount() > 0;
        if (Visible != видно)
            Visible = видно;
    }
}

public static class Подложка
{
    /// <summary>Дать строке тушь с рваными краями — ту же, что у ответов и цели
    /// (26.12: серая плашка со скруглением рядом с ними была из другой игры).</summary>
    public static void Дать(Label л, float тёмность = 0.86f)
    {
        л.AddThemeStyleboxOverride("normal", new StyleBoxEmpty
        {
            ContentMarginLeft = 14, ContentMarginRight = 14,
            ContentMarginTop = 6, ContentMarginBottom = 6,
        });
        л.AddChild(new ТушьUI { Слева_рвано = true, Хвост = 7f, Зерно = 53, Краска = ТушьUI.ТУШЬ with { A = тёмность } });
    }

    /// <summary>
    /// Поставить строку по тексту: шириной в текст (не шире <paramref name="макс"/>),
    /// серединой на <paramref name="центр_x"/>, верхом на <paramref name="у"/>
    /// (или низом, если <paramref name="от_низа"/>). Пустая строка — не видна вовсе,
    /// иначе висела бы пустая плашка.
    /// </summary>
    public static void По_тексту(Label л, float макс, float центр_x, float у, bool от_низа = false)
    {
        string текст_строки = л.Text;
        л.Visible = текст_строки.Length > 0;
        if (!л.Visible)
            return;
        var шрифт = л.GetThemeFont(ШРИФТ);
        int размер = л.GetThemeFontSize(РАЗМЕР);
        var поля = л.GetThemeStylebox(ФОН).GetMinimumSize();
        // то же, что в прошлый кадр, и плашку никто не двигал — мерить незачем:
        // мерка строки шрифтом и четыре установки размера стоили каждый кадр
        // у каждой строки (ночь 09.12, замер кусков кадра)
        ulong id = л.GetInstanceId();
        var ключ = new Мерка(текст_строки, макс, центр_x, у, от_низа, шрифт.GetInstanceId(), размер, поля);
        if (_мерки.TryGetValue(id, out var была) && была.ключ == ключ
            && л.Size == была.размер_итог && л.Position == была.где)
            return;
        float в_строку = макс - поля.X;
        var текст = шрифт.GetMultilineStringSize(текст_строки, HorizontalAlignment.Center, в_строку, размер);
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
        _мерки[id] = (ключ, л.Size, л.Position);
    }

    /// <summary>Самая узкая ширина, при которой строк столько же, сколько при <paramref name="макс"/>:
    /// тогда они почти равны, и последним не висит одно слово.</summary>
    public static float Ровно(Label л, string текст, float макс)
    {
        var шрифт = л.GetThemeFont(ШРИФТ);
        int размер = л.GetThemeFontSize(РАЗМЕР);
        float поля = л.GetThemeStylebox(ФОН).GetMinimumSize().X, широко = макс - поля;
        float Высота(float ш) => шрифт.GetMultilineStringSize(текст, HorizontalAlignment.Center, ш, размер).Y;
        if (текст.Length == 0 || шрифт.GetStringSize(текст, HorizontalAlignment.Left, -1, размер).X <= широко)
            return макс;
        float цель = Высота(широко) + 0.5f, узко = широко * 0.4f;
        for (int i = 0; i < 9; i++)
        {
            float ш = (узко + широко) / 2;
            if (Высота(ш) <= цель)
                широко = ш;
            else
                узко = ш;
        }
        return Mathf.Min(макс, Mathf.Ceil(широко) + поля + 2f);
    }

    // Имена темы — один раз. Строка, отданная движку там, где он ждёт StringName,
    // каждый вызов становится новым объектом с финализатором: такой переживает
    // сборку и уходит в старшее поколение (ночь 09.12, мусор кадра).
    private static readonly StringName ШРИФТ = "font", РАЗМЕР = "font_size", ФОН = "normal";

    /// <summary>Из чего плашка мерилась в прошлый раз: совпало всё — мерка та же.</summary>
    private readonly record struct Мерка(string текст, float макс, float центр_x, float у, bool от_низа,
                                         ulong шрифт, int размер, Vector2 поля);

    private static readonly System.Collections.Generic.Dictionary<ulong, (Мерка ключ, Vector2 размер_итог, Vector2 где)> _мерки = new();
}
