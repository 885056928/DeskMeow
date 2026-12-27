import bpy, math, os
from math import sin, cos, sqrt, pi
from mathutils import Vector
from pathlib import Path
root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
# 三视图使用的坐标系是右、下、朝向观众。还原到 Blender 的 Z 向上系统。
def xyz(p):
    x,y,d=p
    return (x/560,-d/560,(982-y)/560)
arm=bpy.data.armatures.new("MapleRig")
rig=bpy.data.objects.new("MapleRig",arm)
bpy.context.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
def bone(name,head,tail,parent=None):
    b=arm.edit_bones.new(name)
    b.head=xyz(head);b.tail=xyz(tail)
    if parent:b.parent=arm.edit_bones[parent]
def digit(s,f):
    if f==4:return (152*s,500,17),(150*s,515,25),(153*s,528,27)
    x=162+6.1*f; y=[519,518,516,512][f]
    return (x*s,y,15),((x+5+f*.7)*s,y+17-f,16),((x+6+f*.9)*s,[552,556,552,542][f],21)
bone("Pelvis",(0,481,0),(0,401,0))
bone("Spine",(0,404,0),(0,219,0),"Pelvis")
bone("Head",(0,208,0),(0,54,0),"Spine")
bone("Ribbon",(0,226,54),(0,257,61),"Spine")
bone("Tail",(0,492,-50),(44,615,-143),"Pelvis")
bone("TailTip",(44,615,-143),(165,671,-90),"Tail")
for i,s in enumerate([-1,1]):
    k=str(i)
    bone("Upper"+k,(78*s,259,0),(108*s,394,0),"Spine")
    bone("Fore"+k,(108*s,394,0),(145*s,484,11),"Upper"+k)
    bone("Palm"+k,(145*s,484,11),(178*s,548,14),"Fore"+k)
    # 指根和远端分别绑定，拇指走独立的外展方向。
    for f in range(5):
        start,mid,end=digit(s,f)
        tag=k+str(f)
        bone("Finger"+tag,start,mid,"Palm"+k)
        bone("Tip"+tag,mid,end,"Finger"+tag)
    bone("Thigh"+k,(41*s,479,0),(33*s,693,0),"Pelvis")
    bone("Shin"+k,(33*s,693,0),(30*s,898,0),"Thigh"+k)
    bone("Shoe"+k,(30*s,898,0),(30*s,951,51),"Shin"+k)
    bone("Ear"+k,(56*s,72,0),(64*s,15,0),"Head")
    bone("Lock"+k,(62*s,142,51),(58*s,270,83),"Head")
    bone("Curl"+k,(73*s,150,-27),(99*s,332,-35),"Head")
    bone("Ringlet"+k,(45*s,206,62),(65*s,274,78),"Lock"+k)
    bone("CurlEnd"+k,(93*s,232,-23),(116*s,341,-31),"Curl"+k)
bone("Nape",(0,164,-52),(0,244,-71),"Head")
bone("NapeEnd",(0,244,-71),(0,341,-80),"Nape")
bone("Fringe",(-12,61,55),(65,141,62),"Head")
panels=12
for i in range(panels):
    a=2*pi*i/panels
    bone("Hem"+str(i),(55*sin(a),405,49*cos(a)),(147*sin(a),604,141*cos(a)),"Pelvis")
bpy.ops.object.mode_set(mode="OBJECT")
V=[];F=[];UV=[];weights=[];seated=[];zones=[]
# 第二套 UV 给碰撞着色器标记可动表面，边缘权重渐变，避免根部产生接缝。
zone=0
def unit(x):return max(0,min(1,x))
def blend(a,b,t):
    t=unit(t);t=t*t*(3-2*t)
    return {a:1-t,b:t}
def put(p,uv,w,seat=None):
    zones.append((zone/10,unit((p[1]-130)/68) if zone in [1,2] else unit((p[1]-415)/70) if zone==3 else 1))
    V.append(xyz(p));UV.append((uv[0]/1536,1-uv[1]/1024))
    weights.append({w:1} if isinstance(w,str) else w)
    seated.append(xyz(seat or p))
