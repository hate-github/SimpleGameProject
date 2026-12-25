# Любая запись (mp3, ogg, flac, wav) → WAV 32 кГц стерео через Blender без окна:
# ffmpeg ставить не надо, декодер есть у самого Blender (`aud`). Первый шаг
# перед `музыка_переделка.py`; обратный — `музыка_ogg.py`.
#
#   blender -b --factory-startup -P музыка_в_wav.py -- <папка_записей> <папка_wav>

import sys
import wave
from pathlib import Path

import aud
import numpy as np

SR = 32000

арг = sys.argv[sys.argv.index('--') + 1:]
откуда, куда = Path(арг[0]), Path(арг[1])
куда.mkdir(parents=True, exist_ok=True)

for запись in sorted(откуда.iterdir()):
    if запись.suffix.lower() not in ('.mp3', '.ogg', '.flac', '.wav'):
        continue
    x = aud.Sound.file(str(запись)).resample(SR, 3).rechannel(2).data()
    пик = float(np.max(np.abs(x)))
    x = x / max(1.0, пик)                   # mp3 после разбора бывает громче единицы
    with wave.open(str(куда / (запись.stem + '.wav')), 'wb') as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype('<i2').tobytes())
    print(f'В WAV {запись.name}: {len(x) / SR:.1f} с, пик {пик:.2f}')
