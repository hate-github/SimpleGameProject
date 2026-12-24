// Вещи моделями на доске сценки (ночь 05.12; автор: «сделай мини игры не 2д,
// а 3д»). Сценки рисовались фигурами — брус-нож, брус-молоток, палка-монтировка;
// теперь те же файлы, что в мире и в руке: нож автора, разделочная доска,
// сковорода, тарелка, молоток, монтировка, топор; кастрюля и банка — модели
// кодом (`конвейер/посуда_кодом.py`), ключ, ножовка и корпус навесного замка —
// тоже (`конвейер/снасти_кодом.py`).
//
// Здесь — где и как вещь лежит, без движка: оси модели в осях доски
// (`Место`: столбцы базиса с масштабом и начало). Узел (`СитуацияUI`) ставит
// по ним модель в объём (`Стол3D.Модель`), консоль сверяет их вершинами тех же
// файлов (раздел «сценки в объёме», часть 5): нож в резке — лезвием вниз
// и над продуктом, боёк — к гвоздю, лезвие топора — у руки, ручка сковороды —
// там, где её берут. Файла нет — `null`, и сценка рисует вещь фигурами.
//
// Оси доски — как у `Стол3D.П`: x — по полю вправо (середина поля — ноль),
// y — вверх (поле y вниз), z — к зрителю (над столом — вверх).
//
// Уговор осей вещи в руке (`конвейер/в_руках_кодом.py`, `оружие_кодом.py`):
// хват в начале координат, вещь вверх по +Y, боёк, загиб, лезвие — к +X,
// толщина — по Z. Нож автора (`Knife.glb`): клинок по +Y, толщина — по X,
// режущая кромка — к +Z (там толщина ноль), обух — к −Z (5 мм).

using System.Numerics;

namespace Дом.Экран;

public static class ВещиНаДоске
{
    // пути — от папки проекта Godot (узел ставит «res://» спереди)
    public const string НОЖ = "модели/в_руках/Knife.glb";
    public const string ДОСКА = "модели/мебель/cutting_board.glb";
    public const string СКОВОРОДА = "модели/мебель/pan.glb";
    public const string ТАРЕЛКА = "модели/мебель/plate.glb";
    public const string МОЛОТОК = "модели/в_руках/код/Hammer.glb";
    public const string МОНТИРОВКА = "модели/в_руках/код/Crowbar.glb";
    public const string ТОПОР = "модели/в_руках/код/Axe.glb";
    public const string КАСТРЮЛЯ = "модели/кухня/Pot.glb";
    public const string БАНКА = "модели/кухня/Can.glb";
    public const string КЛЮЧ = "модели/сценки/Wrench.glb";
    public const string НОЖОВКА = "модели/сценки/Saw.glb";
    public const string ЗАМОК = "модели/сценки/Padlock.glb";
    public const string БОЛТОРЕЗ_А = "модели/сценки/BoltCutterA.glb";
    public const string БОЛТОРЕЗ_Б = "модели/сценки/BoltCutterB.glb";
    /// <summary>Рука героя в вязаной перчатке (`конвейер/оружие_кодом.py`) — кулак.</summary>
    /// <summary>Вентиль гермодвери: обод в плоскости доски, середина в нуле.</summary>
    public const string ВЕНТИЛЬ = "модели/сценки/Valve.glb";
    /// <summary>Радиус обода в файле (`ВЕНТИЛЬ_Р` конвейера).</summary>
    public const float ВЕНТИЛЬ_Р = 0.30f;
    /// <summary>Луковица автора — одна часть файла; срезы — картинками.</summary>
    public const string ЛУКОВИЦА = "модели/еда/onion.fbx#1 fresh";
    /// <summary>Порченое (план 2.9): луковица и срез с плесенью — автора, прочие срезы — `конвейер/срез_кодом.py`.</summary>
    public const string ЛУКОВИЦА_ГНИЛАЯ = "модели/еда/onion.fbx#1 mold", СРЕЗ_ЛУКА_ГНИЛОГО = "модели/еда/onion_3.png",
                        СРЕЗ_КОЛБАСЫ_ГНИЛОЙ = "модели/сценки/срез_колбаса_гниль.png", СРЕЗ_КАРТОШКИ_ГНИЛОЙ = "модели/сценки/срез_картошка_гниль.png";
    public const string СРЕЗ_ЛУКА = "модели/еда/onion_2.png", СРЕЗ_КОЛБАСЫ = "модели/сценки/срез_колбаса.png",
                        КОЛБАСА_РУМЯНАЯ = "модели/сценки/колбаса_румяная.png", КОЛБАСА_ГОРЕЛАЯ = "модели/сценки/колбаса_горелая.png",
                        ПЯТНА_ЖАРА = "модели/сценки/жар_пятна.png";
    /// <summary>Консервный нож (24.12, по снимкам автора): остриё клюва в нуле, ручка по +X, верх +Y.</summary>
    public const string ОТКРЫВАШКА = "модели/сценки/CanOpener.glb";
    public const string ЛОПАТКА = "модели/сценки/Spatula.glb";
    public const string ПЕРЧАТКА = "модели/в_руках/код/Glove.glb", ПЕРЧАТКА_ЛЕВАЯ = "модели/в_руках/код/GloveL.glb";
    /// <summary>Что пилят (`конвейер/пила_кодом.py`, 24.12): брус в единицу, волокном по X; и на чём.</summary>
    public const string БРУСОК = "модели/сценки/Timber.glb", ТАБУРЕТ = "модели/мебель/stool.glb";
    /// <summary>Сценка щелей (`конвейер/щели_кодом.py`, 24.12): рама в единицах поля,
    /// серединой проёма в нуле; кусок холстины — хват в нуле, висит вниз; комок-затычка —
    /// длиной по X.</summary>
    public const string РАМА_ОКНА = "модели/сценки/WindowFrame.glb", РАМА_ВЫБИТА = "модели/сценки/WindowBroken.glb", ТРЯПКА = "модели/сценки/Rag.glb", ЗАТЫЧКА = "модели/сценки/RagPlug.glb";
    /// <summary>Сценка «прибить» (`конвейер/обшивка_кодом.py`, 24.12): три доски, войлок, стена
    /// и пол листами, лицом к зрителю; дверь и ковёр — те же, что в квартире.</summary>
    public const string ДВЕРЬ = "модели/мебель/door.glb", КОВЁР = "модели/мебель/rug.glb", ВОЙЛОК = "модели/сценки/Felt.glb",
                        СТЕНА_ЛИСТОМ = "модели/сценки/WallSheet.glb", ПОЛ_ЛИСТОМ = "модели/сценки/FloorSheet.glb";
    /// <summary>Что ломают у замка (`конвейер/замки_кодом.py`, 24–25.12), всё в единицах поля:
    /// дощатая дверь погреба, створки ворот, накладка с петлёй, дужка (целиком; верхом до места
    /// реза и куском ноги), половина звена цепи.</summary>
    public const string ДВЕРЬ_ПОГРЕБА = "модели/сценки/ShedDoor.glb", ВОРОТА = "модели/сценки/GateSheet.glb", СТВОРКИ = "модели/сценки/GateDoor.glb", НАКЛАДКА = "модели/сценки/Hasp.glb",
                        ДУЖКА = "модели/сценки/Shackle.glb", ДУЖКА_ВЕРХ = "модели/сценки/ShackleArc.glb", ДУЖКА_НОГА = "модели/сценки/ShackleStub.glb",
                        ПОЛЗВЕНА = "модели/сценки/ChainHalf.glb",
                        РЕШЁТКА = "модели/сценки/CellBars.glb", ПРУТ = "модели/сценки/CellBar.glb", КОРИДОР = "модели/сценки/CellView.glb",
                        ЗАМОК_В_РАЗРЕЗЕ = "модели/сценки/LockCase.glb", ШТИФТ_НИЖНИЙ = "модели/сценки/LockPin.glb", ШТИФТ_ВЕРХНИЙ = "модели/сценки/LockDriver.glb",
                        ПРУЖИНА = "модели/сценки/LockSpring.glb", ОТМЫЧКА = "модели/сценки/LockPick.glb", НАТЯЖИТЕЛЬ = "модели/сценки/LockWrench.glb", ЗАСОВ = "модели/сценки/LockBolt.glb";
    /// <summary>Куски бетона, что держат прут в пороге (`замки_кодом.py`), по порядку `Прут.Кусок`.</summary>
    public static readonly string[] БЕТОН = Enumerable.Range(0, Прут.КУСКОВ).Select(i => $"модели/сценки/SillChunk{i}.glb").ToArray();
    public static readonly string[] ДОСКИ = { "модели/сценки/PlankA.glb", "модели/сценки/PlankB.glb", "модели/сценки/PlankC.glb" };

    /// <summary>Доски ломаемой мебели по порядку `Дерево` (до `ВСЕ`: тот берёт их при постройке).</summary>
    private static readonly string[] ПЛАХИ = { "модели/сценки/BreakVeneer.glb", "модели/сценки/BreakPaint.glb", "модели/сценки/BreakRaw.glb",
                                                 "модели/сценки/BreakBurnt.glb", "модели/сценки/BreakSeat.glb" };

    public static readonly string[] ВСЕ = { НОЖ, ДОСКА, СКОВОРОДА, ТАРЕЛКА, МОЛОТОК, МОНТИРОВКА, ТОПОР, КАСТРЮЛЯ, БАНКА, КЛЮЧ, НОЖОВКА, ЗАМОК, ВЕНТИЛЬ,
                                            БОЛТОРЕЗ_А, БОЛТОРЕЗ_Б, ОТКРЫВАШКА, ЛОПАТКА, ПЕРЧАТКА, РАМА_ОКНА, РАМА_ВЫБИТА, ТРЯПКА, ЗАТЫЧКА,
                                            ДВЕРЬ, КОВЁР, ВОЙЛОК, СТЕНА_ЛИСТОМ, ПОЛ_ЛИСТОМ, ДОСКИ[0], ДОСКИ[1], ДОСКИ[2],
                                            Плаху(Дерево.ШПОН), Плаху(Дерево.КРАСКА), Плаху(Дерево.ДОСКА), Плаху(Дерево.ГАРЬ), Плаху(Дерево.ОБИВКА), ДРОВА, БРУСОК, ТАБУРЕТ, ПЕРЧАТКА_ЛЕВАЯ,
                                            ДВЕРЬ_ПОГРЕБА, ВОРОТА, НАКЛАДКА, ДУЖКА, ДУЖКА_ВЕРХ, ДУЖКА_НОГА, ПОЛЗВЕНА,
                                            РЕШЁТКА, ПРУТ, КОРИДОР, БЕТОН[0], БЕТОН[1], БЕТОН[2], БЕТОН[3], БЕТОН[4], БЕТОН[5],
                                            ЗАМОК_В_РАЗРЕЗЕ, ШТИФТ_НИЖНИЙ, ШТИФТ_ВЕРХНИЙ, ПРУЖИНА, ОТМЫЧКА, НАТЯЖИТЕЛЬ, ЗАСОВ };

