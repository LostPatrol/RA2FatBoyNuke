#include "NukeAuthor.h"
#include "Misc/FileHelper.h"
#include "Engine/Texture2D.h"
#include "Sound/SoundWave.h"
#include "Sound/SoundCue.h"
#include "Sound/SoundNodeWavePlayer.h"
#include "Materials/Material.h"
#include "Materials/MaterialExpressionCustom.h"
#include "Materials/MaterialExpressionTextureCoordinate.h"
#include "Materials/MaterialExpressionParticleRelativeTime.h"
#include "Materials/MaterialExpressionTextureSample.h"
#include "Particles/ParticleSystem.h"
#include "Particles/ParticleSpriteEmitter.h"
#include "Particles/ParticleLODLevel.h"
#include "Particles/ParticleModuleRequired.h"
#include "Particles/Spawn/ParticleModuleSpawn.h"
#include "Particles/Lifetime/ParticleModuleLifetime.h"
#include "Particles/Size/ParticleModuleSize.h"
#include "Particles/Size/ParticleModuleSizeMultiplyLife.h"
#include "Distributions/DistributionVectorConstantCurve.h"
#include "Particles/Velocity/ParticleModuleVelocity.h"
#include "Particles/Light/ParticleModuleLight.h"
#include "Particles/Color/ParticleModuleColorOverLife.h"
#include "Distributions/DistributionVectorUniform.h"
#include "Distributions/DistributionFloatConstantCurve.h"
#include "Distributions/DistributionFloatConstant.h"
#include "Distributions/DistributionVectorConstant.h"
#include "Misc/PackageName.h"
#include "AssetRegistry/AssetRegistryModule.h"
IMPLEMENT_PRIMARY_GAME_MODULE(FDefaultGameModuleImpl,FSD,"FSD");

template<class T> static T* Asset(FString Name)
{
    auto* P=CreatePackage(*(TEXT("/Game/WeaponsNTools/GrenadeLauncher/Particles/")+Name));
    return NewObject<T>(P,*Name,RF_Public|RF_Standalone);
}
static void SaveAsset(UObject* A)
{
    A->PostEditChange();
    FAssetRegistryModule::AssetCreated(A);
    auto* P=A->GetOutermost();
    FString File=FPackageName::LongPackageNameToFilename(P->GetName(),FPackageName::GetAssetPackageExtension());
    IFileManager::Get().MakeDirectory(*FPaths::GetPath(File),true);
    if(!UPackage::SavePackage(P,A,RF_Public|RF_Standalone,*File)) UE_LOG(LogTemp,Fatal,TEXT("Save failed"));
}
template<class T> static T* Node(UMaterial* M)
{
    auto* N=NewObject<T>(M);
    M->Expressions.Add(N);
    return N;
}

static UTexture2D* Texture(const TCHAR* Name,const TCHAR* Input,int32 Width,int32 Height)
{
    TArray<uint8> Pixels;
    if(!FFileHelper::LoadFileToArray(Pixels,*(FPaths::ProjectDir()/Input)) || Pixels.Num()!=Width*Height*4)
        UE_LOG(LogTemp,Fatal,TEXT("Bad atlas %s"),Input);
    auto* T=Asset<UTexture2D>(Name);
    T->Source.Init(Width,Height,1,1,TSF_BGRA8,Pixels.GetData());
    T->MipGenSettings=TMGS_NoMipmaps;
    T->NeverStream=true;
    T->Filter=TF_Bilinear;
    T->CompressionSettings=TC_BC7;
    SaveAsset(T);
    return T;
}

