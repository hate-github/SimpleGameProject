// Радио и телевизор за дверями (план ночи 02.12.2026, блок 19). Подъезд
// до метели и пока есть ток — не тишина: из-за части дверей бубнит радио,
// играет музыка. Слышно только у двери, приглушённо, — кто и что, решает
// `Дом.Экран.Фон.За_дверью_эфир` (живут и свет — как окно, час героя).
// Звуки — те же, что у своего приёмника (`звуки/код/радио_*`).

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly HashSet<int> _эфир_у = new();
    private readonly Dictionary<int, AudioStreamPlayer3D> _эфир = new();
    private double _час_мира = 12.0;
    private double _эфир_след;

    private void Эфир_кадр(double delta)
    {
        _эфир_след -= delta;
        if (_эфир_след > 0)
            return;
        _эфир_след = 1.0;
        foreach (var д in _двери)
        {
            string? что = Дом.Экран.Фон.За_дверью_эфир(д.квартира, _эфир_у.Contains(д.квартира), _час_мира);
            _эфир.TryGetValue(д.квартира, out var п);
            if (п is not null && !IsInstanceValid(п))
            {
                _эфир.Remove(д.квартира);
                п = null;
            }
            if (что is null)
            {
                п?.Stop();
                continue;
            }
            if (п is null)
            {
                // за створкой, на высоте головы; глухо — фильтр стены
                var где = д.перед with { X = д.перед.X - д.в_дом * 1.1f } + new Vector3(0, 1.4f, 0);
                п = Звуки.Точка(this, что, где, громкость: -22f, размер: 0.7f, дальше_не: 4.5f, петля: true);
                п.AttenuationFilterCutoffHz = 1400f;
                _эфир[д.квартира] = п;
            }
            if (!п.Playing)
                п.Play();
        }
    }

    /// <summary>
    /// Эхо подъезда (ночь 02.12, блок 31): бетонная клетка гулкая — шаги
    /// на марше, хлопок двери, голоса, радио за дверью отдают в неё хвост.
    /// Область на всю шахту от пола первого этажа до потолка последнего;
    /// звук, что звучит внутри, часть себя посылает в шину эха.
    /// </summary>
    private void Эхо_подъезда(int этажей)
    {
        Шины.Завести();
        float высота = этажей * ЭТАЖ;
        var область = new Area3D
        {
            Name = "эхо_подъезда",
            CollisionLayer = Шины.СЛОЙ_ЭХА,
            CollisionMask = 0,
            Monitoring = false,
            ReverbBusEnabled = true,
            ReverbBusName = Шины.ЭХО,
            ReverbBusAmount = 0.35f,
            ReverbBusUniformity = 0.3f,
            Position = new Vector3(0, высота / 2, (ЗАД + ГЛУБИНА) / 2),
        };
        область.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(ШИРИНА * 2, высота, ГЛУБИНА - ЗАД) },
        });
        AddChild(область);
    }

    /// <summary>Сколько дверей сейчас бубнит (проба).</summary>
    public int Эфир_звучит() => _эфир.Values.Count(п => IsInstanceValid(п) && п.Playing);
}
