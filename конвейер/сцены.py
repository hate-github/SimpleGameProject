# Места игры сценами Blender — смотреть, двигать, подписывать (29.12.2026).
#
# Автор: «Я хочу, чтобы у меня был перед глазами дом, вокруг него территория, дома рядом с ним. Отдельно был
# магазин строительный, магазин продуктов, локации с лутом… школы, заводы. Это нужно, чтобы я точечно проверял,
# что в игре не так… двигать предметы, самостоятельно их расставлять. Или ставить условно кубики, подписывать их».
#
#   собрать <папка выноса> <куда> [место …] — из выноса живого мира (`сцены_вынос.py`) — по файлу на место.
#            Вещь — один объект с русским именем: двигается и вращается вокруг вертикали. Стены, пол, снег
#            и чужие дома не выделяются; потолки и крыша спрятаны (глазик в списке справа).
#            Готовый файл НЕ ПЕРЕЗАПИСЫВАЕТСЯ: его правит автор.
#   прочесть <файл.blend> [куда.txt] — что автор сдвинул, повернул, убрал, поставил и подписал: словами и в осях
#            игры. Файл автора только читается. В игру это переносится руками: одна вещь — таблица, другая — код.
#   проверить <вынос> <пустая папка> — собрать, сдвинуть, убрать, поставить кубик, прочесть: ровно это и вышло.
#
#   blender -b --factory-startup -P сцены.py -- собрать ../../песочница/вынос ../../сцены_blender
#
# Оси: Blender (x, y, z) = игра (x, −z, y); ноль сцены — середина места.
import bpy, sys, os, json, math, re
import numpy as np
from mathutils import Matrix, Vector

ЗДЕСЬ = os.path.dirname(os.path.abspath(__file__))
ГОДОТ = os.path.join(os.path.normpath(os.path.join(ЗДЕСЬ, '..')), 'Дом.Годот')

ВЕЩЬ_НЕ_БОЛЬШЕ = 5.0       # крупнее — разбирать на части, не вышло — постройка
МОДЕЛЬ_НЕ_БОЛЬШЕ = 9.0     # целая модель двигается и такая: гараж, машина, вагон
ДЕТАЛЬ_НЕ_БОЛЬШЕ = 1.6     # безымянная коробка крупнее — кусок стены или пола
СДВИНУТО, ПОВЁРНУТО = 0.02, 1.0        # метра, градуса — меньше считается случайным

НЕ_ДВИГАЕТСЯ = re.compile(
    r'стен|пол\d|_пол\b|^пол_|потолок|крыша|обои|побелк|кафель|снег|стекло|рамы|фасад|тропинк|дорожк|след|напротив|дальний|'
    r'^здание_(дом|школа|котельная)|пачка_|ограда|забор|перила|подвал|секция|шахта|лестница|вал_снега|козырёк|пол_крыльцо|'
    r'коробка_двери|свет_из|шов_ленты|трубы_батареи|патрон|комната_в_окне')
ЗА_ОКНОМ = re.compile(r'комната_в_окне|снег|PowerLine|Drainpipe|Downpipe|EaveSnow|вид_секция|секция|фасад_|напротив|дальний|Balcony|lamp_post')
СВЕРХУ = re.compile(r'потолок|крыша|EaveSnow|фасад_Chimney|TvAntenna|Antenna')

