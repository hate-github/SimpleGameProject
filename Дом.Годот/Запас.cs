// Модели мира читаются с диска впрок (27.12.2026). Мир строится одним кадром, и две
// трети этого кадра — чтение файлов: жизнь начиналась семь секунд чёрного экрана, и
// каждая следующая — столько же, потому что между жизнями прежний мир всё отпускал.
// Теперь их читают потоки, пока игрок в меню, и держат до выхода из игры: столько же
// памяти, сколько мир и так занимает всю жизнь. Нажал «дальше» раньше, чем дочитали, —
// остальное прочтёт сама постройка, как прежде.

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
    public static readonly string[] ПОЗЖЕ = { "зал", "колония", "сценки" };

    /// <summary>Столько файлов читается разом: больше — меню дёргается.</summary>
    public const int РАЗОМ = 4;

    private const string МОДЕЛИ = "res://модели";

    private static readonly Queue<string> _ждут = new();
    private static readonly List<string> _читают = new();
    private static readonly List<Resource> _держим = new();
    private static bool _готово, _начали;

    public static string Сколько => $"держим {_держим.Count}, читают {_читают.Count}, ждут {_ждут.Count}";

    /// <summary>Кадр меню. Дочитали — одна проверка и выход.</summary>
    public static void Кадр()
    {
        if (_готово)
            return;
        if (!_начали)
        {
            _начали = true;
            foreach (string папка in ПАПКИ)
                foreach (string файл in ResourceLoader.ListDirectory(папка.Length == 0 ? МОДЕЛИ : МОДЕЛИ + "/" + папка))
                    if (файл.EndsWith(".glb", System.StringComparison.Ordinal) || файл.EndsWith(".fbx", System.StringComparison.Ordinal))
                        _ждут.Enqueue(папка.Length == 0 ? $"{МОДЕЛИ}/{файл}" : $"{МОДЕЛИ}/{папка}/{файл}");
        }
        for (int i = _читают.Count - 1; i >= 0; i--)
        {
            var как = ResourceLoader.LoadThreadedGetStatus(_читают[i]);
            if (как == ResourceLoader.ThreadLoadStatus.InProgress)
                continue;
            if (как == ResourceLoader.ThreadLoadStatus.Loaded && ResourceLoader.LoadThreadedGet(_читают[i]) is { } есть)
                _держим.Add(есть);
            _читают.RemoveAt(i);
        }
        while (_читают.Count < РАЗОМ && _ждут.Count > 0)
        {
            string путь = _ждут.Dequeue();
            if (ResourceLoader.LoadThreadedRequest(путь) == Error.Ok)
                _читают.Add(путь);
        }
        _готово = _читают.Count == 0 && _ждут.Count == 0;
        if (_готово)
            GD.Print($"[запас] моделей мира прочитано впрок: {_держим.Count}, через {Time.GetTicksMsec()} мс от запуска");
    }
}