static UMaterialExpression* Expr(UMaterial* M,const TCHAR* Type)
{
    FString Path=FString(TEXT("/Script/Engine.MaterialExpression"))+Type;
    auto* N=NewObject<UMaterialExpression>(M,FindObjectChecked<UClass>(nullptr,*Path));
    M->Expressions.Add(N);
    return N;
}
static UMaterialExpressionCustom* Code(UMaterial* M,ECustomMaterialOutputType Type,const TCHAR* Source)
{
    auto* C=Node<UMaterialExpressionCustom>(M);
    C->OutputType=Type;
    C->Inputs.Reset();
    C->Code=Source;
    return C;
}
static void Link(UMaterialExpressionCustom* C,const TCHAR* Name,UMaterialExpression* Value,int32 Index=0)
{
    auto& In=C->Inputs.AddDefaulted_GetRef();
    In.InputName=Name;
    In.Input.Connect(Index,Value);
}
static UMaterial* Surface(const TCHAR* Name)
{
    auto* M=Asset<UMaterial>(Name);
    M->SetShadingModel(MSM_Unlit);
    M->BlendMode=BLEND_Translucent;
    M->bUsedWithParticleSprites=true;
    M->TwoSided=true;
    return M;
}
enum class ELayer { Crown, Shaft, Dust };
static UMaterialExpressionTextureSample* Frame(UMaterial* M,UTexture2D* T,UMaterialExpression* UV,UMaterialExpression* Age,ELayer Layer)
{
    auto* Coords=Code(M,CMOT_Float2,TEXT("float f=min(77.,floor(saturate(Age01)*78.)); float2 p=UV0*float2(1280.,1152.); "));
    if(Layer==ELayer::Dust)
        Coords->Code+=TEXT("float2 cell=clamp(UV0,.002,.998); ");
    else if(Layer==ELayer::Crown)
        Coords->Code+=TEXT("float2 cell=clamp(p-float2(192,0),.5,895.5)/896.; ");
    else
        Coords->Code+=TEXT("float2 cell=clamp(p-float2(384,0),.5,float2(511.5,895.5))/float2(512,896); ");
    Coords->Code+=TEXT("return (float2(fmod(f,9.),floor(f/9.))+cell)/9.;");
    Link(Coords,TEXT("Age01"),Age);
    Link(Coords,TEXT("UV0"),UV);
    auto* S=Node<UMaterialExpressionTextureSample>(M);
    S->Texture=T;
    S->Coordinates.Connect(0,Coords);
    return S;
}

static UMaterial* Cloud(UTexture2D* T,bool Crown)
{
    auto* M=Surface(Crown?TEXT("M_RA2Nuke"):TEXT("M_RA2Column"));
    auto* UV=Node<UMaterialExpressionTextureCoordinate>(M);
    auto* Age=Expr(M,TEXT("ParticleRelativeTime"));
    M->bEnableResponsiveAA=true;
    auto* S=Frame(M,T,UV,Age,Crown?ELayer::Crown:ELayer::Shaft);
    auto* Offset=Code(M,CMOT_Float3,
        TEXT("float2 p=UV0*float2(320,288); float f=min(floor(Age01*39.),38.); ")
        TEXT("float3 up=float3(0,0,1); float3 delta=Eye-BasePos; ")
        TEXT("float3 toward=normalize(float3(delta.xy+float2(0.001,0),0)); ")
        TEXT("float3 across=cross(toward,up); ")
        TEXT("float3 dst=BasePos+across*(p.x-Anchor.x)*4.; "));
    // Ground dust is centred on (162,189). Sink the stem slightly into the floor.
    auto* Anchor=Code(M,CMOT_Float3,TEXT("return float3(162,194,192);"));
    Link(Offset,TEXT("Anchor"),Anchor);
    if(Crown)
    {
        Offset->Code+=TEXT("float cy=f<6.?lerp(174.,65.,f/6.):min(85.,61.+(f-6.)*1.1); ")
            TEXT("float z=(Anchor.y-cy)*4.; float3 aim=normalize(delta-up*z); ")
            TEXT("float tilt=smoothstep(0.05,0.92,aim.z)*smoothstep(1.,6.,f); ")
            TEXT("float3 axis=normalize(lerp(up,up*length(aim.xy)-toward*aim.z,tilt)); ")
            TEXT("dst+=up*z+axis*(cy-p.y)*4.*(1.+0.52*tilt)+toward*3.; ");
    }
    else
    {
        Offset->Code+=TEXT("dst+=up*(Anchor.z-p.y)*4.48; ");
    }
    Offset->Code+=TEXT("return dst-VertexPos;");
    Link(Offset,TEXT("UV0"),UV);
    Link(Offset,TEXT("Age01"),Age);
    Link(Offset,TEXT("Eye"),Expr(M,TEXT("CameraPositionWS")));
    Link(Offset,TEXT("BasePos"),Expr(M,TEXT("ParticlePositionWS")));
    Link(Offset,TEXT("VertexPos"),Expr(M,TEXT("WorldPosition")));
    M->WorldPositionOffset.Connect(0,Offset);
    auto* Hot=Code(M,CMOT_Float3,
        TEXT("float heat=(1.-smoothstep(.018,.094,Phase))*smoothstep(.1,.85,Art.r)*(.45+.55*Art.g); ")
        TEXT("return Art+float3(2.65,2.48,2.08)*heat;"));
    Link(Hot,TEXT("Art"),S);
    Link(Hot,TEXT("Phase"),Age);
    M->EmissiveColor.Connect(0,Hot);
    M->Opacity.Connect(4,S);
    SaveAsset(M);
    return M;
}

