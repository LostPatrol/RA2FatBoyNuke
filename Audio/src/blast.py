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
def drift(period):
 x=np.arange(0,6.2,period)
 return np.interp(t,x,r.uniform(.52,1.48,len(x)))
def make(wide):
 global r
 r=np.random.default_rng(573+wide)
 bass=band(25,65)*env(0,.12,.145,1.07,1,.66,2,.58,2.65,.38,3.24,.72,3.95,.48,4.4,.39,5,.18,6,.065)*drift(.165)
 bass+=band(65,145)*env(0,1.15,.43,.94,1,.6,1.93,.61,2.53,.32,3.46,.58,4,.36,4.6,.23,5.94,.04)*drift(.09)
 bass+=band(18,39)*env(0,.1,.42,.38,2.7,.28,3.5,.49,4.3,.37,5.7,.09,6,.04)*(1+wide*.48)
 for s,p,h,d,a in [(0,206,78,.117,1.85),(.125,124,42,.23,1.37),(.41,100,35,.18,.67),(1.67,94,39,.22,.44),(3.12,83,30,.32,.57),(3.79,94,40,.21,.5),(4.38,70,26,.21,.37)]:
  u=np.maximum(t-s,0)
  bass+=a*hit(s,d)*np.sin(6.283185*(h*u+(p-h)*d*.33*(1-np.exp(-u/(d*.33)))))
 body=band(140,294)*.44+band(298,645)*.24
 body*=env(0,.99,.19,1.2,1,.81,1.87,.86,2.5,.41,3.3,.44,4.1,.27,5.1,.075,6,.03)*drift(.05)
 def cloud():
  cracks=np.zeros(N)
  for s in [.002,.135,.187,.257,.382,.51,.79,1.03,1.78,2.14,3.23,3.85]+list(r.uniform(.15,2.35,58)):
   i=int(F*s);d=r.uniform(.009,.065);n=int(5*d*F)
   cracks[i:i+n]+=r.uniform(.18,1.35)*np.exp(-np.arange(n)/(d*F))
  grit=(.53+.32*cracks)*drift(.017)
  swell=env(0,.35,.101,.23,.148,1.16,.55,1.04,1.7,.77,2.24,.66,2.69,.38,3.2,.36,4,.225,5,.067,6,.014)
  air=(band(640,1290)*.33+band(1250,2570)*.32)*swell*env(0,1,2,1,3,1.82,5,1.62)
  air+=band(2500,5100)*.34*swell*env(0,1.1,1,1,1.85,.69,2.54,.23,4,.15,6,.08)
  air+=band(4900,9900)*.18*swell*env(0,1.15,.83,.97,1.69,.31,2.65,.062,6,.017)
  return air*grit+band(650,8700)*(.39*hit(0,.028)+.62*hit(.139,.055)+.34*hit(.38,.06))
 air=cloud()
 mid=bass+body+air*(1-.19*wide)
 side=(cloud()*.55+band(190,420)*.15*env(0,.3,.52,1,2.8,.56,4,.3,6,.02))*env(0,.06,.3,.64,2,1)*wide
 def finish(x):
  y=filt(np.tanh(x*(1.07-.22*wide)),17,10050 if not wide else 13500)
  return np.tanh(y*(1.24-.39*wide))*env(0,0,.00075,1,.68,1,1.82,.86,2.61,.72,3.26,.82,4.3,.45,5.72,.27,t[-1],0)
 y=np.array([finish(mid+side),finish(mid-side)]).T if wide else finish(mid)
 y*=.83/np.max(abs(resample_poly(y,4,1,axis=0)))
 write(['Blast_Classic.wav','Blast_Wide.wav'][wide],F,np.rint(y*32767).astype('int16'))
make(0)
make(1)
