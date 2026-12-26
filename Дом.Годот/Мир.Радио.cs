// Радио на кухне своей квартиры (план ночи 02.12.2026, блок 2): переносной
// приёмник на столике под клеёнкой (26.12, F2 № 6; прежде — коробка на стене
// со шнуром). Что передают, решает `Дом.Экран.Радио`, а ведёт узел
// (`ДомУзел.Радио.cs`); мир держит вещь, её область для прицела и звуки:
// шорох эфира, голос, музыку между новостями и песни музыкальной волны.
// Работает от батареек — тока ему не надо: передача идёт, пока станция
// в эфире, а дальше — треск.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Что звучит из приёмника.</summary>
    public enum ЗвукРадио { ТИХО, ГОЛОС, МУЗЫКА, ТРЕСК, ШОРОХ }

    private Node3D? _радио;
    private AudioStreamPlayer3D? _радио_шорох, _радио_голос, _радио_музыка, _радио_песня;

    /// <summary>Приёмник под прицелом — подсказку и действие ставит узел.</summary>
    public Предмет? Радио { get; private set; }

    /// <summary>Где приёмник (середина), если он есть в мире.</summary>
    public Vector3? Радио_где => _радио is not null && IsInstanceValid(_радио) ? _радио.GlobalPosition : null;

    private void Радио_на_кухне(float с, float y, bool дальняя)
    {
        var (lx, z, рыск) = Дом.Экран.Радио.СТОЛИК(дальняя);
        float угол = с > 0 || рыск == 180f ? рыск : -рыск;
        var столик = new Node3D { Name = "столик_радио", Position = Точка(с, lx, y, z), RotationDegrees = new Vector3(0, угол, 0) };
        AddChild(столик);
        if (Модель_кухни(столик, "KitchenTable"))
        {
            var тело = new StaticBody3D { CollisionLayer = Хранилище.СЛОЙ_МЕБЕЛИ, Position = new Vector3(0, Дом.Экран.Радио.СТОЛ_ВЫСОТА / 2, 0) };
            тело.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Дом.Экран.Радио.СТОЛ_ШИРИНА, Дом.Экран.Радио.СТОЛ_ВЫСОТА, Дом.Экран.Радио.СТОЛ_ГЛУБИНА) } });
            Поверхность.Пометить(тело, Поверхность.ДЕРЕВО);
            столик.AddChild(тело);
        }
        // приёмник — ближе к стене и чуть вполоборота, как поставили; начало узла — его середина
        _радио = new Node3D
        {
            Name = "радио", Position = new Vector3(0.02f, Дом.Экран.Радио.СТОЛ_ВЫСОТА + 0.095f, -0.05f), RotationDegrees = new Vector3(0, -9f, 0),
        };
        столик.AddChild(_радио);
        var вещь = new Node3D { Position = new Vector3(0, -0.095f, 0) };
        _радио.AddChild(вещь);
        Модель_кухни(вещь, "Radio");

        Радио = Предмет.Вокруг(_радио, new Aabb(new Vector3(-0.15f, -0.095f, -0.05f), new Vector3(0.30f, 0.24f, 0.10f)),
                               0.15f, "радио");
        _радио_шорох = Звуки.Точка(_радио, "радио_помехи", Vector3.Zero, громкость: -20f, размер: 1.2f, дальше_не: 9f, петля: true);
        _радио_голос = Звуки.Точка(_радио, "радио_голос", Vector3.Zero, громкость: -12f, размер: 1.2f, дальше_не: 9f, петля: true);
        _радио_музыка = Звуки.Точка(_радио, "радио_музыка", Vector3.Zero, громкость: -13f, размер: 1.2f, дальше_не: 9f, петля: true);
        // песни музыкальной волны — той же вещью, но через её динамик (`Шины.ПРИЁМНИК`)
        _радио.AddChild(_радио_песня = new AudioStreamPlayer3D
        {
            Name = "радио_песня", Bus = Шины.ПРИЁМНИК, VolumeDb = 1f, UnitSize = 1.2f, MaxDistance = 11f, AreaMask = 1u | Шины.СЛОЙ_ЭХА,
        });
    }

    /// <summary>Модель из `модели/кухня` в осях узла: низ на нуле, лицом в +Z.</summary>
    private static bool Модель_кухни(Node3D куда, string файл)
    {
        string путь = $"res://модели/кухня/{файл}.glb";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D сцена)
        {
            GD.PrintErr($"нет модели {путь}");
            return false;
        }
        куда.AddChild(сцена);
        return true;
    }

    /// <summary>Играет ли ещё песня (на паузе — тоже да).</summary>
    public bool Радио_песня_идёт => _радио_песня is not null && IsInstanceValid(_радио_песня) && _радио_песня.Playing;

    /// <summary>Поставить песню на музыкальной волне; null — снять. Ответ — пошла ли.</summary>
    public bool Радио_песня(string? пьеса)
    {
        if (_радио_песня is null || !IsInstanceValid(_радио_песня))
            return false;
        _радио_песня.Stop();
        string путь = $"res://музыка/{пьеса}.ogg";
        if (пьеса is null || !ResourceLoader.Exists(путь) || GD.Load<AudioStream>(путь) is not { } запись)
            return false;
        _радио_песня.Stream = запись;
        _радио_песня.Play();
        return true;
    }

    /// <summary>Что звучит из приёмника сейчас. Шорох эфира — под всем,
    /// кроме тишины; треск — громче, один.</summary>
    public void Радио_звук(ЗвукРадио что)
    {
        if (_радио_шорох is null || !IsInstanceValid(_радио_шорох))
            return;
        Петля(_радио_шорох, что != ЗвукРадио.ТИХО, что == ЗвукРадио.ТРЕСК ? -13f : -20f);
        Петля(_радио_голос!, что == ЗвукРадио.ГОЛОС, -12f);
        Петля(_радио_музыка!, что == ЗвукРадио.МУЗЫКА, -13f);

        static void Петля(AudioStreamPlayer3D п, bool играть, float громкость)
        {
            п.VolumeDb = громкость;
            if (играть && !п.Playing)
                п.Play();
            else if (!играть && п.Playing)
                п.Stop();
        }
    }
}
