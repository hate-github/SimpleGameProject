// Когда ролику дела проскочить (24.12.2026): дело делается само — навык с порога,
// сценки нет, — и в одном случае из десяти показывают съёмку. Правило —
// `Дом.Экран.Ролики`, показ — `РоликUI`.

using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ДомУзел
{
    private Ролики _ролики = new();
    private РоликUI _ролик = null!;

    private void Ролики_завести()
    {
        _ролики = Ролики.Прочитать(Пути.Данные);
        _ролик = new РоликUI { Name = "ролик_дела" };
        AddChild(_ролик);
    }

    /// <summary>Новая игра — цифры снова не сказаны; та же — чьи сказаны, из файла.</summary>
    private void Ролики_прочесть()
    {
        _ролик.Прервать();
        _ролики.сказаны.Clear();
        try
        {
            if (_игра is { } игра && System.IO.File.Exists(Пути.Ролики)
                && System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(Пути.Ролики)) is System.Text.Json.Nodes.JsonObject о
                && о["зерно"]?.GetValue<long>() == игра.зерно && о["сказаны"] is System.Text.Json.Nodes.JsonArray были)
                foreach (var р in были)
                    _ролики.сказаны.Add(р!.GetValue<string>());
        }
        catch (System.Exception e)
        {
            GD.Print($"[ролики] не прочитаны: {e.Message}");      // не беда: цифры скажут ещё раз
        }
    }

    /// <summary>Дело <paramref name="ключ"/> пошло само: выпал ролик — показать.</summary>
    private void Ролик_дела(string? ключ, double? бросок = null)
    {
        if (_ролики.Для(ключ) is not { } р || _ролик.Идёт || РоликUI.Файл(р.ролик) is not { } файл
            || !_ролики.Выпал(бросок ?? System.Random.Shared.NextDouble()))
            return;
        var голос = РоликUI.Голос(р.цифра);
        if (!_ролики.Сказать(р, голос is not null))
            голос = null;
        else if (_игра is { } игра)
            try
            {
                System.IO.File.WriteAllText(Пути.Ролики, new System.Text.Json.Nodes.JsonObject
                {
                    ["зерно"] = игра.зерно,
                    ["сказаны"] = new System.Text.Json.Nodes.JsonArray(_ролики.сказаны.Select(с => (System.Text.Json.Nodes.JsonNode?)с).ToArray()),
                }.ToJsonString());
            }
            catch (System.Exception e)
            {
                GD.Print($"[ролики] не записаны: {e.Message}");
            }
        _ролик.Показать(файл, _ролики.секунд, голос);
    }

    /// <summary>Проба (только песочница): ролик дела сейчас, без броска.</summary>
    public string Проба_ролик(string ключ)
    {
        if (!Пути.Песочница)
            return "нельзя";
        Ролик_дела(ключ, 0.0);
        return $"идёт {_ролик.Идёт}, сказаны [{string.Join(", ", _ролики.сказаны)}], файл {(_ролики.Для(ключ) is { } р ? РоликUI.Файл(р.ролик) is not null : null)}";
    }
}