def grid(start,n,count):
    for j in range(count-1):
        for i in range(n):
            a=start+j*n+i;b=start+j*n+(i+1)%n
            F.append((a,a+n,b+n,b))
    F.append(tuple(range(start,start+n)))
    a=start+(count-1)*n
    F.append(tuple(reversed(range(a,a+n))))
# 每一圈描述高度、横向半径、纵深、中心横坐标、中心纵深。
def loft(rows,bind,paint,n=40,fold=None):
    st=len(V)
    for row in rows:
        y,r,d,x0,z0=(*row,*([0]*(5-len(row))))
        for i in range(n):
            a=2*pi*i/n;u=sin(a);v=cos(a)
            x=x0+u*r;z=z0+v*d
            p=(x,y,z);q=None
            if fold:p,q=fold(p,a)
            w=bind(y) if callable(bind) else bind
            if fold:
                # 相邻褶片沿方位平滑混合，裙腰固定，避免急停时开裂。
                part=i*panels/n;index=int(part)
                mix=unit((y-415)/79)
                w={"Pelvis":1-mix,"Hem"+str(index):mix*(1-part+index),"Hem"+str((index+1)%panels):mix*(part-index)}
            put(p,paint(x,y,u,v),w,q)
    grid(st,n,len(rows))
def solid(x,y):return lambda *a:(x,y)
def ball(x,y,z,rx,ry,rz,bind,paint,n=18):
    loft([(y-ry*cos(t*pi/12),max(.02,rx*sin(t*pi/12)),max(.02,rz*sin(t*pi/12)),x,z) for t in range(13)],bind,paint,n)
# 平行传送截面沿三维曲线前进，避免发卷和尾巴在拐弯处翻折。
def tube(path,bind,paint,n=14,steps=5):
    st=len(V);pp=list(map(Vector,path));samples=[]
    for j in range(len(pp)-1):
        a,b,c,d=pp[max(0,j-1)],pp[j],pp[j+1],pp[min(len(pp)-1,j+2)]
        for h in range(steps):
            t=h/steps
            samples.append(b+.5*t*((c-a)+t*(2*a-5*b+4*c-d+t*(-a+3*b-3*c+d))))
    samples.append(pp[-1]);axis=Vector((0,0,1))
    for j,p in enumerate(samples):
        f=(samples[min(j+1,len(samples)-1)]-samples[max(0,j-1)]).xyz.normalized()
        if abs(axis.dot(f))>.995:axis=Vector((1,0,0))
        right=f.cross(axis).normalized();axis=right.cross(f).normalized()
        v=j/(len(samples)-1)
        for i in range(n):
            a=2*pi*i/n;u=sin(a)
            pos=p.xyz+(axis*cos(a)+right*u)*max(p.w,.2)
            put(pos,paint(u,v),bind(v) if callable(bind) else bind)
    grid(st,n,len(samples))
def gold(u,v):return (1210+18*u+7*sin(v*7),60+76*v)
def honey(u,v):return (1188+18*u-4*sin(v*5),87+111*v)
skin=solid(288,167)
# 头、发箍和颈部，脸部的 UV 在眼睛周围保持正面图像素比例。
zone=4
faceStart=len(V)
loft([(44,10,12,0,-4),(51,37,41),(65,59,61),(91,74,74),(116,80,79),(133,76,77),(140,74,77),(146,72,76,0,1),(152,70,75,0,2),(156,69,73,0,4),(160,67,71,0,6),(163,66,70,0,7),(165,65,70,0,7),(167,63,69,0,8),(171,61,68,0,8),(176,57,67,0,9),(180,53,65,0,10),(184,49,62,0,13),(187,45,61,0,14),(192,37,56,0,16),(197,25,49,0,23),(201,16,35,0,35),(204,9,20,0,47),(206,1,5,0,61)],"Head",
 lambda x,y,u,v:(294+x,min(201,max(57,y))) if v>=0 else (1222-x,max(53,y)),112)
# 从侧视图还原鼻尖和下颌，保留眼睛区域的原始 UV。
for j in range(faceStart,len(V)):
    x,d,z=V[j];h=982-560*z
    if d<0:
        nose=6.5*math.exp(-((x*560/10)**2+((h-164)/5.4)**2))+2*math.exp(-((x*560/11)**2+((h-182)/3)**2))
        V[j]=seated[j]=(x,d-nose/560,z)
