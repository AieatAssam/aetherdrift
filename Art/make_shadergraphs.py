"""Writes the Shader Graph assets. Run: python3 Art/make_shadergraphs.py Assets/Aetherdrift/Shaders"""
import json,uuid,hashlib,sys
out=sys.argv[1]; HLSL='7a1c0de5ad0f4c0e9f3b5e2d6c8a4b10'
class G:
    def __init__(s,name): s.n=name; s.k=0; s.b=[]; s.nodes=[]; s.edges=[]; s.props=[]; s.x=-900
    def id(s): s.k+=1; return hashlib.md5(f'{s.n}{s.k}'.encode()).hexdigest()
    def slot(s,cls,i,name,kind,val=None,stage=3,ref=None,**kw):
        o=dict(m_SGVersion=0,m_Type='UnityEditor.ShaderGraph.'+cls+'MaterialSlot',m_ObjectId=s.id(),m_Id=i,m_DisplayName=name,m_SlotType=kind,m_Hidden=False,m_ShaderOutputName=ref or name,m_StageCapability=stage)
        if val is not None: o['m_Value']=val; o['m_DefaultValue']=val
        o['m_Labels']=[]; o.update(kw); s.b.append(o); return o['m_ObjectId']
    def node(s,cls,name,slots,ver=0,pos=(0,0),**kw):
        o=dict(m_SGVersion=ver,m_Type='UnityEditor.ShaderGraph.'+cls,m_ObjectId=s.id(),m_Group=dict(m_Id=''),m_Name=name,
          m_DrawState=dict(m_Expanded=True,m_Position=dict(serializedVersion='2',x=float(pos[0]),y=float(pos[1]),width=0.0,height=0.0)),
          m_Slots=[dict(m_Id=i) for i in slots],synonyms=[],m_Precision=0,m_PreviewExpanded=False,m_DismissedVersion=0,m_PreviewMode=0,m_CustomColors=dict(m_SerializableColors=[]))
        o.update(kw); s.b.append(o); s.nodes.append(o['m_ObjectId']); return o['m_ObjectId']
    def edge(s,a,ai,b,bi): s.edges.append(dict(m_OutputSlot=dict(m_Node=dict(m_Id=a),m_SlotId=ai),m_InputSlot=dict(m_Node=dict(m_Id=b),m_SlotId=bi)))
    def prop(s,kind,ref,name,val,y):
        pid=s.id(); cls,ver={'f':('Vector1',1),'c':('Color',3),'v':('Vector4',1),'t':('Texture2D',0)}[kind]
        o=dict(m_SGVersion=ver,m_Type=f'UnityEditor.ShaderGraph.Internal.{cls}ShaderProperty',m_ObjectId=pid,m_Guid=dict(m_GuidSerialized=str(uuid.UUID(s.id()))),m_Name=name,m_DefaultRefNameVersion=1,m_RefNameGeneratedByDisplayName=name,m_DefaultReferenceName=ref,m_OverrideReferenceName=ref,m_GeneratePropertyBlock=True,m_UseCustomSlotLabel=False,m_CustomSlotLabel='',m_DismissedVersion=0,m_Precision=0,overrideHLSLDeclaration=False,hlslDeclarationOverride=0,m_Hidden=False,m_Value=val)
        if kind=='f': o.update(m_FloatType=0,m_RangeValues=dict(x=0.0,y=1.0))
        if kind=='t': o['m_Value']=dict(m_SerializedTexture='',m_Guid=''); o.update(isMainTexture=False,useTilingAndOffset=False,useTexelSize=True,isHDR=False,m_Modifiable=True,m_DefaultType=0)
        if kind=='c': o.update(isMainColor=False,m_ColorMode=1)
        s.b.append(o); s.props.append(pid)
        z=dict(x=0.,y=0.,z=0.,w=0.)
        sl=s.slot('Texture2D',0,name,1,ref='Out',m_BareResource=False) if kind=='t' else s.slot('Vector1',0,name,1,0.0,ref='Out') if kind=='f' else s.slot('Vector4',0,name,1,z,ref='Out')
        return s.node('PropertyNode','Property',[sl],pos=(-900,y),m_Property=dict(m_Id=pid))
    def func(s,name,ins,outs):
        z={'Vector1':0.0,'Vector2':dict(x=0.,y=0.),'Vector3':dict(x=0.,y=0.,z=0.),'Vector4':dict(x=0.,y=0.,z=0.,w=0.)}
        sl=[s.slot(t,i,n,0,z[t]) if t in z else s.slot('Texture2DInput',i,n,0,m_BareResource=False,m_Texture=dict(m_SerializedTexture='',m_Guid=''),m_DefaultType=0) for i,(n,t,_,_) in enumerate(ins)]
        sl+=[s.slot(t,len(ins)+i,n,1,z[t]) for i,(n,t) in enumerate(outs)]
        f=s.node('CustomFunctionNode',name+' (Custom Function)',sl,ver=1,pos=(-450,0),m_SourceType=0,m_FunctionName=name,m_FunctionSource=HLSL,m_FunctionSourceUsePragmas=True,m_FunctionBody='')
        for i,(_,_,n,si) in enumerate(ins): s.edge(n,si,f,i)
        return f,len(ins)
    def save(s,color,alpha=None,surface=0,mode=0,lit=None):
        def block(desc,sl): return s.node('BlockNode',desc,[sl],m_SerializedDescriptor=desc)
        z=dict(x=0.,y=0.,z=0.)
        v=[block('VertexDescription.'+n,s.slot(n,0,n,0,z,stage=1,m_Space=0)) for n in('Position','Normal','Tangent')]
        g=dict(x=.5,y=.5,z=.5)
        bc=block('SurfaceDescription.BaseColor',s.slot('ColorRGB',0,'Base Color',0,g,stage=2,ref='BaseColor',m_ColorMode=0,m_DefaultColor=dict(r=.5,g=.5,b=.5,a=1.)))
        fr=[bc]; s.edge(*color,bc,0)
        if surface:
            a=block('SurfaceDescription.Alpha',s.slot('Vector1',0,'Alpha',0,1.0,stage=2)); fr.append(a); s.edge(*alpha,a,0)
        if lit:
            for n,(src,kind) in lit.items():
                if kind=='n': sl=s.slot('Normal',0,'Normal (World Space)',0,z,stage=2,ref='NormalWS',m_Space=2)
                elif kind=='c': sl=s.slot('ColorRGB',0,n,0,z,stage=2,m_ColorMode=1,m_DefaultColor=dict(r=0.,g=0.,b=0.,a=1.))
                else: sl=s.slot('Vector1',0,n,0,1.0,stage=2)
                b=block('SurfaceDescription.'+n,sl); fr.append(b); s.edge(*src,b,0)
        cat=dict(m_SGVersion=0,m_Type='UnityEditor.ShaderGraph.CategoryData',m_ObjectId=s.id(),m_Name='',m_ChildObjectList=[dict(m_Id=p) for p in s.props])
        sub=dict(m_SGVersion=2,m_Type='UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget',m_ObjectId=s.id(),m_KeepLightingVariants=False,m_DefaultDecalBlending=True,m_DefaultSSAO=False)
        if lit: sub=dict(m_SGVersion=2,m_Type='UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget',m_ObjectId=sub['m_ObjectId'],m_WorkflowMode=1,m_NormalDropOffSpace=2,m_ClearCoat=False,m_BlendModePreserveSpecular=False)
        tg=dict(m_SGVersion=1,m_Type='UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget',m_ObjectId=s.id(),m_Datas=[],m_ActiveSubTarget=dict(m_Id=sub['m_ObjectId']),m_AllowMaterialOverride=False,m_SurfaceType=surface,m_ZTestMode=4,m_ZWriteControl=0,m_AlphaMode=mode,m_RenderFace=0 if surface else 2,m_AlphaClip=False,m_CastShadows=bool(lit),m_ReceiveShadows=bool(lit),m_DisableTint=False,m_Sort3DAs2DCompatible=False,m_AdditionalMotionVectorMode=0,m_AlembicMotionVectors=False,m_SupportsLODCrossFade=False,m_CustomEditorGUI='',m_SupportVFX=False)
        ref=lambda l:[dict(m_Id=i) for i in l]
        gd=dict(m_SGVersion=3,m_Type='UnityEditor.ShaderGraph.GraphData',m_ObjectId=s.id(),m_Properties=ref(s.props),m_Keywords=[],m_Dropdowns=[],m_CategoryData=ref([cat['m_ObjectId']]),m_Nodes=ref(s.nodes),m_GroupDatas=[],m_StickyNoteDatas=[],m_Edges=s.edges,
          m_VertexContext=dict(m_Position=dict(x=0.,y=0.),m_Blocks=ref(v)),m_FragmentContext=dict(m_Position=dict(x=0.,y=200.),m_Blocks=ref(fr)),
          m_PreviewData=dict(serializedMesh=dict(m_SerializedMesh='{"mesh":{"instanceID":0}}',m_Guid=''),preventRotation=False),m_Path='Aetherdrift',m_GraphPrecision=1,m_PreviewMode=2,m_OutputNode=dict(m_Id=''),m_SubDatas=[],m_ActiveTargets=ref([tg['m_ObjectId']]))
        open(f'{out}/{s.n}.shadergraph','w').write('\n\n'.join(json.dumps(o,indent=4) for o in [gd,*s.b,cat,sub,tg])+'\n')
