// Что видно в ящике, когда крышку проломили (F2 25.12.2026, автор: «содержимое ящика должно быть не
// просто какая-то коробочка, а меняться в зависимости от лута»). Добыча — тем же счётом, что запас
// героя («еда», «железо», «топливо», «лекарства»); каждая единица — кучка или пара банок на своём
// месте. Рисует `СитуацияUI.Топориком`, ставит `ВещиНаДоске.В_ящик`, проверка — раздел «замки».

namespace Дом.Экран;

public static class ЛутЯщика
{
    public enum Банка { НЕТ, СТОИТ, ЛЕЖИТ }

    /// <summary>Одна вещь в ящике: модель, место на поле, поворот; у банок — как лежит.</summary>
    public readonly record struct Кучка(string файл, float x, float y, float угол, Банка банка = Банка.НЕТ);

    /// <summary>Мест в ящике — три на два; над чем лежит, и какой мерой банки (поле).</summary>
    public const int МЕСТ = 6;
    public const float ДНО = 0.022f, БАНКА_Ш = 0.125f, БАНКА_В = 0.128f;
    private const float ШАГ_X = 0.32f, ШАГ_Y = 0.33f;

    public const string ГВОЗДИ = "модели/сценки/CrateNails.glb", ПРОВОЛОКА = "модели/сценки/CrateWire.glb",
                        ПЕТЛИ = "модели/сценки/CrateHinge.glb", УГОЛЬ = "модели/сценки/CrateCoal.glb",
                        ЛЕКАРСТВА = "модели/сценки/CrateMeds.glb";

    /// <summary>Банки — те же, что на полке у героя (`data/еда.json`).</summary>
    public static readonly string[] БАНКИ =
    {
        "модели/еда/Canned pork.fbx#pork unopen fresh", "модели/еда/Canned beef.fbx#beef unopen fresh",
        "модели/еда/Canned peas.fbx#peas unopen fresh", "модели/еда/Canned condensed milk.fbx#condensed milk unopen",
    };

    // гвозди, проволока и петли — железо (27.12: доски и железо врозь); доски — это сам ящик, внутри их не видно
    private static readonly string[] ЖЕЛЕЗКИ = { ГВОЗДИ, ПРОВОЛОКА, ПЕТЛИ };

    /// <summary>Что бывает в ящике: чем больше чего нашлось, тем больше мест занято; пустой — солома.</summary>
    public static IReadOnlyList<Кучка> Разложить(IReadOnlyDictionary<string, double> добыча, int зерно)
    {
        var г = new ГенКухни(зерно);
        var места = Enumerable.Range(0, МЕСТ).OrderBy(_ => г.Д()).ToList();
        var вещи = new List<Кучка>();
        int занято = 0;
        (float x, float y) Место()
        {
            int м = места[занято++];
            return ((Топором.ЛЕВО + Топором.ПРАВО) / 2 + (м % 3 - 1) * ШАГ_X + (float)г.Д(-0.02, 0.02),
                    0.5f + (м / 3 - 0.5f) * ШАГ_Y + (float)г.Д(-0.012, 0.012));
        }
        int Сколько(string что, double в_месте) => Math.Min(МЕСТ - занято, (int)Math.Ceiling(добыча.GetValueOrDefault(что) / в_месте - 1e-9));

        for (int n = Сколько("еда", 2), i = 0; i < n; i++)
        {
            var (x, y) = Место();
            int какая = г.Ц(БАНКИ.Length);
            bool две = добыча["еда"] - 2 * i > 1.0;
            // одна лежит этикеткой к нам, другая рядом стоит
            float угол = (float)г.Д(-0.5, 0.5);
            вещи.Add(new Кучка(БАНКИ[какая], x - (две ? 0.075f : 0f), y, угол, Банка.ЛЕЖИТ));
            if (две)
                вещи.Add(new Кучка(БАНКИ[(какая + г.Ц(2)) % БАНКИ.Length], x + 0.075f, y + 0.02f, (float)г.Д(0, 6.28), Банка.СТОИТ));
        }
        for (int n = Сколько("лекарства", 1), i = 0; i < n; i++)
        {
            var (x, y) = Место();
            вещи.Add(new Кучка(ЛЕКАРСТВА, x, y, (float)г.Д(-0.35, 0.35)));
        }
        int первый = г.Ц(ЖЕЛЕЗКИ.Length);
        for (int n = Сколько("железо", 1), i = 0; i < n; i++)
        {
            var (x, y) = Место();
            вещи.Add(new Кучка(ЖЕЛЕЗКИ[(первый + i) % ЖЕЛЕЗКИ.Length], x, y, (float)г.Д(-3.1, 3.1)));
        }
        for (int n = Сколько("топливо", 1), i = 0; i < n; i++)
        {
            var (x, y) = Место();
            вещи.Add(new Кучка(УГОЛЬ, x, y, (float)г.Д(-3.1, 3.1)));
        }
        return вещи;
    }

    /// <summary>Чья-то добыча наугад — для стенда и там, где её не назвали.</summary>
    public static IReadOnlyDictionary<string, double> Случайный(int зерно)
    {
        var г = new ГенКухни(unchecked(зерно * 31 + 7));
        return г.Ц(6) switch
        {
            0 => new Dictionary<string, double> { ["еда"] = 3 + г.Ц(6) },
            1 => new Dictionary<string, double> { ["железо"] = 2 + г.Ц(4) },
            2 => new Dictionary<string, double> { ["топливо"] = 2 + г.Ц(4) },
            3 => new Dictionary<string, double> { ["лекарства"] = 1 + г.Ц(3), ["еда"] = г.Ц(3) },
            4 => new Dictionary<string, double> { ["железо"] = 1 + г.Ц(2), ["еда"] = 2 + г.Ц(3) },
            _ => new Dictionary<string, double> { ["топливо"] = 1 + г.Ц(2), ["железо"] = 1 + г.Ц(3) },
        };
    }
}
