import numpy as np
from scipy.signal import butter,sosfilt, resample_poly
from scipy.io.wavfile import write
F=48000
t=np.arange(round(F*5.968375))/F
N=t.size
def filt(x,lo,hi):
 return sosfilt(butter(3,[lo,hi],fs=F,btype='band',output='sos'),x)
def band(l,h):
 x=filt(r.normal(size=N+F),l,h)[F:]
 return x/x.std()
def env(*a):return np.interp(t,a[::2],a[1::2])
def hit(s,d):
 u=np.maximum(0,t-s)
 return -np.expm1(-u/.002)*np.exp(-u/d)
from scipy.io.wavfile import read
from scipy.ndimage import maximum_filter1d,uniform_filter1d
from scipy.signal import sosfiltfilt
for hard,suffix in enumerate(['','_Hard']):
 old=read('Blast_attack'+suffix+'.wav')[1]
 x=old/32768
 def lp(h):
  return sosfiltfilt(butter(2,h,fs=F,output='sos'),x,axis=0)
 b=.108-.017*hard
 r=np.random.default_rng(929)
 def bloom(s,d):
  u=np.maximum(t-s,0)
  return (1-np.exp(-u/.004))*np.exp(-u/d)
 body=band(95,214)*(.128*bloom(.004,.057)+.115*bloom(b+.003,.067))
 body+=band(173,305)*(.067*bloom(.004,.038)+.063*bloom(b,.044))
 body+=.115*np.sin(2*np.pi*(74*t+1.93*(1-np.exp(-t/.022))))*bloom(0,.068)
 high=x-lp(2600)
 edge=env(0,.72,.009,.74,.02,.52,b-.004,.49,b,.79,b+.005,.76,b+.012,.48,.24,.55)
 y=x+(.49+.15*(1-hard))*(lp(323)-lp(79))+.09*(lp(95)-lp(35))-.17*(lp(2600)-lp(620))-(1-edge[:,None])*high+body[:,None]
 factor=uniform_filter1d(np.minimum(1,.881/maximum_filter1d(abs(y).max(1),660)),610)
 y=x+(y*factor[:,None]-x)*env(0,1,.166,1,.26,0)[:,None]
 out=np.rint(y*32768).astype('int16')
 assert np.array_equal(old[12480:],out[12480:])
 print(suffix,abs(resample_poly(y[:12480],4,1,axis=0)).max())
 for l,h in [(30,90),(90,320),(2600,13000)]:
  def level(z):return np.std(sosfiltfilt(butter(3,[l,h],fs=F,btype='band',output='sos'),z[:12480],axis=0)[:8640])
  print(l,round(20*np.log10(level(y)/level(x)),2))
 write('NuclearBlast.wav' if hard else 'Blast_warm.wav',F,out)
