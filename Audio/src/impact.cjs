// Run in the render directory after spatial.py. Each trial resets the original seed.
for (const trial of [1,2,3]) {
const fs=require('fs'),D='trials/',R=48000,N=R*.7,pi=Math.PI
fs.mkdirSync(D,{recursive:true})
let seed=8643
function rand(){seed^=seed<<13;seed^=seed>>>17;seed^=seed<<5;return(seed>>>0)/2147483648-1}
const samples=()=>new Float64Array(N)
function noise(a,b){
 let x=samples().map(rand)
 for(let j=0;j<2;j++)for(let f of [a,b]){
  let l=0,k=1-Math.exp(-2*pi*f/R)
  x=x.map(v=>{l+=k*(v-l);return f===a?v-l:l})
 }
 let gain=Math.sqrt(N/x.reduce((s,v)=>s+v*v,0));return x.map(v=>v*gain)
}
const snap=noise(2300,9200),tear=noise(680,3200),chest=noise(115,460),slam=noise(40,130),side=noise(720,4600)
const rise=(t,a,b)=>{const z=Math.min(1,Math.max(0,(t-a)/(b-a)));return z*z*(3-2*z)}
let clusters=
    trial===1 ? [[.00045,.027,1.13],[.008,.017,.76],[.023,.023,.71],[.049,.051,.74],[.096,.047,.39],[.14,.063,.27],[.216,.052,.24],[.296,.046,.12]] :
    trial===2 ? [[.00045,.008,.75],[.006,.014,.58],[.022,.021,.55],[.031,.041,.75],[.061,.031,.6],[.102,.044,.53],[.162,.034,.38],[.202,.051,.31],[.296,.046,.12]] :
                [[.001,.009,.63],[.006,.014,.58],[.022,.021,.55],[.031,.041,.75],[.061,.031,.6],[.102,.044,.53],[.162,.034,.38],[.202,.051,.31],[.296,.046,.12]]
const impulse=samples(),sideFX=samples()
for(let i=0;i<N;i++){
 let t=i/R,e=0
 for(const [s,d,w] of clusters)if(t>s)e+=w*(1-Math.exp(-(t-s)/.00021))*Math.exp(-(t-s)/d)
 let hit=
    trial===1 ? Math.sin(2*pi*(49*t+2.15*(1-Math.exp(-92*t))))*Math.exp(-t/.06) :
    trial===2 ? Math.sin(2*pi*(55*t+1.71*(1-Math.exp(-122*t))))*Math.exp(-t/.06) :
                Math.sin(2*pi*(55*t+1.71*(1-Math.exp(-122*t))))*Math.exp(-t/.06)
 let bass=
    trial===1 ? rise(t,0,.002)*(hit*.63+slam[i]*.38*Math.exp(-t/.068)) :
    trial===2 ? rise(t,0,.002)*(hit*.78+slam[i]*.48*Math.exp(-t/.087)) :
                rise(t,0,.002)*(hit*.58+slam[i]*.37*Math.exp(-t/.087))
 let top=
    trial===1 ? .225*tear[i]+.108*snap[i]+.27*chest[i] :
    trial===2 ? .185*tear[i]+.093*snap[i]+.38*chest[i] :
                .168*tear[i]+.084*snap[i]+.34*chest[i]
 let crunch=
    trial===1 ? Math.tanh(top*1.78)*.77 :
    trial===2 ? Math.tanh(top*1.54)*.76 :
                Math.tanh(top*1.54)*.76
 impulse[i]=
    trial===1 ? bass+e*crunch :
    trial===2 ? bass+e*crunch :
                bass+e*crunch*(.65+.35*rise(t,.012,.04))
 sideFX[i]=
    trial===1 ? e*side[i]*.115*rise(t,.006,.018) :
    trial===2 ? e*side[i]*.087*rise(t,.006,.018) :
                e*side[i]*.087*rise(t,.006,.018)
}
for(let name of ['Classic','Wide']){
 let f=fs.readFileSync('Blast_'+name+'_spatial.wav'),o=Buffer.from(f),ch=f.readUInt16LE(22),p=12
 while(f.toString('ascii',p,p+4)!=='data')p+=8+f.readUInt32LE(p+4)+(f.readUInt32LE(p+4)&1)
 p+=8
 for(let i=0;i<N;i++){
 let t=i/R
 let b=
    trial===1 ? impulse[i]+.24*(impulse[i-3191]||0)-.17*(impulse[i-6936]||0)+.113*(impulse[i-11871]||0) :
    trial===2 ? impulse[i]+.24*(impulse[i-3191]||0)-.17*(impulse[i-6936]||0)+.113*(impulse[i-11871]||0) :
                impulse[i]+.29*(impulse[i-3191]||0)-.17*(impulse[i-6936]||0)+.113*(impulse[i-11871]||0)
 let release=
    trial===1 ? 1-rise(t,.235,.7) :
    trial===2 ? 1-rise(t,.18,.7) :
                1-rise(t,.165,.62)
 let band=1-rise(t,.103,.35)
 for(let c=0;c<ch;c++){
 let j=p+2*(i*ch+c),v=f.readInt16LE(j)/32768
 let edge=
    trial===1 ? ch===1?b*.8:b+(c?1:-1)*(sideFX[i]+.18*(impulse[i-2063]||0)) :
    trial===2 ? ch===1?b*.83:b*.88+(c?1:-1)*(sideFX[i]+.18*(impulse[i-2063]||0)) :
                ch===1?b*.84:b*.82+(c?1:-1)*(sideFX[i]+.13*(impulse[i-2063]||0))
 let mix=
    trial===1 ? v*(1-.1*band)+edge :
    trial===2 ? v*(1-.07*band)+edge :
                v*(1-.07*band)+edge
 let out=
    trial===1 ? .82*Math.tanh(mix*1.64) :
    trial===2 ? .808*Math.tanh(mix*1.65) :
                .84*Math.tanh(mix*(ch===1?1.61:1.39))
 let y=
    trial===1 ? v+release*(out-v) :
    trial===2 ? v+release*(out-v) :
                v+rise(t,0,.0012)*release*(out-v)
 o.writeInt16LE(Math.round(y*32768),j)
 }
 }
 if(!o.subarray(p+N*2*ch).equals(f.subarray(p+N*2*ch)))throw Error('tail')
 fs.writeFileSync(D+name+'-T'+trial+'.wav',o)
 if(trial===3) fs.writeFileSync('Blast_'+name+'_impact.wav',o)
}
}
