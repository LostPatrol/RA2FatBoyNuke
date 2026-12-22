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
 r=np.random.default_rng(12018+w)
 old=read('Blast_'+name+'_tail.wav')[1]
 def burst(s,d,a=.00045):
  u=np.maximum(t-s,0)
  return -np.expm1(-u/a)*np.exp(-u/d)
 freq=env(0,156,.017,101,.044,56,.068,33,.103,48,.153,51,.19,36,.22,38,.286,49,.32,39,.375,66,.43,36,.5,46,.54,65,.64,44,.78,57,1,42)+band(4,19)*env(0,2,.25,5,.55,10)
 sub=np.sin(2*np.pi*np.cumsum(freq)/F)*env(0,0,.009,.07,.026,.34,.053,.29,.098,.34,.147,.46,.195,.73,.236,.58,.266,.66,.329,.36,.39,.25,.436,.56,.485,.41,.55,.23,.632,.48,.697,.25,.79,.35,1.2,.25)
 sub+=band(35,93)*env(0,0,.08,.045,.2,.036,.38,.073,.72,.136,1.2,.13)
 def sound():
  snap=(band(330,590)*.163+band(810,2100)*.065+band(2100,14400)*.05)*burst(.001,.012)
  snap+=band(145,350)*(.066*burst(.006,.027)+.166*burst(.081,.035)+.064*burst(.113,.037))
  snap+=band(330,1050)*(.089*burst(.066,.042)+.07*burst(.091,.072))
  snap+=(band(1550,5200)*.067+band(4900,12800)*.044)*(burst(.083,.044)+.66*burst(.105,.045)+.26*burst(.147,.052))
  air=(.033*band(540,1340)+.034*band(1270,2750)+.029*band(2700,5300)+.025*band(5200,10000)*env(0,1,.29,.96,.68,.17))
  air*=env(0,0,.085,.05,.159,.54,.216,.89,.327,.68,.415,1.32,.49,1.11,.546,1.18,.68,.38,.81,.23,1.2,.19)*(1+.17*band(7,33))
  air+=band(180,580)*.036*env(0,0,.084,.1,.13,.8,.24,.5,.43,.92,.68,.48,1,1)
  return snap+air
 mid=sub+sound()+band(88,150)*env(0,0,.022,.061,.12,.047,.25,.031,.385,.094,.48,.037,.85,.082)
 side=(sound()*.77+band(53,141)*env(0,0,.025,.067,.152,.022,.33,.028,.52,.067,.78,.079))*w
 x=np.column_stack([mid+side,mid-side]) if w else mid
 pk=np.max(abs(x),axis=1) if w else abs(x)
 g=uniform_filter1d(np.minimum(1,.852/maximum_filter1d(pk,550)),490)
 a=env(0,0,.68,0,1.16,np.pi/2)
 if w:g=g[:,None];a=a[:,None]
 y=x*g*np.cos(a)+old/32768*np.sin(a)
 out=np.rint(y*32768).astype('int16')
 assert np.array_equal(out[t>=1.16],old[t>=1.16])
 print(name,np.max(abs(resample_poly(y,4,1,axis=0))))
 write('Blast_'+name+'_spatial.wav',F,out)
