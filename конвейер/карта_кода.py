# -*- coding: utf-8 -*-
"""Карта кода: имя функции, файл или слово — и коротко, где это и с чем связано.

    python -X utf8 конвейер/карта_кода.py Домушник.Кусок      функция: где, что делает, кого зовёт, кто зовёт её
    python -X utf8 конвейер/карта_кода.py ДомУзел.Кража.cs    файл: что в нём и кто им пользуется
    python -X utf8 конвейер/карта_кода.py кладов              слово: в каких именах и памятках встречается

Просьба автора 28.12.2026: «чтобы контекст так быстро не забивался у сессии, когда она читает код».
Строится из исходников при каждом вызове: ни базы, ни файла, который надо обновлять. Ответ — до сорока строк.
Чья это функция, карта решает по записи: `Тип.Имя(`, `переменная.Имя(` (тип переменной ищет в том же файле),
`Имя(` внутри своего класса. Не решила — пишет вызов под «неясно, чья», а не выбирает за читающего.
Не видит: вызовы, собранные из строк на ходу, и сигналы, что привязаны в сценах (их показывает строка «строкой»).
"""
import json
import os
import re
import sys
from collections import defaultdict

КОРЕНЬ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
СБОРКИ = ("Дом.Ядро", "Дом.Экран", "Дом.Годот", "Дом.Консоль")
СТРОК = 40
СЛОВА_ЯЗЫКА = set("""if for foreach while switch return new await else using lock catch when is as in out ref var throw case
 typeof nameof sizeof default base this yield do try finally checked unchecked fixed stackalloc and or not with get set init add
 remove where select from operator async static public private protected internal override virtual abstract sealed readonly const
 partial params goto""".split())

# эти имена есть и у чужих типов: одно объявление в проекте ещё не значит, что зовут его
ОБЩИЕ = set("Equals ToString GetHashCode Dispose Add Remove Clear Contains Count Next Read Write Close Play Stop".split())

# ---------------------------------------------------------------- исходник без комментариев и строк

_НАЧАЛО = re.compile(r'//|/\*|\$*@?\$*"|\'(?:\\.[^\']*|[^\'\\\n])\'')
# обычная строка целиком — без вставок и не сырая: таких почти все
_ПРОСТАЯ = re.compile(r'\$?"(?!"")(?:\\.|[^"\\\n{])*"(?!")|"(?!"")(?:\\.|[^"\\\n])*"(?!")')


def _пусто(т):
    return re.sub(r"[^\n]", " ", т)


def очистить(т):
    """Код той же длины: комментарии и содержимое строк — пробелами, края строк и вставок — `¦` (иначе слова
    по обе стороны строки читались бы как «тип имя»); `{…}` внутри `$"…"` остаётся кодом.
    Вторым — сами строки: (место, текст)."""
    части, строки, i, n = [], [], 0, len(т)
    while True:
        м = _НАЧАЛО.search(т, i)
        if not м:
            части.append(т[i:])
            break
        а = м.start()
        части.append(т[i:а])
        зн = м.group()
        if зн == "//":
            к = т.find("\n", а)
            к = n if к < 0 else к
            части.append(" " * (к - а))
        elif зн == "/*":
            к = т.find("*/", а)
            к = n if к < 0 else к + 2
            части.append(_пусто(т[а:к]))
        elif зн[0] == "'":
            к = м.end()
            части.append(_края(к - а))
        elif пр := _ПРОСТАЯ.match(т, а):
            к = пр.end()
            части.append(_края(к - а))
            строки.append((а + len(зн), пр.group()[len(зн):-1]))
        else:
            к, кусок, слова = _строка(т, а, зн)
            части.append(кусок)
            строки += слова
        i = к
    return "".join(части), строки


def _края(n):
    return "¦" + " " * (n - 2) + "¦"


def _строка(т, а, зн):
    """Строковый литерал с места `а`: (где кончился, замена той же длины, тексты)."""
    n, долларов, дословно = len(т), зн.count("$"), "@" in зн
    j = а + len(зн)
    кавычек = 1
    while not дословно and т.startswith('"', а + len(зн) - 1 + кавычек):
        кавычек += 1
    if not дословно and кавычек == 2:                       # пустая строка ""
        return а + len(зн) + 1, _края(len(зн) + 1), []
    сырая = not дословно and кавычек >= 3
    if сырая:
        j = а + len(зн) - 1 + кавычек
    вышло, текст, слова, начало = ["¦" + " " * (j - а - 1)], [], [], j
    while j < n:
        с = т[j]
        if сырая and т.startswith('"' * кавычек, j):
            к = j + кавычек
            while к < n and т[к] == '"':
                к += 1
            вышло.append("¦" * (к - j))
            j = к
            break
        if not сырая and с == '"':
            if дословно and т.startswith('""', j):
                вышло.append("  ")
                текст.append('"')
                j += 2
                continue
            вышло.append("¦")
            j += 1
            break
        if not сырая and not дословно and с == "\\":
            вышло.append("  ")
            текст.append(т[j:j + 2])
            j += 2
            continue
        if долларов and с == "{":
            скобок = 1
            while т.startswith("{", j + скобок):
                скобок += 1
            нужно = долларов if сырая else 1
            if not сырая and скобок % 2 == 0 or сырая and скобок < нужно:
                вышло.append(" " * скобок)
                текст.append("{" * скобок)
                j += скобок
                continue
            вышло.append("¦" * скобок)
            j += скобок
            к, код, внутри = _дырка(т, j)
            вышло.append(код)
            слова += внутри
            текст.append("…")
            j = к
            for _х in range(нужно):
                if т.startswith("}", j):
                    вышло.append("¦")
                    j += 1
            continue
        вышло.append("\n" if с == "\n" else " ")
        текст.append(с)
        j += 1
    слова.append((начало, "".join(текст)))
    return j, "".join(вышло), слова