    /// <summary>Доска ломаемой мебели (`конвейер/ломать_кодом.py`, 24.12): куб в метр, длиной
    /// по X, толщиной по Y; части — <see cref="ЦЕЛАЯ"/> и обломок рваным краем к +X.</summary>
    public static string Плаху(Дерево д) => ПЛАХИ[(int)д];
    public const string ЦЕЛАЯ = "#Slab", ОБЛОМОК = "#Stub";

    /// <summary>Дрова (`конвейер/дрова_кодом.py`, 24.12): чурбак, его половины и колода — каждая часть
    /// в единицу, стоит вдоль Y, раскол — по плоскости x = 0.</summary>
    public const string ДРОВА = "модели/сценки/Firewood.glb";
    public const string ЧУРБАК = "#Round", ПРАВОЕ = "#HalfA", ЛЕВОЕ = "#HalfB", КОЛОДА = "#Block";

    /// <summary>Чурбак, половина или колода: где середина целого, как повёрнут, радиус и высота.</summary>
    public static Место? Чурбаком(Vector3 центр, Quaternion поворот, float радиус, float высота)
        => new Место(Vector3.Transform(Vector3.UnitX, поворот) * радиус * 2, Vector3.Transform(Vector3.UnitY, поворот) * высота,
                     Vector3.Transform(Vector3.UnitZ, поворот) * радиус * 2, центр);

    /// <summary>Доска вещи (`Ломать`): куда и как повёрнута, какого размера.</summary>
    public static Место? Плаха(Рамка р, Ломать.Поза п, Vector3 размер)
        => р.размер.X < 1e-4f ? null
         : new Место(Vector3.Transform(Vector3.UnitX, п.поворот) * размер.X, Vector3.Transform(Vector3.UnitY, п.поворот) * размер.Y,
                     Vector3.Transform(Vector3.UnitZ, п.поворот) * размер.Z, п.центр);

    /// <summary>Лист лежит полом: лицом вверх на высоте <paramref name="y"/>, дальним краем у <paramref name="от_z"/>.</summary>
    public static Место? Полом(Рамка р, float y, float от_z, float мера)
    {
        if (р.размер.X < 1e-4f)
            return null;
        var б = new Место(Vector3.UnitX * мера, -Vector3.UnitZ * мера, Vector3.UnitY * мера, Vector3.Zero);
        return б with { начало = new Vector3(0, y, от_z) - б.Точка(new Vector3((р.мин.X + р.макс.X) / 2, р.макс.Y, р.макс.Z)) };
    }

    /// <summary>Топор по вещи, что стоит перед героем: рука справа снизу, лезвие — в точке
    /// <paramref name="цель"/>; <paramref name="взмах"/> 0 — в дереве, 1 — занесён над плечом.</summary>
    public static Место? Топор_в_вещь(Рамка р, Vector3 цель, float взмах)
    {
        Vector3 вдоль0 = Vector3.Normalize(new(-0.62f, 0.52f, -0.58f)), лезвием0 = new(-0.55f, -0.62f, -0.35f),
                вдоль1 = Vector3.Normalize(new(0.25f, 0.88f, 0.40f)), лезвием1 = new(-0.75f, 0.30f, -0.60f);
        var кромка = new Vector3(р.макс.X, р.макс.Y - ЛЕЗВИЕ_ДОЛЯ * р.размер.Y, 0);
        if (Вещью(р, кромка, цель, вдоль0, лезвием0, ТОПОР_ДЛИНА) is not { } бьёт)
            return null;
        var рука = бьёт.Точка(Топорище(р)) + new Vector3(0.05f, 0.04f, 0.10f) * взмах;
        return Вещью(р, Топорище(р), рука, Vector3.Lerp(вдоль0, вдоль1, взмах), Vector3.Lerp(лезвием0, лезвием1, взмах), ТОПОР_ДЛИНА);
    }

    /// <summary>Где на топорище рука (в осях модели).</summary>
    public static Vector3 Топорище(Рамка р) => new(0, р.мин.Y + (1f - ТОПОР_ХВАТ) * р.размер.Y, 0);

    /// <summary>Числа `конвейер/посуда_кодом.py`: радиус внутренней стенки
    /// кастрюли (`ВНУТРИ`), радиус крышки банки внутри шва (`КРЫШКА`) и на
    /// сколько крышка ниже верха шва (`КРЫШКА_НИЖЕ` + подъём шва 0.2 мм).</summary>
    public const float КАСТРЮЛЯ_ВНУТРИ = 0.093f, БАНКА_КРЫШКА = 0.0465f, БАНКА_КРЫШКА_НИЖЕ = 0.0037f;
    /// <summary>Суп ниже канта кастрюли на столько: камера стола смотрит
    /// наискось, и край ближней стенки закрывает полосу супа шириной
    /// примерно столько же — пена у края должна быть видна.</summary>
    public const float ГЛАДЬ_НИЖЕ = 0.04f;

    /// <summary>Числа `конвейер/снасти_кодом.py`: радиус кольца ключа во впадинах
    /// граней (`КЛЮЧ_ВНУТРИ`) и длина полотна ножовки от кончика до рукояти
    /// (`ПОЛОТНО`). Уговор осей — там же: ключ лежит, середина кольца в нуле,
    /// рукоять по +X, толщина по +Y от нуля; пила — кончики зубьев на нуле
    /// по Y, кончик полотна в X = −ПОЛОТНО, рукоять от нуля по +X; замок — верх
    /// корпуса по Y, скважина к +Z.</summary>
    public const float КЛЮЧ_ВНУТРИ = 0.0105f, ПОЛОТНО = 0.40f;
    /// <summary>Гайка сценки «гайки»: радиус по вершинам, низ (на плите) и высота.</summary>
    public const float ГАЙКА_R = 0.04f, ГАЙКА_НИЗ = 0.02f, ГАЙКА_ВЫС = 0.035f;
    /// <summary>На сколько наживлённая гайка выше севшей (ночь 11.12): по мере тяги
    /// она садится по болту на шайбу — затянутое видно по самой гайке.</summary>
    public const float ГАЙКА_ХОД = 0.02f;

    /// <summary>Насколько гайка с тягой <paramref name="тяга"/> выше севшей:
    /// ноль — села (тяга 1 и дальше).</summary>
    public static float Гайка_над(double тяга) => ГАЙКА_ХОД * (1f - (float)Math.Clamp(тяга, 0.0, 1.0));
    /// <summary>Кольцо ключа во впадинах — во столько раз шире гайки: надетое,
    /// оно её не режет, а обнимает.</summary>
    public const float КЛЮЧ_ШИРЕ = 1.1f;
    /// <summary>Низ кольца: надетого — чуть над плитой (гайка в кольце),
    /// у руки — над концом болта (0.02 + 0.05).</summary>
    public const float КЛЮЧ_НА_ГАЙКЕ = 0.024f, КЛЮЧ_НАД = 0.075f;
    /// <summary>Куда смотрит рукоять ключа, пока его не надели: вниз-вправо, как
    /// прежняя палка (60 и 40 точек).</summary>
    public const float КЛЮЧ_ПОКОЙ_X = 0.832f, КЛЮЧ_ПОКОЙ_Y = 0.555f;
    /// <summary>Полотно ножовки в сценке — такой длины.</summary>
    public const float НОЖОВКА_ДЛИНА = 0.6f;
    /// <summary>Числа болтореза (`конвейер/снасти_кодом.py`): X оси шарнира
    /// и места реза на режущей кромке (кромка — X модели при Z = 0).</summary>
    public const float БОЛТОРЕЗ_ОСЬ = 0.075f, БОЛТОРЕЗ_РЕЗ = 0.030f;
    /// <summary>Болторез во столько раз крупнее настоящего (от реза до конца
    /// ручки 0.56 м — 0.65 поля, как прежние палки) и на такой высоте плоскость
    /// между губками: перед лицом корпуса замка (0.075) — ручки идут над ним,
    /// губки — перед ногой дужки, а не в корпусе.</summary>
    public const float БОЛТОРЕЗ_М = 1.15f, БОЛТОРЕЗ_H = 0.092f;

    /// <summary>Нож резки: косо к продукту (рукоять к зрителю справа, остриё —
    /// дальше слева), чтобы клинок был виден боком, а не ребром; доля сдвига
    /// по x на единицу по y.</summary>
    public const float НОЖ_РЕЗКИ_КОСО = 0.32f;
    /// <summary>И наклонён к зрителю на столько градусов: камера стола смотрит
    /// вдоль оси y доски, и стоящий отвесно клинок она видела ребром — чёрной
    /// чертой поперёк продукта (снимок пробы).</summary>
    public const float НОЖ_РЕЗКИ_НАКЛОН = 28f;
    public const float НОЖ_РЕЗКИ_ДЛИНА = 0.55f;
    /// <summary>Над продуктом — на столько выше его верха низ лезвия.</summary>
    public const float НОЖ_РЕЗКИ_НАД = 0.015f;
    /// <summary>Середина клинка — доля длины ножа от торца рукояти.</summary>
    public const float КЛИНОК_ДОЛЯ = 0.72f;
    public const float МОЛОТОК_ДЛИНА = 0.36f;
    /// <summary>Середина бойка — ниже верха на долю длины.</summary>
    public const float БОЁК_ДОЛЯ = 0.06f;
    public const float МОНТИРОВКА_НЕ_КОРОЧЕ = 0.42f;
    /// <summary>Монтировка толще своей длины: в масштабе сценки она тоньше
    /// гвоздя и на тёмной двери пропадала (снимок пробы).</summary>
    public const float МОНТИРОВКА_ТОЛЩЕ = 2.2f;
    public const float ТОПОР_ДЛИНА = 0.5f;
    /// <summary>Середина лезвия топора — ниже верха на долю длины.</summary>
    public const float ЛЕЗВИЕ_ДОЛЯ = 0.1f;