zone=0
loft([(160,20,20),(201,18,20),(225,22,21),(235,28,24)],"Spine",lambda x,y,u,v:(294+x,204+min(1,max(0,(y-200)/14))*5))
zone=2
# 后发带有独立的体积，发尾分束控制。
loft([(41,9,9,0,-12),(46,37,32,0,-14),(63,63,54,0,-19),(106,82,71,0,-19),(153,81,60,0,-30),(192,77,47,0,-51),(231,85,40,0,-69),(275,99,37,0,-78),(302,88,34,0,-75),(323,64,25,0,-74),(343,32,12,0,-81),(352,5,4,0,-85)],
 lambda y:blend("Head","Nape",(y-125)/72) if y<205 else blend("Nape","NapeEnd",(y-205)/95),lambda x,y,u,v:(1223-x*.94,min(299,y+6)) if abs(u)<.87 else (1223-x*.92,min(284,y+6)),64)
zone=0
loft([(23,5,4,0,11),(29,25,12,0,14),(39,36,14,0,24),(54,46,14,0,44),(66,48,10,0,56),(71,44,4,0,52)],"Head",lambda x,y,u,v:(294+x,min(77,y+7*(1-u*u))))
# 沿额头曲率铺放偏分刘海，末端可离开面部，避免转向时像贴在皮肤上。
def fringe(path,width):
    start=len(V)
    for (x,y,d),r in zip(path,width):
        for i in range(16):
            a=i*pi/8;u=sin(a)
            p=x+u*r
            z=d+r*.27*cos(a)-u*r*.35*x/50
            put((p,y,z),(294+p,min(134,y)),blend("Head","Fringe",(y-72)/60))
    grid(start,16,len(path))
fringe([(-13,56,51),(-10,66,64),(-5,79,73),(3,95,78),(18,112,78),(33,125,74),(48,135,64),(64,141,51),(80,139,40),(88,135,37)],[2,9,13,16,14,11,8,5,2,.3])
# 口袋、围裙和衣领通过正背投影，腰部和胸腔独立弯曲。
loft([(211,21,24),(220,35,36),(234,73,44),(251,83,49),(273,75,65,0,10),(293,69,79,0,16),(312,68,81,0,16),(326,66,72,0,13),(340,61,57,0,4),(374,51,45),(393,55,46),(417,63,55),(430,64,56)],lambda y:blend("Spine","Pelvis",(y-345)/70),lambda x,y,u,v:(294+x*.96,y) if v>.16 or y<270 else (1223-x*.77,y) if y>=375 else (266+u*6,354+unit((y-270)/105)*20),48)
ball(0,246,54,11,12,10,"Ribbon",lambda x,y,u,v:(294+x,y))
for s in [-1,1]:
    ball(s*13,231,54,11,9,6,"Spine",lambda x,y,u,v:(294+x,y))
zone=3
# 坐下时裙摆绕过膝盖，在大腿上方铺开，后裙收拢到坐骨下方。
def fold(p,a):
    x,y,z=p;u=sin(a);v=cos(a);k=unit((y-412)/203)
    r=1+.029*sin(18*a)*k+.015*sin(36*a)*k**4
    hem=(3*sin(a*18)+2.3*cos(36*a)-28*u*u)*k**5
    dy=y+hem
    seat=(x*r*(1+.012*k),dy-k*(101+16*v)-22*max(0,v)*sin(k*pi)+10*k*u*u,z*r+k*(92+36*v))
    return (x*r,dy,z*r),seat
loft([(395,54,46),(404,57,48),(415,66,55),(430,80,67),(455,99,83),(487,120,101),(518,139,119),(547,150,134),(563,153,140),(574,155,142),(580,154,141),(584,151,139),(587,149,138),(591,154,144),(598,158,149),(608,163,154),(613,161,152),(615,159,149),(610,154,144),(593,142,130),(554,127,119)],"Pelvis",
 lambda x,y,u,v:((294+x*.95 if v>=0 else 1223-x*.95),y-min(25,27*u*u)*unit((y-450)/150)-3),216,fold)