// Reproject the visible opaque surface into a world XY footprint. Reject
// other rooms, steep walls and distant geometry, even at grazing angles.
static UMaterial* Ground(UTexture2D* T)
{
    auto* M=Surface(TEXT("M_RA2Ground"));
    M->bDisableDepthTest=true;
    auto* Age=Expr(M,TEXT("ParticleRelativeTime"));
    auto* Hit=Code(M,CMOT_Float3,TEXT("return (Eye-BasePos)+(VertexPos-Eye)*(DepthCm/max(Zcm,1.));"));
    Link(Hit,TEXT("Eye"),Expr(M,TEXT("CameraPositionWS")));
    Link(Hit,TEXT("BasePos"),Expr(M,TEXT("ParticlePositionWS")));
    Link(Hit,TEXT("VertexPos"),Expr(M,TEXT("WorldPosition")));
    Link(Hit,TEXT("DepthCm"),Expr(M,TEXT("SceneDepth")));
    Link(Hit,TEXT("Zcm"),Expr(M,TEXT("PixelDepth")));
    auto* UV=Code(M,CMOT_Float2,
        TEXT("return P.xy/float2(1280.,2338.56)+float2(162./320.,189./288.);"));
    Link(UV,TEXT("P"),Hit);
    auto* S=Frame(M,T,UV,Age,ELayer::Dust);
    auto* Ring=Code(M,CMOT_Float1,
        TEXT("float r=length(floor(P.xy/4.)*4.); float t=saturate(Age01*2.6); ")
        TEXT("return (1.-smoothstep(5.,25.,abs(r-660.*(1.-pow(1.-t,2.)))))*(1.-t);"));
    Link(Ring,TEXT("P"),Hit);
    Link(Ring,TEXT("Age01"),Age);
    auto* Color=Code(M,CMOT_Float3,TEXT("return DustRGB+Wave*float3(1.7,.64,.12);"));
    Link(Color,TEXT("DustRGB"),S);
    Link(Color,TEXT("Wave"),Ring);
    auto* Alpha=Code(M,CMOT_Float1,
        TEXT("float3 n=normalize(cross(ddx(P),ddy(P))+float3(0,0,0.0001)); ")
        TEXT("float slope=smoothstep(.32,.75,abs(n.z)); ")
        TEXT("float footprint=1.-smoothstep(552.,576.,max(abs(P.x-20.)*.9,abs(P.y))); ")
        TEXT("return slope*(1.-smoothstep(75.,220.,abs(P.z)))*saturate(A*footprint+Wave*.83);"));
    Link(Alpha,TEXT("A"),S,4);
    Link(Alpha,TEXT("P"),Hit);
    Link(Alpha,TEXT("Wave"),Ring);
    M->EmissiveColor.Connect(0,Color);
    M->Opacity.Connect(0,Alpha);
    SaveAsset(M);
    return M;
}

static UMaterial* Flecks(bool Flash)
{
    auto* M=Surface(Flash?TEXT("M_RA2Flash"):TEXT("M_RA2Cinders"));
    M->BlendMode=BLEND_Additive;
    auto* Age=Expr(M,TEXT("ParticleRelativeTime"));
    auto* Color=Code(M,CMOT_Float3,TEXT("return lerp(float3(2.7,1.45,.45),float3(.55,.08,.02),sqrt(T));"));
    Link(Color,TEXT("T"),Age);
    auto* Alpha=Code(M,CMOT_Float1,Flash?
        TEXT("return pow(saturate(1.-length(UV0-.5)*2.),3.)*(1.-T)*.72;"):
        TEXT("return (1.-smoothstep(.34,1.,T))*step(length(floor(UV0*5.)-2.),2.1);"));
    Link(Alpha,TEXT("T"),Age);
    Link(Alpha,TEXT("UV0"),Node<UMaterialExpressionTextureCoordinate>(M));
    if(!Flash)
    {
        auto* Gravity=Code(M,CMOT_Float3,TEXT("return float3(0,0,-470.*T*T);"));
        Link(Gravity,TEXT("T"),Age);
        M->WorldPositionOffset.Connect(0,Gravity);
    }
    M->EmissiveColor.Connect(0,Color);
    M->Opacity.Connect(0,Alpha);
    SaveAsset(M);
    return M;
}