    public readonly record struct Рамка(Vector3 мин, Vector3 макс)
    {
        public Vector3 размер => макс - мин;
    }

    /// <summary>Модель в осях доски: столбцы базиса (с масштабом) и начало.</summary>
    public readonly record struct Место(Vector3 X, Vector3 Y, Vector3 Z, Vector3 начало)
    {
        /// <summary>Точка модели (в её осях) — в оси доски.</summary>
        public Vector3 Точка(Vector3 м) => X * м.X + Y * м.Y + Z * м.Z + начало;
    }

    /// <summary>Точка поля на высоте h — в оси доски (как `Стол3D.П`).</summary>
    public static Vector3 П(float x, float y, float h = 0f) => new(x - Сценка.ШИРИНА / 2, 0.5f - y, h);

    /// <summary>Направление поля (y вниз) — в оси доски.</summary>
    public static Vector3 Д(float dx, float dy) => new(dx, -dy, 0f);

    /// <summary>Вещь: точка модели <paramref name="своя"/> (в её осях) встаёт в
    /// <paramref name="где"/>; ось Y модели — по <paramref name="вдоль"/>, ось X —
    /// к <paramref name="бок"/> (без составляющей вдоль), Z — X × Y;
    /// <paramref name="длина"/> — вся модель по Y; <paramref name="толще"/> —
    /// во сколько раз толще по X и Z, чем велит длина.</summary>
    public static Место? Вещью(Рамка р, Vector3 своя, Vector3 где, Vector3 вдоль, Vector3 бок, float длина, float толще = 1f)
    {
        if (р.размер.Y < 1e-4f || вдоль.LengthSquared() < 1e-10f)
            return null;
        var y = Vector3.Normalize(вдоль);
        var x = бок - y * Vector3.Dot(бок, y);
        if (x.LengthSquared() < 1e-8f)
            return null;
        x = Vector3.Normalize(x);
        var z = Vector3.Cross(x, y);
        float м = длина / р.размер.Y;
        var б = new Место(x * м * толще, y * м, z * м * толще, Vector3.Zero);
        return б with { начало = где - б.Точка(своя) };
    }

    /// <summary>Плоская вещь (доска, тарелка) на прямоугольник поля (x, y — левый
    /// верх, ш × в) от высоты h0 толщиной t: Y модели — к зрителю, длинная
    /// сторона модели — по длинной стороне места.</summary>
    public static Место? Плитой(Рамка р, float x, float y, float ш, float в, float h0, float t)
    {
        var с = р.размер;
        if (с.X < 1e-4f || с.Y < 1e-4f || с.Z < 1e-4f || ш <= 0 || в <= 0 || t <= 0)
            return null;
        Vector3 X, Z;
        float sx, sz;
        if (с.Z >= с.X == ш >= в)
        {
            (X, Z) = (Vector3.UnitY, Vector3.UnitX);      // Z модели — по полю вправо
            (sx, sz) = (в / с.X, ш / с.Z);
        }
        else
        {
            (X, Z) = (Vector3.UnitX, -Vector3.UnitY);     // X модели — по полю вправо
            (sx, sz) = (ш / с.X, в / с.Z);
        }
        var б = new Место(X * sx, Vector3.UnitZ * (t / с.Y), Z * sz, Vector3.Zero);
        var середина = new Vector3(р.мин.X + с.X / 2, р.мин.Y, р.мин.Z + с.Z / 2);
        return б with { начало = П(x + ш / 2, y + в / 2, h0) - б.Точка(середина) };
    }

    /// <summary>Нож плашмя (чистка): остриё — над точкой поля (x, y), нож лежит
    /// на плоскости высоты h (рукоять толще клинка — ею и лежит; остриём на h
    /// рукоять уходила под неё), рукоять — к <paramref name="куда_x"/>,
    /// <paramref name="куда_y"/>; клинок длиной <paramref name="клинок"/> — нож
    /// целиком в 1.8 раза длиннее.</summary>
    public static Место? Нож_плашмя(Рамка р, float x, float y, float h, float куда_x, float куда_y, float клинок)
        => Вещью(р, new Vector3(р.мин.X, р.макс.Y, 0), П(x, y, h + 0.003f), -Д(куда_x, куда_y), Vector3.UnitZ, клинок * 1.8f);

    /// <summary>Нож резки: стоймя лезвием вниз над продуктом (верх продукта —
    /// <paramref name="верх"/>), середина кромки — над разрезом (нож_x, ЦY),
    /// рукоять — к зрителю справа.</summary>
    public static Место? Нож_резки(Рамка р, float нож_x, float центр_y, float верх)
    {
        var y = Vector3.Normalize(Д(-НОЖ_РЕЗКИ_КОСО, -1f));            // от рукояти к острию: дальше и левее
        // отвесно Z = X × Y смотрел бы вниз при X = (−y.Y, y.X, 0); наклон
        // поворачивает X вокруг оси ножа к зрителю (+z) — кромка уходит вниз-вбок
        float β = НОЖ_РЕЗКИ_НАКЛОН * MathF.PI / 180f;
        var x = new Vector3(-y.Y, y.X, 0f) * MathF.Cos(β) + Vector3.UnitZ * MathF.Sin(β);
        return Вещью(р, new Vector3(0, р.мин.Y + КЛИНОК_ДОЛЯ * р.размер.Y, р.макс.Z),
                     П(нож_x, центр_y, верх + НОЖ_РЕЗКИ_НАД), y, x, НОЖ_РЕЗКИ_ДЛИНА);
    }

    /// <summary>Сковорода: чаша — середина в (x, y), радиус по ободу
    /// <paramref name="r"/> (по рамке поперёк ручки — Z модели), ручка — к +x поля.</summary>
    public static Место? Сковорода(Рамка р, float x, float y, float r)
    {
        float чаша = р.размер.Z / 2;
        if (чаша < 1e-4f || r <= 0)
            return null;
        float м = r / чаша;
        var б = new Место(Vector3.UnitX * м, Vector3.UnitZ * м, -Vector3.UnitY * м, Vector3.Zero);
        var середина = new Vector3(р.мин.X + чаша, р.мин.Y, р.мин.Z + чаша);
        return б with { начало = П(x, y, 0f) - б.Точка(середина) };
    }

    /// <summary>Кастрюля: середина дна — в (x, y), внутренняя стенка — по
    /// радиусу <paramref name="r"/> (там, где сценка варит), ушки — по x поля
    /// (к зрителю они закрыли бы суп).</summary>
    public static Место? Кастрюля(Рамка р, float x, float y, float r)
        => Посудой(р, x, y, r / КАСТРЮЛЯ_ВНУТРИ);

    /// <summary>Верх канта кастрюли при радиусе <paramref name="r"/>.</summary>
    public static float Кастрюли_верх(Рамка р, float r) => р.размер.Y * r / КАСТРЮЛЯ_ВНУТРИ;

    /// <summary>Банка: середина дна — в (x, y), край крышки внутри шва (по нему
    /// ведут нож) — по радиусу <paramref name="r"/>; <paramref name="угол"/> — провёрнута
    /// вокруг своей оси (рад, против часовой по доске).</summary>
    public static Место? Банка(Рамка р, float x, float y, float r, float угол = 0f)
        => Посудой(р, x, y, r / БАНКА_КРЫШКА, угол);

    /// <summary>Консервный нож: клюв остриём в (x, y) на высоте <paramref name="h"/>, рукоять
    /// вправо вдоль края банки, поднята на <paramref name="наклон"/> (рад).</summary>
    public static Место? Открывашка(Рамка р, float x, float y, float h, float наклон)
    {
        if (р.размер.X < 1e-4f)
            return null;
        float c = MathF.Cos(наклон) * ОТКРЫВАШКА_М, s = MathF.Sin(наклон) * ОТКРЫВАШКА_М;
        return new Место(new Vector3(c, 0, s), new Vector3(-s, 0, c), new Vector3(0, -ОТКРЫВАШКА_М, 0), П(x, y, h));
    }
    /// <summary>Во сколько раз нож крупнее настоящего (банка — впятеро) и где на нём рука:
    /// метры модели от острия вдоль ручки и вверх (`ОТКРЫВАШКА_ОСЬ` конвейера).</summary>
    public const float ОТКРЫВАШКА_М = 3.6f, ОТКРЫВАШКА_ХВАТ = 0.112f, ОТКРЫВАШКА_ОСЬ = 0.026f;
    /// <summary>Где кулак на ручке ножа, стоящего так же.</summary>
    public static Vector3 Открывашки_хват(float x, float y, float h, float наклон)
        => П(x, y, h) + ОТКРЫВАШКА_М * (ОТКРЫВАШКА_ХВАТ * new Vector3(MathF.Cos(наклон), 0, MathF.Sin(наклон))
                                        + ОТКРЫВАШКА_ОСЬ * new Vector3(-MathF.Sin(наклон), 0, MathF.Cos(наклон)));

    /// <summary>Высота крышки банки при радиусе <paramref name="r"/>.</summary>
    public static float Банки_крышка(Рамка р, float r) => (р.размер.Y - БАНКА_КРЫШКА_НИЖЕ) * r / БАНКА_КРЫШКА;

    /// <summary>Посуда стоймя (Y модели — к зрителю, X — по x поля, лицо +Z —
    /// вниз по доске), середина дна по рамке — в (x, y), масштаб <paramref name="м"/>.</summary>
    private static Место? Посудой(Рамка р, float x, float y, float м, float угол = 0f)
    {
        if (р.размер.Y < 1e-4f || !(м > 0) || float.IsInfinity(м))
            return null;
        float c = MathF.Cos(угол) * м, s = MathF.Sin(угол) * м;     // вокруг своей оси, против часовой по доске
        var б = new Место(new Vector3(c, s, 0), Vector3.UnitZ * м, new Vector3(s, -c, 0), Vector3.Zero);
        var дно = new Vector3((р.мин.X + р.макс.X) / 2, р.мин.Y, (р.мин.Z + р.макс.Z) / 2);
        return б with { начало = П(x, y, 0f) - б.Точка(дно) };
    }