def _дырка(т, j):
    """Код внутри `{…}` до закрывающей скобки или до формата после двоеточия."""
    n, глубина, вышло, слова, тройных = len(т), 0, [], [], 0
    while j < n:
        с = т[j]
        if с in "([{":
            глубина += 1
        elif с in ")]":
            глубина -= 1
        elif с == "}":
            if глубина == 0:
                return j, "".join(вышло), слова
            глубина -= 1
        elif с == "?" and глубина == 0 and т[j + 1:j + 2] not in (".", "?", "["):
            тройных += 1
        elif с == ":" and глубина == 0:
            if т[j + 1:j + 2] == ":":
                вышло.append("::")
                j += 2
                continue
            if тройных:
                тройных -= 1
            else:                                         # дальше — формат числа, не код
                к = т.find("}", j)
                к = n if к < 0 else к
                вышло.append(" " * (к - j))
                j = к
                continue
        м = _НАЧАЛО.match(т, j)
        if м:
            зн = м.group()
            if зн.endswith('"'):
                к, кусок, внутри = _строка(т, j, зн)
                вышло.append(кусок)
                слова += внутри
                j = к
                continue
            if зн[0] == "'":
                вышло.append(_края(len(зн)))
                j = м.end()
                continue
        вышло.append(с)
        j += 1
    return j, "".join(вышло), слова


# ---------------------------------------------------------------- что объявлено

_ТИП = re.compile(r"\b(class|struct|interface|enum|record(?:\s+(?:struct|class))?)\s+(\w+)")
_ЗНАК = re.compile(r"[{}();\[\]]|=>|=(?!=)")


class Имя:
    __slots__ = ("имя", "владелец", "вид", "файл", "с", "по", "место", "конец", "тело")

    def __init__(self, имя, владелец, вид, файл, с, по, место, конец, тело):
        self.имя, self.владелец, self.вид, self.файл = имя, владелец, вид, файл
        self.с, self.по, self.место, self.конец, self.тело = с, по, место, конец, тело

    @property
    def полное(self):
        return f"{self.владелец}.{self.имя}" if self.владелец else self.имя