# имя файла модели или узла → как подписать
ПО_РУССКИ = {
    'Ambulance': 'скорая помощь', 'Antenna': 'антенна', 'TvAntenna': 'антенна', 'Balcony': 'балкон', 'BalconyB': 'балкон', 'Barrel': 'бочка',
    'BarrelDown': 'бочка на боку', 'barrel': 'бочка', 'Drum': 'бочка', 'Barrier': 'шлагбаум', 'Bathtub': 'ванна', 'BathtubShort': 'ванна сидячая', 'Bed': 'койка',
    'BedBare': 'койка без матраса', 'BedRolled': 'койка со скаткой', 'bed': 'кровать', 'Bedside': 'тумбочка', 'nightstand': 'тумбочка', 'Blackboard': 'школьная доска',
    'Blanket': 'одеяло', 'BlastDoor': 'гермодверь', 'BoilerHouse': 'котельная', 'BoltCutter': 'болторез', 'BookPile': 'стопка книг', 'BookRack': 'книжный стеллаж',
    'BookRackLean': 'книжный стеллаж накренился', 'Boxcar': 'товарный вагон', 'Buck': 'козлы', 'BufferStop': 'тупиковый упор', 'Bugler': 'горнист', 'Bunk': 'нары',
    'BunkerHatch': 'люк бункера', 'BunkerVent': 'труба бункера', 'CableReel': 'катушка с кабелем', 'ReelBare': 'катушка пустая', 'Canopy': 'козырёк', 'CanteenBench': 'скамья столовой',
    'CanteenBenchDown': 'скамья столовой упала', 'CanteenTable': 'стол столовой', 'CarpetBar': 'перекладина для ковров', 'CashOka': 'касса', 'CellBars': 'решётка камеры', 'CellBench': 'нары камеры',
    'CellDoor': 'дверь камеры', 'CementStack': 'мешки цемента', 'Chimney': 'труба', 'CoalHeap': 'куча угля', 'CoalSack': 'мешок угля', 'Crate': 'ящик', 'Crates': 'ящики', 'Crowbar': 'лом',
    'Desk': 'парта', 'DeskFallen': 'парта упала', 'DeskStacked': 'парты друг на друге', 'DialScales': 'весы', 'Scales': 'весы', 'Dovecote': 'голубятня', 'Downpipe': 'водосток', 'Drainpipe': 'водосток',
    'DrillPress': 'сверлильный станок', 'Drip': 'капельница', 'DryingLines': 'сушилка для белья', 'DutyCounter': 'стойка дежурного', 'DutyDesk': 'стол дежурного', 'EaveSnowA': 'снег на карнизе', 'EaveSnowB': 'снег на карнизе',
    'EvidenceCabinet': 'шкаф вещдоков', 'FencePanel': 'секция забора', 'Fermenter': 'ферментёр', 'Film': 'плёнка', 'FilterUnit': 'фильтр', 'Firewood': 'дрова', 'Flagpole': 'флагшток', 'Fridge': 'холодильник', 'FridgeLow': 'холодильник низкий',
    'GarageRow': 'ряд гаражей', 'garage': 'гараж', 'GasBottle': 'газовый баллон', 'GasStove': 'газовая плита', 'GateLeaf': 'створка ворот', 'GatePost': 'столб ворот', 'Girder': 'балка', 'GlassCabinet': 'стеклянный шкаф',
    'GlassCabinetOpen': 'стеклянный шкаф открыт', 'GlassCabinetTorn': 'стеклянный шкаф разбит', 'Globe': 'плафон', 'GuardBooth': 'будка охраны', 'GunSafe': 'оружейный шкаф', 'Gurney': 'каталка', 'GurneySheet': 'каталка с простынёй',
    'GymBench': 'скамья спортзала', 'GymBenchDown': 'скамья спортзала упала', 'Hammer': 'молоток', 'HardwareCounter': 'прилавок строительного', 'HeatArch': 'теплотрасса аркой', 'HeatNode': 'тепловой узел', 'HeatPipe': 'труба теплотрассы',
    'HonorBoard': 'доска почёта', 'Hoop': 'баскетбольное кольцо', 'InstrumentTable': 'столик с инструментами', 'JoinerBench': 'верстак', 'JunkBike': 'старый велосипед', 'JunkBoards': 'старые доски', 'JunkFridge': 'старый холодильник', 'JunkShelves': 'старые полки',
    'KitchenSink': 'мойка', 'KitchenTable': 'кухонный стол', 'Knife': 'нож', 'LabCabinet': 'шкаф лаборатории', 'LabTable': 'стол лаборатории', 'LibraryDesk': 'стол библиотекаря', 'Mains': 'электрощит', 'MainsTorn': 'электрощит вырван', 'Manhole': 'люк',
    'Mats': 'маты', 'MedBox': 'аптечка', 'MedCrates': 'ящики с медикаментами', 'MedLitter': 'медицинский мусор', 'MetalBench': 'железный верстак', 'Mirror': 'зеркало', 'MorgueFridge': 'холодильник морга', 'MorgueTable': 'стол морга', 'MorgueTableSheet': 'стол морга с простынёй',
    'OpLamp': 'операционная лампа', 'OpTable': 'операционный стол', 'PaintPyramid': 'пирамида банок краски', 'Pallet': 'поддон', 'Pallets': 'поддоны', 'Pantry': 'кладовка', 'Papers': 'бумаги', 'PharmacyCounter': 'прилавок аптеки', 'Pillar': 'колонна', 'PipeRack': 'стойка с трубами',
    'Planks': 'доски', 'Plumbing': 'трубы сантехники', 'Porch': 'крыльцо', 'PowerLine': 'опора ЛЭП', 'Puddle': 'лужа', 'Rack': 'стеллаж', 'SteelRack': 'железный стеллаж', 'Radiator': 'батарея', 'radiator': 'батарея', 'Radio': 'радио', 'Reception': 'регистратура', 'Rifle': 'ружьё',
    'Riser': 'стояк', 'Rocket': 'ракета с площадки', 'Rolls': 'рулоны', 'RoofSign': 'вывеска на крыше', 'Rubble': 'обломки', 'Sandbox': 'песочница', 'Sash': 'оконная рама', 'SashBroken': 'оконная рама разбита', 'SchoolChair': 'школьный стул', 'Screen': 'ширма', 'Seats': 'ряд сидений',
    'Serving': 'раздача столовой', 'ShopDoor': 'дверь магазина', 'ShopWindow': 'витрина', 'ShovelBarrel': 'бочка с лопатами', 'SinkBack': 'раковина', 'Slabs': 'плиты', 'SlideGate': 'откатные ворота', 'SnowshoeWall': 'снегоступы на стене', 'Sofa': 'диван', 'Stack': 'штабель',
    'StationDoor': 'дверь участка', 'StoveOld': 'старая печь', 'stove': 'буржуйка', 'Substation': 'подстанция', 'SunWindow': 'окно', 'SwitchBoard': 'щит с рубильниками', 'Tank': 'бак', 'TankCar': 'цистерна', 'TeaTin': 'банка чая', 'Tires': 'покрышки', 'Toilet': 'унитаз',
    'ToolBoard': 'щит с инструментом', 'ToolWall': 'инструмент на стене', 'Truck': 'грузовик', 'Vent': 'вентиляция', 'WallBars': 'шведская стенка', 'Wardrobe': 'гардероб', 'closet': 'шкаф', 'Washbasin': 'умывальник', 'WaterJar': 'банка с водой', 'WeldBars': 'приваренные прутья',
    'WeldFlat': 'приваренный лист', 'WellRings': 'кольца колодца', 'Wiring': 'проводка', 'bucket': 'ведро', 'car_snow': 'машина под снегом', 'chair': 'стул', 'cup': 'кружка', 'cutting_board': 'разделочная доска', 'generator': 'генератор', 'lamp_post': 'фонарь',
    'door': 'дверь', 'frame': 'дверная коробка', 'door frame': 'дверная коробка', 'plan_sheet': 'план на стене', 'лист_tally_png': 'лист на стене', 'лист_wanted_jpg': 'розыск на стене',
    'mailboxes': 'почтовые ящики', 'monitor': 'монитор', 'mouse': 'мышь компьютера', 'pan': 'сковорода', 'panel': 'панель', 'pc': 'компьютер', 'plate': 'тарелка', 'rug': 'ковёр', 'stool': 'табурет', 'swing': 'качели', 'table': 'стол', 'window': 'окно',
}
# безымянная сетка — по картинке на ней
ПО_КАРТИНКЕ = {'деревья_мёртвые': 'сухое дерево', 'Trash can': 'урна', 'Bench_': 'скамейка', 'Black bread': 'чёрный хлеб', 'Loaf': 'батон', 'potato': 'картошка', 'onion': 'лук',
               'радиатор': 'батарея', 'radiator': 'батарея', 'car_snow_snow': 'снежный ком', 'lamp_post_concrete': 'бетонный столб', 'generator_engine': 'железка'}


