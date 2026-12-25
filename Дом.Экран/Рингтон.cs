// Свой звонок телефона (просьба автора 25.12.2026: «загрузить собственный
// рингтон… также нужно ограничить размер файла… чтобы игра не сломалась»).
//
// Игрок выбирает mp3 в настройках (вкладка «Звук»), файл копируется к
// настройкам (`Рингтон.ФАЙЛ`), имя пишется в них же (`Настройки.рингтон`).
// Играет его движок (`Дом.Годот/СвойРингтон.cs`), а что годится — решается
// здесь, без него: чужой файл ломается у живого человека.
//
// Три правила.
//
//  · **Сперва размер, потом чтение.** Фильм с расширением mp3 не должен
//    оказаться в памяти целиком, чтобы его отвергли.
//  · **Имени не верить.** mp3 — это кадры, идущие друг за другом, а не
//    расширение: проверяется цепочка из нескольких, после метки с обложкой.
//  · **Не вышло — прежний цел.** Новый пишется рядом и встаёт на место
//    одним переименованием, когда проверен уже движком.

using System.Text;

namespace Дом.Экран;

public static class Рингтон
{
    /// <summary>Копия выбранного — рядом с настройками.</summary>
    public const string ФАЙЛ = "рингтон.mp3";

    /// <summary>Предел размера: четыре минуты в лучшем качестве — для звонка
    /// с запасом, а в памяти незаметно.</summary>
    public const int ПРЕДЕЛ_МБ = 10;
    public const long ПРЕДЕЛ = ПРЕДЕЛ_МБ * 1024L * 1024L;

    /// <summary>Сколько кадров подряд должно сойтись, чтобы это было mp3:
    /// один похожий заголовок найдётся в любом файле.</summary>
    public const int КАДРОВ = 4;

    /// <summary>Как далеко от начала звука искать первый кадр.</summary>
    private const int ИСКАТЬ = 64 * 1024;

    public const string ПУСТОЙ = "файл пустой";
    public const string НЕ_MP3 = "это не mp3 или файл испорчен";
    public const string НЕ_ОТКРЫЛСЯ = "файл не открылся";
    public const string НЕ_СОХРАНИЛСЯ = "не удалось сохранить звонок";

    /// <summary>Что не так с размером — или null.</summary>
    public static string? Размер(long байт)
        => байт <= 0 ? ПУСТОЙ
         : байт > ПРЕДЕЛ ? $"файл больше {ПРЕДЕЛ_МБ} МБ"
         : null;

    /// <summary>Имя для настроек и экрана: только имя, без папок и мусора.</summary>
    public static string Имя(string путь)
    {
        string имя = путь[(путь.LastIndexOfAny(new[] { '/', '\\' }) + 1)..];
        var чисто = new StringBuilder();
        foreach (var р in имя.EnumerateRunes())
            if (!Rune.IsControl(р) && чисто.Length < 120)
                чисто.Append(р.ToString());
        return чисто.ToString().Trim();
    }