class Файл:
    def __init__(self, путь):
        self.путь = путь
        with open(os.path.join(КОРЕНЬ, путь), encoding="utf-8-sig", newline="") as ф:
            self.сырой = ф.read().replace("\r\n", "\n")
        self._код = None
        self._имена = None

    def _прочесть(self):
        self._код, self._строки = очистить(self.сырой)
        self._концы = [м.start() for м in re.finditer("\n", self.сырой)]

    @property
    def код(self):
        if self._код is None:
            self._прочесть()
        return self._код

    @property
    def строки(self):
        self.код
        return self._строки

    def строка(self, место):
        import bisect
        self.код
        return bisect.bisect_left(self._концы, место) + 1

    @property
    def имена(self):
        if self._имена is None:
            self._имена = []
            self._тело(0, len(self.код), "", None)
            self._имена.sort(key=lambda и: (и.место, -и.конец))
        return self._имена

    def _пара(self, i, откр, закр, до):
        глубина = 0
        for м in re.finditer("[" + re.escape(откр + закр) + "]", self.код[i:до]):
            глубина += 1 if м.group() == откр else -1
            if глубина == 0:
                return i + м.end()
        return до

    def _тело(self, i, до, владелец, вид_типа):
        """Пройти тело типа (или файла) член за членом."""
        код = self.код
        while i < до:
            м = re.compile(r"\S").search(код, i, до)
            if not м:
                return
            i = начало = м.start()
            if код[i] == "[":                              # атрибут
                i = self._пара(i, "[", "]", до)
                continue
            if код[i] == "#":                              # директива препроцессора
                к = код.find("\n", i)
                i = до if к < 0 else к
                continue
            if код[i] in "};":
                i += 1
                continue
            if вид_типа == "enum":
                к = код.find(",", i, до)
                к = до if к < 0 else к
                слово = re.compile(r"\w+").match(код, i)
                if слово:
                    self._добавить(слово.group(), владелец, "значение", начало, к, None)
                i = к + 1
                continue
            # заголовок члена — до `{`, `=>`, `=` или `;` вне скобок
            j, скобка, имя_до, конец, тело = i, 0, None, до, None
            открыл = None
            while j < до:
                з = _ЗНАК.search(код, j, до)
                if not з:
                    j = до
                    break
                зн = з.group()
                if зн in "([":
                    if зн == "(" and имя_до is None and re.search(r"\w[>\s]*$", код[i:з.start()]) \
                            and not re.search(r"\b(?:static|public|private|internal|protected|readonly|async|override|virtual|abstract|sealed|new)\s*$", код[i:з.start()]):
                        имя_до = з.start()
                    j = self._пара(з.start(), зн, ")" if зн == "(" else "]", до)
                    continue
                открыл, j = зн, з.end()
                break
            заголовок = код[i:(j - len(открыл)) if открыл else j]
            т = _ТИП.search(заголовок)
            if т and (имя_до is None or i + т.start() < имя_до):
                имя = т.group(2)
                if т.group(1).startswith("record") and имя_до is not None:
                    self._поля_записи(имя_до, имя, до)
                if открыл == "{":
                    конец = self._пара(j - 1, "{", "}", до)
                    self._добавить(имя, владелец, т.group(1).split()[0], начало, конец, None)
                    self._тело(j, конец - 1, имя, т.group(1).split()[0])
                else:
                    к = код.find(";", j - 1, до)
                    конец = до if к < 0 else к + 1
                    self._добавить(имя, владелец, т.group(1).split()[0], начало, конец, None)
                i = конец
                continue
            if re.match(r"\s*(?:global\s+)?(?:using|namespace)\b", заголовок):
                i = j                                      # `namespace X {` — внутрь, `using …;` — мимо
                continue
            if открыл == "{":
                конец = self._пара(j - 1, "{", "}", до)
                тело = (j, конец)
                хвост = re.compile(r"\s*=(?!=|>)").match(код, конец)         # свойство с начальным значением
                if хвост and имя_до is None:
                    конец = self._до_точки(хвост.end(), до)
            elif открыл in ("=>", "="):
                конец = self._до_точки(j, до)
                тело = (j, конец)
            else:
                конец = j
            if имя_до is not None and not (открыл == "=" and not re.search(r"\)\s*$", заголовок)):
                м = re.search(r"(\w+)\s*(?:<[^()]*>)?\s*$", код[i:имя_до])
                имя = м.group(1) if м else None
                if имя and "operator" not in заголовок:
                    self._добавить(имя, владелец, "функция", начало, конец, тело)
                    if тело:
                        self._местные(тело, имя, владелец)
            else:
                слова = re.findall(r"(\w+)\s*(?=,|$)", re.sub(r"<[^<>]*(?:<[^<>]*>[^<>]*)*>", "", заголовок))
                имя = слова[-1] if слова else None
                if re.search(r"\bthis\s*\[", заголовок):
                    имя = None
                if имя and имя not in СЛОВА_ЯЗЫКА:
                    вид = "свойство" if открыл in ("{", "=>") else "поле"
                    self._добавить(имя, владелец, вид, начало, конец, тело)
                    if вид == "поле" and тело:             # `int а = 1, б = 2;`
                        for ещё in self._через_запятую(тело):
                            self._добавить(ещё, владелец, "поле", начало, конец, None)
            i = max(конец, начало + 1)

    def _поля_записи(self, скобка, владелец, до):
        """`record Итог(Словарь<string, double> унёс, int часов)` — это тоже свойства."""
        конец = self._пара(скобка, "(", ")", до)
        кусок, глубина, начало = self.код[скобка + 1:конец - 1], 0, 0
        for i, с in enumerate(кусок + ","):
            глубина += (с in "(<[{") - (с in ")>]}")
            if с == "," and глубина == 0:
                м = re.match(r"(\s*)[^=]*?(\w+)\s*(?:=.*)?$", кусок[начало:i], re.S)
                if м:
                    self._добавить(м.group(2), владелец, "свойство", скобка + 1 + начало + len(м.group(1)), скобка + 1 + i, None)
                начало = i + 1

    def _через_запятую(self, тело):
        глубина, имена, код = 0, [], self.код
        for м in re.compile(r"[(\[{<]|[)\]}>]|,\s*(\w+)\s*(?==|,|;)").finditer(код, *тело):
            if м.group(1):
                if глубина == 0:
                    имена.append(м.group(1))
            elif м.group() in "([{":
                глубина += 1
            elif м.group() in ")]}":
                глубина -= 1
        return имена

    def _до_точки(self, i, до):
        while i < до:
            м = re.compile(r"[({\[;]").search(self.код, i, до)
            if not м:
                return до
            if м.group() == ";":
                return м.end()
            i = self._пара(м.start(), м.group(), {"(": ")", "{": "}", "[": "]"}[м.group()], до)
        return до

    _МЕСТНАЯ = re.compile(r"(?<=[;{}])\s*(?:static\s+|async\s+|unsafe\s+)*((?:\([^()]*\)|[\w.]+(?:<[^()=;{}]*?>)?)[?\[\],\s]*)\s(\w+)\s*(?:<\w+(?:,\s*\w+)*>)?\s*(?=\()")

    def _местные(self, тело, внутри, владелец):
        код = self.код
        for м in self._МЕСТНАЯ.finditer(код, *тело):
            if м.group(2) in СЛОВА_ЯЗЫКА or re.match(r"\W*(?:return|new|await|else|throw|yield|case|goto|var|in|do|using|is|not)\b", м.group(1)):
                continue
            после = self._пара(м.end(), "(", ")", тело[1])
            х = re.compile(r"\s*(?:where\b[^{=]*)?(\{|=>)").match(код, после)
            if not х:
                continue
            конец = self._пара(х.start(1), "{", "}", тело[1]) if х.group(1) == "{" else self._до_точки(х.end(), тело[1])
            self._добавить(м.group(2), владелец, f"местная в {внутри}", м.start(1), конец, (х.end(), конец))

    def _добавить(self, имя, владелец, вид, место, конец, тело):
        self._имена.append(Имя(имя, владелец, вид, self.путь, self.строка(место), self.строка(max(место, конец - 1)), место, конец, тело))

    def чьё(self, место):
        """Самый узкий член, внутри которого это место."""
        лучший = None
        for и in self.имена:
            if и.место > место:
                break
            if и.конец > место and и.вид not in ("class", "struct", "interface", "enum", "record"):
                if лучший is None or и.конец - и.место < лучший.конец - лучший.место:
                    лучший = и
        return лучший

    def в_типе(self, место):
        """Имена типов, внутри которых это место, от узкого к широкому."""
        свои = [и for и in self.имена if и.вид in ("class", "struct", "interface", "record") and и.место <= место < и.конец]
        return [и.имя for и in sorted(свои, key=lambda и: и.конец - и.место)]

    def что_это(self, и):
        """Первая фраза комментария над объявлением."""
        строки, i, взял = self.сырой.split("\n"), и.с - 2, []
        while i >= 0 and re.match(r"\s*(?:///?|\[)", строки[i]):
            if not строки[i].lstrip().startswith("["):
                взял.insert(0, re.sub(r"^\s*///?\s?", "", строки[i]))
            i -= 1
        т = " ".join(взял)
        м = re.search(r"<summary>(.*?)(?:</summary>|$)", т, re.S)
        т = м.group(1) if м else т
        т = re.sub(r"<(?:see|paramref|c)[^>]*?(?:cref|name)=\"([^\"]*)\"\s*/?>", r"\1", т)
        т = re.sub(r"<[^>]+>|[─-]{4,}", "", т)
        т = re.sub(r"\s+", " ", т).strip()
        м = re.match(r"(.{25,}?(?<![\s(«][\w]{1})(?<![\s(«][\w]{2})(?<![\s(«]им)[.!?])\s", т + " ")
        return коротко(м.group(1) if м else т, 190)