def Б(т):
    """Преобразование Godot (12 чисел: столбцы и место) → матрица 4×4 в осях Blender."""
    г = np.eye(4)
    г[:3, 0], г[:3, 1], г[:3, 2], г[:3, 3] = т[0:3], т[3:6], т[6:9], т[9:12]
    return ОСИ @ г @ np.linalg.inv(ОСИ)


ОСИ = np.array([[1, 0, 0, 0], [0, 0, -1, 0], [0, 1, 0, 0], [0, 0, 0, 1]], float)


# ------------------------------------------------------------------ сетки выноса

class Вынос:
    def __init__(я, папка, имя):
        with open(os.path.join(папка, имя + '.json'), encoding='utf-8') as ф:
            о = json.load(ф)
        я.бин = np.fromfile(os.path.join(папка, имя + '.bin'), np.uint8)
        я.сетки, я.краски, я.вещи, я.надписи, я.место = о['сетки'], о['краски'], о['вещи'], о['надписи'], о['место']
        я._части = {}

    def кусок(я, где, вид, по):
        от, сколько = где
        return np.frombuffer(я.бин[от:от + сколько].tobytes(), вид).reshape(-1, по)

    def части(я, ключ):
        """Части сетки: точки (Godot), треугольники, развёртка, цвета, своя краска."""
        if ключ not in я._части:
            части = []
            for ч in я.сетки[ключ]:
                if 'точки' not in ч:
                    части.append(None)
                    continue
                т = я.кусок(ч['точки'], np.float32, 3).astype(float)
                н = я.кусок(ч['номера'], np.int32, 1).ravel() if 'номера' in ч else np.arange(len(т))
                н = н[:len(н) // 3 * 3].reshape(-1, 3)[:, ::-1]          # Godot обходит по часовой
                р = я.кусок(ч['развёртка'], np.float32, 2) if 'развёртка' in ч else None
                ц = я.кусок(ч['цвета'], np.float32, 4) if 'цвета' in ч else None
                части.append((т, н, р, ц, ч.get('краска', '')))
            я._части[ключ] = части
        return я._части[ключ]


# ------------------------------------------------------------------ что двигается

def файл_модели(цепь):
    """Номер внешнего узла цепочки, поставленного из файла модели, или None."""
    номера = [i for i, у in enumerate(цепь) if у[1]]
    return номера[-1] if номера else None


def имя_узла(имя):
    return '' if имя.startswith('@') or re.fullmatch(r'(Node3D|MeshInstance3D|StaticBody3D|Sketchfab_model|root)\d*', имя) else имя


def подпись(кусок, уровень, краски=None):
    """Как назвать вещь: по-русски по файлу модели, а нет его — по узлу игры (не выше <уровень> сверху) или по картинке."""
    цепь = кусок['цепь']
    узлы = [имя_узла(у[0]) for у in цепь][:max(1, len(цепь) - уровень)]
    верх = next((у for у in reversed(узлы) if у), '')
    if верх.startswith('у_соседа_'):
        return верх[len('у_соседа_'):].replace('_', ' ')
    i = файл_модели(цепь)
    if i is not None:
        файл = os.path.splitext(os.path.basename(цепь[i][1]))[0]
        return ПО_РУССКИ.get(файл, файл)
    верх = re.sub(r'^(мебель|здание_вещь|вид)_', '', верх)
    if not верх:
        картинки = ' '.join(((краски or {}).get(м) or {}).get('картинка') or '' for м in кусок['мат'])
        return next((имя for часть, имя in ПО_КАРТИНКЕ.items() if часть in картинки), 'деталь')
    верх = ПО_РУССКИ.get(верх, верх)
    return re.sub(r'[_|]+', ' ', re.sub(r'_?\d+$', '', верх)).strip() or 'деталь'


def рамка(куски):
    lo, hi = np.full(3, np.inf), np.full(3, -np.inf)
    for к in куски:
        lo, hi = np.minimum(lo, к['lo']), np.maximum(hi, к['hi'])
    return lo, hi


def разложить(куски, краски, уровень=0):
    """[(куски, имя, двигается)] — сверху вниз по узлам: группа крупнее вещи разбирается на узлы под ней."""
    out, группы = [], {}
    for к in куски:
        ц = к['цепь']
        у = ц[max(0, len(ц) - 1 - уровень)]
        группы.setdefault((у[0], tuple(round(v, 3) for v in у[2])) if len(ц) > уровень else id(к), []).append(к)
    for г in группы.values():
        lo, hi = рамка(г)
        вширь = max(hi[0] - lo[0], hi[1] - lo[1])
        имена = [имя_узла(у[0]) for у in г[0]['цепь'][max(0, len(г[0]['цепь']) - 1 - уровень):]]
        стоит = any(НЕ_ДВИГАЕТСЯ.search(и) for и in имена)
        i = min((файл_модели(к['цепь']) if файл_модели(к['цепь']) is not None else -1) for к in г)
        модель = i >= 0 and len(г[0]['цепь']) - 1 - уровень <= i
        имя = подпись(г[0], уровень, краски)
        сложная = sum(len(ч[0]) for к in г for ч in к['части']) > 60
        if not стоит and вширь <= (МОДЕЛЬ_НЕ_БОЛЬШЕ if модель else ВЕЩЬ_НЕ_БОЛЬШЕ):
            двигается = имя != 'деталь' or max(hi - lo) <= ДЕТАЛЬ_НЕ_БОЛЬШЕ or сложная and вширь <= 3
            out.append((г, имя, двигается))
        elif модель or all(len(к['цепь']) <= уровень + 1 for к in г):
            out.append((г, имя, False))
        else:
            out += разложить(г, краски, уровень + 1)
    return out


def собрать_детали(группы):
    """Безымянные коробки, что касаются друг друга, — один предмет: нары, тумба, ящик из досок. Не крупнее 2.6 м."""
    детали = [г for г in группы if г[2] and г[1] == 'деталь']
    прочее = [г for г in группы if not (г[2] and г[1] == 'деталь')]
    if len(детали) < 2:
        return группы
    рамки = [рамка(г[0]) for г in детали]
    lo, hi = np.array([р[0] for р in рамки]), np.array([р[1] for р in рамки])
    чей = np.arange(len(детали))
    for i in range(len(детали)):
        for j in np.flatnonzero(np.all((lo <= hi[i] + 0.02) & (hi >= lo[i] - 0.02), axis=1)):
            а, б = чей[i], чей[j]
            if а == б:
                continue
            вместе = (чей == а) | (чей == б)
            if (hi[вместе].max(axis=0) - lo[вместе].min(axis=0)).max() <= 2.6:
                чей[вместе] = min(а, б)
    for м in np.unique(чей):
        свои = np.flatnonzero(чей == м)
        прочее.append((sum((детали[i][0] for i in свои), []), 'предмет' if len(свои) > 1 else 'деталь', True))
    return прочее


def острова(т, н):
    """Номер связного куска для каждого треугольника: общие точки — по месту."""
    _, один = np.unique(np.round(т, 4), axis=0, return_inverse=True)
    один = один.ravel()
    т3 = один[н]
    метка = np.arange(один.max() + 1)
    while True:
        м = метка[т3].min(axis=1)
        новая = метка.copy()
        for k in range(3):
            np.minimum.at(новая, т3[:, k], м)
        новая = новая[новая]
        if (новая == метка).all():
            return метка[т3[:, 0]]
        метка = новая


def на_части(кусок):
    """Слитая сетка (полки и кассы зала) — вещами: связные куски, что касаются друг друга, — одна вещь."""
    out = []
    куски = []
    for n, (т, н, р, ц, кр) in enumerate(кусок['части']):
        о = острова(т, н)
        for м in np.unique(о):
            тр = н[о == м]
            точки = т[np.unique(тр)]
            куски.append((n, тр, точки.min(axis=0), точки.max(axis=0)))
    lo, hi = np.array([к[2] for к in куски]), np.array([к[3] for к in куски])
    чей = np.arange(len(куски))
    for i in range(len(куски)):
        рядом = np.all((lo <= hi[i] + 0.015) & (hi >= lo[i] - 0.015), axis=1)
        чей[np.isin(чей, чей[рядом])] = чей[рядом].min()
    for м in np.unique(чей):
        части = []
        for i in np.flatnonzero(чей == м):
            n, тр, _, _ = куски[i]
            т, _, р, ц, кр = кусок['части'][n]
            части.append((т, тр, р, ц, кр))
        н = dict(кусок, части=части, lo=lo[чей == м].min(axis=0), hi=hi[чей == м].max(axis=0))
        out.append(н)
    return out


# ------------------------------------------------------------------ Blender

def коллекция(имя, родитель=None):
    к = bpy.data.collections.new(имя)
    (родитель or bpy.context.scene.collection).children.link(к)
    return к


КАРТИНКА_НЕ_БОЛЬШЕ = 384       # встроенная видеокарта: на полных 2048 точках восемнадцать квартир роняли драйвер
КАРТИНКИ = ['']                # куда складывать уменьшенные копии


def картинка_сцены(путь, имя):
    """Уменьшенная копия картинки игры рядом со сценами: исходные не нужны, папку можно перенести."""
    копия = os.path.join(КАРТИНКИ[0], re.sub(r'[^\w.-]+', '_', имя[len('res://'):]))
    копия = os.path.splitext(копия)[0] + ('.png' if путь.lower().endswith('.png') else '.jpg')
    if not os.path.exists(копия):
        os.makedirs(КАРТИНКИ[0], exist_ok=True)
        к = bpy.data.images.load(путь)
        ш, в = к.size
        д = КАРТИНКА_НЕ_БОЛЬШЕ / max(ш, в, 1)
        if д < 1:
            к.scale(max(1, round(ш * д)), max(1, round(в * д)))
        к.filepath_raw, к.file_format = копия, 'PNG' if копия.endswith('.png') else 'JPEG'
        к.save()
        bpy.data.images.remove(к)
    return bpy.data.images.load(копия, check_existing=True)


def краска_в(в, ключ, готовые):
    о = в.краски.get(ключ) or {}
    цвет = о.get('цвет') or [0.6, 0.6, 0.6, 1]
    картинка = о.get('картинка')
    образец = (tuple(round(c, 3) for c in цвет), картинка, bool(о.get('вершины')), int(о.get('прозрачность') or 0))
    if образец in готовые:
        return готовые[образец]
    м = bpy.data.materials.new(os.path.splitext(os.path.basename(картинка))[0] if картинка else 'цвет')
    м.use_nodes = True
    узлы, связи = м.node_tree.nodes, м.node_tree.links
    б = next(н for н in узлы if н.type == 'BSDF_PRINCIPLED')
    б.inputs['Roughness'].default_value = 0.9
    rgb = [c if c <= 0.04045 / 12.92 else c for c in цвет[:3]]
    линейный = [(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4) for c in rgb]
    м.diffuse_color = (*линейный, 1)
    б.inputs['Base Color'].default_value = (*линейный, 1)
    путь = os.path.join(ГОДОТ, картинка[len('res://'):]) if картинка else ''
    if путь and os.path.exists(путь):
        т = узлы.new('ShaderNodeTexImage')
        т.image = картинка_сцены(путь, картинка)
        смесь = узлы.new('ShaderNodeMix')
        смесь.data_type, смесь.blend_type = 'RGBA', 'MULTIPLY'
        смесь.inputs[0].default_value = 1
        а, д, выход = [i for i in смесь.inputs if i.type == 'RGBA'][0], [i for i in смесь.inputs if i.type == 'RGBA'][1], [o for o in смесь.outputs if o.type == 'RGBA'][0]
        д.default_value = (*линейный, 1)
        связи.new(т.outputs['Color'], а)
        связи.new(выход, б.inputs['Base Color'])
        if образец[3]:
            связи.new(т.outputs['Alpha'], б.inputs['Alpha'])
        узлы.active = т
    elif образец[2]:
        ц = узлы.new('ShaderNodeVertexColor')
        ц.layer_name = 'цвет'
        связи.new(ц.outputs['Color'], б.inputs['Base Color'])
    if образец[3] and цвет[3] < 0.99:
        б.inputs['Alpha'].default_value = max(цвет[3], 0.15)
        м.diffuse_color = (*линейный, max(цвет[3], 0.15))
    готовые[образец] = м
    return м


def сетка_из(имя, куски, обратно, в, краски):
    """Одна сетка Blender из кусков выноса; точки — в осях вещи (обратно = мир → вещь)."""
    точки, лица, uv, цвета, номер, слоты = [], [], [], [], [], []
    база = 0
    есть_цвет = False
    for к in куски:
        for (т, н, р, ц, _), мат in zip(к['части'], к['мат']):
            if not len(н):
                continue
            о = в.краски.get(мат) or {}
            if мат not in слоты:
                слоты.append(мат)
            п = н.reshape(-1)
            if о.get('кругом') and о.get('картинка'):
                мир = т if о.get('по_миру') else к['свои'](т)
                м = о.get('масштаб') or [1, 1, 1]
                г = np.stack([мир[:, 0], мир[:, 2], -мир[:, 1]], 1)[н]                  # назад в оси Godot
                нормаль = np.abs(np.cross(г[:, 1] - г[:, 0], г[:, 2] - г[:, 0]))
                ось = np.repeat(нормаль.argmax(axis=1), 3)
                г = г.reshape(-1, 3) * м
                u = np.where(ось == 0, г[:, 2], г[:, 0])
                v = np.where(ось == 1, -г[:, 2], г[:, 1])
                uv.append(np.stack([u, v], 1))
            elif р is not None:
                м = о.get('масштаб') or [1, 1, 1]
                uv.append(np.stack([р[п, 0] * м[0], 1 - р[п, 1] * м[1]], 1))
            else:
                uv.append(np.zeros((len(п), 2)))
            if ц is not None and о.get('вершины'):
                цвета.append(ц[п])
                есть_цвет = True
            else:
                цвета.append(np.ones((len(п), 4)))
            точки.append((np.c_[т, np.ones(len(т))] @ обратно.T)[:, :3])
            лица.append(п + база)
            номер.append(np.full(len(н), слоты.index(мат)))
            база += len(т)
    if not точки:
        return None
    т, л = np.concatenate(точки), np.concatenate(лица)
    м = bpy.data.meshes.new(имя)
    м.vertices.add(len(т))
    м.vertices.foreach_set('co', т.astype(np.float32).ravel())
    м.loops.add(len(л))
    м.loops.foreach_set('vertex_index', л.astype(np.int32))
    м.polygons.add(len(л) // 3)
    м.polygons.foreach_set('loop_start', np.arange(0, len(л), 3, dtype=np.int32))
    слой = м.uv_layers.new(name='развёртка')
    слой.data.foreach_set('uv', np.concatenate(uv).astype(np.float32).ravel())
    if есть_цвет:
        а = м.color_attributes.new('цвет', 'FLOAT_COLOR', 'CORNER')
        а.data.foreach_set('color', np.concatenate(цвета).astype(np.float32).ravel())
    for с in слоты:
        м.materials.append(краска_в(в, с, краски))
    м.polygons.foreach_set('material_index', np.concatenate(номер).astype(np.int32))
    м.update(calc_edges=True)
    м.validate()
    return м


def куски_места(в, сдвиг):
    """Каждая сетка выноса (и каждая штука пачки) — точками в осях сцены."""
    out = []
    for вещь in в.вещи:
        части = [ч for ч in в.части(вещь['сетка'])]
        for т12 in вещь.get('много') or [вещь['где']]:
            M = Matrix.Translation(сдвиг)
            M = np.array(M) @ Б(т12)
            готовые, мат = [], []
            for i, ч in enumerate(части):
                if ч is None:
                    continue
                т, н, р, ц, своя = ч
                т = np.stack([т[:, 0], -т[:, 2], т[:, 1]], 1)
                готовые.append(((np.c_[т, np.ones(len(т))] @ M.T)[:, :3], н, р, ц, своя))
                краски = вещь.get('краски') or []
                мат.append((краски[i] if i < len(краски) and краски[i] else (краски[0] if len(краски) == 1 and краски[0] else '')) or своя)
            if not готовые:
                continue
            все = np.concatenate([ч[0] for ч in готовые])
            обратно = np.linalg.inv(M) if abs(np.linalg.det(M)) > 1e-12 else np.eye(4)
            out.append(dict(цепь=вещь['цепь'], части=готовые, мат=мат, lo=все.min(axis=0), hi=все.max(axis=0), M=M,
                            свои=lambda т, о=обратно: (np.c_[т, np.ones(len(т))] @ о.T)[:, :3]))
    return out


def поставить(в, куски, имя, двигается, кол, краски, счёт, готовые, место, потолок_от=None):
    lo, hi = рамка(куски)
    if not np.isfinite(lo).all():
        return None
    опора = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]])
    ц = куски[0]['цепь']
    i = файл_модели(ц)
    т12 = ц[i if i is not None else -1][2]
    рыск = 0.0
    if двигается:
        б = Б(т12)
        рыск = math.atan2(б[1, 0], б[0, 0])
    W = Matrix.Translation(Vector(опора)) @ Matrix.Rotation(рыск, 4, 'Z')
    обратно = np.array(W.inverted())
    # одинаковые вещи — одна сетка: стул правится глазом один раз, а файл вдвое легче
    ключ = None
    if двигается and i is not None:
        ключ = (имя, len(куски), tuple(tuple(к['мат']) for к in куски), tuple(tuple(np.round(обратно @ np.r_[(к['lo'] + к['hi']) / 2, 1], 2)) for к in куски),
                sum(len(ч[1]) for к in куски for ч in к['части']))
    м = готовые.get(ключ) if ключ else None
    if м is None:
        м = сетка_из(имя, куски, обратно, в, краски)
        if м is None:
            return None
        if ключ:
            готовые[ключ] = м
    счёт[имя] = счёт.get(имя, 0) + 1
    о = bpy.data.objects.new(f'{имя} {счёт[имя]}' if двигается else f'· {имя} {счёт[имя]}', м)
    о.matrix_world = W
    о.rotation_mode = 'XYZ'
    кол.objects.link(о)
    if двигается:
        о.lock_rotation = (True, True, False)
        о.lock_scale = (True, True, True)
        о['вещь'] = имя
        о['узел'] = ' / '.join(у[0] for у in reversed(ц))[:300]
        о['модель'] = ц[i][1] if i is not None else ''
        о['место'] = место
        о['было'] = [float(опора[0]), float(опора[1]), float(опора[2]), math.degrees(рыск)]
    return о