// Low plumes move away from the contact in three dimensions. Quantize the
// edge and the three ash tones to keep the pixels visible as the puffs fade.
static UMaterial* Plume()
{
    auto* M=Surface(TEXT("M_RA2Plume"));
    auto* Age=Expr(M,TEXT("ParticleRelativeTime"));
    auto* UV=Node<UMaterialExpressionTextureCoordinate>(M);
    auto* Noise=Code(M,CMOT_Float1,
        TEXT("float2 cell=floor(UV0*14.); return frac(52.982*frac(dot(cell,float2(.06711,.00584))+Seed));"));
    Link(Noise,TEXT("UV0"),UV);
    Link(Noise,TEXT("Seed"),Expr(M,TEXT("ParticleRandom")));
    auto* Alpha=Code(M,CMOT_Float1,
        TEXT("float2 q=(floor(UV0*14.)-6.5)/7.; float d=length(q)+.31*N; ")
        TEXT("return step(d,.44+.64*saturate(T*2.))*smoothstep(0.,.22,T)*(1.-smoothstep(.32,1.,T))*.63;"));
    Link(Alpha,TEXT("N"),Noise);
    Link(Alpha,TEXT("UV0"),UV);
    Link(Alpha,TEXT("T"),Age);
    auto* Color=Code(M,CMOT_Float3,
        TEXT("float k=floor(saturate(.58*N+.62*UV0.y)*3.)/3.; ")
        TEXT("return lerp(float3(.50,.37,.21),float3(.12,.086,.065),k);"));
    Link(Color,TEXT("N"),Noise);
    Link(Color,TEXT("UV0"),UV);
    auto* Height=Code(M,CMOT_Float3,TEXT("return float3(0,0,18.+35.*sin(T*3.14159));"));
    Link(Height,TEXT("T"),Age);
    M->WorldPositionOffset.Connect(0,Height);
    M->EmissiveColor.Connect(0,Color);
    M->Opacity.Connect(0,Alpha);
    SaveAsset(M);
    return M;
}

