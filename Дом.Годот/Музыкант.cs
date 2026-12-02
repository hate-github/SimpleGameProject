// Музыкант: играет пьесы (`Дом.Годот/музыка/*.ogg`, пишет их
// `конвейер/музыка_кодом.py`) по правилам `Дом.Экран.Музыка`.
//
// Один проигрыватель на шине «Музыка» (своя громкость в настройках). Работает
// и на паузе мира (карман, меню): музыка — не часть мира, её время своё.
// Пьеса играет раз; кончилась — тишина (`Музыка.Пауза`), потом следующая
// к месту. Сменилось место — гаснет за `Музыка.ГАСНЕТ` и уступает. Громкость
// меняется плавно: вниз быстро (под реплику радио), вверх медленно.
//
// «Точно воспроизводилась»: файла нет или он не грузится — строка в журнал
// и повтор через полминуты, а не тишина навсегда; узел ничего не ждёт
// от мира, кроме ответа «где мы» (`Где`), и без него играет как в меню.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

/// <summary>Где сейчас игрок — для выбора пьесы и громкости.</summary>
public readonly record struct МестоМузыки(bool в_меню, bool до_метели, double час,
                                          bool радио, bool сирена, bool разговор, bool дело);

public partial class Музыкант : Node
{
    /// <summary>Где игрок. Ставится корневым узлом; нет — как в меню.</summary>
    public System.Func<МестоМузыки>? Где { get; set; }

    private AudioStreamPlayer _игрок = null!;
    private readonly Dictionary<string, AudioStream?> _пьесы = new(System.StringComparer.Ordinal);
    private string? _играет;
    private bool _гаснет;
    private double _время, _тишина_до = Музыка.ПЕРВАЯ_ЧЕРЕЗ;
    private int _пауз;
    private float _доля;                      // громкость сейчас, линейно

    /// <summary>Что играет — или null, тишина (для проб и журнала).</summary>
    public string? играет => _играет;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Шины.Завести();
        _игрок = new AudioStreamPlayer { Bus = Шины.МУЗЫКА, VolumeDb = Музыка.МОЛЧИТ_ДБ, Name = "музыка" };
        AddChild(_игрок);
        _игрок.Finished += Кончилась;
    }

    private AudioStream? Пьеса(string имя)
    {
        if (_пьесы.TryGetValue(имя, out var есть))
            return есть;
        string путь = $"res://музыка/{имя}.ogg";
        AudioStream? поток = ResourceLoader.Exists(путь) ? GD.Load<AudioStream>(путь) : null;
        if (поток is AudioStreamOggVorbis ogg)
            ogg.Loop = false;                 // пьеса — раз, потом тишина
        if (поток is null)
            GD.PrintErr($"[музыка] нет пьесы {путь}");
        _пьесы[имя] = поток;
        return поток;
    }

    private void Начать(string имя)
    {
        if (Пьеса(имя) is not { } поток)
        {
            _пьесы.Remove(имя);               // попробовать снова — файл мог подоспеть
            _тишина_до = _время + 30;
            return;
        }
        _игрок.Stream = поток;
        _доля = Mathf.DbToLinear(Цель());
        _игрок.VolumeDb = Mathf.LinearToDb(_доля);
        _игрок.Play();
        _играет = имя;
        _гаснет = false;
        if (Пути_следить)
            GD.Print($"[музыка] {имя}");
    }

    /// <summary>Печатать ли в журнал, что заиграло (слежка корня).</summary>
    public bool Пути_следить { get; set; }

    private void Кончилась()
    {
        _играет = null;
        _гаснет = false;
        _тишина_до = _время + Музыка.Пауза(_пауз++);
    }

    private МестоМузыки Место() => Где?.Invoke() ?? new МестоМузыки(true, true, 12, false, false, false, false);

    private float Цель()
    {
        var м = Место();
        return Музыка.ГРОМКОСТЬ_ДБ + Музыка.Притушить(м.радио, м.сирена, м.разговор, м.дело);
    }

    public override void _Process(double delta)
    {
        _время += delta;
        var м = Место();
        string нужна = Музыка.Какая(м.в_меню, м.до_метели, м.час);
        if (_играет is null)
        {
            if (_время >= _тишина_до)
                Начать(нужна);
            return;
        }
        if (нужна != _играет)
            _гаснет = true;
        float цель = _гаснет ? 0f : Mathf.DbToLinear(Цель());
        // вниз — быстро (радио заговорило), вверх — медленно; гаснет — за ГАСНЕТ
        float скорость = _гаснет ? (float)(Mathf.DbToLinear(Музыка.ГРОМКОСТЬ_ДБ) / Музыка.ГАСНЕТ)
                       : цель < _доля ? 0.6f : 0.08f;
        _доля = Mathf.MoveToward(_доля, цель, скорость * (float)delta);
        _игрок.VolumeDb = _доля <= 0.0005f ? -80f : Mathf.LinearToDb(_доля);
        if (_гаснет && _доля <= 0.0005f)
        {
            _игрок.Stop();
            _играет = null;
            _гаснет = false;
            _тишина_до = _время + 8;          // новое место — после короткой тишины
        }
    }

    /// <summary>Проба: сразу начать пьесу к месту (без первой тишины).</summary>
    public string Сейчас()
    {
        _тишина_до = 0;
        _время = System.Math.Max(_время, 0.001);
        if (_играет is null)
            Начать(Музыка.Какая(Место().в_меню, Место().до_метели, Место().час));
        return $"музыка: {_играет ?? "тишина"}, {_игрок.VolumeDb:0.0} дБ, играет {_игрок.Playing}";
    }
}
