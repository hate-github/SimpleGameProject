// Слой поверх объёма сценки (план ночи 05.12, п. 4): карточка
// «как играть» перед сценкой и рука-подсказка (шкал и счёта нет с 24.12). Рисует его `СитуацияUI` — здесь только холст, лежащий поверх
// `Стол3D` (дочерний узел рисуется после родителя, а объём — тоже дочерний).

using Godot;

namespace Дом.Годот;

public partial class СитуацияПоверх : Control
{
    public System.Action<СитуацияПоверх>? Рисовать;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Draw() => Рисовать?.Invoke(this);
}