# ---------------------------------------------------------------- поиск

def коротко(т, n):
    return т if len(т) <= n else т[:n - 1].rstrip() + "…"


def все_файлы():
    пути = []
    for сборка in СБОРКИ:
        for где, папки, файлы in os.walk(os.path.join(КОРЕНЬ, сборка)):
            папки[:] = [п for п in папки if п not in ("bin", "obj", ".godot", "addons")]
            пути += [os.path.relpath(os.path.join(где, ф), КОРЕНЬ).replace("\\", "/") for ф in файлы if ф.endswith(".cs")]
    return [Файл(п) for п in sorted(пути)]


_НЕ_ТИП = re.compile(r"\b(?:return|new|await|else|is|as|in|out|ref|case|throw|not|and|or|when|goto|using)$")


def объявлено_ли(т, имя):
    """Может ли имя быть объявлено в этом исходнике: перед ним тип или слово вроде `class`, после — то, что
    бывает после имени. Дешёвый отбор файлов; решает разбор (`Файл.имена`)."""
    i, n = т.find(имя), len(имя)
    while i >= 0:
        до, после = т[i - 1:i], т[i + n:i + n + 1]
        if до.isspace() and not (после.isalnum() or после == "_"):
            начало = т.rfind("\n", 0, i) + 1
            строка = т[начало:i].rstrip()
            дальше = т[i + n:i + n + 40].lstrip(" ")[:2]
            if (дальше[:1] in "<({=;,:\n" or дальше[:1] == "" or дальше == "//") and дальше != "==" and "//" not in строка and not строка.startswith("*"):
                if not строка or строка[-1] in ">])?," or (строка[-1].isalnum() or строка[-1] == "_") and not _НЕ_ТИП.search(строка):
                    return True
        i = т.find(имя, i + n)
    return False


class Код:
    def __init__(self):
        self.файлы = все_файлы()
        self.по_пути = {ф.путь: ф for ф in self.файлы}
        self._где = {}
        self._предки = {}
        self._разделы = None

    def со_словом(self, имя):
        return [ф for ф in self.файлы if имя in ф.сырой]

    def где(self, имя):
        """Все объявления с этим именем."""
        if имя not in self._где:
            self._где[имя] = [и for ф in self.файлы if имя in ф.сырой and объявлено_ли(ф.сырой, имя) for и in ф.имена if и.имя == имя]
        return self._где[имя]

    def тип_члена(self, и):
        """Каким типом объявлено поле, свойство или функция: последнее слово перед именем, `?` и `<…>` сняты."""
        код = self.по_пути[и.файл].код[и.место:и.конец]
        м = re.match(r"(?:\[[^\]]*\]\s*)*((?:[\w.]+(?:<[^;(){}=]*?>)?[?\[\]]*\s+)*?)([\w.]+)(?:<[^;(){}=]*?>)?[?\[\]]*\s+" + re.escape(и.имя) + r"\b", код)
        return м.group(2).split(".")[-1] if м else None

    def предки(self, тип):
        """Базовые типы и интерфейсы, какие названы в заголовках, до самого верха."""
        if тип not in self._предки:
            self._предки[тип] = set()
            прямые = set()
            for и in self.где(тип):
                if и.вид in ("class", "record", "interface", "struct"):
                    заголовок = re.split(r"[{;]", self.по_пути[и.файл].код[и.место:и.конец])[0]
                    заголовок = re.sub(r"\([^()]*(?:\([^()]*\)[^()]*)*\)", "", заголовок)
                    if ":" in заголовок:
                        прямые |= set(re.findall(r"\w+", заголовок.split(":", 1)[1])) - СЛОВА_ЯЗЫКА
            прямые = {п for п in прямые if п != тип and any(и.вид in ("class", "record", "interface") for и in self.где(п))}
            self._предки[тип] = прямые | set().union(*(self.предки(п) for п in прямые)) if прямые else set()
        return self._предки[тип]

    def подходят(self, тип, владельцы):
        """Чьи из владельцев могут отозваться у переменной этого типа: он сам, его предки и наследники."""
        свои = {тип} | self.предки(тип)
        return {в for в in владельцы if в in свои or в and тип in self.предки(в)}

    def тип_переменной(self, ф, имя, место):
        """Тип переменной в этом месте — или None, если по записи не понять. Смотрит в своей функции выше
        по тексту, потом поля и свойства своего типа во всех его частях."""
        где = ф.чьё(место)
        начало = где.место if где else 0
        while где and где.вид.startswith("местная"):          # местная видит и то, что вокруг неё
            вокруг = [и for и in ф.имена if и.место < где.место and и.конец >= где.конец and и.вид == "функция"]
            где = вокруг[-1] if вокруг else None
            начало = где.место if где else начало
        тут = ф.код[начало:место]
        последний = None
        э = re.escape(имя)
        for м in re.finditer(rf"\b(?P<т>[^\W\d]\w*)(?:<[^;(){{}}]*?>)?(?:\[\])?\??\s+{э}\b(?!\s*\()|(?P<ч>[}})\],>])\s*{э}\b(?=\s*(?:[=)&|;?:,]|in\b))|\(\s*{э}\s*[,)][^;{{}}]*?=>|(?<![\w.]){э}\s*=>", тут):
            последний = м
        if последний is not None:
            т = последний.group("т")
            if т == "var" or т in СЛОВА_ЯЗЫКА or т is None:
                до = тут[:последний.end()]
                м = re.search(rf"(\w+)(\s*\((?:[^()]|\([^()]*\))*\))?\s+is\s+(?:not\s+)?\{{[^{{}}]*\}}\s*{э}$", до)     # `Бункер_ is {{ }} б`
                if м is None:
                    м = re.compile(r"\s*=\s*new\s+(\w+)").match(тут, последний.end())
                    if м:
                        return м.group(1)
                    м = re.compile(r"\s*=\s*(?:[\w]+[?!]?\.)*(\w+)(\s*\((?:[^()]|\([^()]*\))*\))?\s*[;!]").match(тут, последний.end())   # `var с = Склад();`
                if м is None or м.group(1) == имя:
                    return None
                виды = ("функция",) if м.group(2) else ("поле", "свойство")
                типы = {self.тип_члена(и) for и in self.где(м.group(1)) if и.вид in виды}
                return типы.pop() if len(типы) == 1 else None if м.group(2) else self.тип_переменной(ф, м.group(1), начало + последний.start())
            # русское слово, которым не назван ни один тип, — не тип: «шанс р» после разбора кортежа
            return т if not re.search("[а-яё]", т, re.I) or any(и.вид in ("class", "record", "struct", "interface", "enum") for и in self.где(т)) else None
        for тип in ф.в_типе(место):
            for кто in {тип} | self.предки(тип):
                н = {self.тип_члена(и) for и in self.где(имя) if и.владелец == кто and и.вид in ("поле", "свойство")}
                if len(н) == 1:
                    return н.pop()
        return None

    def тип_вызова(self, ф, скобка):
        """Что отдаёт вызов, который кончается этой скобкой: `Округа.У(h)` — Округа."""
        глубина, i = 0, скобка
        while i >= 0:
            глубина += (ф.код[i] == ")") - (ф.код[i] == "(")
            if глубина == 0:
                break
            i -= 1
        м = re.search(r"(?:(\w+)\s*[?!]?\.\s*)?(\w+)\s*$", ф.код[max(0, i - 80):i])
        if not м or м.group(2) in СЛОВА_ЯЗЫКА:
            return None
        все = [и for и in self.где(м.group(2)) if и.вид == "функция"]
        свои = [и for и in все if м.group(1) and и.владелец == м.group(1)] or все
        типы = {self.тип_члена(и) for и in свои}
        return типы.pop() if len(типы) == 1 else None

    def расширение(self, и):
        """`static … Имя(this Тип т, …)` — зовётся от чего угодно."""
        return bool(re.match(r"[^(]*\(\s*this\s", self.по_пути[и.файл].код[и.место:и.конец]))

    def разделы(self):
        """Функция проверки → как называется раздел (`Дом.Консоль/Программа.cs`)."""
        if self._разделы is None:
            self._разделы = {}
            ф = self.по_пути.get("Дом.Консоль/Программа.cs")
            if ф:
                for м in re.finditer(r'"([^"\n]+)"\s*,\s*\(\)\s*=>\s*\w+\.(\w+)\(', ф.сырой):
                    self._разделы.setdefault(м.group(2), м.group(1))
        return self._разделы

    def раздел(self, ф, место):
        """Раздел, в котором лежит это место проверки, — или имя файла."""
        и = ф.чьё(место)
        р = self.разделы()
        if и and и.имя in р:
            return р[и.имя]
        свои = [р[к.имя] for к in ф.имена if к.имя in р]
        внутри = [р[к.имя] for к in ф.имена if к.имя in р and к.место <= место < к.конец]
        if внутри:
            return внутри[0]
        return свои[0] if len(set(свои)) == 1 else (f"{os.path.basename(ф.путь)}: {и.имя}" if и else os.path.basename(ф.путь))