z4=dict(x=0.,y=0.,z=0.,w=0.)
def uv(g,ch=0): return g.node('UVNode','UV',[g.slot('Vector4',0,'Out',1,z4)],pos=(-900,-300-ch*100),m_OutputChannel=ch)
def time(g): return g.node('TimeNode','Time',[g.slot('Vector1',i,n,1,0.0) for i,n in enumerate(['Time','Sine Time','Cosine Time','Delta Time','Smooth Delta'])],pos=(-900,-200))
col=lambda r,g,b:dict(r=r,g=g,b=b,a=1.)

g=G('Nebula'); u=uv(g); t=time(g)
sp=g.node('ScreenPositionNode','Screen Position',[g.slot('Vector4',0,'Out',1,z4)],pos=(-900,500),m_ScreenSpaceType=1)
sd=g.node('SceneDepthNode','Scene Depth',[g.slot('ScreenPosition',0,'UV',0,z4,m_ScreenSpaceType=0),g.slot('Vector1',1,'Out',1,0.0,stage=2)],pos=(-900,600),m_DepthSamplingMode=2)
off=g.prop('v','_LayerOffset','Layer Offset',z4,0); a=g.prop('c','_TintA','Tint A',col(.01,.09,.07),80); b=g.prop('c','_TintB','Tint B',col(.05,.45,.3),160)
d=g.prop('f','_Density','Density',.6,240); fd=g.prop('f','_FadeDistance','Fade Distance',8.,320); wt=g.prop('t','_Wisps','Wisps',None,400)
f,n=g.func('Nebula',[('UV','Vector2',u,0),('Offset','Vector4',off,0),('TintA','Vector3',a,0),('TintB','Vector3',b,0),('Density','Vector1',d,0),('Time','Vector1',t,0),('SceneDepth','Vector1',sd,1),('ScreenPos','Vector4',sp,0),('FadeDistance','Vector1',fd,0),('Wisps','T',wt,0)],[('Color','Vector3'),('Alpha','Vector1')])
g.save((f,n),(f,n+1),1,0)