static void Scalar(UParticleModule* Owner,FRawDistributionFloat& Field,float Value)
{
    auto* D=NewObject<UDistributionFloatConstant>(Owner);
    D->Constant=Value;
    Field.Distribution=D;
}
static void VectorValue(UParticleModule* Owner,FRawDistributionVector& Field,FVector Value)
{
    auto* D=NewObject<UDistributionVectorConstant>(Owner);
    D->Constant=Value;
    Field.Distribution=D;
}
static UParticleLODLevel* Layer(UParticleSystem* PS,UMaterial* M,float LifeTime,FVector Dimensions,int Count=1)
{
    auto* E=NewObject<UParticleSpriteEmitter>(PS);
    E->EmitterName=M->GetFName();
    PS->Emitters.Add(E);
    E->CreateLODLevel(0);
    auto* L=E->LODLevels[0];
    auto* R=L->RequiredModule;
    R->Material=M;
    R->EmitterLoops=1;
    R->EmitterDuration=LifeTime;
    R->ScreenAlignment=PSA_Rectangle;
    R->EmitterOrigin=FVector::ZeroVector;
    Scalar(L->SpawnModule,L->SpawnModule->Rate,0);
    FParticleBurst Burst;
    Burst.Count=Count;
    Burst.CountLow=-1;
    Burst.Time=0;
    L->SpawnModule->BurstList.Add(Burst);
    auto* Life=NewObject<UParticleModuleLifetime>(PS);
    Scalar(Life,Life->Lifetime,LifeTime);
    Life->LODValidity=1;
    L->Modules.Add(Life);
    auto* Size=NewObject<UParticleModuleSize>(PS);
    VectorValue(Size,Size->StartSize,Dimensions);
    Size->LODValidity=1;
    L->Modules.Add(Size);
    return L;
}
// One invisible sprite drives a transient point light at the impact.
// Cascade reads RadiusScale only on spawn, but tracks sprite size every frame.
static void TerrainFlash(UParticleSystem* PS, UMaterial* Invisible, bool CastShadow)
{
    auto* Flash=Layer(PS,Invisible,.32f,FVector(100,100,1));
    Flash->RequiredModule->EmitterOrigin=FVector(175,0,0);

    auto* Color=NewObject<UParticleModuleColorOverLife>(PS);
    VectorValue(Color,Color->ColorOverLife,FVector(100,74,47));
    Scalar(Color,Color->AlphaOverLife,1);
    Color->LODValidity=1;
    Flash->Modules.Add(Color);

    auto* Growth=NewObject<UParticleModuleSizeMultiplyLife>(PS);
    auto* Size=NewObject<UDistributionVectorConstantCurve>(Growth);
    Size->ConstantCurve.AddPoint(0,FVector(.12f,.12f,1));
    Size->ConstantCurve.AddPoint(.18f,FVector(.48f,.48f,1));
    Size->ConstantCurve.AddPoint(.43f,FVector(.90f,.90f,1));
    Size->ConstantCurve.AddPoint(.64f,FVector::OneVector);
    Size->ConstantCurve.AddPoint(1,FVector::OneVector);
    Growth->LifeMultiplier.Distribution=Size;
    Growth->MultiplyX=true;
    Growth->MultiplyY=true;
    Growth->MultiplyZ=false;
    Growth->LODValidity=1;
    Flash->Modules.Add(Growth);

    auto* Light=NewObject<UParticleModuleLight>(PS);
    Light->SpawnFraction=1;
    Light->bUseInverseSquaredFalloff=true;
    Light->bAffectsTranslucency=false;
    Light->bHighQualityLights=CastShadow;
    Light->bShadowCastingLights=CastShadow;
    VectorValue(Light,Light->ColorScaleOverLife,FVector::OneVector);
    Scalar(Light,Light->RadiusScale,16);
    Scalar(Light,Light->LightExponent,16);
    auto* Power=NewObject<UDistributionFloatConstantCurve>(Light);
    Power->ConstantCurve.AddPoint(0,0);
    Power->ConstantCurve.AddPoint(.09f,185000);
    Power->ConstantCurve.AddPoint(.24f,850000);
    Power->ConstantCurve.AddPoint(.40f,640000);
    Power->ConstantCurve.AddPoint(.61f,185000);
    Power->ConstantCurve.AddPoint(.78f,37000);
    Power->ConstantCurve.AddPoint(1,0);
    Light->BrightnessOverLife.Distribution=Power;
    Light->LODValidity=1;
    Flash->Modules.Add(Light);
}

static void Launch(UParticleSystem* PS,UParticleLODLevel* L,FVector Low,FVector High)
{
    auto* V=NewObject<UParticleModuleVelocity>(PS);
    V->bInWorldSpace=true;
    auto* Range=NewObject<UDistributionVectorUniform>(V);
    Range->Min=Low;
    Range->Max=High;
    V->StartVelocity.Distribution=Range;
    Scalar(V,V->StartVelocityRadial,0);
    V->LODValidity=1;
    L->Modules.Add(V);
}

