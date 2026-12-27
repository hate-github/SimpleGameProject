// Свет газовой горелки в сценке (27.12.2026, автор: «сварка газом»). Прежде здесь была маска
// сварщика с тёмным стеклом: у пламени её нет, комната остаётся видна.

using Godot;

namespace Дом.Годот;

public partial class Стол3D
{
    private OmniLight3D? _пламя;

    /// <summary>Свет ванны под горелкой: где (в осях доски) или null — не греет.</summary>
    public void Пламя(Vector3? где, float сила)
    {
        if (!_готов || где is null && _пламя is null)
            return;
        if (_пламя is null)
            _доска.AddChild(_пламя = new OmniLight3D { OmniRange = 0.9f, OmniAttenuation = 1.5f, LightColor = new Color(1f, 0.74f, 0.42f), LightEnergy = 0f, Visible = false });
        _пламя.Visible = где is not null;
        if (где is not { } г)
            return;
        _пламя.Position = г + new Vector3(0.02f, 0.02f, 0.10f);
        _пламя.LightEnergy = 0.24f * сила * _сл.RandfRange(0.82f, 1.12f);
    }
}