z3=dict(x=0.,y=0.,z=0.)
def normal(g,space,y=300): return g.node('NormalVectorNode','Normal Vector',[g.slot('Vector3',0,'Out',1,dict(x=0.,y=0.,z=1.))],pos=(-900,y),m_Space=space)
def position(g,space,y=400): return g.node('PositionNode','Position',[g.slot('Vector3',0,'Out',1,z3)],ver=1,pos=(-900,y),m_Space=space,m_PositionSource=0)
def view(g,y=500): return g.node('ViewDirectionNode','View Direction',[g.slot('Vector3',0,'Out',1,z3)],ver=1,pos=(-900,y),m_Space=2)
def vcol(g,y=600): return g.node('VertexColorNode','Vertex Color',[g.slot('Vector4',0,'Out',1,dict(x=1.,y=1.,z=1.,w=1.))],pos=(-900,y))

g=G('RimShip'); hc=g.prop('c','_HullColor','Hull Color',col(.04,.043,.047),0); rc=g.prop('c','_RimColor','Rim Color',col(.02,.2,.14),80); gc=g.prop('c','_GlowColor','Glow Color',col(6.,2.8,.8),120); pw=g.prop('f','_RimPower','Rim Power',4.,160); ds=g.prop('f','_DetailScale','Detail Scale',1.3,200); gl=g.prop('f','_Gloss','Gloss',1.,220)
dn=g.prop('t','_DetailNormal','Detail Normal',None,240); dm=g.prop('t','_DetailMask','Detail Mask',None,280); mi=g.prop('t','_Micro','Micro',None,300)
tc=g.prop('c','_TrimColor','Trim Color',col(.30,.22,.14),320); pc=g.prop('c','_PaintColor','Paint Color',col(.34,.35,.34),340)
f,n=g.func('Hull',[('PositionOS','Vector3',position(g,0),0),('PositionWS','Vector3',position(g,4),0),('NormalWS','Vector3',normal(g,2),0),('ViewWS','Vector3',view(g),0),('Baked','Vector4',vcol(g),0),('UV','Vector2',uv(g),0),('Extra','Vector4',uv(g,1),0),('DetailNormal','T',dn,0),('DetailMask','T',dm,0),('Micro','T',mi,0),('HullColor','Vector3',hc,0),('TrimColor','Vector3',tc,0),('PaintColor','Vector3',pc,0),('RimColor','Vector3',rc,0),('GlowColor','Vector3',gc,0),('RimPower','Vector1',pw,0),('DetailScale','Vector1',ds,0),('Gloss','Vector1',gl,0)],
 [('BaseColor','Vector3'),('Normal','Vector3'),('Metallic','Vector1'),('Smoothness','Vector1'),('Emission','Vector3'),('Occlusion','Vector1')])
