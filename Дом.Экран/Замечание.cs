// Замечание автора-тестировщика (клавиша `Клавиши.ЗАМЕЧАНИЕ`, просьба 24.12.2026).
//
// Автор играет и пишет замечания словами по памяти: «в подвале у стены что-то
// торчит», — а искать это место приходится пробами. Здесь замечание пишется
// там, где его заметили: слова человека, а всё остальное — где стоял, куда
// смотрел, какой день и час, какой экран открыт — игра знает сама.
//
// Движок (`Дом.Годот/ЗамечаниеUI.cs`) ловит клавишу, снимает кадр и собирает
// обстановку; что из этого пишется и под каким именем — здесь, без движка,
// чтобы проверялось из консоли (раздел «замечание»).
//
// Три правила.
//
//  · **Запись самостоятельна.** Её читают через неделю и на другой сборке:
//    зерно, день и час, шаг сценария и версия лежат в каждой.
//  · **Чего не знаем — того нет.** В меню нет ни дня, ни места: поля просто
//    не пишутся, а не пишутся нулями — ноль прочли бы как день и час.
//  · **Ничего не затирать.** Два замечания за секунду — два имени.

using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Дом.Экран;

/// <summary>Где герой: координаты мира, имя места и куда смотрит (градусы:
/// рыск и наклон).</summary>
public sealed record ГдеГерой(double x, double y, double z, string место, double рыск, double наклон);

/// <summary>На что смотрели: слова игры («соседка из кв.6»), её же ключ
/// («сосед:лида») и что на самом деле на луче — узел движка и точка в мире.
/// Последнее — для вещей, до которых игре дела нет: стена, щель, модель.</summary>
public sealed record ПодПрицелом(string слова, string ключ, string узел, (double x, double y, double z)? точка);

/// <summary>Что игра знает о миге, когда нажали клавишу. Пусто — неизвестно.</summary>
public sealed record МигИгры
{
    public string сборка { get; init; } = "";
    public long? зерно { get; init; }
    public string герой { get; init; } = "";
    /// <summary>Которая это жизнь, с первой.</summary>
    public int? жизнь { get; init; }
    /// <summary>День метели; до неё — отрицательный, как в прологе.</summary>
    public int? день { get; init; }
    public double? час { get; init; }
    public ГдеГерой? где { get; init; }
    public ПодПрицелом? прицел { get; init; }
    /// <summary>Открытые экраны, верхний — первым; никакого — пусто.</summary>
    public IReadOnlyList<string> экраны { get; init; } = Array.Empty<string>();
    public string мини_игра { get; init; } = "";
    public string сценарий { get; init; } = "";
    /// <summary>Недавние просадки кадра (`Просадки`); не было — пусто.</summary>
    public string кадр { get; init; } = "";
    /// <summary>Почему обстановка не прочлась, если не прочлась.</summary>
    public string беда { get; init; } = "";
}

public static class Замечание
{
    public const int ДЛИНА = 2000;

    /// <summary>Есть ли что записать: пустая строка — не замечание.</summary>
    public static bool Годится(string? слова) => !string.IsNullOrWhiteSpace(слова);

    /// <summary>
    /// Имя пары файлов без расширения — по времени: сортировка по имени
    /// и есть порядок замечаний. Занято — «_2», «_3»…: прошлое не затирается.
    /// </summary>
    public static string Имя(DateTime когда, Func<string, bool> занято)
    {
        string имя = когда.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
        if (!занято(имя))
            return имя;
        int n = 2;
        while (занято($"{имя}_{n}"))
            n++;
        return $"{имя}_{n}";
    }

    /// <summary>«1.0.0+7f68c3ee5a…» и время сборки → «7f68c3ee от 2026-12-24 19:40».
    /// Коммита в версии нет (собрано вне репозитория) — версия как есть.</summary>
    public static string Сборка(string версия, DateTime? собрано)
    {
        int плюс = версия.IndexOf('+');
        string что = плюс < 0 ? версия : версия[(плюс + 1)..];
        if (плюс >= 0 && что.Length > 8)
            что = что[..8];
        string когда = собрано?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "";
        return что.Length == 0 ? когда : когда.Length == 0 ? что : $"{что} от {когда}";
    }

    /// <summary>Час дня человеку: 13.5 → «13:30». Минуты вниз: 13:59.9 — ещё не 14:00.</summary>
    public static string Часы(double час)
    {
        int минут = (int)Math.Floor(час * 60 + 1e-6);
        return string.Create(CultureInfo.InvariantCulture, $"{Math.DivRem(минут, 60, out int м) % 24:00}:{м:00}");
    }

    private static readonly JsonSerializerOptions КАК_ПИСАТЬ = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,     // кириллица остаётся читаемой
    };

    /// <summary>Запись рядом со снимком. <paramref name="снимок"/> — имя файла
    /// или null: кадра нет (окна нет, движок не отдал) — слова всё равно пишутся.</summary>
    public static string ВJson(string слова, DateTime когда, string? снимок, МигИгры миг)
    {
        var о = new JsonObject
        {
            ["слова"] = слова.Trim(),
            ["когда"] = когда.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        };
        void Слово(JsonObject куда, string ключ, string что)
        {
            if (что.Length > 0)
                куда[ключ] = что;
        }
        Слово(о, "снимок", снимок ?? "");
        Слово(о, "сборка", миг.сборка);
        if (миг.зерно is long зерно)
            о["зерно"] = зерно;
        Слово(о, "герой", миг.герой);
        if (миг.жизнь is int жизнь)
            о["жизнь"] = жизнь;
        if (миг.день is int день)
            о["день"] = день;
        if (миг.час is double час)
        {
            о["час"] = Число(час);
            о["часы"] = Часы(час);
        }
        if (миг.где is { } г)
        {
            var где = new JsonObject();
            Слово(где, "место", г.место);
            Точка(где, г.x, г.y, г.z);
            где["рыск"] = Число(г.рыск);
            где["наклон"] = Число(г.наклон);
            о["где"] = где;
        }
        if (миг.прицел is { } п)
        {
            var прицел = new JsonObject();
            Слово(прицел, "слова", п.слова);
            Слово(прицел, "ключ", п.ключ);
            Слово(прицел, "узел", п.узел);
            if (п.точка is { } т)
                Точка(прицел, т.x, т.y, т.z);
            if (прицел.Count > 0)
                о["прицел"] = прицел;
        }
        if (миг.экраны.Count > 0)
            о["экраны"] = new JsonArray(миг.экраны.Select(э => (JsonNode?)JsonValue.Create(э)).ToArray());
        Слово(о, "мини-игра", миг.мини_игра);
        Слово(о, "сценарий", миг.сценарий);
        Слово(о, "кадр", миг.кадр);
        Слово(о, "беда", миг.беда);
        return о.ToJsonString(КАК_ПИСАТЬ);
    }

    private static void Точка(JsonObject куда, double x, double y, double z)
    {
        куда["x"] = Число(x);
        куда["y"] = Число(y);
        куда["z"] = Число(z);
    }

    /// <summary>До сотых: сантиметр и минута. Нечисло JSON не держит — оно уронило бы запись.</summary>
    private static JsonNode? Число(double ч) => double.IsFinite(ч) ? JsonValue.Create(Math.Round(ч, 2)) : null;
}
