// Свои плакаты в гараже (просьба автора 30.11.2026; `конвейер/плакаты.py`).
// В модели гаража стояли настоящие советские плакаты, права на которые
// у наследников художников. Свои вшиты прямо в модель — в `garage.fbx`
// у узлов Video «poster 1.jpg» и «poster 5.jpg» содержимое подменено
// (`конвейер/fbx_bin.py`), подмены в коде нет:
//
//  1. **В модели — свои.** Картинки узлов «poster 1.jpg» и «poster 5.jpg»
//     байт в байт равны `конвейер/плакаты/*.jpg`, а пропорции — как у старых
//     (148 × 214 и 324 × 214): иначе плакат ляжет на развёртку криво.
//  2. **Старых нет нигде в файле.** Ни одна вшитая картинка не равна старой
//     (сверка по MD5 — самих старых в репозитории нет).
//  3. **Godot достал свои.** `garage_16/17.png` — того же размера, что свои
//     (у старых был 148 × 214 и 324 × 214): импорт после правки модели прошёл.
//  4. **Плакаты по стенам** (просьба автора 01.12.2026): каждый из списка
//     `Мир.ПЛАКАТЫ_НА_СТЕНАХ` нарисован (`конвейер/плакаты_ещё.py`) и повешен,
//     лишних картинок нет, мир их вешает.
//  5. **Фон главного меню** — шейдер `ФонМенюUI` стоит в меню и написан
//     латиницей (кириллицу шейдеры Godot не принимают).

using System.Security.Cryptography;

namespace Дом.Консоль;

public static partial class Проверки
{
    private static readonly HashSet<string> СТАРЫЕ_ПЛАКАТЫ_MD5 = new(StringComparer.Ordinal)
    {
        "353dfa7bf1dd0b8647676f40b2d3aa31",   // poster 1.jpg, 148 × 214
        "8ea60620cc51be9de1d17bb141723143",   // poster 5.jpg, 324 × 214
    };

