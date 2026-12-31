// Картинки моделей лежат сжатыми, как их держит видеокарта (31.12.2026, `конвейер/картинки_видеокарте.py`).
//
// Несжатые занимали 790 МБ при 256 «своих» у встроенной видеокарты, и всякая мелочь сверх них заводилась у
// драйвера отдельным куском: меню дёргалось, жизнь строилась девять секунд вместо трёх, а раз в пять секунд
// кадр стоял. Файлов `.import` в репозитории нет: на чистой копии проверять нечего — их ещё не сделал движок.

using System.Text.RegularExpressions;

namespace Дом.Консоль;

public static partial class Проверки
{
    /// <summary>Каждая ли картинка моделей сжата; рисунок в несколько клеток и то, что код читает по точкам, — нет.</summary>
    private static void Картинки_сжаты(string модели, Action<string> беда)
    {
        string проект = Path.GetDirectoryName(модели)!;
        var нет = new List<string>();
        foreach (string файл in Directory.EnumerateFiles(модели, "*.import", SearchOption.AllDirectories))
        {
            string имя = Path.GetRelativePath(модели, файл).Replace('\\', '/')[..^7], текст = File.ReadAllText(файл);
            if (!текст.Contains("importer=\"texture\"", StringComparison.Ordinal) || текст.Contains("compress/mode=2", StringComparison.Ordinal)
                || имя.StartsWith("граффити/", StringComparison.Ordinal) || имя == "склад/net.png")
                continue;
            string готовая = Path.Combine(проект, Regex.Match(текст, @"(?m)^path(?:\.\w+)?=""res://(.+?)""").Groups[1].Value);
            if (!File.Exists(готовая))
                continue;
            byte[] шапка = new byte[16];
            using (var поток = File.OpenRead(готовая))
                поток.ReadExactly(шапка);
            if (Math.Min(BitConverter.ToInt32(шапка, 8), BitConverter.ToInt32(шапка, 12)) >= 32)
                нет.Add(имя);
        }
        if (нет.Count > 0)
            беда($"картинок моделей не сжато: {нет.Count} ({string.Join(", ", нет.Take(3))}) — `python -X utf8 конвейер/картинки_видеокарте.py сжать`, потом `--import`");
    }
}