def надпись(н, сдвиг, кол):
    к = bpy.data.curves.new('надпись', 'FONT')
    к.body = н['текст'][:200]
    к.size = max(н['высота'], 0.02)
    к.align_x, к.align_y = 'CENTER', 'CENTER'
    о = bpy.data.objects.new('надпись «' + н['текст'].replace('\n', ' ')[:30] + '»', к)
    M = np.array(Matrix.Translation(сдвиг)) @ Б(н['где'])
    R = np.eye(4)
    R[:3, 0], R[:3, 1], R[:3, 2] = M[:3, 0], M[:3, 2], -M[:3, 1]
    R[:3, 3] = M[:3, 3]
    о.matrix_world = Matrix(R.tolist())
    м = bpy.data.materials.new('надпись')
    м.diffuse_color = (*н['цвет'][:3], 1)
    к.materials.append(м)
    кол.objects.link(о)


ЗАЛ = {'магазин_полки': 'стеллаж', 'магазин_кассы': 'касса', 'магазин_лента': 'лента кассы', 'магазин_вещи': 'вещь зала'}


def зал_вещами(группы):
    """Зал магазина — слитый файл: полки, кассы и вещи разобрать на штуки, а товар и ценники отдать стеллажу под ними."""
    чьи = lambda г: г[0]['цепь'][-1][0]
    штуки, прочее, товар, мелочь = [], [], [], []
    for г, имя, двигается in группы:
        if чьи(г) in ЗАЛ:
            for ч in на_части(dict(г[0], части=[(*ч[:4], м) for ч, м in zip(г[0]['части'], г[0]['мат'])])):
                ч['мат'] = [x[4] for x in ч['части']]
                штуки.append([[ч], ЗАЛ[чьи(г)], max(ч['hi'][:2] - ч['lo'][:2]) <= 14])
        elif чьи(г) == 'магазин_товар':
            товар += г
        elif двигается and max(рамка(г)[1] - рамка(г)[0]) < 0.45:
            мелочь.append((г, имя, двигается))
        else:
            прочее.append((г, имя, двигается))
    полки = [ш for ш in штуки if ш[1] == 'стеллаж']
    рамки = [(ш[0][0]['lo'].copy(), ш[0][0]['hi'].copy()) for ш in полки]

    def под(середина):
        for ш, (lo, hi) in zip(полки, рамки):
            if (середина[:2] >= lo[:2] - 0.12).all() and (середина[:2] <= hi[:2] + 0.12).all():
                return ш
        return None

    for г in мелочь:
        lo, hi = рамка(г[0])
        ш = под((lo + hi) / 2)
        if ш is None:
            прочее.append(г)
        else:
            ш[0].extend(г[0])
    for к in товар:
        доли = {}
        for (т, н, р, ц, св), мат in zip(к['части'], к['мат']):
            о = острова(т, н)
            метки, где = np.unique(о, return_inverse=True)
            где = где.ravel()
            середины = т[н].mean(axis=1)
            сумма = np.stack([np.bincount(где, середины[:, i]) for i in range(3)], 1) / np.bincount(где)[:, None]
            чей = [под(с) for с in сумма]
            номер = np.array([-1 if ч is None else next(i for i, ш in enumerate(полки) if ш is ч) for ч in чей])
            for i in np.unique(номер):
                доли.setdefault(int(i), []).append(((т, н[номер[где] == i], р, ц, св), мат))
        for i, д in доли.items():
            кусок = dict(к, части=[x[0] for x in д], мат=[x[1] for x in д])
            if i < 0:
                прочее.append(([кусок], 'товар', False))
            else:
                полки[i][0].append(кусок)
    return [(г, и, д) for г, и, д in штуки] + прочее