    public static List<string> Плакаты_(Action<string> w)
    {
        var плохо = new List<string>();
        string папка = Path.Combine(Пути.Корень, "Дом.Годот", "модели", "гараж");
        string свои_папка = Path.Combine(Пути.Корень, "конвейер", "плакаты");
        var вшитые = Вшитые_картинки(Path.Combine(папка, "garage.fbx"));

        foreach (var (в_модели, свой, извлечён, ш, в) in new[]
                 {
                     ("poster 1.jpg", "плакат_бензин.jpg", "garage_16.png", 148, 214),
                     ("poster 5.jpg", "плакат_инструмент.jpg", "garage_17.png", 324, 214),
                 })
        {
            string путь = Path.Combine(свои_папка, свой);
            if (!File.Exists(путь))
            {
                плохо.Add($"нет своего плаката конвейер/плакаты/{свой}");
                continue;
            }
            var б = File.ReadAllBytes(путь);
            var (пш, пв) = Размер_jpg(б);
            if (пв == 0 || Math.Abs((double)пш / пв - (double)ш / в) > 0.02 * ш / в)
                плохо.Add($"{свой}: {пш}×{пв} — пропорции не как у старого {в_модели} ({ш}×{в})");
            var там = вшитые.Where(к => к.файл.EndsWith(в_модели, StringComparison.Ordinal)).ToList();
            if (там.Count != 1)
                плохо.Add($"garage.fbx: картинок «{в_модели}» с содержимым {там.Count}, а не одна");
            else if (!там[0].байты.AsSpan().SequenceEqual(б))
                плохо.Add($"garage.fbx: «{в_модели}» — не {свой} (python конвейер/плакаты.py)");
            string png = Path.Combine(папка, извлечён);
            var (иш, ив) = File.Exists(png) ? Размер_png(File.ReadAllBytes(png)) : (0, 0);
            if ((иш, ив) != (пш, пв))
                плохо.Add($"{извлечён}: {иш}×{ив}, а свой {пш}×{пв} — Godot не достал из модели новый плакат (импорт)");
            w($"  {в_модели} → {свой}: {пш}×{пв}, {извлечён} {иш}×{ив}");
        }
        foreach (var (файл, байты) in вшитые)
            if (СТАРЫЕ_ПЛАКАТЫ_MD5.Contains(Convert.ToHexString(MD5.HashData(байты)).ToLowerInvariant()))
                плохо.Add($"garage.fbx: «{файл}» — старый советский плакат");
        w($"  вшитых картинок в модели: {вшитые.Count}");

        // ---- 4. плакаты по стенам (`конвейер/плакаты_ещё.py`, `Мир.Плакаты.cs`) ----
        string стены = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "Мир.Плакаты.cs"));
        var список = System.Text.RegularExpressions.Regex.Match(стены, @"ПЛАКАТЫ_НА_СТЕНАХ = new\[\]\s*\{([^}]*)\}");
        var имена = System.Text.RegularExpressions.Regex.Matches(список.Groups[1].Value, "\"([^\"]+)\"")
            .Select(m => m.Groups[1].Value).ToList();
        string картинки = Path.Combine(Пути.Корень, "Дом.Годот", "модели", "плакаты");
        if (имена.Count < 10)
            плохо.Add($"плакатов на стенах {имена.Count} — список в Мир.Плакаты.cs не прочитан или пуст");
        foreach (var имя in имена)
        {
            if (!File.Exists(Path.Combine(картинки, имя + ".jpg")))
                плохо.Add($"плакат «{имя}» висит, а картинки модели/плакаты/{имя}.jpg нет (python конвейер/плакаты_ещё.py)");
            if (!стены.Contains($"Плакат(\"{имя}\"", StringComparison.Ordinal)
                && !(имя is "свет" or "газ" && стены.Contains("\"свет\" : \"газ\"", StringComparison.Ordinal)))
                плохо.Add($"плакат «{имя}» в списке, а на стену не повешен");
        }
        if (Directory.Exists(картинки))
            foreach (var файл in Directory.GetFiles(картинки, "*.jpg").Select(Path.GetFileNameWithoutExtension))
                if (!имена.Contains(файл!, StringComparer.Ordinal))
                    плохо.Add($"картинка модели/плакаты/{файл}.jpg есть, а плаката нет нигде");
        if (!File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "Мир.cs")).Contains("Плакаты_развесить();", StringComparison.Ordinal))
            плохо.Add("мир не вешает плакаты: Плакаты_развесить() не зовётся");

        // ---- 5. фон главного меню (`ФонМенюUI`) ----
        string меню = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "ГлавноеМенюUI.cs"));
        if (!меню.Contains("ФонМенюUI _фон = new()", StringComparison.Ordinal))
            плохо.Add("главное меню без фона: ФонМенюUI не ставится");
        string фон = File.ReadAllText(Path.Combine(Пути.Корень, "Дом.Годот", "ФонМенюUI.cs"));
        int от = фон.IndexOf("КОД = \"\"\"", StringComparison.Ordinal), до = фон.LastIndexOf("\"\"\";", StringComparison.Ordinal);
        if (от < 0 || до < от)
            плохо.Add("фон меню: шейдер не найден");
        else if (фон[от..до].Skip(6).Any(c => c is >= 'А' and <= 'я' or 'ё' or 'Ё'))
            плохо.Add("фон меню: в шейдере кириллица — Godot такой шейдер не соберёт");
        // и звучит, пока видно (ночь 02.12, блок 9): вьюга и ходики, спряталось — тихо
        if (!фон.Contains("Звуки.Взять(\"вьюга\"", StringComparison.Ordinal) || !фон.Contains("Звуки.Взять(\"тиканье\"", StringComparison.Ordinal))
            плохо.Add("фон меню молчит: нет вьюги или ходиков");
        if (!фон.Contains("NotificationVisibilityChanged", StringComparison.Ordinal))
            плохо.Add("фон меню звучит и под игрой: не гаснет, когда меню спрятано");
        w($"  плакатов на стенах: {имена.Count} ({string.Join(", ", имена)}); фон меню — шейдер");
        return плохо;
    }

    /// <summary>Вшитые картинки FBX: имя файла узла Video и его содержимое.</summary>
    private static List<(string файл, byte[] байты)> Вшитые_картинки(string путь)
    {
        var out_ = new List<(string, byte[])>();
        void Обойти(IEnumerable<УзелFbx> узлы)
        {
            foreach (var у in узлы)
            {
                if (у.имя == "Video" && у.Один("RelativeFilename")?.св[0] is string файл
                    && у.Один("Content")?.св.FirstOrDefault() is byte[] { Length: > 0 } байты)
                    out_.Add((файл.Replace('\\', '/'), байты));
                Обойти(у.дети);
            }
        }
        Обойти(Fbx.Читать(путь));
        return out_;
    }

    private static (int ш, int в) Размер_png(byte[] б) =>
        б.Length < 24 ? (0, 0)
            : ((б[16] << 24) | (б[17] << 16) | (б[18] << 8) | б[19], (б[20] << 24) | (б[21] << 16) | (б[22] << 8) | б[23]);

    /// <summary>Размер JPEG по первому кадру SOF.</summary>
    private static (int ш, int в) Размер_jpg(byte[] б)
    {
        int p = 2;
        while (p + 9 < б.Length && б[p] == 0xFF)
        {
            byte m = б[p + 1];
            int длина = (б[p + 2] << 8) | б[p + 3];
            if (m is >= 0xC0 and <= 0xCF && m is not (0xC4 or 0xC8 or 0xCC))
                return ((б[p + 7] << 8) | б[p + 8], (б[p + 5] << 8) | б[p + 6]);
            p += 2 + длина;
        }
        return (0, 0);
    }
}
