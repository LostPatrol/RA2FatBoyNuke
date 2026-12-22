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
old=read('upload/Blast_Wide_impact.wav')[1]
x=old/32768
low=sosfiltfilt(butter(4,140,fs=F,output='sos'),x,axis=0)
for hard in (0,1):
 r=np.random.default_rng(8913)
 def pop(s,d,a=.0002):
  u=np.maximum(t-s,0)
  return -np.expm1(-u/a)*np.exp(-u/d)
 def chirp(s,f,k,d):
  u=np.maximum(t-s,0)
  return np.sin(2*np.pi*(k*u+(f-k)*d*.48*(-np.expm1(-u/(d*.48)))))*pop(s,d)
 b=.108-.017*hard
 thud=.29*chirp(.012,141,47,.058)+.19*chirp(b,167,60,.038)
 bass=low*env(0,0,.01,.1,.025,.24,.048,.55,.089,.64,b,.5,b+.035,.91,.185,1)[:,None]
 common=.205*band(2300,13500)*pop(b+.002,.0034)+.157*band(500,2200)*pop(b,.008)+.165*chirp(.003,830,328,.007)
 channels=[]
 for i in [0,1]:
  s=.002+i*.0013
  a=b+i*.003
  pre=chirp(s+.002,595,260,.009)*.268+band(310,930)*.18*pop(s,.009)+band(750,2900)*.093*pop(s+.003,.006)
  pre+=band(3300,12000)*(.106*pop(s,.003)+.095*pop(s+.008,.002))
  pre+=band(190,610)*(.13*pop(.051+.004*i,.009)+.104*pop(.07,.014)) +band(700,5100)*(.065*pop(.053,.012)+.04*pop(.069,.009))
  front=band(165,470)*.174*pop(a,.027)+.206*chirp(a,488,124,.017)+band(550,1720)*.086*pop(a,.023)
  front+=band(2200,9300)*(.125*pop(a+.001,.006)+.043*pop(a+.008,.04))
  front+=band(320,1200)*.061*pop(a+.028,.033)
  channels.append(pre*(1+.22*hard)+(common+front)*(1+.34*hard)+thud)
 residual=(x-low)*env(0,0,.017,0,.03,.055,.061,.126,b-.006,.14,b+.02,.48,.172,.72,.235,1)[:,None]
 y=bass+residual+np.stack(channels,axis=1)
 y=x+(y-x)*env(0,1,.18,1,.26,0)[:,None]
 g=uniform_filter1d(np.minimum(1,.872/maximum_filter1d(abs(y).max(1),290)),250)
 y[:12480]*=g[:12480,None]
 out=np.rint(y*32768).astype('int16')
 assert np.array_equal(old[12480:],out[12480:])
 print(hard,abs(resample_poly(y[:12480],4,1,axis=0)).max(),np.round(10*np.log10(np.mean(y[:9600].reshape(-1,240,2)**2,axis=(1,2)))))
 write(['Blast_attack.wav','Blast_attack_Hard.wav'][hard],F,out)