_ПЕРЕД = re.compile(r"(?:(\w+)|([)\]>¦]))\s*[?!]?\.\s*$")


def чей_вызов(код, ф, место, имя, владельцы):
    """Чьё имя стоит в этом месте: множество владельцев; пустое — точно чужое; None — по записи не понять."""
    до = ф.код[max(0, место - 80):место]
    if re.search(r"\bnew\s+$", до):
        return set()
    м = _ПЕРЕД.search(до)
    if not м:
        for свой in ф.в_типе(место):                       # своё или унаследованное, от узкого типа к широкому
            есть = код.подходят(свой, владельцы)
            if есть:
                return есть
        использует = set(re.findall(r"using\s+static\s+(?:[\w.]+\.)?(\w+)\s*;", ф.сырой)) & владельцы
        return использует or None
    расширения = {и.владелец for и in код.где(имя) if и.владелец in владельцы and и.вид == "функция" and код.расширение(и)}
    слово = м.group(1)
    if слово is None:                                       # `Округа.У(h)?.Имя(`, `ряд[0].Имя(`
        тип = код.тип_вызова(ф, место - len(до) + м.start(2)) if м.group(2) == ")" else None
        if тип is None:
            return расширения if расширения == владельцы else None
        return код.подходят(тип, владельцы) or расширения or (None if код.где(тип) else set())
    if слово == "this":
        return set().union(*(код.подходят(т, владельцы) for т in ф.в_типе(место))) or None
    if слово == "base":
        return set().union(*(код.предки(т) for т in ф.в_типе(место))) & владельцы or None
    точка = re.search(r"[\w)\]]\s*[?!]?\.\s*$", до[:м.start(1)])
    if not точка:
        типом = any(и.вид in ("class", "struct", "record", "interface", "enum") for и in код.где(слово))
        тип = слово if типом else код.тип_переменной(ф, слово, место)      # `Домушник.Кусок(` или `б.Открыть(`
    else:                                                   # `h.journal.line(`: у чьих-то полей с этим именем один тип
        типы = {код.тип_члена(и) for и in код.где(слово) if и.вид in ("поле", "свойство", "значение")}
        типы |= {слово for и in код.где(слово) if и.вид in ("class", "struct", "record", "interface")}
        тип = типы.pop() if len(типы) == 1 else None
    if тип is None:
        return расширения if расширения == владельцы else None
    есть = код.подходят(тип, владельцы)
    if есть:
        return есть
    if расширения:
        return расширения
    # тип чужой (List, string, Node3D) — и имя чужое; тип свой, а такого у него нет, — угадан неверно: не ручаемся
    return None if точка or код.где(тип) else set()


