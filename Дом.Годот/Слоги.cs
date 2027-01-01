// Говорит слогами: печатается строка — звучат записи её слогов (`Дом.Экран/РечьСоседа.cs`): сколько тянется слог, столько
// знаков печать и пробегает молча. Три источника по кругу —
// слог не обрывает прошлый. Один на окно разговора и один на мысль героя.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Слоги : Node
{
    private readonly AudioStreamPlayer[] _голос = new AudioStreamPlayer[3];
    private readonly float _дб;
    private int _черёд, _сказано;
    private double _молчит;

    /// <summary>Знаков за кадр больше этого — строку показали разом, а не сказали.</summary>
    private const int РАЗОМ = 12;

    public Слоги() : this(0f) { }

    public Слоги(float дб) => _дб = дб;

    public override void _Ready()
    {
        for (int i = 0; i < _голос.Length; i++)
            AddChild(_голос[i] = new AudioStreamPlayer { Bus = Шины.ШАГИ, Name = $"слог{i}" });
    }

    /// <summary>Сколько слогов прозвучало — пробе.</summary>
    public int Прозвучало { get; private set; }

    /// <summary>Новая строка, или в ленте уже есть сказанное: говорить со знака <paramref name="от"/>.</summary>
    public void Сначала(int от = 0) => (_сказано, _молчит) = (от, 0);

    /// <summary>Кадр печати: видно столько знаков; <paramref name="вслух"/> — говорят ли этот знак (ремарка — молча).</summary>
    public void Кадр(string текст, int видно, Тембр т, double delta, System.Func<int, bool>? вслух = null)
    {
        _молчит -= delta;
        видно = Mathf.Min(видно, текст.Length);
        if (видно - _сказано > РАЗОМ)
            _сказано = видно;
        for (; _сказано < видно; _сказано++)
        {
            if (текст[_сказано] is var знак && _сказано > 0 && char.IsLetter(текст[_сказано - 1]) && РечьСоседа.Вдох(знак) is > 0f and var вдох)
                _молчит = System.Math.Max(_молчит, 0) + вдох;              // на запятой и точке переводят дух
            if (_молчит > 0 || РечьСоседа.На_знаке(текст, _сказано, т) is not { } с || вслух is not null && !вслух(_сказано)
                || Звуки.Взять(с.запись) is not { } поток)
                continue;
            var г = _голос[_черёд++ % _голос.Length];
            г.Stream = поток;
            г.PitchScale = с.высота;
            г.VolumeDb = _дб + с.дб;
            г.Play();
            Прозвучало++;
            _молчит = с.тянет;
        }
    }

    /// <summary>Замолчать сразу: вышли в меню, закрыли окно.</summary>
    public void Стоп()
    {
        foreach (var г in _голос)
            г?.Stop();
    }
}
