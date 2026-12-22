from pathlib import Path
import numpy as np
from scipy.io.wavfile import read,write
import sys
root=Path(sys.argv[1])
(root/'tracks').mkdir(parents=True, exist_ok=True)
paths=['Wide_spatial','Wide_impact','attack_Hard','warm_Hard']
project=['<REAPER_PROJECT 0.1 "7.0" 0','  SAMPLERATE 48000 1 0','  PANLAW 1']
prev=0
mix=0
for i,version in enumerate(paths):
    rate,data=read(root/('NuclearBlast.wav' if i == 3 else 'Blast_'+version+'.wav'))
    pcm=data.astype(np.float32)/32768
    name=['StereoBase','Impact','Attack','Warmth'][i]
    path='tracks/'+name+'.wav'
    write(root/path,rate,pcm-prev)
    prev=pcm
    mix+=read(root/path)[1]
    assert np.array_equal(mix,pcm)
    project.extend(f'''  <TRACK
    NAME "{name}"
    VOLPAN 1 0 -1 -1 1
    <ITEM
      POSITION 0
      LENGTH 5.968375
      LOOP 0
      FADEIN 1 0 0 1 0 0
      FADEOUT 1 0 0 1 0 0
      NAME "{name}"
      <SOURCE WAVE
        FILE "{path}"
      >
    >
  >'''.splitlines())
project.append('>')
(root/'NuclearBlast.rpp').write_text('\n'.join(project)+'\n')
print('All four cumulative mixes match rendered PCM exactly.')


