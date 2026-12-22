// Explosion. Orthographic volume renderer, coordinates in plume space.
// No images, colour tables or motion tracks read from disk.
using System;
using System.IO;
using System.Threading.Tasks;
using System.Numerics;
using static System.MathF;

public static class Explosion {
 static readonly float[] table=new float[128*128*128];
 static readonly Vector3[] fire=Colours(0x37080a,0x530807,0x790605,0xa21304,0xc92503,0xf44702,0xff6c03,0xff9404,0xffbf09,0xffe818,0xfff64a,0xfffd91,0xfffed0,0xfffdf2);
 static readonly Vector3[] ash=Colours(0x302731,0x48383a,0x655048,0x896c59,0xb48f6d,0xe7c793);
 static Vector3[] Colours(params int[] a) => Array.ConvertAll(a,x=>new Vector3(x>>16,(x>>8)&255,x&255));
 static Explosion(){
   var r=new Random(312715);
   for(int i=0;i<table.Length;i++)table[i]=(float)(2*r.NextDouble()-1);
 }
 static float L(float a,float b,float t)=>a+(b-a)*t;
 static float Sat(float t)=>Min(1,Max(0,t));
 static float S(float t)=>t*t*(3-2*t);
 static float F(float a,float b,float t)=>S(Sat((t-a)/(b-a)));
 static float P(float x)=>x*x;
 static float N(float x,float y,float z){
   float a=Floor(x),b=Floor(y),c=Floor(z);
   float u=S(x-a),v=S(y-b),w=S(z-c);
   int i=(int)a&127,j=((int)b&127)<<7,k=((int)c&127)<<14;
   int ii=(i+1)&127,jj=(j+128)&16256,kk=(k+16384)&2080768;
   var d=table;
   return L(L(L(d[k+j+i],d[k+j+ii],u),L(d[k+jj+i],d[k+jj+ii],u),v),
            L(L(d[kk+j+i],d[kk+j+ii],u),L(d[kk+jj+i],d[kk+jj+ii],u),v),w);
 }
 static float Fractal(float x,float y,float z){
   float q=N(x,y,z);
   float b=N(y*2.13f+21,z*2.13f+5,x*2.13f+q);
   float c=N(z*4.4f+b,x*4.4f+17,y*4.4f);
   return q+.54f*b+.265f*c+.14f*N(x*9.1f,y*9.1f+c,z*9.1f+31)+.068f*N(y*19,z*19,x*19);
 }
 static Vector3 Ramp(Vector3[] map,float a){
   float x=Sat(a)*(map.Length-1);
   int i=Math.Min(map.Length-2,(int)x);
   // Short plateaus keep distinct colour masses on lit billows.
   return Vector3.Lerp(map[i],map[i+1],L(x-i,F(.24f,.76f,x-i),.76f));
 }
 struct Layer {
   public Vector3 rgb;
   public float alpha;
   public void Add(Vector3 c,float a){
     float w=Sat(a)*(1-alpha); rgb+=c*w;alpha+=w;
   }
 }
 sealed class Plume {
   float t,cy,rx,ry,dx,drift,fade,shock;
   readonly bool refined;
   public Plume(float time,bool refined){
     this.refined=refined;
     t=time;
     // Piecewise acceleration of the fireball, then broadening at the top.
     float lift=Min(t,7.65f);
     cy=166-22*lift+1.52f*P(Max(0,lift-2.6f))+1.3f*P(Max(0,lift-4.2f))
       +2.4f*F(3.2f,6,t)*F(11,7,t)+8.25f*F(6.8f,11.8f,t)+22*F(9,30,t)+7*F(24,32,t)+2.3f*F(29,33,t)-9.5f*F(33.5f,35.9f,t);
     rx=45+6*F(0,4,t)+31*F(3.6f,9.15f,t)+11*F(8,15,t)-8*F(17,29,t)+2.8f*F(21,27,t)*F(32,28,t);
     ry=43+9.4f*F(3,10,t)+2.1f*F(8,14,t)+3.5f*F(17,29,t)+6.4f*F(29,35,t);
     drift=t*.095f;dx=1+.94f*Sin(t*.84f)+3.27f*F(21,31,t);
     fade=F(35.22f,39.53f,t);
     shock=1-Exp(-Max(0,t-1)*.194f);
   }
   // The velocity and temperature curves are fitted to regional motion and
   // brightness over time. No reference frames enter the renderer.
   // The camera sees two branches of the roll. Use horizontal half-width,
   // depth below the crown (in units of the visible neck height), and depth
   // into the surface for the material chart. The dividing curve rises out
   // towards the shoulders. Velocities here are per original 50 ms interval.
   static Vector2 Flow(float x,float v,float s){
     float u=Abs(x);
     float young=F(12,6,s), late=F(19,26,s), surge=F(27,34,s);
     float overturn=F(20,23,s)*F(28,24.5f,s);
     float split=.521f-.227f*u+.053f*late+.107f*young-.155f*F(26,31.5f,s)-.068f*overturn+.021f*Sin(7*x+.28f*s)+.009f*Sin(21*x-.7f*s);
     float a=v-split, b=v-.376f;
     float r=Sqrt(P(x)+P(b*1.38f)+.019f);
     float edge=F(.52f,.98f,u), low=F(.55f,.95f,v);
     float side=(5.57f+3.67f*young+1.76f*late+1.08f*overturn+.97f*F(23,27,s)*F(30,28,s)+.48f*Sin(1.33f*s-2.15f)+.88f*F(14,17,s)*F(19.5f,17,s))*x/r;
     side*=1-.34f*edge-.40f*low+.09f*Sin(13*v+.48f*s+4*x);
     float liftRate=7.19f+1.16f*F(11,13,s)*F(16.5f,14,s)-1.24f*F(17,19,s)*F(22,20,s);
     liftRate+=1.17f*F(8,10,s)*F(13.5f,11,s)+2.05f*F(21,23,s)*F(30,28,s);
     float up=liftRate/(1+P(u*2.35f))*(.74f+.26f*F(.08f,.25f,v));
     float down=(5.49f-1.37f*young+1.15f*Sin(.91f*s-3.76f)-1.94f*late+1.03f*overturn+.19f*F(11,13,s)*F(16,13,s))*(1-.51f*edge-.14f*low*edge-.24f*F(.4f,.7f,u));
     float vertical=L(-up,down,F(-.153f,.137f+.193f*u,a));
     vertical+=edge*(1.27f-1.72f*F(.5f,.8f,v));
     vertical+=.35f*Sin(12*x+4*v-.53f*s)-.69f*Sin(3.05f*x)*F(.09f,.46f,u)+(.85f-2.43f*F(13.6f,15.4f,s)*F(16.9f,15.4f,s))*F(.41f,.62f,u)*F(.28f,.72f,v);
     // The inlet advances over the cooler front, splitting higher in the image
     // before rolling down the face again. Keep some lateral speed at the lip.
     float advance=F(26,31.5f,s);
     vertical+=F(20,23,s)*F(27,24,s)*F(.36f,.66f,v)*.56f;
     vertical+=advance*(1.57f*F(.29f,.58f,v)+1.08f*F(.23f,.4f,v))*(1-.93f*edge);
     float catchUp=F(30.4f,32.6f,s)*F(35.6f,34.7f,s);
     vertical-=advance*F(.3f,.49f,v)*(1.79f-.35f*F(.29f,.54f,u)-.63f*catchUp*F(.55f,.3f,u));
     vertical-=advance*F(.36f,.66f,u)*1.98f;
     vertical+=.53f*F(20,23,s)*F(27,24,s)*F(.26f,.48f,v);
     return new Vector2(side*(1+.151f*advance)/93,vertical*(1-.72f*surge*F(.49f,.22f,v))/92);
   }
   Vector2 Trace(float x,float v,float dt){
     Vector2 p=new Vector2(x,v);
     const int steps=4;
     float h=dt/steps;
     float axial=F(.32f,.02f,Abs(v-.5f)+.33f*Abs(x));
     for(int i=0;i<steps;i++){
       float s=t+i*h;
       Vector2 mid=p+(.5f*h)*Flow(p.X,p.Y,s);
       p+=h*Flow(mid.X,mid.Y,s+.5f*h);
       // Avoid projecting the inlet onto a singular point.
       if(i>0)p=Vector2.Lerp(p,new Vector2(x,v)+Flow(x,v,t)*((i+1)*h*.4f),.18f*axial);
     }
     return p;
   }
   // Overlapping time charts limit the stretch of a material filament near
   // the inlet. The weight and its derivative vanish at both handovers.
   struct Field {
     public float a,b,depth,speed;
     public Field(Vector2 p,float seed,float dt){
       a=p.X*6.25f+seed*23.17f;
       b=p.Y*6.1f+seed*9.31f;
       depth=seed*17.37f;
       speed=dt*.33f;
     }
     public Vector3 Sample(float shell){
       float z=depth+shell*3.1f+speed*shell;
       float l=N(a*.69f+9,b*.69f,z-14);
       float h=N(a*1.36f+.44f*l,b*1.36f-.17f*l,z*1.44f);
       float f=N(a*2.81f+.51f*h,b*2.81f+.44f*l,z*2.8f);
       float q=N(a*5.8f+f*.4f,b*5.8f+h*.65f,z*4.6f+15);
       float d=N(a*12.1f+.6f*q,b*12.1f+.63f*f,z*7.8f);
       float m=N(a*24.3f+.33f*d,b*24.3f+.5f*q,z*12.7f);
       float grain=.37f*q+.197f*d+.124f*m;
       return new Vector3(.85f*l+.96f*h+.61f*f+grain,
         .67f*l+.63f*h-.48f*f+.42f*grain,h-.71f*f+.68f*q+.54f*d);
     }
   }
   static readonly Vector3[] fallout=Colours(0x402e28,0x5a3a31,0x864e36,0x9c6956,0xd08c7c,0xffc49e);
   static readonly Vector3[] embers=Colours(0x470000,0x6d0100,0x8b0401,0xa91301,0xc12400,0xdc3a00,
     0xed5102,0xfb6b03,0xff8b05,0xffac04,0xffca01,0xffe214,0xfff542,0xfffd97,0xfffede);
   static Vector3 Heat(float light){
     float q=Sat((light-28)/224)*14;
     int i=Math.Min(13,(int)q);
     float w=q-i;
     return Vector3.Lerp(embers[i],embers[i+1],L(w,F(.30f,.70f,w),.8f));
   }
   // A hand-tuned ramp in perceived brightness. Most of each band stays
   // nearly flat. Fade only at a band boundary to avoid per-frame popping.
   static readonly Vector3[] bands=Colours(0x4c0100,0x6e0100,0x920500,0xb62500,0xd43100,
      0xda4802,0xf94e00,0xff7100,0xff8e00,0xffab00,0xffca04,0xffeb0d,0xfff54f,0xffffbd);
   static float YLight(Vector3 c)=>.4f*c.X+.5f*c.Y+.1f*c.Z;
   static Vector3 Blocks(float l){
     int i=0;
     while(i<bands.Length-2 && l>YLight(bands[i+1]))i++;
     float h=Sat((l-YLight(bands[i]))/(YLight(bands[i+1])-YLight(bands[i])));
     return Vector3.Lerp(bands[i],bands[i+1],F(.435f,.565f,h));
   }
   void Crown(ref Layer pix,float X,float Y){
     float x=(X-dx)/rx, y=(Y-cy)/ry, u=Abs(x);
     if(u>1.26f||Abs(y)>1.36f)return;
     float v=(y+1)*.592f;
     float shoulder=F(.34f,.94f,u);
     float bloom=F(3,11,t);
     float launch=F(2.5f,4.5f,t)*F(9,5,t);
     // The second upwelling reaches the crown first, then rolls along
     // the shoulders. Shape and heat follow the same moving front.
     float flare=F(28.1f,31.1f,t), roll=F(30,35,t);
     float crestRadius=.36f+.124f*flare+.16f*roll+.254f*F(33.75f,35.30f,t);
     float advanceY=.382f+.065f*flare-.021f*roll;
     float foldY=.193f+.016f*flare+.067f*roll;
     float waveR=Sqrt(P(x/crestRadius)+P((v-advanceY+.024f*roll*u)/foldY));
     float shellRoll=F(26,34,t);
     float bend=.042f*Sin(11*x+.38f*t)+.019f*Cos(23*x-.4f*t);
     float notch=F(2,6,t)*F(15,8,t);
     float splitTop=notch*F(-.22f,-.77f,y)*(.20f*F(.31f,.01f,u)+.125f*F(.42f,.81f,u)-.044f*F(.21f,.04f,Abs(u-.345f)));
     float bow=splitTop-.04f*Sin(6*x+.16f*t)*F(.29f,-.5f,y)+.056f*F(.63f,.023f,u)*F(-.32f,-.87f,y);
     float lobe=.048f*Cos(8*x+.37f*t)*F(.22f,.95f,y)+.088f*F(.72f,.3f,u)*F(.3f,.85f,y)
       -.258f*F(27,35,t)*F(.03f,.43f,x)*F(.9f,.39f,x)*F(.02f,.56f,y)
       +shellRoll*F(.24f,.75f,y)*(.11f*F(-.08f,-.46f,x)*F(-1,-.47f,x)-.068f*F(.35f,.04f,Abs(x-.39f)))
       -.07f*shellRoll*F(.53f,.87f,y);
     float skew=.045f*x*Sin(.23f*t);
     float bottom=F(.21f,.93f,y);
     float qy=(y-skew-bow-lobe+shoulder*bottom*.062f*bloom);
     float roundness=.056f*bloom*F(0,.37f,qy)+.13f*F(.61f,1,u);
     float radial=Sqrt(x*x+qy*qy*(1-roundness*x*x));
     if(radial>1.28f)return;
     const float span=3.5f;
     float k=(t+2.1f)/span,seed=Floor(k+.5f);
     float dt=(seed-k)*span;
     float w=(k-seed)*2.0943951f;
     Field old=new Field(Trace(x,v,dt),seed,dt);
     Field next=new Field(Trace(x,v,dt+span),seed+1,dt+span);
     Field past=new Field(Trace(x,v,dt-span),seed-1,dt-span);
     // Three raised cosines with a constant sum of squared weights.
     float wa=.471405f*(1+Cos(w)),wb=.471405f*(1+Cos(w-2.0943951f)),wc=.471405f*(1+Cos(w+2.0943951f));
     float a=Atan2(qy,x);
     float macro=.017f*Sin(7*a+.157f*t)+.011f*Sin(11*a-.38f*t+.8f)+.014f*Sin(16*a-.11f*t);
     float shell=.982f+macro*(1-.47f*F(14,29,t))+.011f*F(.84f,1,u)*bloom+.027f*F(-.21f,-.70f,y)*F(.15f,.56f,u)
       -.012f*F(21,25,t)*F(29,24,t)*shoulder+.018f*F(18,20,t)*F(24,21,t)*shoulder;
     shell+=shellRoll*F(.1f,-.55f,y)*(-.096f*F(.4f,.92f,u)+.045f*F(.49f,.04f,u)+.017f*Cos(13*x-3*roll))
         +.016f*roll*F(.38f,.8f,y)*F(.40f,.14f,u)
        +.023f*F(20,29,t)*F(.72f,1,u)*F(.63f,.3f,y)
        +.039f*F(22,28,t)*F(.53f,.86f,u)*F(.0f,.52f,y)
        -.012f*F(18,27,t)*F(.8f,1,u);
     if(fade>0){
       // Open holes in the cooling shell. The upper, thinner gas clears first.
       float breakup=Fractal(x*5,y*4+drift,t*.16f);
       float lace=Fractal(19*x+drift,18*y,1.3f+.17f*t);
       float tail=F(36.3f,38.35f,t);
       float erosion=.51f*breakup+.49f*lace+.098f-.078f*F(37,38,t)+(.09f+.44f*tail)*y;
       shell-=fade*(.026f+(.93f+.22f*tail+.076f*F(36,37,t)*F(38,37,t))*F(.26f,-.36f,erosion));
     }
     float baseLight=253-52*F(1.5f,4.15f,t)-58*F(3.42f,6.4f,t)-57*F(5,10.6f,t)
       -32*F(10,21,t)-26*F(20,31,t)-30*launch-7*F(5,7,t)*F(10,8,t)+11*F(10,16,t)*F(22,18,t)+2*F(4,6,t)*F(11,8.3f,t)-6*F(2,3,t)*F(5,3,t);
     // The inlet contributes to the first front until t=23.7.
     float yHot=F(.74f,.29f,v);
     float inlet=F(.47f,.06f,u)*F(.71f,.48f,v)*F(.11f,.36f,v);
     float late=F(16,30,t);
     float front=F(.5f,.88f,v);
     float lip=F(.53f,1,u)*F(.13f,.56f,v);
     float hot=F(10,19,t)*(18*inlet+7*yHot)
       +late*(15*inlet+27*yHot)
       +14*late*yHot*F(.71f,.41f,u)*F(.1f,.3f,u)
       -20*late*yHot*F(.35f,.76f,u);
     float neck=F(.66f,1.08f,v)*F(.81f,.4f,u);
     float atNeck=F(.725f,.36f,u)*F(.68f,1,v)*F(31,23,t);
     // Cooling annulus between the rising core and the outer, lit fringe.
     float annulus=F(.22f,.47f,u)*F(.84f,.61f,u)*F(.2f,.55f,v)*F(1.09f,.78f,v);
     float turn=F(6,11,t)*F(28,21,t);
     float middle=F(.55f,.78f,v)*F(1.17f,.88f,v);
     float axis=F(.31f,.08f,u);
     float surge=F(.2f,.38f,v)*F(.58f,.47f,v)*axis;
     float bridge=F(.49f,.32f,u)*F(.88f,1.18f,v)*F(28,19,t);
     float tongue=F(13,19,t)*F(33,29,t);
     hot+=turn*(10*surge-14*annulus-8*middle*axis)+8*bridge+2*tongue*surge
       +7*F(6,9,t)*F(14,11,t)*(1-axis)+4*F(9,13,t)*F(20,16,t)*middle
       -6*F(4,6,t)*F(10,8,t)*F(.5f,.1f,v);
     float early=F(3.2f,9,t)*F(23,11,t);
     hot+=9*F(22,27,t)*F(32,27,t)*F(.75f,.56f,v)*F(.88f,.51f,u)
         -7*F(23,29,t)*F(.39f,.78f,u)*yHot;
     float skinLift=F(.34f,.04f,v);
     float jet=F(.58f,.08f,u)*F(.08f,.32f,v)*F(.73f,.48f,v);
     float heel=F(.64f,.98f,v);
     float taper=F(.38f,.77f,u);
     float coreLight=baseLight+hot+11*F(.4f,.05f,v)+F(3,7,t)*(early*(-7*F(.15f,.43f,u)*F(.7f,.5f,u)
         +10*front)+7*neck*(1-late)+lip*6);
     coreLight+=turn*(-8*axis+5*F(.24f,.47f,u))*F(.08f,.48f,v);
     float trench=F(.21f,.43f,u)*F(.85f,.55f,u);
     float dark=42-12*F(23,29,t)+4*roll+3*(1-taper);
     float lid=F(.65f,.08f,v)*(21+6*trench);
     float feed=F(19,26,t)*F(32,28.5f,t);
     float heatFloor=dark+lid+jet*feed*19+6*F(.77f,.52f,v)*(1-roll);
     // The hottest part cools after reaching the rim. The return on the
     // front face travels lower than the tongues visible on either side.
     float liftHeat=106-3*flare-14*roll+3*F(33.8f,35,t);
     float baseContrast=F(3,6,t)*(1-.86f*F(64,31,coreLight))*(1-.33f*turn*middle-.17f*turn*annulus)
           *(1-.17f*F(4,8,t)*F(17,14,t))*(1-.18f*F(4,6,t)*F(11,8,t));
     float transition=F(20.4f,23.7f,t);
     float chimney=F(.39f,.14f,u)*F(.49f,.26f,v)*F(6,11,t);
     float warmTop=F(29,35,t)*F(.27f,.025f,v);
     float broad=F(.29f,.49f,u)*F(.92f,.62f,u);
     float surgeRim=F(28,31.5f,t)*F(.65f,.22f,v);
     float quiet=F(20,22,t)*F(27,24,t);
     float torch=F(3,7,t)*F(12,8,t);
     coreLight+=torch*(14*F(.35f,.69f,v)+6*F(.16f,.46f,u)-7*axis)
           +6*turn*F(.33f,.07f,v)*axis;
     float lateTop=F(.42f,.025f,v);
     float coolingLight=L(70,93,F(29,35,t))-15*taper;
     float pooling=F(18,23,t)*F(32,28,t);
     coreLight+=pooling*(10*jet-11*F(.12f,.36f,u))+turn*(7*axis-4*F(.4f,.7f,u))*F(.22f,.56f,v);
     float capFloor=F(.52f,.79f,v)*F(24,30,t);
     float settle=F(34.9f,36.25f,t);
     // Different folds cool at different times, but the last ash still clears on cue.
     float localTime=t;
     if(refined && t>32){
       float hotPocket=.64f*N(X*.056f,Y*.068f,drift)+.36f*N(X*.12f,Y*.135f,drift);
       localTime+=F(32,34,t)*F(38,36,t)*(-.16f+.52f*v-.88f*hotPocket);
     }
     float coolAsh=refined?F(34.84f,37.72f,localTime):F(35.4f,37.1f,t);
     // Ray march from the near surface. Shell depth is measured relative
     // to the moving ellipsoid, keeping fine ash and hot folds in register.
     float near=Sqrt(Max(.001f,P(shell+.198f)-P(radial)));
     float far=Min(near,1.29f);
     for(float z=far;z>=-far && pix.alpha<.996f;z-=.041f){
       float d=Sqrt(radial*radial+z*z);
       float depth=shell-d;
       if(depth<-.148f)continue;
       Vector3 noise=wa*old.Sample(depth)+wb*next.Sample(depth)+wc*past.Sample(depth);
       float thick=depth+(.023f-.013f*late)*noise.Y+.005f*noise.Z;
       if(thick<-.133f)continue;
       float density=F(-.043f,.064f+.19f*F(.44f,.99f,atNeck),thick)*(.93f-.62f*coolAsh)*(1-F(37.4f,39,t));
       float fray=F(-.134f,-.022f,thick+.024f*noise.Z)*F(-.25f,.59f,noise.Y-.3f*noise.Z);
       density+=.012f*fray*F(.88f,.985f,radial)*(1-settle);
       if(density<.0001f)continue;
       float rim=F(.72f,1.03f,radial-.034f*noise.Y-.031f*noise.Z);
       float warp=.214f*noise.Y+.147f*noise.Z+1.39f*bend;
       // Let the lobes overtake each other as the front turns down.
       float lipShift=F(.29f,.59f,v)*(.187f*noise.Z-.115f*noise.X+.091f*Sin(21*x+.58f*t));
       float ring=waveR+warp+lipShift;
       float swell=F(1.5f,.5f,ring);
       float crest=Exp(-P(3.3f*(ring-.83f)));
       float returnFlow=F(.65f,.27f,u)*F(.27f,.54f,v)*F(.83f,.54f,v)*roll;
       float lateHeat=L(heatFloor,liftHeat-.9f*late,swell)
         +crest*(3+3*roll)+7*returnFlow;
       lateHeat=L(lateHeat,coolingLight,lateTop);
       lateHeat+=10*F(.44f,.05f,v)*F(.82f,.53f,u)+10*taper*roll*F(.68f,.42f,v)+7*pooling*jet-7*roll*axis;
       lateHeat-=capFloor*(1-heel)*3;
       float grad=L(coreLight+rim*(32+22*early-33*late)*(1-atNeck),lateHeat,transition);
       grad+=transition*(broad*(10*surgeRim-14*quiet)+warmTop*(9+8*broad)-7*roll*axis*F(.19f,.46f,v))+3*skinLift;
       float contrast=L((1.17f-.059f*turn)*baseContrast*(1-.19f*rim), .23f+.32f*swell+.26f*crest+.36f*skinLift+.29f*F(.68f,.5f,v)+.06f*broad*surgeRim,transition);
       float n=noise.X+.12f*noise.Z;
       float relief=L(n,2.0f*F(-.87f,.87f,n)-1,.20f);
       float shadows=F(.2f,.51f,u)*F(1,.57f,u)*F(.16f,.48f,v);
       grad+=transition*(4*F(23,26,t)*F(34,30,t)*F(.62f,.29f,v)*axis+6*shadows-5*F(.63f,.86f,v)-7*taper);
       grad+=F(6,9,t)*F(15,10,t)*(-9+15*F(.35f,.75f,v))+2*F(10,15,t)*F(23,21,t);
       float dead=F(.64f,.85f,v)*F(23,30,t);
       grad+=-3*F(9,12,t)*F(22,17,t)+7*pooling*F(.1f,.47f,v)*F(.9f,.6f,v)*(1-taper);
       grad+=3.5f*F(22.5f,25,t)*F(27,25,t)*broad-6*F(26,30,t)*F(34,31,t)*broad-3*transition*F(.48f,.25f,v);
       grad=L(grad,31+9*roll+3*noise.Y,.57f*dead);
       float light=grad+(1.8f+27*contrast)*relief;
       float tongueHeat=baseLight+hot+21+10*torch+33*noise.X+3*noise.Z;
       light=L(light,tongueHeat,chimney*(1-transition)*.71f);
       light+=chimney*transition*(5*noise.X+2*noise.Z);
       // Local rolling ridges break the lower contour of the second burst.
       light+=transition*(crest*(5*noise.Z-3*noise.Y)+3.7f*shadows+1.65f-2.15f*quiet+4*F(.29f,.1f,v)-3.7f*F(25,27,t)*F(30,28,t)-1.2f*roll*F(35,33,t));
       light+=F(5,8,t)*F(11.5f,9,t)*(-9+5*noise.X+noise.Z)+5*F(5,6,t)*F(7,6,t);
       light-=2.7f*F(12,14,t)*F(17,15,t);
       float scatter=(.5f*noise.Z+noise.Y)*F(.08f,.36f,v);
       light+=scatter*(1+5*F(5,9,t)*F(16,11,t));
       light=L(light,30+6*roll+2*noise.Z,.56f*dead*F(.51f,.85f,v));
       light=L(light,Min(121,light),transition*.93f);
       // The cooled outer optical depth is measured in pixels. A thinner
       // illuminated underlayer separates the ember bands from the grey.
       float width=1/Sqrt(P(x/rx)+P(qy/ry)+.000001f);
       float inside=(shell-radial+.021f*noise.Y+.007f*noise.Z)*width;
       float mist=F(.28f,.08f,v);
       float cooling=F(13,28,t);
       float ashW=11.4f+.96f*launch-6.4f*cooling+.81f*noise.X+1.39f*noise.Y;
       ashW-=2.5f*chimney*(1-transition);
       float veil=F(ashW+2.7f,-1.3f,inside+1.01f*noise.Z);
       float under=F(ashW+10,ashW-1.7f,inside+.91f*noise.Y);
       float flank=F(.11f,.42f,v);
       float fall=F(14,25,t);
       float fold=F(.44f,.09f,Abs(x-.39f))*F(.46f,.72f,y)*shellRoll;
       float ashLight=.716f-.17f*fall+.075f*noise.Y+.078f*noise.Z;
       ashLight+=flank*(.057f-.44f*cooling)+mist*(.12f*fall+.13f*roll);
       float soot=Sat(F(.5f,4,t)*(.76f*veil+.228f*under)*(1-.125f*cooling)*(1-atNeck)+coolAsh+.21f*settle+fold*.19f*under);
       Vector3 grey=Ramp(fallout,ashLight);
       grey+=new Vector3(7,-4,-10)*F(7,13,t)*F(19,15,t)+new Vector3(14,0,2)*F(17,21,t)*F(27,24,t);
       grey+=new Vector3(-5,9,0)*flank*cooling+new Vector3(9,3,0)*flank*F(11,15,t)*F(21,18,t)+new Vector3(29,10,2)*flank*F(16,20,t)*F(28,24,t);
       grey+=new Vector3(-2,7,-9)*mist*cooling+new Vector3(9,9,6)*warmTop;
       Vector3 transmitted=Vector3.Lerp(Heat(light),Heat(light+15+10*early),.62f*under*(1-cooling)*(1-atNeck));
       Vector3 color=Vector3.Lerp(transmitted,grey,soot);
       float reflected=F(.93f,1.04f,v)*F(.77f,.4f,u)*F(7,11,t)*F(22,19,t);
       color+=new Vector3(5,8,3)*reflected;
       if(localTime>35){
         // Grey ash replaces the reflected orange once the heat front is spent.
         float cold=F(35,37.13f,localTime);
         float clear=F(37,38,t);
         float grain=18*noise.X+12*noise.Z+9*noise.Y;
         Vector3 dust=Vector3.Lerp(new Vector3(112,89,86),new Vector3(110,101,101),clear);
         dust+=new Vector3(grain*(1-.51f*clear));
         color+=new Vector3(1,.57f,.29f)*(11-18*v)*F(35,36,t)*F(37,36,t);
         color=Vector3.Lerp(color,dust,cold*(.46f+.54f*F(36,37.4f,t)));
       }
       if(refined && t<3.4f){
         // Short yellow fissures against the white core, strongest at the perimeter.
         float seam=F(.45f,.93f,.65f*noise.X+.46f*noise.Z+.37f*u);
         color=Vector3.Lerp(color,new Vector3(255,219,68),seam*.69f*F(3.4f,1.1f,t));
       }
       pix.Add(color,density);
     }
   }
   // Cooling moves up the column. The bottom boils away later, faster
   // than the colour change. Keep the last dense parcels bright.
   void Stem(ref Layer pix,float X,float Y){
     if(t<.7f||t>=36||Abs(X)>80||pix.alpha>=.994f)return;
     float cool=F(14,20.5f,t)*F(116,137,Y);
     // In projected pixels, the stem retracts in two stages before the final lift.
     float root=200-15*F(19,27,t)-13.3f*F(26,32,t)+2.3f*F(28,30,t)*F(31.5f,30,t)
       -9.8f*F(31,33.55f,t)-20.7f*F(33.32f,36,t)+.61f*F(31.35f,32.4f,t)*F(34,32.4f,t)-.8f*F(29,31,t)*F(32,31,t);
     float bottom=L(199-42*F(17,34,t),root,cool);
     float h=(Y-cy)/(bottom-cy);
     if(h<0||h>1.2f)return;
     float buckle=N(X*.04f,Y*.038f,4+drift)*6+X*.11f;
     float q=Cos((Y-151+buckle)*.133f+drift*1.53f);
     float collar=F(3,9,t)*F(27,18,t)*Exp(-P((Y-156+buckle+13*Sin(drift*1.6f))/12));
     float width=(38+1.1f*q+8*F(.83f,.22f,h)+1.5f*F(.79f,1,h)+3.3f*collar)*(1-.31f*F(13,34,t));
     width+=cool*(-1.1f+5*F(.98f,.62f,h)-3.8f*F(22,28,t)*F(31,28,t)+2*F(28,31,t)-4*F(32.4f,35,t));
     // A rolling bright collar above a narrower, darker return flow.
     float curl=0,waist=0;
     if(refined){
       float strength=F(3,8,t)*F(31,21,t);
       float ridge=155-1.32f*(t-13)+.48f*buckle+.17f*X-4.7f*P(X/40)+2.4f*Sin(.57f*t);
       curl=strength*Exp(-P((Y-ridge)/7.2f));
       waist=strength*Exp(-P((Y-ridge-12)/8.8f));
       width+=1.65f*curl-5.2f*waist+2.5f*strength*F(175,194,Y);
     }
     float x=(X-dx*(1-h)-2.8f*Sin(6*h+drift)+2.9f*F(28,32,t))/width;
     float y=Y*.065f+t*.216f;
     float noiseEdge=N(X*.35f,Y*.39f,t*.19f);
     float rim=F(.5f,.99f,Abs(x));
     float split=F(25,32,t);
     // Two rounded lobes pull into the neck at slightly different times.
     float foot=x-.06f*Sin(.65f*t);
     float scallop=Max(1.15f-14*P(foot+.34f),3.95f-17*P(foot-.41f));
     scallop+=1.1f*N(x*4.1f,t*.19f,2)+2.8f*F(.47f,.02f,Abs(x-.38f))*F(31,32,t)*F(35,32,t);
     float edge=bottom-Y-2.1f*F(30,32,t)+split*(scallop-3.8f*P(x)-4.2f*P(P(x))+1.7f*x);
     float tail=F(32.8f,35.6f,t);
     // Follow the receding hot band in local space as ash cools below it.
     float height=Y+.72f*buckle+9*rim-177.6f+2.4f*(t-21)+4*F(24,17,t);
     float reflection=F(.22f,.84f,Abs(x))*F(181,160,Y);
     float join=F(21,26,t)*F(32,28,t)*F(172,140,Y);
     float wave=F(-23,6,height),ashMix=F(3,21,height);
     float sparks=N(X*1.34f,Y*1.17f+.57f*t,drift);
     for(float z=1.23f;z>-1.23f&&pix.alpha<.994f;z-=.059f){
       float r=Sqrt(x*x+z*z);
       if(r>1.4f)continue;
       float n=Fractal(3.2f*x+21,y+.57f*r,z*3.2f+15+.12f*t);
       float pocket=Fractal(5*x,y*1.64f,5*z);
       float density=F(-.14f,.19f,.976f-r+.165f*n+.086f*pocket)*F(1.11f,.88f,h+.102f*n+.052f*pocket)*F(.45f,-.64f,-n*.68f-.32f);
       float cloud=F(-.096f,.125f,.932f-r+.11f*n+.065f*pocket-.145f*tail)
         *F(-1.5f,3.1f,edge+2.6f*n+1.4f*pocket+1.6f*noiseEdge)*F(.9f,.16f,tail-.51f*n-.29f*pocket-.28f);
       density=L(density,cloud,cool);
       // Occlude the low coals where the blast fan has swept the floor clear.
       density*=1-F(2,4,t)*F(21,17,t)*F(192,203,Y+3*F(8,4,t)+1.7f*pocket+1.3f*n);
       if(density<.005f)continue;
       float heat=1.001f-.406f*F(1,11,t)-.162f*F(10,27,t)-.135f*n+
         .112f*pocket+.063f*q-.13f*Abs(x)+.057f*collar-.042f*F(.7f,1,h)+.20f*F(13,26,t)*F(.69f,1,h)-.106f*F(4,10,t)*Exp(-P((Y-174+buckle*.63f)/8))*F(26,16,t)-.085f*F(.49f,.1f,h)-.084f*F(2,6,t)*F(14,9,t)
         +.05f*F(.5f,.69f,h)*F(.91f,.76f,h)*F(8,13,t)*F(24,19,t);
       float neckLight=F(1.26f,.86f,(Y-cy)/ry)*F(1,4,t)*F(28,18,t);
       heat+=.061f*curl-.132f*waist-.044f*neckLight;
       float soot=Sat(.47f*F(.69f,1.17f,Abs(x))*F(1,10,t)+F(17,32,t)*.60f);
       Vector3 hot=Vector3.Lerp(Ramp(fire,heat),Ramp(ash,.57f+n*.19f),soot);
       if(cool>0){
         float fleck=F(.436f,.68f,sparks+.29f*pocket-.045f*n+.13f*noiseEdge)*wave*F(33.12f,31.1f,t)*F(20,6,height)*(.57f+.4f*rim+.08f*x);
         float shade=(.82f*pocket-.76f*n+.45f*q+.24f*noiseEdge)*L(27,15,wave);
         Vector3 warm=Vector3.Lerp(new Vector3(226,109,3),new Vector3(251,191,124),wave);
         warm=Vector3.Lerp(warm,new Vector3(179,161,140),ashMix);
         float dust=Sat((.22f-.16f*join)*rim+.06f*F(26,32,t)+.11f*F(-7,-21,height)*F(21,29,t)+.34f*tail);
         warm=Vector3.Lerp(warm,new Vector3(131,109,94),dust);
         warm+=new Vector3(1,.97f,.67f)*shade+new Vector3(49,88,107)*fleck;
         warm+=new Vector3(2,21,5)*F(16,22,t)*F(31,26,t)*F(.2f,.83f,Abs(x));
         warm-=new Vector3(3,5,1)*F(17,23,t)*F(30,25,t);
         warm+=new Vector3(5,5,9)*F(24,27,t)*F(30,28,t)-new Vector3(6,3,3)*F(28.8f,32,t);
         warm-=new Vector3(24,12,5)*F(31,34,t)*F(165,149,Y);
         warm+=new Vector3(1,9,21)*F(30,33,t)*F(164,148,Y);
         warm+=join*(new Vector3(48,54,31)*reflection-new Vector3(18,22,16));
         warm+=new Vector3(7,10,6)*F(19,22,t)*F(27,24,t);
         warm+=new Vector3(11,-6,-4)*F(28,31,t)*F(35,33,t)*F(14,4,edge);
         warm+=new Vector3(1,5,5)*F(29,32,t)*F(.2f,.76f,Abs(x));
         warm-=new Vector3(13,0,-7)*F(31.5f,34,t);
         warm+=new Vector3(0,8,5)*F(28,30,t)*F(32,31,t);
         float roll=F(28,32,t);
         warm+=new Vector3(17,20,16)*roll*noiseEdge;
         warm+=new Vector3(5,2,-7)*roll*F(34,32,t)*F(.88f,.31f,Abs(x));
         warm+=new Vector3(1,3,8)*roll*F(34,32,t);
         warm+=new Vector3(3,4,3)*F(32,34,t)*F(165,153,Y);
         warm+=new Vector3(1,4,4)*F(33.5f,34,t);
         warm+=new Vector3(12,7,6)*F(25,30,t)*(F(-.25f,.65f,shade/20)-.5f);
         warm+=new Vector3(12,28,8)*curl-new Vector3(24,31,10)*waist;
         hot=Vector3.Lerp(hot,warm,cool);
       }
       pix.Add(hot,.58f*density*(1-F(35,35.9f,t)));
     }
   }
   // A shallow fan of ash rolls across the floor after the shock front.
   // Projection is in plume pixels. Each parcel has a heading, a footprint
   // and an extinction time. Only the softer fringe is translucent.
   readonly struct Parcel {
     public readonly float x,y,c,s,span,thickness,life,cast;
     public Parcel(float x,float y,float degrees,float length,float radius,float end,float warmth){
       this.x=x;this.y=y;
       float angle=degrees*(PI/180);
       c=Cos(angle);s=Sin(angle);
       span=length;thickness=radius;life=end;cast=warmth;
     }
   }
   // Centre at t=32, heading in degrees, two radii, end time and tint.
   // The shared expansion carries the entire fan outward in projection.
   static readonly Parcel[] fan={
     new(-56,219,151,13.1f,9.45f,36.51f,3),new(-36,210,148,12,4.2f,34.1f,6),
     new(-34,202,159,12,3.8f,33.6f,7),new(-71,211,156,17,3.4f,31.7f,-2),
     new(-4,222,95,15,5.75f,34.39f,4),new(0,233,70,10,4,33.5f,1),
     new(9,219,78,15,3.65f,33.9f,11),new(22,210,66,10,5.2f,33.8f,3),
     new(34,213,48,13,3.85f,33.7f,1),new(37,224,39,9,3.72f,34.3f,-5),
     new(52,222,59,12.2f,4.15f,35.97f,-12),new(45,207,39,11,2.8f,32.9f,0),
     new(75,199,16,17.3f,6.7f,33.82f,9),new(53,197,22,13,5.3f,32.1f,-2),
     new(61,187,-2,11,4,31.9f,-2),new(58,162,-29,16,3.9f,34.7f,16),
     new(43,157,-31,14,2.3f,34.52f,19),new(35,176,-26,15,4,31.2f,10),
     new(-102,179,181,13,3.9f,35.6f,-24),new(-78,166,188,10,4.6f,32.7f,-23),
     new(-60,168,201,14,4,32.7f,-12),new(-63,181,196,17,6,31.4f,-13),
     new(-44,192,181,14,6,31,-1),new(-51,201,163,16,7,31.5f,5),
     new(-22,208,123,11,5,30.5f,5),new(17,205,58,14,6,31.7f,10),
     new(26,221,73,13,5,30.7f,3),new(33,193,13,12,7,30,6)
   };
   void AshFan(float X,float Y,ref float density,ref Vector3 colour){
     float blend=F(14,22,t);
     if(blend<=0)return;
     float expand=1+.024f*(t-32);
     float cx=X/expand,cy=(Y-190)/expand+190;
     float curl=Fractal(cx*.108f,cy*.134f,2+.074f*t);
     float grain=N(cx*.49f+curl,cy*.62f,drift);
     float rolling=N(cx*.095f,cy*.104f+.17f*t,11);
     float fleck=.35f*curl+.39f*grain+.14f*rolling;
     float best=-2,cast=0;
     float young=F(32,22,t);
     float spread=1-.135f*F(26,22,t)-.021f*F(29,31,t)*F(32,31,t);
     for(int i=0;i<fan.Length;i++){
       ref readonly Parcel p=ref fan[i];
       float back=p.life-t;
       if(back<-.4f)continue;
       float dx=cx-p.x,dy=cy-p.y;
       if(Abs(dx)>38||Abs(dy)>33)continue;
       float u=(dx*p.c+dy*p.s)/(p.span*(1+.23f*young)*spread);
       float v=(dy*p.c-dx*p.s+1.22f*curl+Sin(3*u+i+.36f*t)*1.18f)/(p.thickness*(1.025f+.087f*young+.008f*F(24,27,t)*F(31,28,t)));
       float wear=1.02f*F(2.6f,-.1f,back)+.89f*F(.54f,-.33f,back);
       float d=.968f-P(u)-P(v)*(1-.32f*u)+fleck-wear;
       if(d>best){best=d;cast=p.cast;}
     }
     float holes=F(.44f,.9f,grain-.52f*rolling-.34f*curl);
     float clumps=F(-.24f,.19f,best-.97f*holes);
     float r=Sqrt(X*X+P((Y-190)*2.15f));
     float loose=F(25,32,t);
     float skin=F(.14f,.42f,rolling+.51f*curl+.2f*grain+.54f-.019f*r-.29f*loose)
       *F(86,45,r)*F(32,24,t);
     float trails=F(.13f,.38f,density)*F(31,21,t);
     float amount=Max(Max(clumps,skin),trails)*F(36.58f,36,t);
     // Dust trapped in the outer wake breaks up into a few drifting patches.
     float wake=0;
     if(t<31&&r>78){
       float ring=Abs(r-99-1.94f*(t-18)+3.5f*curl);
       float plume=N(X*.066f,Y*.097f,t*.061f)+.4f*grain+.13f*curl;
       wake=F(9,2,ring)*F(.51f,.82f,plume+.05f-.028f*(t-20))*F(31,26,t);
       float chip=1-P((X+32)/7)-P((Y-258-1.4f*(t-26))/12)+fleck-.92f*F(26,30,t);
       wake=Max(wake,F(-.12f,.25f,chip)*F(31,28,t));
     }
     float cool=F(29.7f,36.8f,t);
     float light=(15*curl+7*grain+16*rolling+cast)*(1-.42f*cool);
     float yellow=F(-.15f,.83f,rolling-.28f*curl+.11f*grain);
     Vector3 sun=new Vector3(154,136,116)+new Vector3(1,.72f,.34f)*light;
     sun+=new Vector3(18,10,-5)*yellow;
     sun+=new Vector3(79,58,16)*F(.39f,.79f,rolling-.61f*curl+.16f*grain)*F(31,25,t);
     sun+=new Vector3(12,3,0)*F(.4f,.82f,curl)*F(35,27,t);
     sun=Vector3.Lerp(sun,new Vector3(110,102,101)+new Vector3(1,.76f,.49f)*light*.54f,cool);
     sun+=new Vector3(6,5,3)*F(30,33,t)*F(36,33,t);
     sun+=new Vector3(5,5,3)*F(27,23,t)-new Vector3(2,2,3)*F(32,35,t)*F(36,35,t);
     float ember=F(.73f,.04f,Sqrt(P((cx+56)/14)+P((cy-219)/9)));
     float shade=F(.04f,.82f,rolling+.24f*grain);
     sun+=new Vector3(7,-13,-10)*F(26,31,t)*F(36,34,t)*Max(ember,shade);
     sun+=new Vector3(2,5,3)*F(23,28,t)*F(35,33,t)-new Vector3(4,1,1)*F(30,32,t)*F(34,33,t);
     // Group neighbouring tones in the same warm grey as the cooling column.
     float band=(sun.Y-102)/12;
     float step=Floor(band)+F(.29f,.71f,band-Floor(band));
     sun+=new Vector3(14,12,7)*(step-band)*.83f;
     sun=Vector3.Lerp(sun,new Vector3(106,96,96)+new Vector3(11*curl),wake);
     amount=Max(amount,wake);
     colour=Vector3.Lerp(colour,sun,blend);
     density=L(density,amount,blend);
   }
   // Dust is swept into two separate elliptical fronts. Each puff keeps its
   // angular position and expands in world units as the spacing increases.
   static readonly Vector3[] limestone=Colours(0x564341,0x6e5f5b,0x827270,0x928480,0x9a9289,0xa49d94);
   static readonly Vector3[] umber=Colours(0x4d3931,0x745f52,0x887766,0x938574,0x9e9888,0xb8a98a);
   static readonly Vector3[] sand=Colours(0x6c584b,0x937867,0xa49576,0xb4a17a,0xd0a969,0xffc56c,0xffe5ae);
   float Wave(float X,float Y,bool outer,out Vector3 colour){
     colour=Vector3.Zero;
     float dx=X-2.6f,dy=2*(Y-(outer?188.8f+.14f*t:189.55f));
     float rad=Sqrt(dx*dx+dy*dy);
     float radius=outer?136+2.93f*(t-14)-.36f*P(Max(0,12-t))-.84f*P(Max(0,8-t))
                       :88+2.46f*(t-14)-.247f*P(Max(0,10-t))-.18f*P(Max(0,6-t));
     float d=rad-radius;
     if(Abs(d)>19)return 0;
     float c=dx/Max(1,rad),s=dy/Max(1,rad);
     int count=outer?66:43;
     float sector=(Atan2(dy,dx)/(2*PI)+.5f)*count;
     int cell=(int)Floor(sector+.5f);
     float best=-3,noise=0;
     float age=outer?F(6,16,t):F(8,20,t);
     // The fast front thins first. Uneven angular pressure keeps gaps
     // aligned with the same moving debris through the break-up.
     float attrition=outer?
       .53f*F(4,11,t)+.269f*F(11,16,t)+.85f*F(14.5f,17.45f,t)+.236f*F(17,19,t)
         -.072f*F(11,9,t)
       :.246f*F(7,14,t)+.438f*F(13.6f,19.7f,t)+.068f*F(13,10,t)
         +.024f*F(11,14,t)+.22f*F(8,5,t)+.024f*F(16,18,t);
     float strong=Exp(-P(5*(c-.26f)))*F(.25f,.75f,s);
     float forward=F(0,.47f,s), rear=F(.02f,-.43f,s);
     float left=F(-.66f,-.96f,c),east=F(.65f,.94f,c);
     float bias;
     if(outer){
       bias=1.1f*strong-.4f*Exp(-P(8*(c-.86f)))*F(.23f,.44f,s)
         -.68f*Exp(-P(5*(c+.21f)))*forward-.17f*F(.28f,-.17f,c)*F(-.83f,-.39f,c)*forward
         +.22f*F(.82f,.99f,c)-.59f*left*rear
         +rear*(.6f*Exp(-P(7*(c-.73f)))-.35f*Exp(-P(10*(c-.88f))));
     }else{
       bias=.31f*strong+.23f*left+.09f*east+.31f*F(-.75f,-.92f,c)*rear
         -.19f*F(.98f,.79f,s)-(.89f*Exp(-P(7*(c-.51f)))+.6f*Exp(-P(8*(c+.5f)))
         +.57f*Exp(-P(5*(c+.17f)))+.56f*Exp(-P(8*(c+.95f))))*forward;
     }
     float driftN=N(5*c+19,5*s,outer?9:13);
     float swath=outer?7.37f-1.44f*age+.74f*F(7,5,t):8.15f-1.36f*age;
     swath*=1-.37f*F(6,3,t)*F(.29f,.74f,s);
     for(int j=cell-1;j<=cell+1;j++){
       int seed=(j+count)%count+(outer?0:71);
       float size=table[seed],shift=table[seed+152],stretch=table[seed+307],fade=table[seed+463];
       float u=(sector-j+.54f*shift)*(2*PI/count)*radius;
       float v=d+.43f*u*stretch+4.05f*table[seed+607]+1.5f*driftN-.58f;
       if(Abs(v)>13||Abs(u)>17)continue;
       float n=N(.12f*u+seed,.103f*v,drift+seed);
       float b=N(.32f*u+.51f*n,.368f*v+seed,drift*.71f+seed);
       float q=N(.86f*u+seed,.77f*v+.48f*b,drift);
       float w=1.097f-attrition-.151f*F(4,7,t)*F(11,9,t)+.206f*F(7,5,t)+.33f*size+(.22f+.42f*age)*fade+.18f*driftN+bias*age;
       float along=Abs((u+1.26f*b+.61f*n)/(7.62f+3.37f*stretch));
       float across=Abs((v+1.95f*n)/(swath+.88f*shift));
       float value=w-P(along)*(.73f+.27f*along)-P(across)*(.78f+.22f*across)+.22f*n+.36f*b+.38f*q;
       value-=.41f*F(.34f,.83f,-b+.25f*q-.51f*stretch)*age;
       value+=.077f*age;
       if(value>best){best=value;noise=.1f*size+.78f*n+.42f*b+.24f*q+.2f*driftN-.31f*w;}
     }
     if(best<-.25f)return 0;
     float light=(outer?.72f:.695f)+.41f*noise+.1f*F(.74f,.18f,best);
     float shaded=outer?
        F(.85f,1,c)*rear+.84f*F(-.9f,-.99f,c)+.85f*Exp(-P(8*(c-.61f)))*forward+.69f*Exp(-P(8*(c+.7f)))*rear
        : F(.6f,.94f,c)+.9f*Exp(-P(9*(c+.25f)))*forward+.55f*F(-.78f,-.99f,c)*rear;
     light-=.46f*shaded*F(5,11,t)*F(23,17,t);
     colour=Ramp(outer?limestone:umber,light);
     // Dark centres are most visible while the two fronts are close.
     float heat=F(11,5,t);
     float clump=F(.4f,1.26f,best+.69f*noise);
     colour+=new Vector3(12,11,10)*(1-4*clump)*heat;
     colour+=new Vector3(14,12,7)*F(7,5,t);
     if(outer){
       colour+=new Vector3(8,5,-6)*heat+new Vector3(7,4,4)*F(7,11,t);
       colour=Vector3.Lerp(colour,new Vector3(116,104,100)+new Vector3(12*noise),F(15,17.8f,t));
     }else{
       colour+=new Vector3(10,-11,-28)*heat+new Vector3(6,8,14)*F(7,11,t)
              -new Vector3(8,9,5)*F(15,20,t);
     }
     return F(-.134f,.095f,best);
   }
   // Follow the same material through the hand-off from lifted dust
   // to cold ash. Distance is in the plane of the ground, not on screen.
   float DustFlow(float x,float depth,float radius,float scale,float elapsed,out float eddy,out float b,out float grain){
     float travel=elapsed*(1.51f-.009f*elapsed)*F(3,38,radius);
     float c=x/Max(radius,1),s=depth/Max(radius,1);
     float p=(x-c*travel)/scale,q=(depth-s*travel)/scale;
     eddy=Fractal(.067f*p,.081f*q,4+.057f*t);
     b=N(.23f*p+.56f*eddy,.24f*q,drift);
     grain=N(.58f*p,.56f*q+.49f*b,drift);
     return travel;
   }
   // Projected centres at t=14, velocity along the heading and time of
   // emergence. The last two trails rise through the cooling front later.
   static readonly (Parcel puff,float speed,float start)[] ribs={
     (new(-46,190,178,16,4.3f,23,-3),1.54f,10),
     (new(-38,196,164,14,4.2f,24,7),1.57f,10),
     (new(-25,201,148,15,4.1f,26,3),1.72f,10),
     (new(-16,204,145,13,4.1f,26,8),1.9f,10),
     (new(-9,201,131,10,4.8f,26,2),1.55f,10),
     (new(-2,202,107,7,2.4f,23,-7),1.49f,10),
     (new(2,202,98,9,3.3f,27,7),1.89f,10),
     (new(6,203,83,7,2.5f,26,3),1.29f,10),
     (new(13,197,48,15,4.6f,26,2),1.09f,10),
     (new(27,212,47,15,5.4f,24,-9),1.51f,10),
     (new(41,202,28,18,4.4f,24,-6),1.53f,10),
     (new(46,195,16,12,3.2f,26,6),1.64f,10),
     (new(46,188,-5,12,3.6f,26,8),1.52f,10),
     (new(4,189,78,11,3.7f,27,14),1.54f,16),
     (new(10,188,42,10,4.8f,27,12),1.41f,16)
   };
   void DustRibs(float x,float Y,float r,float curl,float b,float grain,ref float fill,ref Vector3 grit){
     float form=F(10,13,t)*F(164,188,Y)*F(88,70,r)*F(26,23.8f,t);
     if(form<=0)return;
     float best=-2,light=0;
     float surge=F(12,16,t)*F(22,17,t);
     for(int i=0;i<ribs.Length;i++){
       ref readonly Parcel rib=ref ribs[i].puff;
       float tx=x-rib.x,ty=Y-rib.y;
       float along=(tx*rib.c+ty*rib.s-(t-14)*ribs[i].speed)/rib.span;
       if(Abs(along)>1.6f)continue;
       float cross=(ty*rib.c-tx*rib.s+1.25f*curl+.95f*b+.89f*Sin(3.5f*along+i))/rib.thickness;
       float width=1-.32f*along+.17f*Sin(along*4.5f+2*i);
       float delayed=ribs[i].start>10?F(ribs[i].start+3,ribs[i].start,t):0;
       float d=1-P(along)-P(cross)*width+.34f*grain+.22f*curl
              -.87f*F(rib.life-3.5f,rib.life,t)-1.86f*delayed;
       if(d>best){
         best=d;
         light=.72f-.55f*P(along-.32f)-.82f*P(cross+.19f*Sin(i))
            +rib.cast*.021f+.21f*curl+.23f*b+.18f*grain-.135f*F(14,18,t)
            +surge*.13f*F(36,13,Abs(x));
       }
     }
     float dust=F(-.18f,.18f,best);
     float heat=F(-.1f,1,light);
     Vector3 tint=Vector3.Lerp(new Vector3(151,131,110),new Vector3(255,209,115),heat);
     tint+=new Vector3(21,18,12)*(b+.72f*grain+.83f*curl);
     tint+=new Vector3(14,27,41)*F(.83f,1.25f,light);
     float raised=form*F(7,22,r);
     grit=Vector3.Lerp(grit,tint,raised*dust);
     fill=Max(fill,dust*form);
     // The outer end cools first. Leave the travelling yellow flecks
     // intact while the fine dust around them turns to brown.
     grit+=new Vector3(-9,-6,5)*form*F(31,63,r)*(1-.79f*heat)
          +new Vector3(9,6,0)*form*F(41,24,r);
   }
   // Rising ash curls across the foot of the stem. The middle is hot and
   // the streaks cool to ochre as the front picks up heavier material.
   void LiftDust(float X,float Y,ref float density,ref Vector3 colour){
     float x=X-2,v=(Y-189)*2.03f;
     float r=Sqrt(P(x)+P(v));
     if(r>112)return;
     float c=x/Max(r,1),s=v/Max(r,1);
     float h=F(3,13,t),spread=F(7,18,t);
     float scale=.89f+.11f*h;
     // Fade the flow into the rear lip so it does not move the far ring.
     float near=F(154,174,Y);
     float elapsed=Max(0,t-10)*near;
     float travel=DustFlow(x,v,r,scale,elapsed,out float eddy,out float b,out float grain);
     float path=r-travel;
     float front=N(11*c+.5f*eddy,11*s+6,.039f*path+1.3f-.057f*(t-elapsed));
     float tuft=N(23*c+.61f*b,23*s+.36f*eddy,3+.024f*path);
     float bias=.69f*Exp(-P((c-.59f)*3.7f))+.75f*Exp(-P((c+.76f)*4.2f))-.84f*Exp(-P((c+.19f)*4.0f));
     float gap=F(.2f,-.18f,c)*F(-.72f,-.46f,c)*F(.32f,.72f,s);
     float wave=F(.19f,.64f,s)*F(.15f,.42f,c);
     bias+=.49f*wave-.67f*gap-.32f*F(-.19f,.09f,s)*F(.52f,.16f,s)-.53f*F(.08f,-.24f,s);
     float west=Exp(-P(7*(s-.45f)))*F(-.5f,-.73f,c);
     float back=F(.26f,-.03f,s);
     float arc=F(.1f,.58f,c)*Exp(-P(5*(s-.34f)));
     bias+=.79f*west+.69f*arc-.34f*wave-.16f*F(.78f,.99f,s)+.22f*F(11,9,t)
         +F(-.7f,-.94f,c)*(.92f*back-.85f*F(.05f,.25f,s)*F(.39f,.3f,s));
     float advance=L(2*F(17,19,t),1.04f*(t-14)*F(10,14,t),near);
     float cutoff=(69+8*spread-2.84f*F(10,15,t)+advance+10*front+7*eddy+5*bias)*scale;
     // A short, darker burst travels downstage across both fronts.
     float spur=F(.37f,.8f,s)*F(.26f,.031f,Abs(c+.216f+.051f*eddy+.044f*tuft));
     float plume=spur*F(98,76,r-8*front-7*b)*F(29+38*h,45+32*h,r)*F(16,7,t);
     float fingers=F(-.17f,.166f,front+.55f*tuft+.46f*eddy+.3f*b+.19f*grain+bias+.24f-.0052f*r)
        *F(cutoff+5,cutoff-5,r)*F(14,39,r);
     float crown=F(48,39,r+.1f*travel+13*gap-6*eddy-3*grain)*F(44,30,Abs(x)-3*eddy);
     float heel=F(211,203,Y+4*F(8,4,t)-3*eddy-2*b-2*grain-3*tuft)*F(33,19,Abs(x)-4*b)*F(171,186,Y);
     crown=Max(crown,heel);
     float crumble=F(-.55f,.16f,eddy+.55f*b+.27f*grain+.59f);
     float fill=Max(fingers,crown*(.51f+.49f*crumble));
     float warm=F(70,28,r-.35f*travel);
     float value=.309f+.37f*warm+.094f*front+.25f*eddy+.156f*b+.104f*grain
        +.152f*wave-.083f*F(.7f,.96f,c)+.054f*F(.26f,.85f,s);
     Vector3 grit=Ramp(sand,value)+new Vector3(-2,1,4);
     float foot=F(46,23,Abs(x))*F(207,190,Y);
     float glow=F(201,176,Y+6*eddy)*foot;
     grit=Vector3.Lerp(grit,new Vector3(244,154,41)+new Vector3(12,26,15)*(eddy+b*.5f),glow);
     float edge=F(17,39,Abs(x))*F(51,35,Abs(x))*F(198,167,Y);
     grit+=new Vector3(38,32,21)*edge;
     float blast=F(9,4,t),cooling=F(13,17,t);
     // Hot grit drops out near the stem, with cooler material at the tips.
     grit+=new Vector3(3,2,-2)*F(37,56,r)-new Vector3(23,1,-27)*F(12,7,t)*F(32,56,r);
     grit+=new Vector3(3,1,0)+new Vector3(6,4,-4)*F(11,8,t)-new Vector3(11,5,0)*cooling;
     grit+=foot*(new Vector3(-19,-11,-17)+new Vector3(45,30,7)*F(12,8,t));
     grit=Vector3.Lerp(grit,new Vector3(153,129,84)+new Vector3(65,52,32)*(eddy+.7f*b),plume);
     fill=Max(fill,plume*F(-.42f,.19f,b+grain+.44f*eddy+.19f));
     grit+=new Vector3(11,10,8)*(b+grain+.3f*eddy)-new Vector3(12,17,24)*blast*F(16,34,r);
     float radialCut=F(34+6*t,27+5*t,r-7*eddy+3*b);
     fill*=L(1,radialCut,blast*(1-Max(spur,.92f*wave)));
     fill*=F(39+9*t,31+9*t,r)*F(1,0,F(.39f,.69f,s)*F(7,4,t)*F(24+3.1f*t,33+3.1f*t,r)*F(.41f,.22f,c)*(1-spur));
     // Short jets thrown toward the viewer before the front clears the foot.
     float burst=F(10,6,t)*F(189,201,Y)*F(47+2*t,34+2*t,r-6*b)
                *F(-.39f,.15f,front+.77f*tuft+.5f*eddy+.29f*grain+spur);
     fill=Max(fill,burst);
     float sparks=F(.43f,.76f,N((X-c*travel)*1.3f,(Y-.493f*s*travel)*1.17f,drift)+.42f*eddy+.16f*b)*warm;
     grit+=new Vector3(40,45,58)*sparks*F(171,192,Y)*F(204,192,Y)*(1-.63f*F(11,17,t));
     float settle=F(10,15,t)*F(6,31,r)*F(163,190,Y);
     float tipNoise=eddy+.43f*b+.22f*grain;
     Vector3 shaded=new Vector3(153,135,108)+new Vector3(26,21,11)*tipNoise;
     float coolingSide=F(.05f,.43f,c)*F(.04f,.41f,s);
     grit=Vector3.Lerp(grit,shaded,settle*(.18f+.37f*coolingSide+.21f*F(15,20,t)));
     fill*=1-L(.18f,.84f,F(14,18,t))*settle*F(44,71,r)*F(.65f,.16f,tuft+front+.24f*tipNoise);
     DustRibs(x,Y,r,eddy,b,grain,ref fill,ref grit);
     grit+=new Vector3(6,3,5)*settle*F(45,20,r)
        -new Vector3(10,9,2)*settle*F(15,19,t)*F(27,54,r)
        +new Vector3(4,3,-3)*settle*F(17,14,t);
     float mask=F(147,191,Y+7*eddy+2*b);
     fill*=L(1,mask,F(39,28,Abs(x))*F(203,188,Y));
     fill=Max(fill,edge*.83f);
     // During lift-off the closest streaks can briefly overtake the ring.
     float jet=F(13,7,t)*F(176,195,Y)*F(77,38,Abs(x))*.84f;
     float amount=fill*(1-density+jet*density);
     density+=fill*(1-density);
     if(amount>0)colour=Vector3.Lerp(colour,grit,amount/density);
   }
   void Ground(ref Layer pix,float X,float Y,bool front){
     if(t<1||t>36.58f)return;
     float transition=F(2,3.44f,t)*F(22,17,t);
     // Let the slower fan outlive the passing shock. Switch the two
     // descriptions of the same dust at constant integrated opacity.
     float carry=0,used=0;
     if(t>17 && t<26 && Y>157){
       float radial=Sqrt(P(X-2)+P((Y-189)*2.03f));
       // The central stem is revealed before the far tips burn out.
       float edge=F(13,52,radial);
       carry=F(24+2*edge,18+2*edge,t)*F(100,76,radial)*F(157,184,Y);
       transition=Max(transition,carry);
     }
     if(transition>0){
       float x=X-2;
       bool near=Y>190;
       if(near==front&&Y>110&&Y<273){
         float outA=Wave(X,Y,true,out Vector3 outer);
         float inA=Wave(X,Y,false,out Vector3 inner);
         float alpha=outA+inA*(1-outA);
         Vector3 fog=alpha>0?Vector3.Lerp(inner,outer,outA/alpha):Vector3.Zero;
         LiftDust(X,Y,ref alpha,ref fog);
         // The near arc breaks into a narrow soot fan on its inner lip.
         if(near && x<3 && x>-42 && Y>216){
           float reach=Y-230-.99f*(t-14),side=x+20+.46f*reach;
           float whorl=N(.16f*x,.13f*Y,drift+.8f),flake=N(.5f*x,.54f*Y,drift);
           float soot=F(-.28f,.22f,.51f+whorl+1.16f*flake-P((side+5*whorl)/7)-P(reach/14))
                     *F(216,226,Y)*F(6,10,t)*F(22,19,t);
           alpha+=soot*(1-alpha);
           if(soot>0)fog=Vector3.Lerp(fog,new Vector3(103,83,72)+new Vector3(28)*(whorl+flake),soot/alpha);
         }
         float waveTail=F(18,20,t)*F(22,21,t);
         used=transition*alpha+(1-transition)*waveTail*inA*L(.46f,.94f,F(20,21,t));
         pix.Add(fog,used);
       }
       if(front&&Y<=190&&Y>155&&Abs(x)<53){
         float veil=0;
         Vector3 mist=Vector3.Zero;
         LiftDust(X,Y,ref veil,ref mist);
         used=transition*veil*F(155,178,Y)*F(52,37,Abs(x));
         pix.Add(mist,used);
       }
       if(transition>=1)return;
     }
     float v=(Y-194+4*F(14,22,t))*2.15f, r=Sqrt(X*X+v*v);
     if(r>154)return;
     // As the ash takes over, the drifting near side still obscures the
     // lower lip of the stem. Feather the depth change over that lip.
     float overlap=1;
     if(front!=(v>0)){
       if(!front||t<=18||t>=26||v< -34||Abs(X)>56)return;
       float curl=N(.14f*X,.18f*Y,drift);
       overlap=F(18,21,t)*F(26,24,t)*F(56,32,Abs(X))*F(-27,-4,v+6*curl);
       if(overlap<=0)return;
     }
     float a=Atan2(v,X);
     float c=Cos(a),s=Sin(a);
     float n=Fractal(X*.096f,v*.115f,4+t*.063f);
     float b=N(c*31+.65f*n,s*31+.54f*n,r*.038f);
     float dust=145*shock;
     float h=Abs(r-dust-3*n-2*b);
     float opacity=F(10,3,h+.19f*t)*F(-.67f,.29f,.58f*n+b+.77f-.067f*t)*F(25,12,t);
     float wake=F(1,.28f,Abs(r-dust*.69f+5*b)/12)*F(-.43f,.42f,b+n-.05f*t)*F(21,7,t);
     float sp=N(c*12+n*.8f,s*12+n*.74f,r*.02f-.047f*t);
     float spokes=F(-.40f,.37f,sp+.26f*b+.65f*n)*F(95,53,r-16*sp-8*n)*F(2,7,t)*F(35,24,t)*F(17,36,r)*F(-.60f,.26f,n+.33f*b);
     spokes*=F(108,78,r-5*n)*F(1,9,t);
     float core=F(46,9,r-8*n)*F(.3f,1,r/33)*F(28,19,t)*F(1,3,t);
     float energy=Sat(.58f+.16f*n+.11f*b+.107f*F(14,3,t)+.21f*core+.13f*spokes);
     float grit=N(X*.82f,v*.61f,drift);
     float scatter=F(.35f,.6f,grit+.28f*b+.4f*sp)*F(55,28,r)*F(31,19,t)*F(1,5,t);
     float density=Max(Max(opacity,wake),Max(spokes,core));
     Vector3 colour=Vector3.Lerp(Ramp(ash,energy),Ramp(fire,energy),Sat(.3f*core+.044f*spokes));
     colour=Vector3.Lerp(colour,new Vector3(255,230,154),scatter);
     density=Max(scatter,density)*(front?F(0,19,v):1)*.955f;
     AshFan(X,Y,ref density,ref colour);
     if(t>18 && t<26 && front && r<93){
       float x=X-2,depth=(Y-189)*2.03f;
       float dist=Sqrt(x*x+depth*depth);
       DustFlow(x,depth,dist,1,t-10,out float eddy,out float mote,out float grain);
       float warm=F(18,24,t)*F(26,24,t)*F(84,51,dist)*F(.21f,.92f,density);
       colour+=new Vector3(18,16,1)*warm;
       DustRibs(x,Y,dist,eddy,mote,grain,ref density,ref colour);
     }
     pix.Add(colour,overlap*density*(1-transition)/Max(.0001f,1-used*F(0,.21f,carry)));
   }
   public void Row(byte[] data,int row,int scale,int part=0){
     int width=320*scale;
     float y=(row+.5f)/scale;
     for(int i=0;i<width;i++){
       float x=(i+.5f)/scale-160;
       Layer px=default;
       if(part==0||part==3) Ground(ref px,x,y,true);
       float ground=px.alpha;
       if(part==0||part==1) Crown(ref px,x,y);
       float cap=px.alpha-ground;
       // At the join, let rising gas cross the lowest fold of the cap.
       // Interpolate the two depth orders using premultiplied colours.
       float overlap=0;
       if(t>20&&t<36&&Abs(x)<39&&y>110&&y<184){
         float lip=135+16*F(22,31,t)+2*F(32,35,t)+1.5f*F(30,32,t)-.008f*x*x+2.8f*N(.13f*x,.11f*y,drift);
         overlap=F(20,30,t)*F(lip-9,lip+7,y)*F(39,22,Abs(x))*F(36,35,t);
       }
       if(part==0 && overlap>0){
         Layer stem=default;
         Stem(ref stem,x,y);
         px.rgb+=stem.rgb*(1-px.alpha)+overlap*(px.alpha*stem.rgb-stem.alpha*px.rgb);
         px.alpha+=stem.alpha*(1-px.alpha);
         cap*=1-overlap*stem.alpha;
       }else if(part==0||part==2) Stem(ref px,x,y);
       else if(part==1){float keep=1-overlap*.8f; px.alpha*=keep; px.rgb*=keep;}
       if(part==0||part==3) Ground(ref px,x,y,false);
       if(px.alpha<.004f)continue;
       Vector3 c=px.rgb/px.alpha;
       if(cap>.03f && c.X>c.Z+56){
          float lum=.4f*c.X+.5f*c.Y+.1f*c.Z;
          c=Vector3.Lerp(c,Blocks(lum),L(.997f,.83f,F(.32f,.04f,Abs(x)/rx)*F(.07f,-.46f,(y-cy)/ry))*F(.03f,.84f,cap)*F(67,104,c.X-c.Z)*F(36,35,t)*F(1,4,t)*F(53,10,c.Z));
       }
       if(y<201 && c.X>c.Z+45){
          float warmth=(c.X+c.Y*.93f+c.Z*.41f)/559f;
          float shade=warmth*11;
          shade=(Floor(shade)+F(.3f,.7f,shade-Floor(shade)))/11;
          // Preserve the original fire ramp wherever only the crown is visible.
          float ashCoverage=F(14,22,t)*F(.99f,.03f,cap)*F(0,.03f,px.alpha-cap)*F(122,136,y);
          ashCoverage=Max(ashCoverage,F(2,3.44f,t)*F(22,17,t)*F(154,182,y)*F(0,.31f,ground));
          c=Vector3.Lerp(c,Ramp(fire,shade),.52f*(1-ashCoverage)*F(.85f,.04f,cap)*F(49,115,c.X-c.Z)*F(201,180,y)*F(38,35,t));
       }
       c=Vector3.Clamp(c,Vector3.Zero,new Vector3(255));
       int p=(row*width+i)*4;
       data[p]=(byte)Min(255,c.X+.5f);data[p+1]=(byte)Min(255,c.Y+.5f);
       data[p+2]=(byte)Min(255,c.Z+.5f);data[p+3]=(byte)(px.alpha*255*F(39,38,t)+.5f);
     }
   }
 }
 // Part zero is the flat comparison. The game keeps the dust on terrain.
 // Store the 78 frames in 9 x 9 BC7-compatible cells. Extrude RGB only
 // into transparent neighbours to keep bilinear filtering off black edges.
 public static void Bake(string folder) {
   BakeLayer(folder,"explosion-cap.raw",1,4,896,896);
   BakeLayer(folder,"explosion-stem.raw",2,4,512,896);
   BakeLayer(folder,"explosion-dust.raw",3,2,640,576);
 }
 static void BakeLayer(string folder,string name,int part,int scale,int w,int h){
   int stride=320*scale, left=(stride-w)/2;
   byte[] atlas=new byte[9*w*9*h*4];
   for(int frame=0;frame<78;frame++){
     var pixels=new byte[stride*288*scale*4];
     var plume=new Plume(frame*.5f,true);
     Parallel.For(0,h,new ParallelOptions{MaxDegreeOfParallelism=18},row=>{
       plume.Row(pixels,row,scale,part);
     });
     int ox=frame%9*w,oy=frame/9*h;
     for(int y=0;y<h;y++)for(int x=0;x<w;x++){
       int a=((oy+y)*9*w+ox+x)*4, src=(y*stride+left+x)*4;
       // Clamped samples outside a cropped cell must never stretch wisps into lines.
       atlas[a+3]=(x==0||x==w-1||y==0||y==h-1)?(byte)0:pixels[src+3];
       if(pixels[src+3]==0){
         if(x>0&&pixels[src-1]>0)src-=4;
         else if(x+1<w&&pixels[src+7]>0)src+=4;
         else if(y>0&&pixels[src-stride*4+3]>0)src-=stride*4;
         else if(y+1<h&&pixels[src+stride*4+3]>0)src+=stride*4;
       }
       atlas[a]=pixels[src+2]; atlas[a+1]=pixels[src+1]; atlas[a+2]=pixels[src];
     }
   }
   File.WriteAllBytes(Path.Combine(folder,name),atlas);
 }
 public static void Render(string path,int scale,int[] frames,bool refined=false,int part=0){
   using var file=File.Create(path);
   foreach(int i in frames){
     var data=new byte[320*288*scale*scale*4];
     var model=new Plume(i*.5f,refined);
     Parallel.For(0,288*scale,new ParallelOptions{MaxDegreeOfParallelism=18},y=>model.Row(data,y,scale,part));
     file.Write(data);
   }
 }
}
