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
for w,name in enumerate(['Classic','Wide']):
 r=np.random.default_rng(815+w)
 old=read('Blast_'+name+'.wav')[1]/32768
 def blast(s,z):
  u=np.maximum(t-s,0)
  y=np.sin(2*np.pi*(39*u+3.3*(1-np.exp(-u/.026))))*hit(s,.103)*.72
  y+=band(52,159)*hit(s,.151)*.35+band(160,470)*hit(s,.083)*.24
  y+=band(470,1850)*hit(s,.048)*.26+band(1900,8900)*hit(s,.019)*.24
  return z*y
 dry=blast(0,1)+blast(.032,.46)+blast(.115+.056*w,.72)+blast(.247,.32)+blast(.467,.22)
 def wind():
  y=0
  for k,(l,h) in enumerate([(5000,10500),(2400,5300),(1250,2700),(620,1360),(320,700),(160,344)]):
   a=[.14,.19,.26,.4,.59,.82][k]*(1+w*.29)
   y+=band(l,h)*env(0,0,.055,.1,a,.96,a*1.7,.57,a*2.6+.35,.15,2.95,0)*[.042,.067,.083,.095,.096,.093][k]
  return y
 air=wind()
 rumble=(band(30,82)*.16+band(78,165)*.087+band(155,270)*.049)*env(0,0,.04,.83,.097,.35,.18,1,.39,.65,.53,.91,.85,.55,1.21,.81,1.56,.58,1.83,.87,2.22,.64,3,.59)
 def space():
  ir=r.normal(size=F*2)*np.exp(-t[:F*2]/.39)
  ir[:1700]=0
  from scipy.signal import fftconvolve
  return fftconvolve(dry,ir/np.linalg.norm(ir))[:N]
 dry*=env(0,1,.035,1,.079,.34,.104,.48,.13,1,.25,1)
 air*=env(0,0,.09,.18,.21,1,.49,1,1.4,.83)
 rumble*=env(0,.73,.096,.42,.19,1)
 mid=dry+air+rumble+.46*space()
 side=(.7*wind()+.37*space())*w
 x=np.array([mid+side,mid-side]).T if w else mid
 x*=1.14
 peaks=abs(x).max(1) if w else abs(x)
 gain=uniform_filter1d(np.minimum(1,.84/maximum_filter1d(peaks,2200)),1800)
 fade=np.pi/2*env(0,0,1.66,0,2.94,1)
 if w:gain=gain[:,None];fade=fade[:,None]
 y=x*gain*np.cos(fade)+old*.397*np.sin(fade)
 print(name,abs(resample_poly(y,4,1,axis=0)).max(),np.max(abs(y[t>=2.94]-.397*old[t>=2.94])))
 write('Blast_'+name+'_tail.wav',F,np.rint(y*32767).astype('int16'))