    /// <summary>
    /// Прочитать файл, если он годится. Размер — до чтения; и читается
    /// не больше предела, даже если файл за это время вырос.
    /// </summary>
    public static byte[]? Прочесть(string путь, out string? беда)
    {
        try
        {
            var о = new FileInfo(путь);
            if (!о.Exists)
            {
                беда = НЕ_ОТКРЫЛСЯ;
                return null;
            }
            беда = Размер(о.Length);
            if (беда is not null)
                return null;
            using var поток = new FileStream(путь, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var б = new byte[о.Length];
            int есть = поток.ReadAtLeast(б, б.Length, throwOnEndOfStream: false);
            if (есть < б.Length)
                Array.Resize(ref б, есть);
            беда = Mp3(б) ? null : НЕ_MP3;
            return беда is null ? б : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException
                                      or NotSupportedException or System.Security.SecurityException)
        {
            беда = НЕ_ОТКРЫЛСЯ;
            return null;
        }
    }

    /// <summary>
    /// Взять файл игрока: прочесть, спросить движок, играется ли он
    /// (<paramref name="играется"/>), и положить копией на место прежнего.
    /// Возвращает беду — тогда прежний звонок цел — или null.
    /// </summary>
    public static string? Взять(string откуда, string куда, Func<byte[], bool> играется)
    {
        if (Прочесть(откуда, out var беда) is not { } б)
            return беда;
        if (!играется(б))
            return НЕ_MP3;
        string рядом = куда + ".новый";
        try
        {
            File.WriteAllBytes(рядом, б);
            File.Move(рядом, куда, overwrite: true);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            try
            {
                File.Delete(рядом);
            }
            catch (Exception e2) when (e2 is IOException or UnauthorizedAccessException)
            {
                // обломок рядом ничему не мешает: следующий выбор его перепишет
            }
            return НЕ_СОХРАНИЛСЯ;
        }
    }

    /// <summary>mp3 ли это: после метки ID3 — <see cref="КАДРОВ"/> кадра подряд,
    /// каждый там, где кончился прежний.</summary>
    public static bool Mp3(ReadOnlySpan<byte> б)
    {
        int начало = 0;
        // метка ID3v2 с названием и обложкой: длина — по семь бит в байте
        if (б.Length > 10 && б[0] == 'I' && б[1] == 'D' && б[2] == '3')
            начало = 10 + ((б[6] & 0x7f) << 21 | (б[7] & 0x7f) << 14 | (б[8] & 0x7f) << 7 | б[9] & 0x7f);
        for (int i = начало; i < б.Length - 4 && i < начало + ИСКАТЬ; i++)
        {
            int где = i, сошлось = 0;
            while (сошлось < КАДРОВ && Кадр(б, где) is int длина && где + длина <= б.Length)
            {
                где += длина;
                сошлось++;
            }
            if (сошлось == КАДРОВ)
                return true;
        }
        return false;
    }

    private static readonly int[] КБИТ_1 = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320 };
    private static readonly int[] КБИТ_2 = { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160 };
    private static readonly int[] ЧАСТОТЫ = { 44100, 48000, 32000 };

    /// <summary>Длина кадра MPEG Layer III с этого места — или null: не кадр.</summary>
    private static int? Кадр(ReadOnlySpan<byte> б, int где)
    {
        if (где + 4 > б.Length || б[где] != 0xff || (б[где + 1] & 0xe0) != 0xe0)
            return null;
        int версия = б[где + 1] >> 3 & 3;           // 3 — MPEG-1, 2 — MPEG-2, 0 — 2.5
        int слой = б[где + 1] >> 1 & 3;             // 1 — Layer III
        int кбит = б[где + 2] >> 4, частота = б[где + 2] >> 2 & 3;
        if (версия == 1 || слой != 1 || кбит is 0 or 15 || частота == 3)
            return null;
        int гц = ЧАСТОТЫ[частота] / (версия == 3 ? 1 : версия == 2 ? 2 : 4);
        int бит = (версия == 3 ? КБИТ_1 : КБИТ_2)[кбит] * 1000;
        return (версия == 3 ? 144 : 72) * бит / гц + (б[где + 2] >> 1 & 1);
    }

    // ------------------------------------------------------------ громкость

    /// <summary>Как звучит обычный звонок в своих ударах, дБ (замер записи).</summary>
    public const double ОБЫЧНЫЙ_ДБ = -15.5;

    /// <summary>
    /// На сколько поправить громкость своего, чтобы он звонил как обычный:
    /// песня с пластинки записана вдвое-вчетверо громче маримбы и ночью
    /// в тихой квартире оглушила бы. <paramref name="окна"/> — уровни по
    /// полсекунды, дБ; берётся громкая часть, а не среднее: тихое вступление
    /// иначе подняло бы припев.
    /// </summary>
    public static double Поправка(IReadOnlyList<double> окна)
    {
        var слышно = окна.Where(д => д > -50).OrderBy(д => д).ToList();
        if (слышно.Count == 0)
            return 0;
        return Math.Clamp(ОБЫЧНЫЙ_ДБ - слышно[(int)((слышно.Count - 1) * 0.8)], -18, 6);
    }
}
