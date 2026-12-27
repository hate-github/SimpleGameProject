// Замер (только песочница): на сколько вещь, кисти и ступни налётчиков заходят за плоскость
// своей двери (27.12, F2 № 35: «ружье проходит сквозь дверь»). Глазом это видно один кадр из ста.

using Godot;
using Дом.Ядро;
using Дом.Экран;

namespace Дом.Годот;

public partial class ДомУзел
{
    private Dictionary<string, float>? _сквозь;
    private ulong _сквозь_с;        // встали по местам — тогда и мерить

    /// <summary>Проба (только песочница): дать всем у двери <paramref name="оружие"/> («НОЖ», «ДРОБОВИК»; «нет») и мерить;
    /// «что» — что намерено: худшее у каждого, см за полотном (минус — не достаёт).</summary>
    public string Проба_сквозь_дверь(string оружие)
    {
        if (!Пути.Песочница || _партия is null || _налёт is not { } н)
            return "не песочница или налёта нет";
        if (оружие == "что")
            return "сквозь дверь, см: " + string.Join("; ", (_сквозь ?? new()).OrderBy(п => п.Key, System.StringComparer.Ordinal)
                                                                         .Select(п => $"{п.Key} {п.Value * 100:0.0}"))
                   + (_мир.Сосед_по_id(н.вожак) is { } в && _мир.Своя_дверь_где is { } дв ? $"; вожак стоит в {Mathf.Abs(в.GlobalPosition.X - дв.проём.X):0.00} м, велено {_мир.Вожак_от_двери:0.00}, клип {в.аниматор?.сейчас}" : "");
        foreach (string id in н.кто)
            if (_партия.сеанс.дом.живой(id) is { } п)
                п.weapon = оружие == "нет" ? Оружие.НЕТ : System.Enum.Parse<Оружие>(оружие);
        _сквозь = new(System.StringComparer.Ordinal);
        _сквозь_с = Time.GetTicksMsec() + 3000;
        _мир.Соседи(Налёт.У_двери(Подача.Кто_где(_партия.прогон.h, _партия.сеанс.я, _партия.сеанс.хроника), н, _партия.прогон.h),
                    _герой.GlobalPosition, Налёт_руки(Ношение.Соседей(_партия.прогон.h, _в_подъезде, _инструменты)));
        return "мерю: " + оружие;
    }

    private void Сквозь_кадр()
    {
        if (_сквозь is null || Time.GetTicksMsec() < _сквозь_с || _налёт is not { } н || _мир.Своя_дверь_где is not { } д)
            return;
        float знак = Mathf.Sign(д.в_дом);
        void Мерить(string что, Vector3 т)
        {
            float за = -(т.X - д.проём.X) * знак;
            if (!_сквозь.TryGetValue(что, out float было) || за > было)
                _сквозь[что] = за;
        }
        foreach (string id in н.кто)
        {
            if (_мир.Сосед_по_id(id) is not { } ф || ф.идёт || ф.GlobalPosition.DistanceTo(д.проём) > 3f)
                continue;
            string кто = id == н.вожак ? "вожак" : "прочие";
            if (ф.руки.вещь is { } вещь && IsInstanceValid(вещь))
                foreach (var м in вещь.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                    for (int i = 0; i < 8; i++)
                        Мерить(кто + ": вещь", м.GlobalTransform * м.GetAabb().GetEndpoint(i));
            foreach (var с in ф.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>())
                foreach (var (имя, кости) in new[] { ("кисть", new[] { "RightHand", "LeftHand" }), ("ступня", new[] { "RightToeBase", "LeftToeBase" }) })
                    foreach (string к in кости)
                        if (с.FindBone("mixamorig_" + к) is >= 0 and var b)
                            Мерить($"{кто}: {имя}", с.GlobalTransform * с.GetBoneGlobalPose(b).Origin);
        }
    }

    /// <summary>Проба (песочница): кадры загрузки — файлами `user://загрузка_NN.png`; они внутри постройки мира.</summary>
    public string Проба_загрузку_снимать()
    {
        _загрузка.Нарисовано = n =>
        {
            if (n % 5 == 1)                         // запись картинки дольше самого кадра
                GetViewport().GetTexture().GetImage().SavePng($"user://загрузка_{n:00}.png");
        };
        return "снимаю";
    }

    /// <summary>Проба (песочница): кадры следующих секунд — строкой «[миги]» в журнал (`Миги.cs`).</summary>
    public string Проба_миги(double секунд)
    {
        AddChild(new Миги { Секунд = секунд });
        return "пишу";
    }
}