    /// <summary>Ключ лёжа: середина кольца — в (x, y) поля, низ кольца — на высоте
    /// <paramref name="h"/>, рукоять — по направлению поля (<paramref name="dx"/>,
    /// <paramref name="dy"/>); кольцо во впадинах — в `КЛЮЧ_ШИРЕ` раз шире гайки
    /// радиуса <paramref name="r"/> (по вершинам).</summary>
    public static Место? Ключ(Рамка р, float x, float y, float h, float dx, float dy, float r)
    {
        var d = Д(dx, dy);
        if (р.размер.X < 1e-4f || !(r > 0) || d.LengthSquared() < 1e-10f)
            return null;
        d = Vector3.Normalize(d);
        float м = r * КЛЮЧ_ШИРЕ / КЛЮЧ_ВНУТРИ;
        return new Место(d * м, Vector3.UnitZ * м, Vector3.Cross(d, Vector3.UnitZ) * м, П(x, y, h));
    }

    /// <summary>
    /// Рука в перчатке на доске (ночь 11.12): кулак модели `Glove.glb`
    /// (`конвейер/оружие_кодом.py` — кулак сжат вокруг оси +Y, пальцы к −Z,
    /// запястье к +Z) лежит так, что ось кулака идёт по направлению поля
    /// (<paramref name="dx"/>, <paramref name="dy"/>) — вдоль того, что держат
    /// (верёвка, проволока, прут, спица), запястье — к зрителю; середина рамки —
    /// в (x, y) на высоте <paramref name="h"/>, по оси кулака — <paramref name="длина"/>.
    /// </summary>
    public static Место? Кулак(Рамка р, float x, float y, float h, float dx, float dy, float длина = 0.075f)
    {
        var d = Д(dx, dy);
        if (р.размер.Y < 1e-4f || d.LengthSquared() < 1e-10f)
            return null;
        d = Vector3.Normalize(d);
        float м = длина / р.размер.Y;
        var б = new Место(Vector3.Cross(d, Vector3.UnitZ) * м, d * м, Vector3.UnitZ * м, Vector3.Zero);
        return б with { начало = П(x, y, h) - б.Точка((р.мин + р.макс) / 2) };
    }

    /// <summary>
    /// Рука по запястье (24.12, пересмотр мини-игр, правило 6: «руки держат инструмент»):
    /// тот же кулак вокруг оси (<paramref name="dx"/>, <paramref name="dy"/>), но запястье —
    /// к игроку, в сторону (<paramref name="кx"/>, <paramref name="кy"/>) поля и вверх, —
    /// у `Кулак` оно смотрело в глаза обрубком. Рукава нет: автор — «обрежем по кисть».
    /// </summary>
    public static Место? Рукой(Рамка р, float x, float y, float h, float dx, float dy, float длина, float кx, float кy)
    {
        var d = Д(dx, dy);
        if (р.размер.Y < 1e-4f || d.LengthSquared() < 1e-10f)
            return null;
        d = Vector3.Normalize(d);
        var к = Д(кx, кy) is { } пол && пол.LengthSquared() > 1e-10f ? Vector3.Normalize(пол) + Vector3.UnitZ * ПОДЪЁМ_РУКИ : Vector3.UnitZ;
        к -= d * Vector3.Dot(к, d);                                    // запястье поперёк того, что держат
        if (к.LengthSquared() < 1e-6f)
            return null;
        к = Vector3.Normalize(к);
        float м = длина / р.размер.Y;
        var б = new Место(Vector3.Cross(d, к) * м, d * м, к * м, Vector3.Zero);
        return б with { начало = П(x, y, h) - б.Точка((р.мин + р.макс) / 2) };
    }

    /// <summary>
    /// То же, но рукоять идёт куда угодно (<paramref name="вдоль"/>), и к зрителю тоже: запястье —
    /// вправо и вниз (`ОТКУДА_РУКА`), насколько пускает рукоять. По полю же (`Рукой`) рукоять,
    /// поднятая к зрителю, поворачивала запястье прямо в глаза.
    /// </summary>
    public static Место? Рука_на_рукояти(Рамка р, Vector3 где, Vector3 вдоль, float длина, Vector3? откуда = null)
    {
        if (р.размер.Y < 1e-4f || вдоль.LengthSquared() < 1e-10f)
            return null;
        var d = Vector3.Normalize(вдоль);
        var от = откуда ?? ОТКУДА_РУКА;
        var к = от - d * Vector3.Dot(от, d);
        if (к.LengthSquared() < 1e-6f)
            return null;
        к = Vector3.Normalize(к);
        float м = длина / р.размер.Y;
        var б = new Место(Vector3.Cross(d, к) * м, d * м, к * м, Vector3.Zero);
        return б with { начало = где - б.Точка((р.мин + р.макс) / 2) };
    }

    /// <summary>Откуда тянется правая рука в сценке у стены: из-за правого нижнего края.</summary>
    private static readonly Vector3 ОТКУДА_РУКА = Vector3.Normalize(new Vector3(0.95f, -0.82f, 0.28f));
    /// <summary>У верстака руки тянутся от плеч над доской: правая — толкает пилу, левая — держит.</summary>
    public static readonly Vector3 ОТ_ПЛЕЧА = Vector3.Normalize(new Vector3(0.75f, 0.12f, 0.85f)),
                                   ОТ_ЛЕВОГО_ПЛЕЧА = Vector3.Normalize(new Vector3(-0.76f, 0.22f, 0.64f));

    /// <summary>Рама окна: середина проёма — в (x, y) поля, задом на доску, в свою величину.</summary>
    public static Место? Рама_окна(Рамка р, float x, float y)
        => р.размер.X < 1e-4f ? null : new Место(Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, П(x, y, 0f));

    /// <summary>Лист лицом к зрителю: серединой в (x, y), задом на высоте h, в <paramref name="мера"/> раз.</summary>
    public static Место? Листом(Рамка р, float x, float y, float h, float мера = 1f)
    {
        if (р.размер.X < 1e-4f)
            return null;
        var б = new Место(Vector3.UnitX * мера, Vector3.UnitY * мера, Vector3.UnitZ * мера, Vector3.Zero);
        return б with { начало = П(x, y, h) - б.Точка(new Vector3((р.мин.X + р.макс.X) / 2, (р.мин.Y + р.макс.Y) / 2, р.мин.Z)) };
    }

    /// <summary>Ковёр на прямоугольник поля: верх — на h0, низ отходит к зрителю на <paramref name="отошёл"/>.</summary>
    public static Место? Ковром(Рамка р, (float x, float y, float ш, float в) л, float h0, float t, float отошёл)
    {
        if (Плитой(р, л.x, л.y, л.ш, л.в, h0, t) is not { } м)
            return null;
        float угол = MathF.Asin(Math.Clamp(отошёл / л.в, -0.9f, 0.9f)), c = MathF.Cos(угол), s = MathF.Sin(угол);
        Vector3 Крен(Vector3 v) => new(v.X, v.Y * c + v.Z * s, v.Z * c - v.Y * s);
        var верх = П(л.x, л.y, h0);
        return new Место(Крен(м.X), Крен(м.Y), Крен(м.Z), верх + Крен(м.начало - верх));
    }

    /// <summary>Доска обшивки: модель в единицу длины тянется по длине и ширине, наклон — против часовой.</summary>
    public static Место? Доска_на(Рамка р, Прибить.Доска д, float x, float y, float h)
    {
        if (р.размер.X < 1e-4f || р.размер.Y < 1e-4f || р.размер.Z < 1e-4f)
            return null;
        float c = MathF.Cos(д.угол), s = MathF.Sin(д.угол);
        var б = new Место(new Vector3(c, s, 0) * (д.длина / р.размер.X), new Vector3(-s, c, 0) * (д.ширина / р.размер.Y),
                          Vector3.UnitZ * (Прибить.ТОЛЩИНА / р.размер.Z), Vector3.Zero);
        return б with { начало = П(x, y, h) - б.Точка(new Vector3((р.мин.X + р.макс.X) / 2, (р.мин.Y + р.макс.Y) / 2, р.мин.Z)) };
    }

    /// <summary>Метр двери — столько поля, и какая её высота (м) посередине кадра.</summary>
    public const float ДВЕРЬ_МЕРА = 0.66f, ДВЕРЬ_СЕРЕДИНА = 1.12f;

    /// <summary>Дверь за досками: шириной (Z модели) по полю, лицом (+X) к зрителю, вровень с наличником (h = 0).</summary>
    public static Место? Дверь_за(Рамка р, float x)
    {
        if (р.размер.Y < 1e-4f)
            return null;
        var б = new Место(Vector3.UnitZ * ДВЕРЬ_МЕРА, Vector3.UnitY * ДВЕРЬ_МЕРА, -Vector3.UnitX * ДВЕРЬ_МЕРА, Vector3.Zero);
        return б with { начало = П(x, 0.5f, -0.002f) - б.Точка(new Vector3(р.макс.X, р.мин.Y + ДВЕРЬ_СЕРЕДИНА, (р.мин.Z + р.макс.Z) / 2)) };
    }

    /// <summary>Рама сценки щелей, уменьшенная за доски и ковёр: метр — столько поля.</summary>
    public const float ОКНО_МЕРА = 0.42f;

    /// <summary>Молоток у доски, на которую смотрят спереди (24.12; автор: «его конец направлен
    /// примерно в камеру»): кулак справа внизу и ближе к нам, рукоять от него к бойку; занёс —
    /// боёк поднят и откинут к камере, ударил — рукоять почти поперёк, боёк лицом в шляпку,
    /// и предплечье идёт снизу, а не с чужой стороны. <paramref name="взмах"/> — 0 … 1.</summary>
    public static Место? Молоток_в_доску(Рамка р, float x, float y, float h, float взмах)
    {
        var цель = П(x, y, h);
        var низ = Vector3.Normalize(new Vector3(-0.95f, 0.16f, -0.24f));
        var верх = Vector3.Normalize(new Vector3(-0.10f, 0.86f, 0.50f));
        var рука = цель - низ * МОЛОТОК_ХВАТ + new Vector3(0.03f, 0.0f, 0.05f) * взмах;
        var вдоль = Vector3.Normalize(Vector3.Lerp(низ, верх, взмах));
        return Вещью(р, new Vector3(р.мин.X, р.макс.Y - БОЁК_ДОЛЯ * р.размер.Y, 0), рука + вдоль * МОЛОТОК_ХВАТ, вдоль, Vector3.UnitZ, МОЛОТОК_ДЛИНА);
    }