def обращения(код, имя, владельцы, тип=False):
    """Где в коде стоит это имя, кроме объявлений: (файл, место, вызов ли, чьё). `тип` — спрашивают о типе:
    тогда в счёт и `List<Кусок>`, и `Кусок к`, и `Кусок.Какой`."""
    слово = re.compile(rf"\b{re.escape(имя)}\b")
    свои = {(и.файл, м.start()) for и in код.где(имя) for м in [слово.search(код.по_пути[и.файл].код, и.место, и.конец)] if м}
    for ф in код.со_словом(имя):
        for м in слово.finditer(ф.код):
            if (ф.путь, м.start()) in свои:
                continue
            после = ф.код[м.end():м.end() + 80]
            вызов = bool(re.match(r"\s*(?:<[\w,\s.<>?\[\]]*>)?\s*\(", после))
            if тип:
                yield ф, м.start(), вызов, владельцы
                continue
            if not вызов and после.startswith(".") and any(и.вид in ("class", "struct", "record", "enum") for и in код.где(имя)):
                continue
            if not вызов and re.match(r"[?\[\]]*(?:>|\s+\w|\s*\{)", после) and not re.match(r"\s+(?:is|and|or|as|in|when|switch|with|not)\b", после):
                continue                                    # одноимённый тип: `List<Кусок>`, `Кусок к`
            чьё = чей_вызов(код, ф, м.start(), имя, владельцы)
            if чьё is None and len(владельцы) == 1 and имя not in ОБЩИЕ:
                чьё = владельцы                             # такое имя в проекте одно
            yield ф, м.start(), вызов, чьё


# ---------------------------------------------------------------- тексты

def тексты(имя, целым=True):
    """Памятки, правила и CLAUDE.md, что называют это имя: (файл, строка, заголовок над ней)."""
    папки = [("docs/памятка", ".md"), (".claude/rules", ".md")]
    пути = [п + "/" + ф for п, хвост in папки if os.path.isdir(os.path.join(КОРЕНЬ, п))
            for ф in sorted(os.listdir(os.path.join(КОРЕНЬ, п))) if ф.endswith(хвост)] + ["CLAUDE.md"]
    слово = re.compile(rf"\b{re.escape(имя)}\b" if целым else re.escape(имя), 0 if целым else re.I)
    for п in пути:
        полный = os.path.join(КОРЕНЬ, п)
        if not os.path.isfile(полный):
            continue
        with open(полный, encoding="utf-8-sig") as ф:
            for н, стр in enumerate(ф, 1):
                if слово.search(стр):
                    yield п, н, стр.strip()


def строкой(имя):
    """Сцены, данные и пробы, где имя стоит текстом: так зовут сигналы и пробы."""
    папки = [("data", (".json",)), ("Дом.Годот", (".tscn", ".gd", ".godot")), ("конвейер", (".py", ".sh", ".gd")),
             (os.path.join("..", "песочница", "пробы"), (".sh", ".gd", ".py"))]
    # в данных и питоне имя функции — либо в кавычках целиком, либо с подчёркиванием: русское слово само по себе не в счёт
    вызов = re.compile(rf"\b{re.escape(имя)}\b")
    кавычки = re.compile(rf"[\"'&]{re.escape(имя)}[\"']")
    for п, хвосты in папки:
        корень = os.path.join(КОРЕНЬ, п)
        for где, внутрь, файлы in os.walk(корень):
            внутрь[:] = []                                 # сцены, данные и пробы лежат сверху; ниже — копии и модели
            for ф in файлы:
                полный = os.path.join(где, ф)
                if ф.endswith(хвосты) and os.path.getsize(полный) < 3_000_000:
                    try:
                        with open(полный, encoding="utf-8-sig") as о:
                            т = о.read()
                    except (UnicodeDecodeError, OSError):
                        continue
                    if (вызов if "_" in имя or ф.endswith((".tscn", ".gd", ".sh")) else кавычки).search(т):
                        yield os.path.relpath(полный, КОРЕНЬ).replace("\\", "/")


def номера(строки, сколько=4):
    н = sorted(set(строки))
    return ", ".join(map(str, н[:сколько])) + ("…" if len(н) > сколько else "")


def списком(что, сколько, ширина=170):
    """Имена через запятую — не длиннее `сколько` строк; сколько не вошло — числом."""
    строки, стр, осталось = [], "", list(что)
    while осталось:
        след = осталось[0]
        if стр and len(стр) + len(след) + 2 > ширина:
            if len(строки) + 1 >= сколько:
                break
            строки.append(стр + ",")
            стр = ""
            continue
        стр += (", " if стр else "") + след
        осталось.pop(0)
    строки.append(стр + (f" … и ещё {len(осталось)}" if осталось else ""))
    return строки


# ---------------------------------------------------------------- ответы

