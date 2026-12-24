// Рычит из-за угла (25.12.2026, автор: «монстрик… неуместен… Будет какое-то рычание
// в углу слышится»). Где и когда — `Дом.Экран.Рычание`; здесь лампы поворота
// и голос. Фигуры нет никакой: подошёл — обрывается, лампа горит, пусто.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Коридор3D
{
    private readonly Рычание _рык = new();
    private AudioStreamPlayer3D? _рычит, _рычит_эхо;
    private (int x, int z)? _рык_клетка, _рык_за_углом;       // чьи лампы погашены
    private bool _рык_горит = true;

    /// <summary>Говорит глаз — рычать нечему.</summary>
    public bool Тихо { get; set; }

    private void Рык_кадр(float dt, Vector3 от)
    {
        double сила = До_ключа is { } д ? Безумие.От_ключа(д) : 0;
        bool можно = Ключ is not null && !Тихо && _гаснет < 0 && !_темно && _сорван < 0;
        var было = _рык.угол;
        switch (_рык.Кадр(dt, от.X, от.Z, сила, можно, _ключ?.где))
        {
            case Рычание.Случай.ПОГАСЛО:
                (_рык_клетка, _рык_за_углом, _рык_горит) = (_рык.угол!.Value.клетка, _рык.угол.Value.За_углом, true);
                Точка("выключатель", new(_рык_клетка.Value.x * Ш, В, _рык_клетка.Value.z * Ш), -13f, 3f, 26f, false);
                break;
            case Рычание.Случай.ЗАРЫЧАЛО:
                Зарычать(_рык.угол!.Value);
                break;
            case Рычание.Случай.ОБОРВАЛОСЬ:
                Замолкло(было is not null && можно);
                break;
            case Рычание.Случай.ЗАГОРЕЛОСЬ when _рык_клетка is { } к:
                Точка("выключатель", new(к.x * Ш, В, к.z * Ш), -10f, 3f, 26f, false);
                break;
        }
        if (_рык_клетка is null)
            return;
        if (_рык.угол is null)
        {
            // кончилось: лампы — как у всех; погас весь коридор — темно и тут
            if (_гаснет < 0 && !_темно && _сорван < 0)
                Рык_лампы(true);
            (_рык_клетка, _рык_за_углом) = (null, null);
        }
        else if (_рык.Горит != _рык_горит)
            Рык_лампы(_рык.Горит);
    }

    private void Рык_лампы(bool да)
    {
        _рык_горит = да;
        if (_рык_клетка is { } а && _клетки.TryGetValue(а, out var угол))
            Гореть(угол, да);
        if (_рык_за_углом is { } б && _клетки.TryGetValue(б, out var за))
            Гореть(за, да);
    }

    private void Зарычать(Рычание.Угол у)
    {
        Рык_стих();
        var где = new Vector3(у.x, Рычание.НАД_ПОЛОМ, у.z);
        // угол не стена: слышно ясно; отзвук коридора — отдельно, он и остаётся, когда оборвалось
        _рычит = Точка(_рык.голос, где, 2f, 5f, 45f, false);
        _рычит.Bus = Шины.ШАГИ;
        _рычит_эхо = Точка(_рык.голос, где, -6f, 9f, 60f, false);
        _рычит_эхо.Bus = Шины.ЭХО;
    }

    /// <summary>Оборвалось на полузвуке; подошёл сам — на секунду смолкают и лампы.</summary>
    private void Замолкло(bool подошёл)
    {
        Рык_стих();
        if (!подошёл || _гул is null)
            return;
        float была = _гул.VolumeDb;
        var т = CreateTween();
        т.TweenProperty(_гул, "volume_db", была - 22f, 0.05);
        т.TweenInterval(Рычание.ОБОРВАЛ_ТЕМНО);
        т.TweenProperty(_гул, "volume_db", была, 0.8);
    }

    private void Рык_стих()
    {
        foreach (var п in new[] { _рычит, _рычит_эхо })
            if (п is not null && IsInstanceValid(п))
            {
                п.Stop();
                п.QueueFree();
            }
        _рычит = _рычит_эхо = null;
    }

    /// <summary>Проба: что с углом сейчас; <paramref name="сразу"/> — не ждать.</summary>
    public string Проба_рык(bool сразу, Герой герой)
    {
        if (сразу)
            _рык.Сейчас();
        if (_рык.угол is not { } у)
            return $"рык: {_рык.часть}, раз {_рык.раз}";
        var где = GlobalPosition + new Vector3(у.x, Рычание.НАД_ПОЛОМ, у.z);
        var к = герой.глаза.GlobalTransform.AffineInverse() * где;
        bool видно = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(герой.глаза.GlobalPosition, где, 1u)).Count == 0;
        return $"рык: {_рык.часть}, раз {_рык.раз}, {_рык.голос}, до угла {у.до:0.0} м, сторона {Mathf.RadToDeg(Mathf.Atan2(к.X, -к.Z)):0}°, "
               + $"{(видно ? "ВИДНО" : "за углом")}, звучит {(_рычит is { } р && IsInstanceValid(р) && р.Playing ? $"да, {р.Bus}" : "нет")}, лампы {(_рык_горит ? "горят" : "погасли")}";
    }

    /// <summary>Проба: шагнуть к повороту — вплотную, как подошёл бы игрок.</summary>
    public string Проба_к_углу(Герой герой)
    {
        if (_рык.угол is not { } у)
            return "угла нет";
        герой.GlobalPosition = GlobalPosition + new Vector3(у.клетка.x * Ш, 0.05f, у.клетка.z * Ш);
        герой.LookAt(GlobalPosition + new Vector3(у.За_углом.x * Ш, 0.05f, у.За_углом.z * Ш), Vector3.Up);
        return $"у поворота, {_рык.часть}";
    }
}
