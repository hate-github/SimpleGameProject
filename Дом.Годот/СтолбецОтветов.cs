// Ответы героя столбцом (26.12.2026, замечание автора № 2: «просто текст без фона, можно
// сделать стрелочку для выбора и перемещать её на наведённый выбор, он должен
// подсвечиваться»). Выбран всегда ровно один: мышью, стрелками или шагом вперёд-назад;
// Enter и клавиша действия берут выбранный. Номер тоже берёт — его слушает само окно.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class СтолбецОтветов : VBoxContainer
{
    private readonly List<(Button к, ТушьUI тушь, Label? номер)> _ответы = new();
    private int _выбран = -1;
    private double _виден;

    /// <summary>Сколько секунд после появления Enter и E ещё не выбирают: ими только что
    /// допечатывали реплику или брались за вещь.</summary>
    public double Не_сразу { get; init; } = 0.35;

    /// <summary>Ответ в столбец: слова, цифра слева, тушь под ними; <paramref name="куда"/> — не в столбец, а под него
    /// (стрелка ходит и туда).</summary>
    public void Ответ(Button к, string цифра, int кегль, float слева, float шире_не, bool тихо, Container? куда = null)
    {
        var (тушь, номер) = Стиль.Ответом(к, цифра, кегль, слева, шире_не, тихо);
        (куда ?? this).AddChild(к);
        int i = _ответы.Count;
        _ответы.Add((к, тушь, номер));
        к.MouseEntered += () => Выбрать(i);
        if (_выбран < 0 && !к.Disabled)
            Выбрать(i);
    }

    /// <summary>Новый список: прежние строки снимает окно, а выбор — здесь.</summary>
    public void Сначала()
    {
        _ответы.Clear();
        _выбран = -1;
        _виден = 0;
    }

    /// <summary>Поставить стрелку на строку: после взятого товара она остаётся на нём.</summary>
    public void Встать(int i)
    {
        Выбрать(i);
        if (i >= 0 && i < _ответы.Count && _ответы[i].к.GetParent() == this && GetParent() is ScrollContainer окно)
            окно.CallDeferred(ScrollContainer.MethodName.EnsureControlVisible, _ответы[i].к);
    }

    private void Выбрать(int i)
    {
        if (i < 0 || i >= _ответы.Count || _ответы[i].к.Disabled || i == _выбран)
            return;
        _выбран = i;
        for (int n = 0; n < _ответы.Count; n++)
        {
            _ответы[n].тушь.Выбрать(n == i);
            if (_ответы[n].номер is { } номер)
                номер.Visible = n != i;               // на месте цифры — стрелка
        }
    }

    public override void _Process(double delta) => _виден = IsVisibleInTree() ? _виден + delta : 0;

    /// <summary>Клавиша — столбцу: двинуть стрелку или взять выбранный.</summary>
    public bool Ввод(InputEvent e)
    {
        if (!IsVisibleInTree() || _ответы.Count == 0 || e is not InputEventKey { Pressed: true } к)
            return false;
        int шаг = к.Keycode is Key.Up || Управление.Нажато(e, Клавиши.ВПЕРЁД) ? -1
                : к.Keycode is Key.Down || Управление.Нажато(e, Клавиши.НАЗАД) ? 1 : 0;
        if (шаг != 0)
        {
            int куда = Пузырь.Соседний(_ответы.ConvertAll(о => !о.к.Disabled), _выбран, шаг);
            Выбрать(куда);
            if (куда >= 0 && _ответы[куда].к.GetParent() == this && GetParent() is ScrollContainer окно)
                окно.EnsureControlVisible(_ответы[куда].к);
            return true;
        }
        if (к.Echo || !(к.Keycode is Key.Enter or Key.KpEnter || Управление.Нажато(e, Клавиши.ДЕЙСТВИЕ)))
            return false;
        if (_выбран >= 0 && _виден >= Не_сразу)
            _ответы[_выбран].к.EmitSignal(BaseButton.SignalName.Pressed);
        return true;
    }

    /// <summary>Проба: какой ответ под стрелкой.</summary>
    public int Проба_выбран => _выбран;
}
