"""Generate the Russian PCM archive with Piper, outside the running game.
Pass a folder containing the two .onnx voices and corresponding .onnx.json files.
See THIRD-PARTY.txt for the voice sources.
"""
from pathlib import Path
import numpy as np,zipfile,hashlib,wave
from piper_tts import PiperVoice, SynthesisConfig
import sys
out=Path(sys.argv[1])
assets=Path(__file__).resolve().parents[1]/'assets'
names=['Усилена броня','Открыты бастионы','Цитадель готова','Логистика готова','Открыт KITE 24','Открыт ORION 6','Батарея готова','Доступен танк','Доступен «Летун»','Дозор','Воздушный щит','Перехват','Инвертор','Институт','Энергосеть','Медпункт','Рембригада','Реконструкция']
with zipfile.ZipFile(out/'voices-ru.zip','w',zipfile.ZIP_DEFLATED) as z:
 for east,name in enumerate(['denis','dmitri']):
    v=PiperVoice.load(out/f'ru_RU-{name}-medium.onnx')
    assert v.config.sample_rate==22050
    lines=['Закладка на точке A.','Закладка на точке B.','Наш штаб атакован!' if not east else 'Внимание. Ядро под ударом.','Щит базы отключён.','Доступна турель.','Доступен Ледокол.']
    if east:names[7:9]=['Открыта «Сота»','Открыт «Свод»'];names[15]='Наниты'
    lines+=['Исследование завершено. '+what+'.' for what in names]
    for s in 'ABCD':
        lines += [f'Узел {s} подключён.' if east else f'Мы взяли точку {s}.',f'Потеряна точка {s}.',f'Противник у точки {s}.']
    for i,line in enumerate(lines):
        spoken=line.replace('KITE 24','Кайт двадцать четыре').replace('ORION 6','Орион шесть')
        for s,ru in zip('ABCD',['А','Бэ','Цэ','Дэ']):spoken=spoken.replace(' '+s,' '+ru)
        spoken=spoken.replace('Исследование завершено. ','').replace('Закладка на точке','Заряд установлен. Точка')
        chunks=[c.audio_float_array for c in v.synthesize(spoken,SynthesisConfig(length_scale=.94,noise_scale=.47,noise_w_scale=.5))]
        a=np.concatenate(chunks)
        indices=np.flatnonzero(abs(a)>.008)
        a=a[max(indices[0]-750,0):indices[-1]+2200]
        if not east:a=np.interp(np.arange(0,len(a),1.09),np.arange(len(a)),a)
        a=np.clip(a*.81/max(.12,abs(a).max()),-1,1)
        data=(a*32760).astype('<i2').tobytes()
        key=hashlib.sha256(line.encode()).hexdigest().upper()
        z.writestr(str(east)+'-'+key,data)
        if i in (0,15,28):
            with wave.open(str(out/f'{name}-{i}.wav'),'wb') as w:w.setparams((1,2,22050,0,'NONE',''));w.writeframes(data)
    print(name,len(lines),flush=True)
(assets/'voices-ru.bin').write_bytes((out/'voices-ru.zip').read_bytes())