def место_в_сцену(в, сдвиг, родитель, краски, готовые, место, внутри=False):
    """Одно место: вещи, постройка, потолки, надписи — своими коллекциями."""
    двиг, стоит, верх, буквы = (коллекция(и, родитель) for и in ('ДВИГАТЬ', 'стены и пол', 'крыша и потолки', 'надписи'))
    счёт, вещей = {}, 0
    пол = сдвиг[2] + в.место['y']
    куски = куски_места(в, сдвиг)
    if место.startswith('кв_'):                 # двор за окнами квартиры — не её вещи
        куски = [к for к in куски if not ЗА_ОКНОМ.search(' '.join(у[0] + ' ' + у[1] for у in к['цепь'])) and abs((к['lo'] + к['hi'])[1] / 2 - сдвиг[1]) < 6.6]
    группы = разложить(куски, в.краски)
    группы = зал_вещами(группы) if место == 'магазин' else группы
    for группа, имя, двигается in собрать_детали(группы):
        имена = ' '.join(у[0] + ' ' + os.path.basename(у[1]) for к in группа[:1] for у in к['цепь'])
        lo, hi = рамка(группа)
        сверху = bool(СВЕРХУ.search(имена)) or not двигается and lo[2] - пол > 2.3 and (внутри or max(hi[:2] - lo[:2]) > 5)
        поставить(в, группа, имя, двигается and not сверху, верх if сверху else двиг if двигается else стоит, краски, счёт, готовые, место)
        вещей += двигается and not сверху
    for н in в.надписи:
        надпись(н, сдвиг, буквы)
    for к in (стоит, буквы, верх):
        к.hide_select = True
    if внутри:
        глазик(верх)
    return вещей


