# Песни музыкальной волны — голосом маленького приёмника (F2 № 9, 28.12.2026: «я не могу
# отличить звук из радио и фоновую музыку»). Пьеса игры и песня в стерео звучат широко, откуда бы ни шли:
# точка в мире раскладывает по ушам и без того разложенное. Здесь — одна дорожка и динамик с ладонь:
#   полоса  — ни низа, ни верха, середина торчит;
#   хрип    — громкое динамик не тянет;
#   ровнее  — станция поджимает звук, тихого у неё нет;
#   эфир    — шорох под песней, изредка щелчок; волна чуть плывёт.
# Где и как слышно — `Дом.Экран.Радио`, играет `Мир.Радио.cs`. Список — `Радио.ПЕСНИ`.
#
#   blender … -P музыка_в_wav.py -- <ogg> <wav>;  python -X utf8 радио_песни.py <wav> <моно>;
#   blender … -P музыка_ogg.py -- <моно> <Дом.Годот/музыка/радио> MONO

import sys
import wave
import zlib
from pathlib import Path

import numpy as np

from музыка_кодом import SR
from музыка_переделка import громкая_часть, ровнее

ПЕСНИ = ['метелица', 'ямщик', 'тройка']     # пьесы игры в приёмнике не звучат (F2 31.12, № 6)
УРОВЕНЬ = -17.0              # громкая часть, дБ: вровень друг с другом


def спектром(x, крива):
    """Умножить спектр на кривую частоты."""
    n = 1 << int(np.ceil(np.log2(len(x) + SR)))
    ф = np.fft.rfftfreq(n, 1 / SR)
    return np.fft.irfft(np.fft.rfft(x, n) * крива(ф), n)[:len(x)]


def динамик(ф):
    """Динамик в ладонь: снизу от 380 Гц, сверху до 3 кГц, горб на полутора."""
    ф = np.maximum(ф, 1.0)
    низ = 1 / np.sqrt(1 + (380 / ф) ** 6)
    верх = 1 / np.sqrt(1 + (ф / 3000) ** 8)
    return низ * верх * (1 + 0.9 * np.exp(-(np.log2(ф / 1500) / 0.55) ** 2))


def приёмник(x, rng):
    x = ровнее(np.stack([x, x], axis=1), 0.6)[:, 0]
    # волна плывёт: доли процента, ходом в секунды
    t = np.arange(len(x)) / SR
    сдвиг = 0.0011 * np.sin(2 * np.pi * 0.21 * t + rng.uniform(0, 6)) + 0.0005 * np.sin(2 * np.pi * 0.83 * t)
    x = np.interp(t + сдвиг, t, x)
    x = спектром(x, динамик)
    x *= 10 ** ((-14 - громкая_часть(x)) / 20)
    x = np.tanh(2.6 * x) / 2.6                    # хрипит на громком
    x = спектром(x, динамик)
    эфир = спектром(rng.normal(0, 1, len(x)), динамик)
    эфир *= 10 ** (-41 / 20) / np.sqrt(np.mean(эфир ** 2)) * (1 + 0.5 * np.sin(2 * np.pi * 0.11 * t))
    for где in rng.integers(SR, len(x) - SR, int(len(x) / SR / 7)):
        k = int(rng.integers(20, 90))
        эфир[где:где + k] += rng.uniform(-0.07, 0.07) * np.exp(-np.arange(k) / (k / 4))
    x = x * 10 ** ((УРОВЕНЬ - громкая_часть(x)) / 20) + эфир
    край = np.minimum(1, np.minimum(t, t[-1] - t) / 0.25)
    return x * край


if __name__ == '__main__':
    откуда, куда = Path(sys.argv[1]), Path(sys.argv[2])
    куда.mkdir(parents=True, exist_ok=True)
    for имя in ПЕСНИ:
        with wave.open(str(откуда / f'{имя}.wav')) as w:
            assert w.getframerate() == SR, имя
            x = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, 2).astype(float).mean(1) / 32768
        y = приёмник(x, np.random.default_rng(zlib.crc32(имя.encode())))
        пик = np.max(np.abs(y))
        assert пик < 1.0, (имя, пик)
        with wave.open(str(куда / f'{имя}.wav'), 'wb') as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(SR)
            w.writeframes((y * 32767).astype('<i2').tobytes())
        print(f'{имя}: {len(y) / SR:.0f} с, громкая часть {громкая_часть(y):.1f} дБ, пик {пик:.2f}')
