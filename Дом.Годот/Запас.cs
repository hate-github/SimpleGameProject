// Модели мира читаются с диска впрок (27.12.2026). Мир строится одним кадром, и две
// трети этого кадра — чтение файлов: жизнь начиналась семь секунд чёрного экрана, и
// каждая следующая — столько же, потому что между жизнями прежний мир всё отпускал.
// Теперь их читают в меню по одной, с передышкой, и держат до выхода из игры: столько
// же памяти, сколько мир и так занимает всю жизнь. Нажал «дальше» раньше, чем
// дочитали, — остальное прочтёт сама постройка, как прежде.
//
// За моделями — звуки и музыка: каждый впервые прозвучавший читался посреди шага, а пьеса
// меняется как раз в стук, в налёт, на вылазке (F2 27.12 вечером, № 31).
//
// Потоками (`LoadThreadedRequest`) не читать: движок падал в меню в двух запусках
// из восьми — нарушение доступа внутри него самого.
//
// Снег в меню при этом не дёргается (F2 31.12: «микрофризы в главном меню»). Самые долгие файлы —
// до первого кадра, под заставкой; остальные — кусками: картинки модели порознь, потом сама модель,
// и на кадр — не дольше нескольких миллисекунд. С диска всё поднимает заранее свой поток, без движка.
// Дорого было не чтение, а видеопамять: картинки лежали несжатыми (`конвейер/картинки_видеокарте.py`).

using Godot;

namespace Дом.Годот;

public static class Запас
{
    /// <summary>Из чего строится мир — и люди с клипами: первая фигура (кассирша) ставится
    /// той же постройкой. Пустая строка — сама папка моделей. Новое место в игре — строка сюда.</summary>
    public static readonly string[] ПАПКИ =
    {
        "", "бункер", "в_руках", "в_руках/код", "гараж", "двор", "дом", "еда", "завод", "здания", "кабинеты", "квартиры", "кухня", "магазин",
        "мебель", "печь", "подвал", "подъезд", "промзона", "пустырь", "руки", "садовая", "сантехника", "склад",
        "строймаг", "тело", "участок", "фасад", "хозмаг", "люди", "причёски", "анимации",
    };

    /// <summary>Этих впрок не держат: берут по одному, когда дошло, и не посреди шага.</summary>
    public static readonly string[] ПОЗЖЕ = { "зал", "колония" };

    /// <summary>Что звучит: после моделей.</summary>
    public static readonly string[] ЗВУЧИТ = { "звуки", "звуки/код", "музыка" };

    /// <summary>Столы мини-игр — самыми последними: без них первое касание плиты, замка и
    /// решётки камеры стояло по полсекунды (F2 27.12 вечером, № 31).</summary>
    public static readonly string[] СЦЕНКИ = { "сценки" };

    /// <summary>Эти дольше десятка миллисекунд и одним куском: читаются до первого кадра меню.
    /// Какой просится сюда — скажет строка «[запас]» в журнале.</summary>
    public static readonly string[] ТЯЖЁЛЫЕ =
    {
        "модели/дом/дом.glb", "модели/квартиры/вещи_соседей.glb", "модели/квартиры/прихожая.glb", "модели/магазин/магазин.glb",
        "модели/мебель/Wardrobe.glb", "модели/сценки/ChopYard.glb", "модели/сценки/PryLeafWood.glb", "модели/люди/мужчина.fbx",
        "музыка/тревога.ogg", "музыка/тройка.ogg", "музыка/ямщик.ogg",
    };

    /// <summary>Столько миллисекунд читают в кадре. Кусок вышел дольше — после него столько же раз отдыхают.</summary>
    public const double НА_КАДР_МС = 4.0;

    private const string МОДЕЛИ = "res://модели";

    private static readonly Queue<string> _ждут = new();
    private static readonly Queue<string> _картинки = new();
    /// <summary>Чьи картинки сейчас читают: за ними — сам файл.</summary>
    private static string? _чья;
    private static readonly List<Resource> _держим = new();
    private static bool _готово = true;
    private static int _отдых, _файлов;
    private static double _всего, _худший;
    private static string _чей = "";