# 内衬向上折回，去掉横穿双腿的封底。
F.pop()
zone=0
# 后腰缎带下垂，裙面用同一组分区权重，动作中保持贴合。
zone=3
for sideSign in [-1,1]:
    start=len(V)
    for j in range(20):
        k=j/19
        y=401+k*115
        for h in range(8):
            u=h/7-.5
            x=sideSign*(9+55*k+u*(17+30*k))
            z=-sqrt(max(100,(51+70*k)**2-(x*.9)**2))-4
            a=math.atan2(x,z)%(pi*2)
            p,q=fold((x,y-u*17*k,z),a)
            part=a*panels/(2*pi);ix=int(part)
            m=unit((y-415)/79)
            put(p,(1224-sideSign*(12+48*k)+u*10,415+75*k),{"Pelvis":1-m,"Hem"+str(ix):m*(1-part+ix),"Hem"+str((ix+1)%panels):m*(part-ix)},q)
            if j and h:
                v=len(V)-1;quad=(v-9,v-1,v,v-8)
                F.append(quad if sideSign<0 else quad[::-1])
zone=0
# 背后的蝴蝶结
for s in [-1,1]:
    ball(35*s,404,-60,35,21,14,"Pelvis",lambda x,y,u,v:(1223-x,y))
ball(0,399,-73,11,10,10,"Pelvis",solid(1221,396))
tube([(0,480,-48,15),(13,534,-83,18),(58,590,-96,18),(76,632,-103,19),(97,661,-106,20),(123,675,-108,21),(149,673,-112,20),(169,660,-121,16),(178,644,-133,11),(181,634,-142,6),(181,626,-149,.5)],lambda t:blend("Tail","TailTip",(t-.28)/.38),gold,24,8)
for i,s in enumerate([-1,1]):
    k=str(i)
    def side(rows):return [(y,r,d,c*s,z) for y,r,d,c,z in rows]
    loft(side([(10,.6,.6,66,0),(16,8,5,66,0),(30,17,13,64,0),(47,25,20,60,1),(65,24,20,60,1),(79,21,17,60,0),(90,11,10,61,0)]),
         "Ear"+k,lambda x,y,u,v:(294+x*.93,min(87,y+6)) if v>=0 else (1223-x*.94,y+4))
    ball(s*53,76,57,15,11,7,"Head",lambda x,y,u,v:(294+x,y))
    def strand(path,joint,paint=gold):
        tube([(s*x,y,z,r) for x,y,z,r in path],joint,paint,16)
    def curl(t):return blend("Curl"+k,"CurlEnd"+k,(t-.28)/.46)
    def lock(t):return blend("Lock"+k,"Ringlet"+k,(t-.32)/.43)
    zone=1
    strand([(52,68,33,11),(67,110,43,12),(65,158,44,11),(46,205,53,10),(40,231,61,9),(62,249,78,7),(67,269,86,4),(59,279,85,.3)],lock,
           lambda u,v:(229+u*9,97+v*87))
    zone=2
    strand([(67,106,-15,11),(70,174,-14,15),(78,209,-30,19),(111,242,-38,15),(130,282,-38,12),(116,310,-37,8),(124,340,-36,6),(141,329,-32,.3)],curl)
    strand([(47,164,-49,15),(63,227,-64,22),(97,264,-72,18),(87,305,-71,15),(101,333,-57,12),(91,351,-52,6),(79,342,-48,.4)],curl)
    strand([(63,123,6,4),(83,162,3,3),(80,195,3,4),(124,222,-9,5),(120,247,-9,1)],curl)
    strand([(72,191,-24,4),(95,230,-16,8),(143,267,-9,5),(147,306,-3,4),(125,316,0,.4)],curl)
    # 鬓发补齐侧脸到后脑的体积，沿侧视图发流收束。
    loft(side([(61,6,15,50,14),(78,14,38,57,13),(106,19,48,61,9),(135,19,47,62,7),(164,17,41,61,4),(187,13,34,61,0),(211,10,27,60,-9),(244,3,14,68,-32)]),
         lambda y:blend("Head","Curl"+k,(y-164)/75),lambda x,y,u,v:(804-15*v,96+(y-61)*.59),32)
    zone=1
    strand([(55,82,47,4),(66,118,54,5),(63,151,57,5),(48,176,55,3),(37,180,59,.4)],lock)
    zone=2
    # 外发用错开的细束勾出卷曲轮廓和发梢。
    strand([(68,135,-13,5),(89,190,-15,9),(128,217,-17,6),(125,242,-12,3),(112,243,-12,.4)],curl,honey)
    strand([(70,201,-24,8),(107,239,-21,11),(124,281,-13,7),(143,312,-19,4),(154,302,-22,.3)],curl,honey)
    strand([(51,216,-77,9),(79,261,-88,12),(67,310,-91,10),(84,351,-83,6),(98,341,-66,.3)],curl,honey)
    strand([(28,205,-89,6),(47,253,-105,12),(35,308,-112,11),(54,340,-106,8),(50,356,-98,4),(37,351,-96,.3)],curl)
    strand([(60,104,-37,9),(65,146,-56,14),(65,178,-67,14),(87,210,-66,14),(98,240,-63,9),(89,254,-74,2)],curl,honey)
    strand([(34,118,-68,10),(45,162,-80,16),(54,201,-91,19),(77,240,-98,13),(66,276,-104,9),(74,305,-111,5),(89,301,-108,.4)],curl,gold)
    strand([(64,132,-14,2),(70,179,-36,5),(111,222,-49,4),(132,248,-43,3),(138,269,-38,.3)],curl,honey)
    strand([(73,143,-12,2),(78,189,-19,3),(107,222,-30,3),(119,247,-33,1)],curl,gold)
    zone=1
    strand([(52,114,62,4),(62,147,57,5),(52,181,58,4),(44,195,58,2),(38,197,57,.4)],lock,honey)
    zone=0
    # 泡袖、手臂、袖口、掌心和独立手指
    loft(side([(241,9,11,78,0),(249,16,24,82,0),(270,22,30,87,0),(295,26,31,91,0),(313,23,27,91,0),(325,24,26,90,0),(333,30,28,89,0),(346,26,23,88,0)]),"Upper"+k,
         lambda x,y,u,v:(749+17*v+3*u*s,min(342,max(255,y))) if v<.42 else (294+s*(91+14*u*s),min(342,max(268,y))))
    for j in [-1,1]:
        ball(s*100+j*7,324,23,7.5,9,4.5,"Upper"+k,lambda x,y,u,v:(193+9*u,y))
    ball(s*100,324,28,4,5,4,"Upper"+k,solid(192,325))
    loft(side([(316,16,16,89,0),(351,18,18,91,0),(376,17,17,101,0),(395,16,16,108,0),(416,17,17,115,2),(446,15,15,130,6),(471,11,12,141,9),(491,10,10,148,11)]),
         lambda y:blend("Upper"+k,"Fore"+k,(y-372)/43),lambda x,y,u,v:(749+10*u,min(464,max(358,y))))
    loft(side([(462,14,14,139,8),(465,15,15,140,8),(482,15,15,147,10),(488,14,14,148,11)]),"Fore"+k,lambda x,y,u,v:(749+10*u,473+unit((y-462)/26)*19))
    # 扁平掌骨过渡到五根有远端关节的手指，指尖分级收细。
    palm="Palm"+k
    loft(side([(480,9,8,145,11),(488,10,8,150,12),(499,13,8,157,13),(509,14,7,164,15),(516,12,6,169,15),(522,7,4,171,15)]),
         palm,lambda x,y,u,v:(748+u*12,505+(y-490)*.62),24)
    for f in range(5):
        a,b,c=map(Vector,digit(s,f))
        prefix=k+str(f)
        def finger(t):
            if t<.27:return blend(palm,"Finger"+prefix,t/.27)
            return blend("Finger"+prefix,"Tip"+prefix,(t-.32)/.33)
        def pad(p,r):return (*p,r*(1.14 if f==4 else .91 if f==3 else 1))
        tube([pad(a-(b-a)*.38,3.7),pad(a,3.35),pad(a.lerp(b,.68),3.03),pad(b,3.12),pad(b.lerp(c,.54),2.68),pad(c,2.15),pad(c+(c-b)*.115,.25)],finger,
             lambda u,t:(749+u*10,513+12*t),10,3)
    # 双腿共用圆滑的膝盖权重区间，脚跟固定在地平面。
    loft(side([(464,25,28,42,1),(491,40,43,42,0),(548,41,44,42,0),(606,37,38,40,0),(646,30,31,36,0),(678,26,26,34,2),(691,27,27,33,3),(705,26,26,33,0),(733,28,29,33,-5),(754,27,30,33,-6),(790,24,26,32,-5),(841,18,18,31,-2),(884,15,16,30,0),(920,17,18,30,1),(940,18,21,30,8),(959,18,26,30,25)]),
         lambda y:blend("Thigh"+k,"Shin"+k,(y-654)/75) if y<813 else blend("Shin"+k,"Shoe"+k,(y-876)/41),
         lambda x,y,u,v:(255-4*unit((y-680)/35)+9*unit((y-775)/105)+u*(15-7*unit((y-742)/110)),min(910,max(630,y))))
    loft(side([(912,15,12,30,-8),(931,19,26,30,1),(948,21,45,30,14),(958,23,57,30,28),(970,23,55,30,31),(979,20,39,30,44),(982,15,25,30,53)]),
         "Shoe"+k,lambda x,y,u,v:(264+u*11,min(978,max(962,y-2))) if v<.01 or y>=958 else (263+u*16,y-3))
    loft(side([(937,15,14,30,-7),(960,12,12,30,-8),(981,11,11,30,-9)]),"Shoe"+k,solid(266,972),16)

