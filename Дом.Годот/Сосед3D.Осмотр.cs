// Осмотр соседей для проб (только песочница, `ДомУзел.Проба_осмотр`).
//
// Автор, 23.12.2026: «npc появился прямо внутри лестничной площадки на этаж
// выше, торчат только его ноги», «постоянно застревают», «некоторые вообще
// в T-позе стоят», «когда звонят или стучат, неестественно сгибаются». След
// (`Сосед3D.След.cs`) меряет ходьбу пробных фигур; осмотр каждый кадр физики
// смотрит на всех, кто в мире, и записывает, что с кем не так, сколько секунд
// и первый случай — где и чем занят:
//
//  • «в плите»   — между коленями и макушкой есть твёрдое (луч снизу вверх);
//  • «без пола»  — под ногами на четверть метра и дальше ничего;
//  • «стоит в пути» — идёт, а за три секунды не сдвинулся на 0.15 м;
//  • «T-поза»    — обе руки в стороны и выпрямлены;
//  • «согнулся»  — от таза до шеи круче 40° (и чем занят: стучит, звонит);
//  • «друг в друге» — ближе 0.3 м к другому.

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Сосед3D
{
    internal sealed partial class Осмотр : Node
    {
        private sealed class Случай { public double секунд; public int раз; public string первый = ""; public ulong был; }

        private readonly Dictionary<(string кто, string что), Случай> _случаи = new();
        private readonly Dictionary<string, (Vector3 где, double с)> _стоял = new(StringComparer.Ordinal);
        private readonly Dictionary<ulong, int[]> _кости = new();
        private double _t;
        private readonly HashSet<string> _видел = new(StringComparer.Ordinal);

        public override void _PhysicsProcess(double delta)
        {
            _t += delta;
            var все = _все.Where(с => IsInstanceValid(с) && с.IsInsideTree() && с.IsVisibleInTree() && с.CanProcess()).ToList();
            foreach (var с in все)
            {
                _видел.Add(с.id);
                Один(с, все, delta);
            }
        }

        private void Записать(Сосед3D с, string что, double delta, string ещё = "")
        {
            if (!_случаи.TryGetValue((с.id, что), out var х))
                _случаи[(с.id, что)] = х = new Случай();
            if (Engine.GetPhysicsFrames() > х.был + 2)
            {
                х.раз++;
                if (х.первый.Length == 0)
                    х.первый = FormattableString.Invariant(
                        $"{_t:0.0} с, {с.Name} ({с._где.X:0.00} {с._где.Y:0.00} {с._где.Z:0.00}) клип {с.аниматор?.Клип_имя}/{с.аниматор?.сейчас.что} {ещё}");
            }
            х.был = Engine.GetPhysicsFrames();
            х.секунд += delta;
        }

        private void Один(Сосед3D с, List<Сосед3D> все, double delta)
        {
            var п = с.GlobalPosition;
            var мир = с.GetWorld3D().DirectSpaceState;
            if (Луч(мир, п + Vector3.Up * 0.45f, п + Vector3.Up * 1.65f) is { } выше)
                Записать(с, "в плите", delta, $"твёрдое на {выше.Y - п.Y:0.00}");
            if (!с.в_проёме && Луч(мир, п + Vector3.Up * 0.45f, п + Vector3.Down * 0.25f) is null && Мир.Марш_под(п) is null)
                Записать(с, "без пола", delta);
            if (!с.идёт || с._пауза > 0f)
                _стоял[с.id] = (п, _t);
            else if (!_стоял.TryGetValue(с.id, out var б) || Гор(п - б.где) > 0.15f)
                _стоял[с.id] = (п, _t);
            else if (_t - б.с > 3.0)
                Записать(с, "стоит в пути", delta, $"цель {с.цель.X:0.00} {с.цель.Y:0.00} {с.цель.Z:0.00}");
            foreach (var д in все)
                if (string.CompareOrdinal(с.id, д.id) < 0 && п.DistanceTo(д.GlobalPosition) < 0.3f)
                    Записать(с, "друг в друге", delta, $"с {д.Name}");
            if (с._скелет is not { } ск)
                return;
            if (!_кости.TryGetValue(ск.GetInstanceId(), out var к))
                _кости[ск.GetInstanceId()] = к = new[] { "LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm", "RightHand", "Hips", "Neck" }
                    .Select(и => ск.FindBone("mixamorig_" + и)).ToArray();
            if (к.Any(i => i < 0))
                return;
            Vector3 К(int i) => ск.GlobalTransform * ск.GetBoneGlobalPose(к[i]).Origin;
            float Вниз(int а, int б) => Mathf.RadToDeg((К(б) - К(а)).AngleTo(Vector3.Down));
            if (Вниз(0, 1) > 70 && Вниз(1, 2) > 70 && Вниз(3, 4) > 70 && Вниз(4, 5) > 70 && К(2).DistanceTo(К(5)) > 1.1f)
                Записать(с, "T-поза", delta, $"играет {с.аниматор?.Проигрыватель?.IsPlaying()}");
            float наклон = Mathf.RadToDeg((К(7) - К(6)).AngleTo(Vector3.Up));
            // наклон к вещи кладут суставы поверх клипа — после них кости возвращаются
            // к клипу, и здесь его не видно: спрашиваем сами суставы
            наклон += Mathf.RadToDeg(с._суставы?.Наклон ?? 0f);
            if (наклон > 30 && с.аниматор is { поза: ПозаТела.Стоя })
                Записать(с, "согнулся", delta, $"на {наклон:0}°, рука {с._суставы?.Доля:0.0} сдвиг {с._суставы?.Сдвиг.Length():0.00}");
        }

        private static Vector3? Луч(PhysicsDirectSpaceState3D мир, Vector3 от, Vector3 до)
        {
            var л = PhysicsRayQueryParameters3D.Create(от, до, 1, Не_пол);
            var у = мир.IntersectRay(л);
            return у.TryGetValue("position", out var т) ? т.AsVector3() : null;
        }

        public string Итог()
        {
            var строки = _случаи.GroupBy(с => с.Key.что).OrderBy(г => г.Key, StringComparer.Ordinal).Select(г =>
                FormattableString.Invariant($"{г.Key}: {г.Sum(с => с.Value.секунд):0.0} с у {г.Count()} — ")
                + string.Join(" | ", г.OrderByDescending(с => с.Value.секунд).Take(5).Select(с =>
                    FormattableString.Invariant($"{с.Key.кто} {с.Value.секунд:0.0} с ×{с.Value.раз}: {с.Value.первый}"))));
            return FormattableString.Invariant($"осмотрено {_видел.Count} за {_t:0} с. ") + (_случаи.Count == 0 ? "чисто" : string.Join(" ¶ ", строки));
        }
    }
}