    /// <summary>До меню: список файлов — обход папок стоит двести миллисекунд — и самые долгие из них.</summary>
    public static void Начать()
    {
        С_диска();
        Модели(ПАПКИ);
        foreach (string папка in ЗВУЧИТ)
            foreach (string файл in ResourceLoader.ListDirectory($"res://{папка}"))
                if (файл.EndsWith(".mp3", System.StringComparison.Ordinal) || файл.EndsWith(".wav", System.StringComparison.Ordinal)
                    || файл.EndsWith(".ogg", System.StringComparison.Ordinal))
                    _ждут.Enqueue($"res://{папка}/{файл}");
        Модели(СЦЕНКИ);
        _готово = _ждут.Count == 0;
        ulong т = Time.GetTicksUsec();
        foreach (string файл in ТЯЖЁЛЫЕ)
            if (ResourceLoader.Exists("res://" + файл))        // песни радио в репозитории не лежат
                Прочесть("res://" + файл);
        GD.Print($"[запас] до меню: {ТЯЖЁЛЫЕ.Length} за {(Time.GetTicksUsec() - т) / 1000.0:0} мс, впереди файлов {_ждут.Count}");
        (_всего, _худший, _чей) = (0, 0, "");
    }

    /// <summary>Файл игры — в память системы, своим потоком и мимо движка: первый запуск после включения
    /// компьютера читал с диска вчетверо дольше второго.</summary>
    private static void С_диска()
    {
        if (!OS.HasFeature("template"))
            return;
        string игра = System.IO.Path.ChangeExtension(OS.GetExecutablePath(), ".pck");
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                using var файл = new System.IO.FileStream(игра, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite);
                byte[] кусок = new byte[1 << 20];
                while (файл.Read(кусок, 0, кусок.Length) > 0) { }
            }
            catch (System.IO.IOException) { }                    // не вышло — прочтёт сам движок, как прежде
            catch (System.UnauthorizedAccessException) { }
        });
    }

    private static void Модели(string[] папки)
    {
        foreach (string папка in папки)
            foreach (string файл in ResourceLoader.ListDirectory(папка.Length == 0 ? МОДЕЛИ : МОДЕЛИ + "/" + папка))
                if (файл.EndsWith(".glb", System.StringComparison.Ordinal) || файл.EndsWith(".fbx", System.StringComparison.Ordinal))
                    _ждут.Enqueue(папка.Length == 0 ? $"{МОДЕЛИ}/{файл}" : $"{МОДЕЛИ}/{папка}/{файл}");
    }

    /// <summary>Кадр меню: куски, пока не вышло время кадра. Дочитали — одна проверка и выход.</summary>
    public static void Кадр()
    {
        if (_готово || _отдых-- > 0)
            return;
        double мс = 0;
        while (!_готово && мс < НА_КАДР_МС)
            мс += Кусок();
        _отдых = (int)(мс / НА_КАДР_МС) - 1;
        if (_готово)
            GD.Print($"[запас] прочитано впрок: файлов {_файлов}, вещей {_держим.Count}, за {_всего:0} мс, дольше всего кусок {_худший:0} — {_чей}; "
                     + $"через {Time.GetTicksMsec()} мс от запуска; картинки и сетки {Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576.0:0} МБ");
    }

    /// <summary>Одна картинка модели, а кончились картинки — сама модель. Сколько заняло, мс.</summary>
    private static double Кусок()
    {
        ulong т = Time.GetTicksUsec();
        double мс;
        if (_картинки.Count > 0)
            мс = Прочесть(_картинки.Dequeue());
        else if (_чья is { } файл)
        {
            мс = Прочесть(файл);
            _чья = null;
            _файлов++;
            _готово = _ждут.Count == 0;
        }
        else
        {
            _чья = _ждут.Dequeue();
            foreach (string что in ResourceLoader.GetDependencies(_чья))
                _картинки.Enqueue(что.Contains("::") ? что[(что.LastIndexOf("::", System.StringComparison.Ordinal) + 2)..] : что);
            мс = (Time.GetTicksUsec() - т) / 1000.0;
        }
        return мс;
    }

    private static double Прочесть(string файл)
    {
        ulong т = Time.GetTicksUsec();
        if (GD.Load<Resource>(файл) is { } есть)
            _держим.Add(есть);
        double мс = (Time.GetTicksUsec() - т) / 1000.0;
        _всего += мс;
        if (мс > _худший)
            (_худший, _чей) = (мс, файл);
        if (мс > 2 * НА_КАДР_МС && Пути.Песочница)
            GD.Print($"[запас] {мс:0} мс — {файл}");
        return мс;
    }
}
