// Проверка подписей у дверей до метели и между жизнями (проба через MCP,
// 27.10: в прологе каждая дверь читалась «пусто», а у двери висело то, что
// осталось от прошлой жизни — «из-под двери светит»).
//
//  1. **До метели — живьём.** Подпись берёт план подъезда и вид дверей
//     у самого дома: он не идёт, читать его можно всегда; в метель — снимок
//     на вопросе, как было.
//  2. **Новая жизнь — с чистого.** Снимки прошлой жизни сбрасываются.
//  3. **Свежий дом.** У дверей свежего дома нет ни копоти, ни сорванных
//     замков, ни разобранных квартир, ни тел.

using Дом.Ядро;
using Дом.Экран;

namespace Дом.Консоль;

public static partial class Проверки
{
    public static List<string> ДвериДоМетели_(Action<string> w)
    {
        var плохо = new List<string>();
        string узел = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "ДомУзел.cs"));

        // ---- 1. до метели — живьём ----
        if (!узел.Contains("var ж = своя ? null : План_у_двери().FirstOrDefault(", StringComparison.Ordinal)
            || !узел.Contains("var что = Двери_у_двери().FirstOrDefault(", StringComparison.Ordinal)
            || !узел.Contains("=> _пролог is not null && _партия is not null ? _партия.сеанс.План() : _план_вопроса;", StringComparison.Ordinal))
            плохо.Add("двери: подпись до метели берёт снимок вопроса — а вопросов до метели нет («пусто»)");

        // ---- 2. новая жизнь — с чистого ----
        if (!узел.Contains("_двери_снаружи = System.Array.Empty<ДверьСнаружи>();", StringComparison.Ordinal))
            плохо.Add("двери: новая жизнь не сбрасывает вид дверей прошлой");

        // ---- 3. свежий дом ----
        var прогон = new Прогон(Пути.Данные, seed: 3, days: 1, журнал: new Журнал(0, false, TextWriter.Null));
        var сеанс = new Сеанс(прогон.h, "оксана");
        var снаружи = Подача.Снаружи(прогон.h, сеанс.Квартиры());
        var грязные = снаружи.Where(д => д.разобрана || д.взломана || д.горело || д.тело).Select(д => д.квартира).ToList();
        if (грязные.Count > 0)
            плохо.Add($"двери: у свежего дома уже есть следы — кв. {string.Join(", ", грязные)}");
        var план = сеанс.План();
        if (план.Count == 0 || план.Any(ж => !ж.здесь))
            плохо.Add("двери: план свежего дома пуст или в нём выбывшие");

        // ---- 4. небо (автор, 23.11: «без скайбоксов грустно») ----
        string воздух = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "Обстановка3D.cs"));
        if (!воздух.Contains("BackgroundMode = Godot.Environment.BGMode.Sky", StringComparison.Ordinal)
            || !воздух.Contains("shader_type sky;", StringComparison.Ordinal))
            плохо.Add("небо: фон — ровный цвет, неба нет");
        if (!воздух.Contains("_воздух.FogSkyAffect = 0.2f + 0.8f * _пелена;", StringComparison.Ordinal))
            плохо.Add("небо: в метель не застилается — или до неё его съедает туман");
        if (!узел.Contains("double час = _час_неба ?? _партия.сеанс.я.час();", StringComparison.Ordinal)
            || !узел.Contains("_воздух.Час(час);", StringComparison.Ordinal))
            плохо.Add("небо: не знает, который час, — ночью светло");
        if (!узел.Contains("_мир.Час_окон(час);", StringComparison.Ordinal))
            плохо.Add("окна: не знают, который час, — светятся и днём или не светятся вечером");

        // ---- 5. человек на площадке — не дверь (автор, 30.11) ----
        string герой = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "Герой.cs"));
        string живое = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "ДомУзел.Живое.cs"));
        string знакомые = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "ДомУзел.Знакомые.cs"));
        if (!герой.Contains("Перед_соседом = кто;", StringComparison.Ordinal))
            плохо.Add("площадка: взгляд на соседа читается как взгляд на дверь — номер квартиры и стук");
        int от = узел.IndexOf("private void Заговорить(", StringComparison.Ordinal);
        int до = от < 0 ? -1 : узел.IndexOf("    private ", от + 10, StringComparison.Ordinal);
        string заговорить = от < 0 || до < 0 ? "" : узел[от..до];
        if (заговорить.Length == 0 || заговорить.Contains("Звонок(", StringComparison.Ordinal)
            || заговорить.Contains("Стук(", StringComparison.Ordinal)
            || !узел.Contains("var номера = кто is null ? Номера_к_двери(кв) : Номера_к_человеку(кто.id);", StringComparison.Ordinal))
            плохо.Add("площадка: с человеком говорят через стук или звонок в дверь");
        if (!знакомые.Contains("=> _где_живёт.ContainsKey(id) ? имя", StringComparison.Ordinal)
            || !узел.Contains("string имя = На_площадке(id, в.имя);", StringComparison.Ordinal)
            || !живое.Contains("На_ходу(На_площадке(с.id, Как_зовут(с)) + \": «\" + слова + \"»\");", StringComparison.Ordinal))
            плохо.Add("площадка: у незнакомца виден номер квартиры, хотя герой не видел, откуда он");

        // ---- 6. иней на стекле своего окна (план ночи 30.11, блок 4) ----
        string иней = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "Мир.Иней.cs"));
        string мебель = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "Мир.Мебель.cs"));
        if (!иней.Contains("Mathf.Clamp((float)((5.0 - градусов) / 20.0), 0f, 1f)", StringComparison.Ordinal)
            || !узел.Contains("_мир.Иней(Дом.Экран.Подача.Внутри(дом_, _партия.сеанс.я).градусов);", StringComparison.Ordinal)
            || !мебель.Contains("Заиндеветь((MeshInstance3D)н);", StringComparison.Ordinal))
            плохо.Add("иней: стекло своего окна не знает, как холодно в комнате");

        // ---- 7. построенное видно (план ночи 30.11, блок 6) ----
        if (!мебель.Contains("_печь.Visible = к.печь;", StringComparison.Ordinal)
            || !мебель.Contains("_построено.Add((_последняя_мебель!, к => к.генератор));", StringComparison.Ordinal)
            || !мебель.Contains("_построено.Add((плёнка, к => к.утепление >= 1));", StringComparison.Ordinal))
            плохо.Add("квартира: буржуйка видна без постройки, или генератор и утепление не видны");
        {
            var п = new Прогон(Пути.Данные, seed: 3, days: 1, журнал: new Журнал(0, false, TextWriter.Null));
            var я_ = п.h.people[сеанс.я.id];
            п.h.where(я_).shelter["генератор"] = 1;
            if (!Подача.Внутри(п.h, п.h.people[сеанс.я.id]).генератор)
                плохо.Add("квартира: генератор собран, а «что у меня дома» о нём не знает");
        }

        w($"  свежий дом: дверей {снаружи.Count}, следов нет; жильцов на плане {план.Count}");
        return плохо;
    }
}