    /// <summary>Середина рукояти там, где её держат.</summary>
    public static Vector3? Молоток_в_доску_рука(Рамка р, float x, float y, float h, float взмах)
        => Молоток_в_доску(р, x, y, h, взмах)?.Точка(new Vector3(0f, р.мин.Y + МОЛОТОК_ДЕРЖАТ * р.размер.Y, 0f));

    /// <summary>Лицо створки — отсюда тряпка уходит внутрь (`СТВОРКА_Г` конвейера).</summary>
    public const float ЛИЦО_СТВОРКИ = 0.078f;

    /// <summary>Комок в щели: чем глубже затолкан (<paramref name="глубина"/>, как у `Конопатить`),
    /// тем у́же и ближе к лицу створки; рыхлый торчит наружу.</summary>
    public static Место? Затычка(Рамка р, float x, float y, bool стоймя, double глубина, int номер)
    {
        if (р.размер.X < 1e-4f)
            return null;
        float г = (float)Math.Clamp(глубина, 0.0, 1.0), сверх = (float)Math.Clamp(глубина - 1.0, 0.0, 1.2);
        float поперёк = 1.1f - 0.5f * г, наружу = 1.15f - 0.45f * г, длина = 0.98f + 0.08f * г;
        var вдоль = (стоймя ? Vector3.UnitY : Vector3.UnitX) * (номер % 2 == 0 ? 1f : -1f);   // через один — задом наперёд
        var вбок = Vector3.Cross(Vector3.UnitZ, вдоль);
        float а = номер * 1.9f;                           // каждый комок повёрнут по-своему
        var б = new Место(вдоль * длина, (вбок * MathF.Cos(а) * поперёк + Vector3.UnitZ * MathF.Sin(а) * наружу),
                          (-вбок * MathF.Sin(а) * поперёк + Vector3.UnitZ * MathF.Cos(а) * наружу), Vector3.Zero);
        return б with { начало = П(x, y, ЛИЦО_СТВОРКИ + 0.03f * (1f - г) - 0.016f * г - 0.022f * сверх) };
    }

    /// <summary>Тряпка в кулаке: хват в (x, y) на высоте h, висит вниз, <paramref name="качнуло"/> — рад.</summary>
    public static Место? Тряпка(Рамка р, float x, float y, float h, float качнуло, float мера)
        => р.размер.Y < 1e-4f ? null
            : new Место(new Vector3(MathF.Cos(качнуло), MathF.Sin(качнуло), 0) * мера, new Vector3(-MathF.Sin(качнуло), MathF.Cos(качнуло), 0) * мера,
                        Vector3.UnitZ * мера, П(x, y, h));

    /// <summary>Насколько рука поднимается от доски к плечу (на единицу к игроку).</summary>
    public const float ПОДЪЁМ_РУКИ = 0.45f;

    /// <summary>Лопатка: метр модели — столько поля; полотно и где за неё держат — метры
    /// модели (`ЛОПАТКА_ПОЛОТНО` конвейера; ручка поднимается от шейки).</summary>
    public const float ЛОПАТКА_М = 2.6f, ЛОПАТКА_ПОЛОТНО = 0.085f, ЛОПАТКА_ХВАТ = 0.212f, ЛОПАТКА_ХВАТ_ВЫШЕ = 0.0684f;

    /// <summary>Лопатка: середина полотна — в (x, y) поля на высоте h, ручка — туда, куда
    /// её держит `Соломка` (`РУЧКА_КУДА`); <paramref name="крен"/> — повёрнута вокруг ручки
    /// вместе с кучкой (рад).</summary>
    public static Место? Лопатка(Рамка р, float x, float y, float h, float крен)
        => р.размер.X < 1e-4f ? null : Лопаткой(x, y, h, крен);

    private static Место Лопаткой(float x, float y, float h, float крен)
    {
        var д = Д((float)Math.Cos(Соломка.РУЧКА_КУДА), (float)Math.Sin(Соломка.РУЧКА_КУДА));
        var вбок = Vector3.Cross(д, Vector3.UnitZ);
        var вверх = Vector3.UnitZ * MathF.Cos(крен) + вбок * MathF.Sin(крен);
        var б = new Место(д * ЛОПАТКА_М, Vector3.Cross(вверх, д) * ЛОПАТКА_М, вверх * ЛОПАТКА_М, Vector3.Zero);
        // GLB: вверх — Y, вбок модели — −Z
        б = new Место(б.X, б.Z, -б.Y, Vector3.Zero);
        return б with { начало = П(x, y, h) - б.Точка(new Vector3(ЛОПАТКА_ПОЛОТНО / 2, 0, 0)) };
    }

    /// <summary>Где рука держит лопатку (доска).</summary>
    public static Vector3 Лопатки_хват(float x, float y, float h, float крен)
        => Лопаткой(x, y, h, крен).Точка(new Vector3(ЛОПАТКА_ХВАТ, ЛОПАТКА_ХВАТ_ВЫШЕ, 0));

    /// <summary>Запястье руки, поставленной `Рукой`, и куда от него рукав.</summary>
    public static (Vector3 где, Vector3 куда) Запястье_руки(Рамка р, Место м)
        => (м.Точка(new Vector3(Хват.ЗАПЯСТЬЕ.x, (р.мин.Y + р.макс.Y) / 2, р.макс.Z)), Vector3.Normalize(м.Z));

    /// <summary>Где за ножовку берутся: задняя скоба рукояти (оси модели).</summary>
    public static readonly Vector3 НОЖОВКА_ХВАТ = new(0.118f, 0.056f, 0f);

    /// <summary>Ножовка стоймя: середина зубьев — в точке <paramref name="зубья"/>, полотно —
    /// вдоль <paramref name="ход"/> (рукоятью туда же), зубьями вниз.</summary>
    public static Место? Ножовка_поперёк(Рамка р, Vector3 зубья, Vector3 ход)
    {
        if (р.размер.X < 1e-4f || ход.LengthSquared() < 1e-10f)
            return null;
        float м = НОЖОВКА_ДЛИНА / ПОЛОТНО;
        var вдоль = Vector3.Normalize(ход);
        var б = new Место(вдоль * м, Vector3.UnitY * м, Vector3.Cross(вдоль, Vector3.UnitY) * м, Vector3.Zero);
        return б with { начало = зубья - б.Точка(new Vector3(-ПОЛОТНО / 2, 0f, 0f)) };
    }

    /// <summary>Табурет: середина сиденья — в точке, повёрнут, сиденье шириной <paramref name="ш"/>.</summary>
    public static Место? Табуретом(Рамка р, Vector3 верх, Quaternion поворот, float ш)
    {
        if (р.размер.X < 1e-4f)
            return null;
        float м = ш / р.размер.X;
        var б = new Место(Vector3.Transform(Vector3.UnitX, поворот) * м, Vector3.UnitY * м, Vector3.Transform(Vector3.UnitZ, поворот) * м, Vector3.Zero);
        return б with { начало = верх - б.Точка(new Vector3((р.мин.X + р.макс.X) / 2, р.макс.Y, (р.мин.Z + р.макс.Z) / 2)) };
    }

    /// <summary>Корпус навесного замка: середина верха (туда входят ноги дужки) —
    /// в (x, y) поля, «вниз» корпуса — по направлению поля (<paramref name="вниз_x"/>,
    /// <paramref name="вниз_y"/>; качается — повёрнут), ширина <paramref name="ш"/>,
    /// высота <paramref name="в"/>, тыл — на высоте <paramref name="h0"/>, толщина
    /// <paramref name="t"/> к зрителю, скважиной к нему же.</summary>
    public static Место? Замок(Рамка р, float x, float y, float вниз_x, float вниз_y, float ш, float в, float h0, float t)
    {
        var с = р.размер;
        var низ = Д(вниз_x, вниз_y);
        if (с.X < 1e-4f || с.Y < 1e-4f || с.Z < 1e-4f || ш <= 0 || в <= 0 || t <= 0 || низ.LengthSquared() < 1e-10f)
            return null;
        var вверх = -Vector3.Normalize(низ);
        var вправо = new Vector3(вверх.Y, -вверх.X, 0f);
        var б = new Место(вправо * (ш / с.X), вверх * (в / с.Y), Vector3.UnitZ * (t / с.Z), Vector3.Zero);
        var верх = new Vector3((р.мин.X + р.макс.X) / 2, р.макс.Y, р.мин.Z);
        return б with { начало = П(x, y, h0) - б.Точка(верх) };
    }

    /// <summary>Половина болтореза (<paramref name="б"/> — вторая, `BoltCutterB`):
    /// место реза на кромке — в (x, y) поля, ручки — по направлению поля
    /// (<paramref name="вниз_x"/>, <paramref name="вниз_y"/>), разведены
    /// на ±<paramref name="развод"/> вокруг оси шарнира, как ножницы: ручки
    /// врозь — губки врозь, рез посередине между кромками; свёл — кромки
    /// сошлись на резе. Губка половины — по ту сторону кромки, что ручка
    /// другой.</summary>
    public static Место? Болторез(Рамка р, bool б, float x, float y, float вниз_x, float вниз_y, float развод)
    {
        var в = Д(вниз_x, вниз_y);
        if (р.размер.X < 1e-4f || в.LengthSquared() < 1e-10f || !(MathF.Abs(развод) < 1.2f))
            return null;
        в = Vector3.Normalize(в);
        float а = б ? развод : -развод;
        var д = new Vector3(в.X * MathF.Cos(а) - в.Y * MathF.Sin(а), в.X * MathF.Sin(а) + в.Y * MathF.Cos(а), 0f);
        float м = БОЛТОРЕЗ_М;
        var баз = new Место(д * м, Vector3.UnitZ * м, Vector3.Cross(д, Vector3.UnitZ) * м, Vector3.Zero);
        var ось = П(x, y, БОЛТОРЕЗ_H) + в * ((БОЛТОРЕЗ_ОСЬ - БОЛТОРЕЗ_РЕЗ) * м);
        return баз with { начало = ось - баз.Точка(new Vector3(БОЛТОРЕЗ_ОСЬ, 0f, 0f)) };
    }

