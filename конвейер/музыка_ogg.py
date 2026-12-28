# WAV → OGG Vorbis через Blender без окна: у Blender свой кодировщик (audaspace
# с ffmpeg), ставить ничего не надо. Пьесы пишет `музыка_кодом.py`.
#
#   blender -b --factory-startup -P музыка_ogg.py -- <папка_wav> <папка_ogg> [MONO]
#
# MONO — одной дорожкой, вдвое легче: песни приёмника (`радио_песни.py`).

import math
import shutil
import sys
import tempfile
import wave
from pathlib import Path

import bpy

арг = sys.argv[sys.argv.index('--') + 1:]
откуда, куда = Path(арг[0]), Path(арг[1])
каналы, поток = ('MONO', 80) if 'MONO' in арг[2:] else ('STEREO', 128)
куда.mkdir(parents=True, exist_ok=True)

for wav in sorted(откуда.glob('*.wav')):
    with wave.open(str(wav)) as w:
        сек = w.getnframes() / w.getframerate()
        частота = w.getframerate()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    сцена = bpy.context.scene
    сцена.render.fps = 25
    сцена.frame_start = 1
    сцена.frame_end = int(math.ceil(сек * 25)) + 1
    сцена.render.ffmpeg.audio_mixrate = частота
    сцена.render.ffmpeg.audio_channels = каналы
    ред = сцена.sequence_editor_create()
    дорожки = ред.strips if hasattr(ред, 'strips') else ред.sequences   # Blender 5 зовёт их strips
    # кириллицу в пути кодировщик Blender не пишет («couldn't be written with any
    # installed writer») — через временную папку латиницей
    тмп = Path(tempfile.mkdtemp(prefix='muz'))
    shutil.copy(wav, тмп / 'in.wav')
    дорожки.new_sound('in', str(тмп / 'in.wav'), 1, 1)
    bpy.ops.sound.mixdown(filepath=str(тмп / 'out.ogg'), check_existing=False, container='OGG', codec='VORBIS',
                          format='S16', bitrate=поток, accuracy=1024,
                          **({'channels': каналы, 'mixrate': частота} if 'MONO' in арг[2:] else {}))
    путь = куда / (wav.stem + '.ogg')
    shutil.move(str(тмп / 'out.ogg'), путь)
    shutil.rmtree(тмп, ignore_errors=True)
    print(f'{путь.name}: {путь.stat().st_size // 1024} КБ, {сек:.1f} с')