def про_имя(код, полное):
    владелец, _, имя = полное.rpartition(".")
    все = код.где(имя)
    свои = [и for и in все if not владелец or и.владелец == владелец.split(".")[-1]]
    if not свои:
        return None
    if len({и.владелец for и in свои}) > 1 or any(и.вид in ("class", "struct", "record", "interface", "enum") for и in свои) and len(свои) > 12:
        return про_несколько(код, имя, свои)
    вышло = []
    for и in свои[:6]:
        что = код.по_пути[и.файл].что_это(и)
        вышло.append(f"{и.полное} — {и.вид}, {и.файл}:{и.с}" + (f"–{и.по}" if и.по > и.с else ""))
        if что:
            вышло.append("  " + что)
    if len(свои) > 6:
        вышло.append(f"  … и ещё {len(свои) - 6} объявлений с этим именем")
    чьи = {и.владелец for и in свои}
    все_владельцы = {и.владелец for и in все}
    # кого зовёт
    зовёт = []
    for и in свои:
        if и.тело is None:
            continue
        ф = код.по_пути[и.файл]
        for м in re.finditer(r"\b(\w+)\s*(?:<[\w,\s.<>?\[\]]*>)?\s*\(", ф.код[и.тело[0]:и.тело[1]]):
            н = м.group(1)
            if н in СЛОВА_ЯЗЫКА or н in ОБЩИЕ or н == имя:
                continue
            новый = bool(re.search(r"\bnew\s+$", ф.код[max(0, и.тело[0] + м.start(1) - 12):и.тело[0] + м.start(1)]))
            объявлены = [о for о in код.где(н) if (о.вид in ("class", "record", "struct") if новый else о.вид == "функция" or о.вид.startswith("местная"))]
            if not объявлены:
                continue
            владельцы = {о.владелец for о in объявлены}
            if новый:
                чьё = владельцы
            else:
                чьё = чей_вызов(код, ф, и.тело[0] + м.start(1), н, владельцы)
            if чьё is not None and not чьё:
                continue
            точно = [о for о in объявлены if чьё is None or о.владелец in чьё]
            if not точно:
                continue
            первый = точно[0]
            знак = "?" if чьё is None and len(владельцы) > 1 else ""
            свой = первый.владелец == и.владелец
            запись = f"{н if свой or знак else первый.полное}{знак} ({os.path.basename(первый.файл)[:-3]}:{первый.с})" if not знак else f"{н}?"
            if запись not in зовёт:
                зовёт.append(запись)
    if зовёт:
        вышло += ["зовёт:"] + ["  " + с for с in списком(зовёт, 7)]
    # кто зовёт
    в_коде, проверки, неясно = defaultdict(list), defaultdict(list), defaultdict(list)
    for ф, место, вызов, чьё in обращения(код, имя, все_владельцы):
        if чьё is not None and not чьё & чьи:
            continue
        где = ф.чьё(место)
        if ф.путь.startswith("Дом.Консоль/"):
            (проверки if чьё is not None else неясно)[код.раздел(ф, место)].append(ф.строка(место))
            continue
        кто = (где.полное if где else "—", ф.путь)
        (в_коде if чьё is not None else неясно)[кто].append(ф.строка(место))
    def запись(пара):
        кто, строки = пара
        return f"{кто[0]} ({os.path.basename(кто[1])[:-3]}:{номера(строки)})" if isinstance(кто, tuple) else f"«{кто}» :{номера(строки)}"
    вышло.append("зовут:" if в_коде else "зовут: никто из кода")
    if в_коде:
        вышло += ["  " + с for с in списком(map(запись, в_коде.items()), 9)]
    if неясно:
        сперва = sorted(неясно.items(), key=lambda п: not isinstance(п[0], tuple))       # код раньше проверок
        вышло += [f"неясно, чья «{имя}» (их {len(все_владельцы)}):"] + ["  " + с for с in списком(map(запись, сперва), 4)]
    вышло += связи(код, имя, проверки)
    return вышло


def связи(код, имя, проверки):
    """Проверки, памятки, строки — общее для имени и для слова."""
    вышло = []
    if проверки:
        вышло += ["проверяют: " + " ".join(списком([f"«{к}» :{номера(н)}" for к, н in проверки.items()], 2))]
    слово = re.compile(rf"\b{re.escape(имя)}\b")
    сторожат, текстом = defaultdict(list), []
    for ф in код.со_словом(имя):
        for место, т in ф.строки:
            if слово.search(т):
                if ф.путь.startswith("Дом.Консоль/"):
                    где = сторожат[код.раздел(ф, место)]
                    if ф.строка(место) not in где:
                        где.append(ф.строка(место))
                elif re.fullmatch(r"[\w./:]+", т):
                    текстом.append(f"{os.path.basename(ф.путь)}:{ф.строка(место)}")
    if сторожат:
        вышло += ["сторожат текстом: " + " ".join(списком([f"«{к}» :{номера(н)}" for к, н in сторожат.items()], 2))]
    текстом += строкой(имя)
    if текстом:
        вышло += ["строкой: " + " ".join(списком(текстом, 2))]
    п = defaultdict(list)
    for ф, н, _ in тексты(имя):
        п[os.path.basename(ф) if ф.startswith("docs/памятка") else ф].append(н)
    if п:
        вышло += ["памятки: " + " ".join(списком([f"{ф}:{номера(н)}" for ф, н in п.items()], 2))]
    return вышло


def про_несколько(код, имя, все):
    вышло = [f"«{имя}» — {len(все)} объявлений; одно — через точку, `Класс.{имя}`"]
    for и in все[:24]:
        что = коротко(код.по_пути[и.файл].что_это(и), 90)
        вышло.append(f"  {и.полное} — {и.вид}, {и.файл}:{и.с}" + (f" · {что}" if что else ""))
    if len(все) > 24:
        вышло.append(f"  … и ещё {len(все) - 24}")
    return вышло + связи(код, имя, {})


def про_тип(код, и, все):
    вышло = [f"{и.вид} {и.полное} — " + ", ".join(f"{x.файл}:{x.с}–{x.по}" for x in все[:4]) + (f" и ещё {len(все) - 4} файлов" if len(все) > 4 else "")]
    что = next((т for т in (код.по_пути[x.файл].что_это(x) for x in все) if т), "")
    if что:
        вышло.append("  " + что)
    части = {x.файл for x in все}
    члены = [ч for п in sorted(части) for ч in код.по_пути[п].имена if ч.владелец == и.имя and not ч.вид.startswith("местная")]
    if len(части) > 4:
        вышло.append(f"  членов {len(члены)} — смотреть по файлам: карта ИмяФайла.cs")
        вышло += ["  " + с for с in списком([f"{os.path.basename(п)[:-3]} ({sum(ч.файл == п for ч in члены)})" for п in sorted(части)], 14)]
    else:
        вышло += ["  " + с for с in списком([f"{ч.имя}:{ч.с}" for ч in члены], 14)]
    зовут, проверки = defaultdict(int), defaultdict(list)
    for ф, место, _, _ in обращения(код, и.имя, {и.владелец}, тип=True):
        if ф.путь in части:
            continue
        if ф.путь.startswith("Дом.Консоль/"):
            проверки[код.раздел(ф, место)].append(ф.строка(место))
        else:
            зовут[ф.путь] += 1
    if зовут:
        вышло += ["зовут из:"] + ["  " + с for с in списком([f"{os.path.basename(к)[:-3]} ({н})" for к, н in sorted(зовут.items(), key=lambda x: -x[1])], 5)]
    return вышло + связи(код, и.имя, проверки)