int32 UNukeAuthorCommandlet::Main(const FString& Params)
{
    auto* T=Texture(TEXT("T_RA2Nuke"),TEXT("explosion-cap.raw"),8064,8064);
    auto* Column=Texture(TEXT("T_RA2Veil"),TEXT("explosion-stem.raw"),4608,8064);
    auto* Dust=Texture(TEXT("T_RA2Dust"),TEXT("explosion-dust.raw"),5760,5184);
    auto* PS=Asset<UParticleSystem>(TEXT("P_GrenadeLauncher_Explosion_MiniNuke"));
    PS->bUseFixedRelativeBoundingBox=true;
    PS->FixedRelativeBoundingBox=FBox(FVector(-1350),FVector(1350));
    Layer(PS,Ground(Dust),1.95f,FVector(1980,1980,1));
    auto* Ash=Layer(PS,Plume(),1.26f,FVector(75,65,1),32);
    Launch(PS,Ash,FVector(-425,-425,6),FVector(425,425,61));
    Layer(PS,Cloud(Column,false),1.95f,FVector(1280,1152,1));
    Layer(PS,Cloud(T,true),1.95f,FVector(1280,1152,1));
    auto* Sparks=Layer(PS,Flecks(false),1.08f,FVector(11,11,1),52);
    Launch(PS,Sparks,FVector(-735,-735,245),FVector(735,735,835));
    auto* Flare=Layer(PS,Flecks(true),.46f,FVector(760,760,1));
    Launch(PS,Flare,FVector(0,0,520),FVector(0,0,520));
    {
        // Keep the stock light independent of the rising, additive RA2 flash.
        auto* M=Surface(TEXT("M_RA2Light"));
        M->Opacity.UseConstant=true;
        M->Opacity.Constant=0;
        SaveAsset(M);
        auto* Lamp=Layer(PS,M,.55f,FVector(100,100,1));
        Lamp->RequiredModule->EmitterDuration=1;
        Lamp->RequiredModule->EmitterOrigin=FVector(500,0,0);

        // Cascade multiplies light output by the particle's own color and alpha.
        auto* Color=NewObject<UParticleModuleColorOverLife>(PS);
        VectorValue(Color,Color->ColorOverLife,FVector(100,32,1.5f));
        auto* Fade=NewObject<UDistributionFloatConstantCurve>(Color);
        Fade->ConstantCurve.AddPoint(0,1);
        Fade->ConstantCurve.AddPoint(1,0);
        Color->AlphaOverLife.Distribution=Fade;
        Color->LODValidity=1;
        Lamp->Modules.Add(Color);

        auto* Light=NewObject<UParticleModuleLight>(PS);
        Light->SpawnFraction=1;
        Light->bUseInverseSquaredFalloff=true;
        Light->bAffectsTranslucency=false;
        Light->bHighQualityLights=false;
        VectorValue(Light,Light->ColorScaleOverLife,FVector::OneVector);
        Scalar(Light,Light->BrightnessOverLife,600000);
        Scalar(Light,Light->RadiusScale,6);
        Scalar(Light,Light->LightExponent,16);
        Light->LODValidity=1;
        Lamp->Modules.Add(Light);
        TerrainFlash(PS,M,true);
    }
    PS->UpdateAllModuleLists();
    SaveAsset(PS);
    if (FParse::Param(*Params, TEXT("StockSound"))) return 0;
    const FString AudioPath=TEXT("/Game/Audio/SFX/WeaponsNTools/WPN_GrenadeLauncher/");
    auto* Wave=NewObject<USoundWave>(CreatePackage(*(AudioPath+TEXT("W_RA2Nuke"))),TEXT("W_RA2Nuke"),RF_Public|RF_Standalone);
    TArray<uint8> Audio;
    if(!FFileHelper::LoadFileToArray(Audio,*(FPaths::ProjectDir()/TEXT("NuclearBlast.wav"))) || Audio.Num()<44)return 2;
    Wave->RawData.Lock(LOCK_READ_WRITE);
    FMemory::Memcpy(Wave->RawData.Realloc(Audio.Num()),Audio.GetData(),Audio.Num());
    Wave->RawData.Unlock();
    const int32 SampleRate=48000;
    Wave->NumChannels=2;
    Wave->SetSampleRate(SampleRate);
    Wave->RawPCMDataSize=Audio.Num()-44;
    Wave->Duration=Wave->RawPCMDataSize/float(SampleRate*Wave->NumChannels*2);
    SaveAsset(Wave);

    const FString CueName=TEXT("GrenadeLauncher_MiniNukeExplosion_Cue");
    auto* Cue=NewObject<USoundCue>(CreatePackage(*(AudioPath+CueName)),*CueName,RF_Public|RF_Standalone);
    auto* Player=NewObject<USoundNodeWavePlayer>(Cue);
    Player->SetSoundWave(Wave);
    Cue->AllNodes.Add(Player);
    Cue->FirstNode=Player;
    Cue->VolumeMultiplier=1.f;
    Cue->bOverrideAttenuation=true;
    Cue->AttenuationOverrides.AttenuationShapeExtents=FVector(1500,0,0);
    Cue->AttenuationOverrides.FalloffDistance=6500.f;
    SaveAsset(Cue);
    return 0;
}