    /// <summary>Вещь, сделанная прямо в единицах поля (`замки_кодом.py`): её ноль — в (x, y) на
    /// высоте h, верх модели — по направлению поля (<paramref name="вверх_x"/>, <paramref name="вверх_y"/>),
    /// повёрнута вокруг своего верха на <paramref name="вокруг"/>.</summary>
    public static Место? Как_есть(float x, float y, float h, float вверх_x = 0f, float вверх_y = -1f, float вокруг = 0f, float м = 1f)
    {
        var в = Д(вверх_x, вверх_y);
        if (в.LengthSquared() < 1e-10f || м <= 0)
            return null;
        в = Vector3.Normalize(в);
        var б = new Vector3(в.Y, -в.X, 0f) * MathF.Cos(вокруг) + Vector3.UnitZ * MathF.Sin(вокруг);
        return new Место(б * м, в * м, Vector3.Cross(б, в) * м, П(x, y, h));
    }

    /// <summary>На какой высоте висит дужка на двери и цепь на воротах; корпус замка — вокруг дужки, толщиной `ЗАМОК_T`.</summary>
    public const float ДУЖКА_H = 0.04f, ЦЕПЬ_H = 0.045f, ЗАМОК_T = 0.07f, ЗАМОК_Ш = 0.32f, ЗАМОК_В = 0.3f;
    /// <summary>Размеры дужки (`замки_кодом.py`): полширины, нога до дуги, радиус прутка; где режут — над корпусом.</summary>
    public const float ДУЖКА_R = 0.09f, ДУЖКА_ДО_ДУГИ = 0.18f, ДУЖКА_ПРУТОК = 0.0125f, ДУЖКА_РЕЗ = 0.09f;

    /// <summary>Корпус замка у дужки: верх — в (x, y), дужка на высоте h — посередине его толщины.</summary>
    public static Место? Корпус_замка(Рамка р, float x, float y, float h, float вниз_x = 0f, float вниз_y = 1f, float м = 1f)
        => Замок(р, x, y, вниз_x, вниз_y, ЗАМОК_Ш * м, ЗАМОК_В * м, h - ЗАМОК_T * м / 2, ЗАМОК_T * м);

    /// <summary>
    /// Замок под молотком: где верх корпуса и куда он низом, где дужка и куда она верхом.
    /// Корпус виснет на глухой ноге — защёлкнутая с каждым ударом вылезает; от удара замок
    /// вздрагивает. Выбили — дужка отлетает к защёлке, корпус падает.
    /// </summary>
    public static (Vector2 верх, Vector2 низом, Vector2 дужка, Vector2 дужкой) Замок_под_молотком(Сбить м)
    {
        float дрожь = м.после_удара < 0.25 ? 0.035f * MathF.Exp(-(float)м.после_удара / 0.06f) * MathF.Cos((float)м.после_удара * 70f) : 0f;
        float t = (float)Math.Clamp(м.падает / Сбить.ПАДАЕТ, 0, 1);
        float а = (float)м.набок + (м.снято ? 0.5f * t : дрожь * (float)(1.0 - 0.5 * м.сбито));
        var ось = new Vector2(Сбить.ГЛУХАЯ, Сбить.НИЗ + 1.3f * t * t);
        var вбок = new Vector2(MathF.Cos(а), MathF.Sin(а));
        float ад = 2.4f * t;
        return (ось + вбок * (Сбить.X - Сбить.ГЛУХАЯ), new Vector2(-вбок.Y, вбок.X),
                new Vector2(Сбить.X + 0.34f * t, Сбить.НИЗ - 0.30f * t + 1.6f * t * t), new Vector2(MathF.Sin(ад), -MathF.Cos(ад)));
    }

    /// <summary>На какой высоте над дверью ходит молоток у замка: боёк — на дужке, рукоять перед корпусом.</summary>
    public const float МОЛОТОК_У_ЗАМКА = 0.06f;

    /// <summary>Насколько откинут молоток у замка: поднят — ждёт над дужкой, ударил — лёг на неё.</summary>
    public static float Молоток_у_дужки(Сбить м) => м.снято ? 0.6f : 0.6f * MathF.Pow((float)м.поднят, 1.5f);

    /// <summary>Замок в разрезе (`замки_кодом.py`): на какой высоте лежат штифты и отмычка, длина
    /// верхнего штифта, потолок колодца, высота крючка отмычки и где у неё черенок (от кончика).</summary>
    public const float ШТИФТЫ_H = 0.034f, ВЕРХНИЙ_ШТИФТ = 0.17f, КОЛОДЕЦ_ВЕРХ = 0.13f, КРЮЧОК = 0.13f, ЧЕРЕНОК = 0.68f;
    /// <summary>Засов: где он заперт (левый конец), на какой высоте поля и на сколько отходит — чтобы вышел из косяка.</summary>
    public const float ЗАСОВ_X = 1.28f, ЗАСОВ_Y = 0.28f, ЗАСОВ_ХОД = 0.145f, ЗАСОВ_H = 0.032f;

    /// <summary>Штифт в колодце: насколько сдвинут вбок (тот, что держит, дрожит), где остриё нижнего,
    /// где низ верхнего. Встал — верхний остался над чертой, нижний упал обратно.</summary>
    public static (float вбок, float остриё, float верхний) Штифт(Штифты ш, int i)
        => (i == ш.держит ? 0.0045f * MathF.Sin((float)ш.прошло * 58f) : 0f,
            Штифты.СКВАЖИНА_Y - Штифты.ХОД * (float)ш.подъём[i],
            Штифты.ЧЕРТА_Y + Штифты.ХОД * (float)(1.0 - ш.Верхний(i)));

    /// <summary>Пружина — от верхнего штифта до потолка колодца: чем он выше, тем короче.</summary>
    public static Место Пружиной(Штифты ш, int i)
    {
        var (вбок, _, верхний) = Штифт(ш, i);
        float от = верхний - ВЕРХНИЙ_ШТИФТ, длина = MathF.Max(0.01f, от - КОЛОДЕЦ_ВЕРХ);
        return new Место(Vector3.UnitX, Vector3.UnitY * длина, Vector3.UnitZ, П(Штифты.X_штифта(i) + вбок, от, ШТИФТЫ_H));
    }

    /// <summary>Кончик отмычки: ходит вровень с лежащими штифтами, поднимает — вместе со штифтом.</summary>
    public static Vector2 Кончик(Штифты ш) => new(ш.остриё, Штифты.СКВАЖИНА_Y - Штифты.ХОД * (float)ш.приподнято);

    /// <summary>Где рука на черенке отмычки.</summary>
    public static Vector2 Отмычка_рука(Штифты ш) => Кончик(ш) + new Vector2(-ЧЕРЕНОК, КРЮЧОК);

    /// <summary>Засов: открыто — отъехал в замок, из косяка вышел.</summary>
    public static float Засов(Штифты ш)
    {
        float t = (float)ш.отперто;
        return ЗАСОВ_X - ЗАСОВ_ХОД * t * t * (3f - 2f * t);
    }

    /// <summary>Прут камеры: низ — в гнезде порога, верх — в полосе; качают — ходит вокруг верха,
    /// вышел — низ отводят в сторону и на себя.</summary>
    public static Место? Прутом(Прут п)
    {
        float t = (float)Math.Clamp(п.вынимают / Прут.ВЫНИМАЮТ, 0, 1);
        t = t * t * (3f - 2f * t);
        float куда = п.сторона == 0 ? 1f : п.сторона;
        var низ = П(Прут.X + п.качка + 0.26f * куда * t, Прут.НИЗ - 0.05f * t, 0.24f * t);
        var вверх = Vector3.Normalize(П(Прут.X, Прут.ВЕРХ, 0f) - низ);
        var вбок = Vector3.Normalize(Vector3.Cross(вверх, Vector3.UnitZ));
        return new Место(вбок, вверх, Vector3.Cross(вбок, вверх), низ);
    }

    /// <summary>Где на пруте рука, если взялась на высоте <paramref name="y"/> поля.</summary>
    public static Vector3 Прут_рука(Прут п, float y)
    {
        var м = Прутом(п)!.Value;
        return м.Точка(new Vector3(0f, Прут.НИЗ - Math.Clamp(y, Прут.ВЕРХ + 0.15f, Прут.НИЗ - 0.12f), 0f));
    }

    /// <summary>Сколько секунд отбитый кусок видно в полёте.</summary>
    public const double КУСОК_ЛЕТИТ = 0.7;

