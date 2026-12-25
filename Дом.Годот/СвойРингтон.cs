// Звонок телефона героя: обычный — или свой, выбранный игроком (25.12.2026).
//
// Что за файл годится, решает `Дом.Экран.Рингтон`; здесь — поток движка,
// громкость вровень с обычным и окно выбора зовёт `НастройкиUI`.
//
// Телефон один, и звонит он одинаково: в прологе (`ТелефонUI.Входящий`)
// и в конце на кухне (`Конец3D.Звонок`) — звонок тот же, узнаваемый.
//
// Копия пропала или испортилась — молча звонит обычный: проверяется при
// применении настроек, до первого звонка, а не посреди него.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public static class СвойРингтон
{
    /// <summary>Громкость обычного звонка, дБ.</summary>
    private const float ДБ = -9f;

    private static AudioStreamMP3? _свой;
    private static float _поправка;

    /// <summary>Свой выбран и цел.</summary>
    public static bool есть => _свой is not null;

    /// <summary>Что звонит — петлёй, пока не взяли трубку.</summary>
    public static AudioStream? Звонок => _свой ?? Звуки.Взять("звонок_телефона", петля: true);

    /// <summary>И как громко.</summary>
    public static float Громко => _свой is null ? ДБ : ДБ + _поправка;

    /// <summary>По настройкам: выбран свой и копия цела — звонит он.</summary>
    public static void Применить(Настройки н)
    {
        _свой = null;
        if (н.рингтон.Length == 0)
            return;
        if (Рингтон.Прочесть(Пути.Рингтон, out var беда) is { } б)
            _свой = Поток(б);
        if (_свой is null)
            GD.Print($"[рингтон] свой не звучит ({беда ?? Рингтон.НЕ_MP3}) — звонит обычный");
        else
            _поправка = (float)Рингтон.Поправка(Уровни(_свой));
    }

    /// <summary>Игрок выбрал файл. Беда — прежний звонок остаётся.</summary>
    public static string? Выбрать(Настройки н, string путь)
    {
        if (Рингтон.Взять(путь, Пути.Рингтон, б => Поток(б) is not null) is string беда)
            return беда;
        н.рингтон = Рингтон.Имя(путь);
        Применить(н);
        return есть ? null : Рингтон.НЕ_MP3;
    }

    /// <summary>Поток из байтов — или null: движок его не разобрал.</summary>
    private static AudioStreamMP3? Поток(byte[] б)
    {
        var п = AudioStreamMP3.LoadFromBuffer(б);
        if (п is null || п.GetLength() < 0.3)
            return null;
        п.Loop = true;
        return п;
    }

    /// <summary>Уровни первых пятнадцати секунд, по полсекунды, дБ.</summary>
    private static List<double> Уровни(AudioStreamMP3 п)
    {
        var уровни = new List<double>();
        var игра = п.InstantiatePlayback();
        игра.Start(0);
        int окно = (int)(AudioServer.GetMixRate() / 2);
        int сколько = (int)System.Math.Clamp(п.GetLength() * 2, 1, 30);
        for (int i = 0; i < сколько; i++)
        {
            double сумма = 0;
            var кадры = игра.MixAudio(1f, окно);
            foreach (var к in кадры)
                сумма += (к.X * к.X + к.Y * к.Y) * 0.5;
            уровни.Add(10 * System.Math.Log10(сумма / System.Math.Max(1, кадры.Length) + 1e-12));
        }
        игра.Stop();
        return уровни;
    }
}
