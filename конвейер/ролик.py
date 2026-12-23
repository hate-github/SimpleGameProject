# Съёмка дела -> ролик игры (24.12.2026, `data/ролики/ЧИТАЙ.md`): обрезать, уменьшить
# до 512 x 288, убрать звук, перевести в Ogg Theora — другого Godot не играет.
#   blender -b --factory-startup -P конвейер/ролик.py -- съёмка.mp4 гвозди [с_секунды] [секунд]
import os
import shutil
import sys
import tempfile

import bpy

доводы = sys.argv[sys.argv.index('--') + 1:]
откуда, имя = os.path.abspath(доводы[0]), доводы[1]
с_какой = float(доводы[2]) if len(доводы) > 2 else 0.0
секунд = float(доводы[3]) if len(доводы) > 3 else 2.6
куда = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'data', 'ролики', имя + '.ogv')

сц = bpy.context.scene
клип = bpy.data.movieclips.load(откуда)
к_сек = клип.fps or 25.0
ширина, высота = клип.size
сц.render.resolution_x, сц.render.resolution_y, сц.render.resolution_percentage = 512, 288, 100
сц.render.fps = max(1, round(к_сек))
сц.view_settings.view_transform = 'Standard'
ред = сц.sequence_editor_create()
полосы = ред.strips if hasattr(ред, 'strips') else ред.sequences
п = полосы.new_movie('clip', откуда, 1, 1)
пропуск = int(с_какой * к_сек)
п.frame_start = 1 - пропуск
# кадр закрывается целиком: лишнее по краям уходит
масштаб = max(512 / ширина, 288 / высота)
п.transform.scale_x = п.transform.scale_y = масштаб
if hasattr(п, 'fit_method'):
    п.fit_method = 'ORIGINAL'
сц.frame_start = 1
сц.frame_end = max(2, min(int(секунд * к_сек), п.frame_final_duration - пропуск))
н = сц.render.image_settings
if hasattr(н, 'media_type'):
    н.media_type = 'VIDEO'
н.file_format = 'FFMPEG'
ф = сц.render.ffmpeg
ф.format, ф.codec, ф.audio_codec = 'OGG', 'THEORA', 'NONE'
ф.constant_rate_factor = 'HIGH'
# кириллицу в пути вывода Blender не пишет — через временную папку
вр = tempfile.mkdtemp()
сц.render.use_file_extension = False
сц.render.filepath = os.path.join(вр, 'out.ogv')
bpy.ops.render.render(animation=True)
готово = [os.path.join(вр, x) for x in os.listdir(вр)]
if not готово:
    raise SystemExit('Blender rolik ne zapisal')
os.makedirs(os.path.dirname(куда), exist_ok=True)
shutil.copyfile(готово[0], куда)
print('rolik', os.path.getsize(куда), 'bytes, frames', сц.frame_end)