    /// <summary>Кусок бетона у прута: цел — на месте; треснул — отошёл от прута; отбит — отлетел
    /// прочь, кувыркаясь; отлетал своё — null.</summary>
    public static Место? Бетоном(Прут п, int i)
    {
        var (вбок, к_себе) = Прут.Кусок(i);
        var прочь = new Vector3(вбок, 0f, к_себе);
        var низ = П(Прут.X, Прут.НИЗ, 0f);
        var середина = прочь * 0.05f + Vector3.UnitY * 0.02f;
        if (п.разбит[i] < 1.0)
        {
            float треснул = (float)Math.Clamp(п.разбит[i] / Прут.УДАР, 0, 1);
            var наклон = Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.UnitY, прочь)), 0.16f * треснул);
            return Повёрнут(наклон, середина, низ + прочь * (0.012f * треснул));
        }
        float t = (float)п.летит[i];
        if (t > КУСОК_ЛЕТИТ)
            return null;
        var ось = Vector3.Normalize(new Vector3(к_себе, 0.4f, -вбок));
        return Повёрнут(Quaternion.CreateFromAxisAngle(ось, 7f * t), середина, низ + прочь * (0.02f + 0.55f * t) + Vector3.UnitY * (0.9f * t - 2.6f * t * t));
    }

    private static Место Повёрнут(Quaternion к, Vector3 вокруг, Vector3 начало)
    {
        var м = new Место(Vector3.Transform(Vector3.UnitX, к), Vector3.Transform(Vector3.UnitY, к), Vector3.Transform(Vector3.UnitZ, к), Vector3.Zero);
        return м with { начало = начало + вокруг - м.Точка(вокруг) };
    }

    /// <summary>Молоток у прута бьёт сбоку-сверху, перед решёткой; откинут — занесён.</summary>
    public const float МОЛОТОК_У_БЕТОНА = 0.075f;
    public static float Молоток_у_прута(Прут п) => 0.7f * MathF.Pow((float)п.поднят, 1.5f);

    /// <summary>Куда смотрит инструмент у прута: ударил — туда, где попал, занёс — к руке.</summary>
    public static (float x, float y) У_прута(Прут п)
    {
        var (x, y) = п.инструмент;
        return (п.попал.x + (x - п.попал.x) * (float)п.поднят, п.попал.y + (y - п.попал.y) * (float)п.поднят);
    }

    /// <summary>Лом у прута: остриё в бетоне, хвост вверх и к зрителю; занесён — отведён вдоль себя.</summary>
    public static (Vector2 остриё, Vector2 хвост, float h0, float h1) Лом_у_прута(Прут п)
    {
        float занесён = MathF.Pow((float)п.поднят, 1.5f), отвёл = 0.13f * занесён;
        var (x, y) = У_прута(п);
        var вдоль = new Vector2(0.34f, -0.94f);
        var остриё = new Vector2(x, y) + вдоль * отвёл;
        return (остриё, остриё + вдоль * 0.42f, 0.06f + 0.05f * занесён, 0.2f + 0.05f * занесён);
    }

    /// <summary>Перекушенный пруток: концы врозь на столько.</summary>
    public const float РЕЗ_ВРОЗЬ = 0.02f;

    /// <summary>Куда идут ручки болтореза: вниз, чуть врозь от середины — корпус замка виден между ними.</summary>
    public static Vector2 Болторез_вниз(float x) => Vector2.Normalize(new Vector2(Math.Clamp((x - Сценка.ШИРИНА / 2) / 0.09f, -1f, 1f) * 0.25f, 1f));

    /// <summary>Откуда тянутся руки к ручкам: снизу, каждая со своей стороны.</summary>
    public static readonly Vector3 К_ПРАВОЙ_РУЧКЕ = Vector3.Normalize(new Vector3(0.80f, -0.45f, 0.40f)), К_ЛЕВОЙ_РУЧКЕ = Vector3.Normalize(new Vector3(-0.80f, -0.45f, 0.40f));

    /// <summary>Развод ручек: сколько сведено и ещё чуть — пока идёт нажим (отпустят — вернутся).</summary>
    public static float Болторез_развод(Перекусить б) => MathF.Max(0f, 0.32f * (1f - б.сведено) - 0.05f * б.нажим);

    /// <summary>Где на половине болтореза рука (середина резины) и куда от неё губки — в осях доски;
    /// числа — ручка в `снасти_кодом.py`.</summary>
    public static (Vector3 где, Vector3 к_губкам)? Болторез_рука(Рамка р, bool б, float x, float y, float вниз_x, float вниз_y, float развод)
    {
        if (Болторез(р, б, x, y, вниз_x, вниз_y, развод) is not { } м)
            return null;
        Vector3 Ручка(float X)
        {
            float t = (X - 0.112f) / (0.590f - 0.112f);
            float вбок = 0.0145f + (0.0215f - 0.0145f) * t, к_себе = 0.0052f + (X - 0.112f) * 0.105f;
            return м.Точка(new Vector3(X, к_себе - (б ? 0.0100f : 0f), б ? -вбок : вбок));
        }
        return (Ручка(0.50f), Ручка(0.42f) - Ручка(0.56f));
    }

    /// <summary>Звено цепи на доске: середина, куда вниз, лицом или ребром; половины — врозь у перекушенного.</summary>
    public readonly record struct Звено(Vector2 где, Vector2 вниз, bool ребром, bool верх, bool низ);

    /// <summary>Замок на цепи мельче навесного на двери во столько раз; его дужка начинается
    /// на столько ниже конца цепи.</summary>
    public const float ЗАМОК_ЦЕПИ_М = 0.62f, ЗАМОК_ЦЕПИ_НИЖЕ = 0.155f;

    /// <summary>Половинки звеньев, как они висят: у звена их две, концами врозь.</summary>
    public static IReadOnlyList<Место> Половины(IReadOnlyList<Звено> звенья)
    {
        var места = new List<Место>();
        foreach (var з in звенья)
        {
            float вокруг = з.ребром ? MathF.PI / 2 : 0f;
            if (з.верх && Как_есть(з.где.X, з.где.Y, ЦЕПЬ_H, -з.вниз.X, -з.вниз.Y, вокруг) is { } в)
                места.Add(в);
            if (з.низ && Как_есть(з.где.X, з.где.Y, ЦЕПЬ_H, з.вниз.X, з.вниз.Y, вокруг) is { } н)
                места.Add(н);
        }
        return места;
    }

    /// <summary>
    /// Цепь на воротах: девять звеньев от каждого кольца к замку. Перекусили — та половина
    /// выше реза повисла на своём кольце, другая качнулась к отвесу с замком и с хвостом
    /// перекушенной. Замок — где верх его корпуса.
    /// </summary>
    public static (IReadOnlyList<Звено> звенья, Vector2 замок) Цепь(Перекусить б)
    {
        const int N = Перекусить.ЗВЕНЬЕВ;
        int рез = Enumerable.Range(0, б.места.Count).Where(б.Перекушена).Append(-1).First();
        float t = рез < 0 ? 0f : (float)Math.Clamp(б.падает / Перекусить.ПАДАЕТ, 0, 1);
        t = 1f - (1f - t) * (1f - t);
        var звенья = new List<Звено>();
        var замок = new Vector2(Сценка.ШИРИНА / 2, Перекусить.ЦЕПЬ_НИЗ);
        var отвес = Vector2.UnitY;
        static Vector2 В((float x, float y) т) => new(т.x, т.y);
        // нить от кольца: `по` — последнее звено; перекушено оно — нижней половины нет
        void Нить(Vector2 от, Vector2 вниз, float шаг, int по, bool перекушено)
        {
            for (int k = 0; k <= по; k++)
                звенья.Add(new Звено(от + вниз * (шаг * (k + 0.5f)), вниз, k % 2 == 0, true, !(перекушено && k == по)));
        }
        if (рез < 0)
        {
            for (int с = 0; с < 2; с++)
            {
                var (от, до) = Перекусить.Половина(с);
                var д = В(до) - В(от);
                Нить(В(от), Vector2.Normalize(д), д.Length() / N, N - 1, false);
            }
            return (звенья, замок + new Vector2(0, ЗАМОК_ЦЕПИ_НИЖЕ));
        }
        var (створка, звено) = Перекусить.Звено(рез);
        // та, что цела: качнулась к отвесу, на конце — замок
        var (от1, до1) = Перекусить.Половина(1 - створка);
        var д1 = В(до1) - В(от1);
        float шаг_ = д1.Length() / N;
        var вниз1 = Vector2.Normalize(Vector2.Lerp(Vector2.Normalize(д1), отвес, t));
        Нить(В(от1), вниз1, шаг_, N - 1, false);
        var конец = В(от1) + вниз1 * д1.Length();
        замок = Vector2.Lerp(замок, конец, t);
        // перекушенная: выше реза висит на кольце, ниже — хвостом с дужки замка
        var (от2, до2) = Перекусить.Половина(створка);
        var д2 = Vector2.Normalize(В(до2) - В(от2));
        var вниз2 = Vector2.Normalize(Vector2.Lerp(д2, отвес, t));
        Нить(В(от2), вниз2, шаг_, звено, true);
        // хвост: было вверх-наружу, станет вниз — через свою сторону
        float сторона = створка == 0 ? -1f : 1f;
        float угол = MathF.Atan2(-д2.X, -д2.Y);                         // от отвеса
        if (угол * сторона < 0)
            угол += сторона * MathF.Tau;
        угол *= 1f - t;
        var хвост = new Vector2(MathF.Sin(угол), MathF.Cos(угол));
        var у_замка = Vector2.Lerp(В(до2), замок + new Vector2(сторона * Перекусить.ЦЕПЬ_ВРОЗЬ, 0.03f), t);
        for (int k = N - 1; k >= звено; k--)
            звенья.Add(new Звено(у_замка + хвост * (шаг_ * (N - 1 - k + 0.5f)), хвост, k % 2 == 0, true, k != звено));   // нижняя — у замка, верхней у перекушенного нет
        return (звенья, замок + new Vector2(0, ЗАМОК_ЦЕПИ_НИЖЕ));
    }

    /// <summary>Где рука держит молоток — столько поля от бойка по рукояти.</summary>
    public const float МОЛОТОК_ХВАТ = 0.3f;

    /// <summary>Молоток в замахе по гвоздю (24.12; автор: «молоток при зажатии почему-то
    /// приближается к экрану, а не замахивается»): рука справа стоит, боёк ходит
    /// вокруг неё дугой. Угол 0 — боёк на шляпке (x, y), рукоять лежит; больше —
    /// поднят и откинут к руке. Вся дуга — в плоскости доски, к зрителю не едет.</summary>
    public static Место? Молоток_взмах(Рамка р, float x, float y, float h, float угол)
    {
        var рука = П(x + МОЛОТОК_ХВАТ, y, h);
        var вдоль = new Vector3(-MathF.Cos(угол), MathF.Sin(угол), 0f);
        var лапой = new Vector3(MathF.Sin(угол), MathF.Cos(угол), 0f);      // гвоздодёр — назад-вверх
        return Вещью(р, new Vector3(р.мин.X, р.макс.Y - БОЁК_ДОЛЯ * р.размер.Y, 0),
                     рука + вдоль * МОЛОТОК_ХВАТ, вдоль, лапой, МОЛОТОК_ДЛИНА);
    }

    /// <summary>Середина рукояти там, где её держат, — в осях доски: боёк бьёт лицом,
    /// и рукоять выше черты удара на полбойка; кулак по черте висел под ней
    /// (24.12, автор: «молоток в руке»).</summary>
    public static Vector3? Молоток_рука(Рамка р, float x, float y, float h, float угол)
        => Молоток_взмах(р, x, y, h, угол)?.Точка(new Vector3(0f, р.мин.Y + МОЛОТОК_ДЕРЖАТ * р.размер.Y, 0f));

    /// <summary>Доля длины молотка от конца рукояти, где кулак.</summary>
    public const float МОЛОТОК_ДЕРЖАТ = 0.16f;

    /// <summary>Монтировка: плоский конец (низ модели) — в точке
    /// <paramref name="ост_x"/>, <paramref name="ост_y"/> (в щели, на спице
    /// штурвала или у руки) на высоте <paramref name="h_от"/>, лом — к хвосту
    /// на высоте <paramref name="h_до"/>, загиб — к зрителю.</summary>
    public static Место? Монтировка(Рамка р, float ост_x, float ост_y, float хв_x, float хв_y, float h_от = 0.08f, float h_до = 0.12f)
    {
        var от = П(ост_x, ост_y, h_от);
        var до = П(хв_x, хв_y, h_до);
        float длина = MathF.Max(МОНТИРОВКА_НЕ_КОРОЧЕ, new Vector2(хв_x - ост_x, хв_y - ост_y).Length() + 0.06f);
        return Вещью(р, new Vector3(0, р.мин.Y, 0), от, до - от, Vector3.UnitZ, длина, МОНТИРОВКА_ТОЛЩЕ);
    }

    /// <summary>На сколько ниже замка (петли) встаёт в щель лом и какой он длины на доске.</summary>
    public const float ЛОМ_НИЖЕ = 0.1f, ЛОМ_ДЛИНА = 0.38f;

    /// <summary>Лом у двери, остриё и хвост на поле: в щели — хвостом вниз, качается
    /// с рукой; нет — в руке, остриём вверх. Под накладкой — у её края, хвостом от замка.</summary>
    public static (Vector2 остриё, Vector2 хвост) Лом_у_двери(Отжать о)
    {
        if (о.место == Отжать.Место.НЕТ)
            return (new(о.рука_x, о.рука_y), new(о.рука_x + 0.1f, о.рука_y + 0.365f));
        var (x, y) = о.Где(о.место);
        float угол = 0.55f * о.наклон;
        if (о is Сорвать с)
        {
            float вбок = о.место == Отжать.Место.ПЕТЛИ ? -1f : 1f;
            var край = Накладка_ломом(с).Край(вбок);
            (x, y) = (край.X, край.Y);
            угол += 0.35f * вбок;
        }
        else
            y += ЛОМ_НИЖЕ;
        return (new(x, y), new(x + ЛОМ_ДЛИНА * MathF.Sin(угол), y + ЛОМ_ДЛИНА * MathF.Cos(угол)));
    }

    /// <summary>На какой высоте лом под накладкой: остриё — у доски, хвост — в руке.</summary>
    public static (float остриё, float хвост) Лом_под_накладкой(Сорвать с)
        => (0.014f + 0.6f * Накладка_ломом(с).Край_h(с.место == Отжать.Место.ПЕТЛИ ? -1f : 1f), 0.15f);

    /// <summary>Накладка под ломом: середина (там петля с замком), куда верхом, поворот вокруг
    /// своего верха — край отходит от доски, высота середины над доской и сколько уже пролетела.</summary>
    public readonly record struct Сорвана(Vector2 где, Vector2 вверх, float вокруг, float h, float упала)
    {
        private Vector2 Вправо => new(-вверх.Y, вверх.X);
        /// <summary>Низ края, под который заходит лом: правого (1) или левого (−1).</summary>
        public Vector2 Край(float вбок) => где + Вправо * (вбок * Сорвать.КРАЙ * MathF.Cos(вокруг)) - вверх * 0.02f;
        public float Край_h(float вбок) => h + вбок * Сорвать.КРАЙ * MathF.Sin(вокруг);
    }

    /// <summary>Где у накладки шурупы — от середины; на сколько край отходит от доски, пока его рвут,
    /// и на сколько накладка повисает на одном шурупе (рад).</summary>
    public const float ШУРУП_ОТ = 0.185f, НАКЛАДКА_ОТОШЛА = 0.3f, НАКЛАДКА_ПОВИСЛА = 0.42f;

    public static Сорвана Накладка_ломом(Сорвать с)
    {
        // лом давит — край отходит ещё чуть; отпустили — вернулся
        float Отошёл(Отжать.Место м)
        {
            float сила = с.место == м && с.отжато < 1 ? MathF.Max(0f, MathF.Abs(с.наклон) - 0.3f) / 0.7f : 0f;
            return НАКЛАДКА_ОТОШЛА * (float)с.Отжато(м) + 0.06f * сила;
        }
        float пр = Отошёл(Отжать.Место.ЗАМОК), лв = Отошёл(Отжать.Место.ПЕТЛИ);
        float вокруг = MathF.Asin(MathF.Sin(пр) - MathF.Sin(лв)), h = ШУРУП_ОТ * (MathF.Sin(пр) + MathF.Sin(лв));
        // держит тот шуруп, где вырвано меньше: на нём накладка и виснет
        float вбок = с.Отжато(Отжать.Место.ЗАМОК) >= с.Отжато(Отжать.Место.ПЕТЛИ) ? 1f : -1f;
        float t = (float)Math.Clamp(с.падает / Сорвать.ПАДАЕТ, 0, 1);
        float вышел = (float)Math.Clamp((с.отжато - Сорвать.ШУРУП_ВЫШЕЛ) / (1.0 - Сорвать.ШУРУП_ВЫШЕЛ), 0, 1);
        float а = вбок * (НАКЛАДКА_ПОВИСЛА * вышел + 0.8f * t);
        var держит = new Vector2(Сценка.ШИРИНА / 2 - вбок * ШУРУП_ОТ, Сорвать.НАКЛАДКА_Y);
        var вправо = new Vector2(MathF.Cos(а), MathF.Sin(а));
        return new Сорвана(держит + вправо * (вбок * ШУРУП_ОТ * MathF.Cos(вокруг)) + new Vector2(0, 1.4f * t * t),
                           new Vector2(вправо.Y, -вправо.X), вокруг, h, t);
    }

    /// <summary>Лом между спиц: остриё у ступицы, хвост за ободом; давят — подаётся против часовой.</summary>
    public static (Vector2 остриё, Vector2 хвост) Лом_в_вентиле(Гермоштурвал ш)
    {
        var ц = new Vector2(Гермоштурвал.ЦX, Гермоштурвал.ЦY);
        var вдоль = new Vector2(MathF.Cos((float)ш.лом_угол), MathF.Sin((float)ш.лом_угол));
        var вбок = new Vector2(вдоль.Y, -вдоль.X);
        return (ц + вдоль * 0.07f, ц + вдоль * 0.5f + вбок * 0.05f * (float)ш.натяг);
    }

    /// <summary>Топор, если смотреть сверху (стол): рубит вниз, топорище — к зрителю.
    /// <paramref name="замах"/>: 0 — лезвие в доске, 1 — поднят; рука при этом на месте.</summary>
    public static Место? Топор_сверху(Рамка р, float x, float y, float h, float замах)
    {
        var от_себя = Vector3.Normalize(Д(-0.22f, -1f));
        float β = ТОПОР_ПОДНЯТ * замах;
        var вдоль = от_себя * MathF.Cos(β) + Vector3.UnitZ * MathF.Sin(β);
        var лезвием = от_себя * MathF.Sin(β) - Vector3.UnitZ * MathF.Cos(β);
        float до_руки = ТОПОР_ДЛИНА * ТОПОР_ХВАТ;
        var рука = Топора_ось(x, y, h);
        return Вещью(р, new Vector3(р.макс.X, р.макс.Y - ЛЕЗВИЕ_ДОЛЯ * р.размер.Y, 0), рука + вдоль * до_руки, вдоль, лезвием, ТОПОР_ДЛИНА);
    }

    /// <summary>Где на топорище рука: топорище выше кромки на вылет лезвия, и с замахом
    /// рука остаётся на нём.</summary>
    public static Vector3 Топора_хват(float x, float y, float h, float замах)
    {
        var от_себя = Vector3.Normalize(Д(-0.22f, -1f));
        float β = ТОПОР_ПОДНЯТ * замах;
        return Топора_ось(x, y, h) - (от_себя * MathF.Sin(β) - Vector3.UnitZ * MathF.Cos(β)) * ТОПОР_ВЫЛЕТ;
    }
    /// <summary>От топорища до кромки лезвия на доске (топор длиной <see cref="ТОПОР_ДЛИНА"/>).</summary>
    public const float ТОПОР_ВЫЛЕТ = 0.12f;

    private static Vector3 Топора_ось(float x, float y, float h)
        => П(x, y, h) - Vector3.Normalize(Д(-0.22f, -1f)) * (ТОПОР_ДЛИНА * ТОПОР_ХВАТ);
    public const float ТОПОР_ПОДНЯТ = 0.75f, ТОПОР_ХВАТ = 0.72f;

    /// <summary>Вентиль: середина обода в (x, y, h), радиус обода <paramref name="r"/>,
    /// повёрнут на <paramref name="угол"/> (рад, по часовой плюс — как `Гермоштурвал.поворот`).</summary>
    public static Место? Вентиль(Рамка р, float x, float y, float h, float r, float угол)
    {
        if (р.размер.X < 1e-4f)
            return null;
        float м = r / ВЕНТИЛЬ_Р, c = MathF.Cos(угол), s = MathF.Sin(угол);
        return new Место(Д(c, s) * м, Д(s, -c) * м, Vector3.UnitZ * м, П(x, y, h));
    }

    /// <summary>Где рукоять у ножа резки (`Нож_резки`): рука держит его здесь,
    /// кулаком вдоль ножа (<see cref="НОЖ_РЕЗКИ_КОСО"/>).</summary>
    public static (float x, float y) Рукоять_резки(float нож_x, float центр_y)
    {
        float д = (КЛИНОК_ДОЛЯ - РУКОЯТЬ_ДОЛЯ) * НОЖ_РЕЗКИ_ДЛИНА / MathF.Sqrt(1f + НОЖ_РЕЗКИ_КОСО * НОЖ_РЕЗКИ_КОСО);
        return (нож_x + НОЖ_РЕЗКИ_КОСО * д, центр_y + д);
    }
    public const float РУКОЯТЬ_ДОЛЯ = 0.17f;
}