def глазик(кол):
    """Спрятать коллекцию глазиком списка: монитор (`hide_viewport` самой коллекции) в списке не показан, и вернуть её автор бы не смог."""
    def найти(слой):
        if слой.collection == кол:
            слой.hide_viewport = True
            return True
        return any(найти(д) for д in слой.children)
    bpy.context.view_layer.update()
    найти(bpy.context.view_layer.layer_collection)


def кубики(где, шаг=1.0, сколько=12):
    к = коллекция('МОИ КУБИКИ')
    м = bpy.data.materials.new('кубик')
    м.diffuse_color = (0.9, 0.25, 0.05, 1)
    м.use_nodes = True
    next(н for н in м.node_tree.nodes if н.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (0.9, 0.25, 0.05, 1)
    в = [(x, y, z) for x in (-0.25, 0.25) for y in (-0.25, 0.25) for z in (0, 0.5)]
    л = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    for i in range(сколько):
        с = bpy.data.meshes.new('кубик')
        с.from_pydata(в, [], л)
        с.materials.append(м)
        о = bpy.data.objects.new(f'кубик {i + 1}', с)
        о.location = (где[0] + (i % 6) * шаг, где[1] - (i // 6) * шаг, где[2])
        о.show_name = True
        о['кубик'] = [float(v) for v in о.location]
        к.objects.link(о)


def вид_окна(середина, далеко):
    for э in bpy.data.screens:
        for обл in э.areas:
            if обл.type != 'VIEW_3D':
                continue
            for с in обл.spaces:
                if с.type != 'VIEW_3D':
                    continue
                с.shading.type, с.shading.color_type = 'SOLID', 'TEXTURE'
                с.clip_end, с.clip_start = 2000, 0.05
                р = с.region_3d
                р.view_location, р.view_distance = Vector(середина), далеко
                р.view_rotation = Matrix.Rotation(math.radians(50), 4, 'X').to_quaternion()
                р.view_perspective = 'PERSP'


def чисто():
    bpy.ops.wm.read_factory_settings(use_empty=False)
    bpy.context.scene.view_settings.view_transform = 'Standard'
    for о in list(bpy.data.objects):
        bpy.data.objects.remove(о)
    for к in list(bpy.data.collections):
        bpy.data.collections.remove(к)


def сохранить(путь):
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=путь, compress=True)
    bpy.ops.file.make_paths_relative()
    bpy.ops.wm.save_mainfile(compress=True)


КВАРТИР_В_РЯД = 6


def собрать(вынос, куда, имена=None):
    os.makedirs(куда, exist_ok=True)
    КАРТИНКИ[0] = os.path.abspath(os.path.join(куда, 'картинки'))
    есть = sorted(ф[:-5] for ф in os.listdir(вынос) if ф.endswith('.json'))
    места = [м for м in есть if not м.startswith('кв_')]
    квартиры = sorted((м for м in есть if м.startswith('кв_')), key=lambda м: int(м[3:]))
    for место in места + (['квартиры'] if квартиры else []):
        if имена and место not in имена:
            continue
        файл = os.path.abspath(os.path.join(куда, место + '.blend'))
        if os.path.exists(файл):
            print(f'[сцены] {место}: файл уже есть — не трогаю, его правит автор')
            continue
        чисто()
        краски, готовые = {}, {}
        if место == 'квартиры':
            всего = 0
            for i, кв in enumerate(квартиры):
                в = Вынос(вынос, кв)
                краски.clear()                                   # ключи красок — номера живой игры, у каждого выноса свои
                готовые.clear()
                м = в.место
                ряд, столб = i // КВАРТИР_В_РЯД, i % КВАРТИР_В_РЯД
                сдвиг = Vector((-м['x'] + столб * 16.0, м['z'] - ряд * 20.0, -м['y']))
                к = коллекция('кв. ' + кв[3:])
                всего += место_в_сцену(в, сдвиг, к, краски, готовые, кв, внутри=True)
                т = bpy.data.curves.new('номер', 'FONT')
                т.body, т.size, т.align_x = 'кв. ' + кв[3:], 1.4, 'CENTER'
                о = bpy.data.objects.new('номер кв. ' + кв[3:], т)
                о.location = (столб * 16.0, -ряд * 20.0 - 9.3, 0)
                о.hide_select = True
                к.objects.link(о)
            кубики((-4, 12, 0))
            вид_окна((40, -20, 0), 90)
        else:
            в = Вынос(вынос, место)
            м = в.место
            всего = место_в_сцену(в, Vector((-м['x'], м['z'], -м['y'])), bpy.context.scene.collection, краски, готовые, место,
                                  внутри=место in ('бункер', 'квартира_старика', 'магазин', 'строительный'))
            тут = [о for о in bpy.data.objects if 'вещь' in о]
            lo = np.min([о.location[:] for о in тут], axis=0) if тут else np.zeros(3)
            hi = np.max([о.location[:] for о in тут], axis=0) if тут else np.ones(3)
            кубики((float((lo[0] + hi[0]) / 2) - 2.5, float(lo[1]) - 2.5, float(max(lo[2], -0.2))))
            размах = float(max(hi[0] - lo[0], hi[1] - lo[1], 6))
            вид_окна(((lo + hi) / 2).tolist(), min(размах * 1.1, 130))
        bpy.context.scene['опись'] = json.dumps({о.name: list(о['было']) + [о['место'], о['узел']] for о in bpy.data.objects if 'вещь' in о}, ensure_ascii=False)
        bpy.context.scene['сцены'] = 'опять здесь, 29.12.2026'
        сохранить(файл)
        print(f'[сцены] {место}: вещей {всего}, объектов {len(bpy.data.objects)}, сеток {len(bpy.data.meshes)}, картинок {len(bpy.data.images)}, '
              f'{os.path.getsize(файл) / 1048576:.1f} МБ')


def прочесть(файл, куда=None):
    """Что автор сделал со сценой: список (вид, имя, подробности) в осях игры."""
    bpy.ops.wm.open_mainfile(filepath=os.path.abspath(файл))
    bpy.context.view_layer.update()
    опись = json.loads(bpy.context.scene.get('опись', '{}'))
    строки, видел = [], set()

    def в_игре(x, y, z):
        return f'({x:.2f}; {z:.2f}; {-y:.2f})'

    for о in bpy.data.objects:
        м = о.matrix_world
        if 'было' in о and о.name.split('.')[0] in опись and о.name not in видел and '.' not in о.name[-4:]:
            видел.add(о.name)
            x, y, z, r = опись[о.name][:4]
            рыск = math.degrees(м.to_euler('XYZ').z)
            dr = (рыск - r + 180) % 360 - 180
            d = м.translation - Vector((x, y, z))
            if d.length > СДВИНУТО or abs(dr) > ПОВЁРНУТО:
                строки.append(('сдвинул', о.name, f'{опись[о.name][4]}: был {в_игре(x, y, z)}, стал {в_игре(*м.translation)}, на {d.length:.2f} м'
                               + (f', повернул на {dr:.0f}°' if abs(dr) > ПОВЁРНУТО else '') + f'; узел {опись[о.name][5]}'))
        elif 'было' in о:
            строки.append(('добавил копию', о.name, f'{о.get("вещь")} в {в_игре(*м.translation)}, рыск {math.degrees(м.to_euler("XYZ").z):.0f}°, модель {о.get("модель") or "—"}'))
        elif 'кубик' in о:
            было = Vector(о['кубик'])
            if (м.translation - было).length > СДВИНУТО or not re.fullmatch(r'кубик \d+', о.name):
                р = о.dimensions
                строки.append(('кубик', о.name, f'в {в_игре(*м.translation)}, размер {р.x:.2f} × {р.y:.2f} × {р.z:.2f} м'))
        elif о.type in ('MESH', 'FONT', 'EMPTY') and not о.name.startswith(('· ', 'надпись «', 'номер кв.')):
            р = о.dimensions
            текст = f', текст «{о.data.body}»' if о.type == 'FONT' else ''
            строки.append(('поставил новое', о.name, f'в {в_игре(*м.translation)}, размер {р.x:.2f} × {р.y:.2f} × {р.z:.2f} м{текст}'))
    for имя in опись:
        if имя not in видел:
            строки.append(('убрал', имя, f'{опись[имя][4]}: стоял {в_игре(*опись[имя][:3])}; узел {опись[имя][5]}'))
    текст = '\n'.join(f'{в} — {и}: {п}' for в, и, п in строки) or 'ничего не изменено'
    print(текст)
    if куда:
        with open(куда, 'w', encoding='utf-8') as ф:
            ф.write(текст + '\n')
    return строки


def проверить(вынос, папка):
    assert not os.path.exists(папка) or not os.listdir(папка), 'папка не пуста'
    собрать(вынос, папка, ['строительный'])
    файл = os.path.join(папка, 'строительный.blend')
    assert прочесть(файл) == [], 'не трогал ничего — а что-то изменилось'
    вещи = [о for о in bpy.data.objects if 'вещь' in о]
    assert len(вещи) > 10, f'вещей мало: {len(вещи)}'
    вещи[0].location.x += 0.5
    вещи[1].rotation_euler.z += math.radians(90)
    имена = [о.name for о in вещи[:3]]
    bpy.data.objects.remove(вещи[2])
    к = bpy.data.objects['кубик 1']
    к.location = (1, 2, 0)
    к.name = 'здесь ведро'
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.path.join(папка, 'правка.blend')))
    вышло = {(в, и) for в, и, _ in прочесть(os.path.join(папка, 'правка.blend'))}
    надо = {('сдвинул', имена[0]), ('сдвинул', имена[1]), ('убрал', имена[2]), ('кубик', 'здесь ведро')}
    assert вышло == надо, f'вышло {вышло}, а надо {надо}'
    print('[сцены] проверка: прочитано ровно то, что изменено')


if __name__ == '__main__':
    а = sys.argv[sys.argv.index('--') + 1:]
    {'собрать': lambda: собрать(а[1], а[2], а[3:] or None), 'прочесть': lambda: прочесть(а[1], а[2] if len(а) > 2 else None),
     'проверить': lambda: проверить(а[1], а[2])}[а[0]]()