g.save((f,n),lit=dict(NormalWS=((f,n+1),'n'),Metallic=((f,n+2),'f'),Smoothness=((f,n+3),'f'),Emission=((f,n+4),'c'),Occlusion=((f,n+5),'f')))

g=G('Star'); f,n=g.func('Star',[('UV','Vector4',uv(g),0),('Tint','Vector4',vcol(g),0)],[('Color','Vector3'),('Alpha','Vector1')]); g.save((f,n),(f,n+1),1,2)
g=G('Flare'); c=g.prop('c','_Tint','Tint',col(1.,.62,.34),0); f,n=g.func('Flare',[('UV','Vector2',uv(g),0),('Tint','Vector3',c,0),('Time','Vector1',time(g),0)],[('Color','Vector3'),('Alpha','Vector1')]); g.save((f,n),(f,n+1),1,2)
g=G('Plume'); c=g.prop('c','_Tint','Tint',col(.2,.9,1.),0); sd=g.prop('f','_Seed','Seed',0.,80); f,n=g.func('Plume',[('UV','Vector2',uv(g),0),('Tint','Vector3',c,0),('Time','Vector1',time(g),0),('Seed','Vector1',sd,0)],[('Color','Vector3'),('Alpha','Vector1')]); g.save((f,n),(f,n+1),1,2)
g=G('Lamp'); c=g.prop('c','_Tint','Tint',col(4.,1.2,.2),0); f,n=g.func('Lamp',[('NormalWS','Vector3',normal(g,2),0),('ViewWS','Vector3',view(g),0),('Tint','Vector3',c,0)],[('Color','Vector3'),('Alpha','Vector1')]); g.save((f,n),(f,n+1),1,2)
g=G('Planet'); su=g.prop('v','_SunDirection','Sun Direction',z4,0); wt=g.prop('t','_Clouds','Clouds',None,80); gr=g.prop('c','_Grade','Grade',col(1.,1.,1.),120); rn=g.prop('f','_Rings','Rings',0.,160); f,n=g.func('Planet',[('PositionOS','Vector3',position(g,0),0),('NormalWS','Vector3',normal(g,2),0),('ViewWS','Vector3',view(g),0),('Sun','Vector3',su,0),('Clouds','T',wt,0),('Grade','Vector3',gr,0),('Rings','Vector1',rn,0)],[('Color','Vector3')]); g.save((f,n))
g=G('PlanetRing'); su=g.prop('v','_SunDirection','Sun Direction',z4,0); ce=g.prop('v','_Centre','Centre',z4,40); ra=g.prop('f','_Radius','Radius',1.,60); wt=g.prop('t','_Wisps','Wisps',None,80); f,n=g.func('PlanetRing',[('UV','Vector2',uv(g),0),('PositionWS','Vector3',position(g,4),0),('Centre','Vector3',ce,0),('Radius','Vector1',ra,0),('Sun','Vector3',su,0),('Wisps','T',wt,0)],[('Color','Vector3'),('Alpha','Vector1')]); g.save((f,n),(f,n+1),1,0)

g=G('NoiseRing'); u=uv(g); t=time(g)
f,n=g.func('NoiseRing',[('UV','Vector2',u,0),('Time','Vector1',t,0)],[('Color','Vector3'),('Alpha','Vector1')]); g.save((f,n),(f,n+1),1,2)

g=G('NoisePulse'); u=uv(g); a=g.prop('f','_PulseAge','Pulse Age',.5,0); st=g.prop('f','_PulseStrength','Pulse Strength',.5,80)
f,n=g.func('Pulse',[('UV','Vector2',u,0),('Age','Vector1',a,0),('Strength','Vector1',st,0)],[('Color','Vector3'),('Alpha','Vector1')]); g.save((f,n),(f,n+1),1,2)