mesh=bpy.data.meshes.new("MapleBody")
mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new("MapleBody",mesh);bpy.context.collection.objects.link(obj)
uv=mesh.uv_layers.new(name="Portrait")
for loop in mesh.loops:uv.data[loop.index].uv=UV[loop.vertex_index]
# 跨越正背贴图的侧缝面沿同一侧边缘取色，避免把中间的白底投到四肢。
for f in mesh.polygons:
    f.use_smooth=True
    corners=[uv.data[i] for i in f.loop_indices]
    xs=[v.uv.x for v in corners]
    if max(xs)-min(xs)>.2:
        if len(xs)>4:
            for c in corners:c.uv=(.166,.47)
        else:
            for c in corners:
                if c.uv.x>.4:
                    c.uv=min((v.uv[:] for v in corners if v.uv.x<.4),key=lambda q:abs(c.uv.y-q[1]))
physics=mesh.uv_layers.new(name="Contact")
for loop in mesh.loops:physics.data[loop.index].uv=zones[loop.vertex_index]
mesh.uv_layers.active_index=0
# 统一封闭表面的法线方向
import bmesh
bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
mat=bpy.data.materials.new("MapleSilk");mat.use_nodes=True
nodes=mat.node_tree.nodes;tex=nodes.new("ShaderNodeTexImage")
tex.image=bpy.data.images.load(str(root/"Assets/Maple.png"));tex.image.pack()
bsdf=nodes.get("Principled BSDF")
bsdf.inputs["Roughness"].default_value=.82
mat.node_tree.links.new(tex.outputs[0],bsdf.inputs["Base Color"]);mesh.materials.append(mat)
groups={b.name:obj.vertex_groups.new(name=b.name) for b in arm.bones}
for i,w in enumerate(weights):
    for k,v in w.items():
        if v>0:groups[k].add([i],v,"REPLACE")
obj.shape_key_add(name="Basis")
key=obj.shape_key_add(name="Seat");key.value=0
for i,p in enumerate(seated):key.data[i].co=p
mod=obj.modifiers.new("MapleRig","ARMATURE");mod.object=rig;obj.parent=rig
bpy.context.view_layer.objects.active=obj
obj.select_set(True)
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.shading.color_type='TEXTURE'
        view=area.spaces.active.region_3d
        view.view_distance=2.55;view.view_location=(0,0,.85);view.view_rotation=(.707107,.707107,0,0);view.view_perspective='ORTHO'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/"Art/Maple.blend"))
bpy.ops.export_scene.fbx(filepath=str(root/"Assets/Maple.fbx"),object_types={'MESH','ARMATURE'},use_mesh_modifiers=False,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',path_mode='STRIP')
print("Maple",len(V),len(F),len(arm.bones))