def про_файл(код, ф):
    шапка = []
    for стр in ф.сырой.split("\n")[:60]:
        if стр.startswith("//"):
            шапка.append(стр.lstrip("/ "))
        elif стр.strip():
            break
    вышло = [f"{ф.путь} — строк {ф.сырой.count(chr(10)) + 1}"]
    т = " ".join(с for с in шапка if с and not re.fullmatch(r"[─=\-\s]+", с))
    if т:
        вышло.append("  " + коротко(т, 330))
    члены = [и for и in ф.имена if not и.вид.startswith("местная") and и.вид != "значение"]
    большие = [и for и in члены if и.вид not in ("поле", "свойство")]
    сколько = 26
    показать = члены if len(члены) <= сколько else большие
    if len(показать) <= сколько:
        for и in показать:
            что = коротко(ф.что_это(и), 95)
            вышло.append(f"  {и.с}–{и.по} {и.имя}" + (f" — {что}" if что else ""))
    else:
        вышло += ["  " + с for с in списком([f"{и.имя}:{и.с}" for и in показать], сколько)]
    снаружи = defaultdict(set)
    for и in члены:
        if и.вид in ("функция", "class", "record", "struct") and re.search(r"\b(?:public|internal)\b", ф.код[и.место:и.место + 120].split("(")[0]):
            for д in код.со_словом(и.имя):
                if д is not ф and not д.путь.startswith("Дом.Консоль/") and re.search(rf"\b{re.escape(и.имя)}\s*\(", д.код):
                    снаружи[os.path.basename(д.путь)[:-3]].add(и.имя)
    if снаружи:
        вышло += ["имена отсюда встречаются в:"] + ["  " + с for с in списком([f"{к} ({len(н)})" for к, н in sorted(снаружи.items(), key=lambda x: -len(x[1]))], 3)]
    return вышло + связи(код, os.path.basename(ф.путь)[:-3], {})


def про_слово(код, слово):
    ищу = re.compile(re.escape(слово), re.I)
    вышло, нашёл = [], []
    for ф in код.файлы:
        if ф.путь.startswith("Дом.Консоль/") or not ищу.search(ф.сырой):
            continue
        нашёл += [и for и in ф.имена if ищу.search(и.имя) and not и.вид.startswith("местная")]
    if нашёл:
        вышло.append(f"в именах — {len(нашёл)}:")
        вышло += ["  " + с for с in списком([f"{и.полное} ({os.path.basename(и.файл)[:-3]}:{и.с})" for и in нашёл], 14)]
    файлы = [ф.путь for ф in код.файлы if ищу.search(os.path.basename(ф.путь))]
    if файлы:
        вышло += ["файлы: " + " ".join(списком(файлы, 3))]
    в_коде = [(sum(1 for _ in ищу.finditer(ф.сырой)), ф.путь) for ф in код.файлы if not ф.путь.startswith("Дом.Консоль/") and ищу.search(ф.сырой)]
    if в_коде:
        вышло += ["чаще всего в:"] + ["  " + с for с in списком([f"{os.path.basename(п)[:-3]} ({н})" for н, п in sorted(в_коде, reverse=True)], 3)]
    р = [н for н in dict.fromkeys(код.разделы().values()) if ищу.search(н)]
    if р:
        вышло += ["разделы проверки: " + ", ".join(f"«{н}»" for н in р[:8])]
    п = list(тексты(слово, целым=False))
    if п:
        вышло.append("памятки:")
        for ф, н, стр in п[:10]:
            вышло.append(f"  {os.path.basename(ф) if ф.startswith('docs/памятка') else ф}:{н} {коротко(стр, 140)}")
        if len(п) > 10:
            вышло.append(f"  … и ещё {len(п) - 10} строк")
    return вышло or [f"«{слово}» нигде нет: ни в именах, ни в коде, ни в памятках"]


def ответ(код, что):
    if что.endswith(".cs"):
        нашёл = [ф for ф in код.файлы if ф.путь == что.replace("\\", "/") or os.path.basename(ф.путь) == os.path.basename(что)]
        if len(нашёл) == 1:
            return про_файл(код, нашёл[0])
        if нашёл:
            return ["файлов несколько:"] + ["  " + ф.путь for ф in нашёл]
    if re.fullmatch(r"[\w.]+", что):
        имя = что.split(".")[-1]
        типы = [и for и in код.где(имя) if и.вид in ("class", "struct", "record", "interface", "enum")]
        if типы and "." not in что and len({и.владелец for и in типы}) == 1 and all(и.вид in ("class", "struct", "record", "interface", "enum") or и.владелец == имя for и in код.где(имя)):
            return про_тип(код, типы[0], типы)
        вышло = про_имя(код, что)
        if вышло:
            return вышло
    return про_слово(код, что)


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        return 1
    код = Код()
    for что in sys.argv[1:]:
        строки = ответ(код, что)
        if len(строки) > СТРОК:
            строки = строки[:СТРОК - 1] + [f"… и ещё {len(строки) - СТРОК + 1} строк"]
        print("\n".join(строки))
        if len(sys.argv) > 2:
            print()
    return 0


if __name__ == "__main__":
    sys.exit(main())
