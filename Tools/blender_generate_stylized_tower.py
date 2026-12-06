from pathlib import Path
from math import sin, cos, pi
import bpy
from mathutils import Vector

OUT = Path(__file__).resolve().parents[1] / 'Assets' / 'Models'
bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name, rgb, metal=0):
	m = bpy.data.materials.new(name)
	m.diffuse_color = (*rgb, 1)
	m.use_nodes = True
	shader = m.node_tree.nodes.get('Principled BSDF')
	shader.inputs['Base Color'].default_value = m.diffuse_color
	shader.inputs['Metallic'].default_value = metal
	shader.inputs['Roughness'].default_value = .55
	return m


stone = material('Honey sandstone', (.63, .416, .212))
trim = material('Sunlit sandstone', (.75, .52, .28))
wood = material('Sienna', (.255, .075, .031))


def finish(o, mat, bevel):
	o.data.materials.append(mat)
	mod = o.modifiers.new('Soft edges', 'BEVEL')
	mod.width, mod.segments = bevel, 3
	mod.harden_normals = True
	bpy.context.view_layer.objects.active = o
	bpy.ops.object.modifier_apply(modifier=mod.name)
	normal = o.modifiers.new('Face normals', 'WEIGHTED_NORMAL')
	bpy.ops.object.modifier_apply(modifier=normal.name)
	return o


def mesh(name, verts, faces):
	data = bpy.data.meshes.new(name)
	data.from_pydata(verts, [], faces)
	data.update()
	o = bpy.data.objects.new(name, data)
	bpy.context.collection.objects.link(o)
	return o


def block(name, low, high, z0, z1, mat, bevel):
	verts = [(x,y,z) for (l,r,b,t),z in [(low,z0),(high,z1)] for x,y in [(l,b),(r,b),(r,t),(l,t)]]
	faces = [(3,2,1,0),(4,5,6,7)] + [(i,(i+1)%4,4+(i+1)%4,4+i) for i in range(4)]
	return finish(mesh(name, verts, faces), mat, bevel)


def square(r):
	return (-r,r,-r,r)


# Tile each tapered course. The edges coincide; bevels alone reveal the joints.
for row,(z0,z1,r0,r1) in enumerate([(0,.32,1.23,1.20),(.31,.81,1.09,1.045),(.80,1.31,1.045,1.0),(1.30,1.81,1,.955),(1.80,2.30,.955,.91)]):
	xs = [-1,-.36,.37,1] if row%2==0 else [-1,-.06,1]
	ys = [-1,.15,1] if row%2==0 else [-1,-.33,.40,1]
	for l,r in zip(xs,xs[1:]):
		for b,t in zip(ys,ys[1:]):
			coords = (l,r,b,t)
			block('Ashlar',tuple(v*r0 for v in coords),tuple(v*r1 for v in coords),z0,z1,stone,.027)

block('Parapet deck',square(1.115),square(1.115),2.27,2.64,trim,.046)
for x,y in [(x,y) for x in [-.91,0,.91] for y in [-.91,0,.91] if x or y]:
	rect=(x-.205,x+.205,y-.205,y+.205)
	block('Merlon',rect,rect,2.59,2.97,trim,.045)

# Front follows the batter of the wall, so the door and arch stay embedded.
def facade(name, outline, depth, mat):
	verts=[(x,-1.12+.09*(z-.31)+offset,z) for offset in [-depth,.10] for x,z in outline]
	n=len(outline)
	faces=[tuple(range(n)),tuple(reversed(range(n,2*n)))] + [((i+1)%n,i,i+n,(i+1)%n+n) for i in range(n)]
	return finish(mesh(name,verts,faces),mat,.013)

spring=1.18
inner=.34
outer=.49

def arc(r,a):
	return (r*cos(a),spring+r*sin(a))

facade('Arched door',[(-inner,.31),(inner,.31)]+[arc(inner,i*pi/32) for i in range(33)],.005,wood)
for l,r in [(-outer,-inner),(inner,outer)]:
	facade('Jamb',[(l,.31),(r,.31),(r,spring),(l,spring)],.085,trim)
for k in range(7):
	angles=[pi*(k+i/4)/7 for i in range(5)]
	facade('Arch stone',[arc(outer,a) for a in angles]+[arc(inner,a) for a in reversed(angles)],.085,trim)


def join(parts, name, pivot):
	bpy.ops.object.select_all(action='DESELECT')
	for o in parts:
		o.select_set(True)
	bpy.context.view_layer.objects.active=parts[0]
	bpy.ops.object.join()
	o=bpy.context.object
	o.name=name
	bpy.context.scene.cursor.location=pivot
	bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
	return o


tower=join(list(bpy.context.scene.objects),'Tower',(0,0,0))

iron=material('Graphite iron',(.076,.071,.068),.30)
lip=material('Worn iron',(.16,.15,.14),.36)
bore=material('Muzzle interior',(.018,.015,.014))
band=material('Burnt copper',(.52,.16,.052),.24)
bpy.ops.mesh.primitive_cylinder_add(vertices=64,radius=.58,depth=.24,location=(0,0,2.74))
mount=finish(bpy.context.object,wood,.033)
saddle=block('Saddle',(-.21,.21,-.12,.27),(-.21,.21,-.12,.27),2.83,3.28,iron,.026)

# Revolve one continuous section from the back cap around the lip and into the bore.
profile=[(.51,.33),(.48,.365),(.03,.365),(.02,.373),(-.07,.373),(-.095,.352),(-.097,.264),(-.82,.25),(-.84,.307),(-1.02,.307),(-1.055,.284),(-1.055,.169),(-1.03,.154),(-.65,.154)]
n=64
verts=[(r*cos(2*pi*i/n),y,3.48+r*sin(2*pi*i/n)) for y,r in profile for i in range(n)]
faces=[tuple(reversed(range(n)))]
for j in range(len(profile)-1):
	for i in range(n):
		a=j*n+i; b=j*n+(i+1)%n
		faces.append((a,b,b+n,a+n))
faces.append(tuple(range(len(verts)-n,len(verts))))
barrel=mesh('Barrel',verts,faces)
for mat in (iron,band,lip,bore):
	barrel.data.materials.append(mat)
for p in barrel.data.polygons[1:-1]:
	j=(p.index-1)//n
	p.material_index=1 if 2<=j<=5 else 2 if 7<=j<=10 else 3 if j>=11 else 0
	p.use_smooth=profile[j][0]!=profile[j+1][0]
barrel.data.polygons[-1].material_index=3
cannon=join([mount,saddle,barrel],'Cannon',(0,0,2.64))
cannon.parent=tower

OUT.mkdir(parents=True,exist_ok=True)
bpy.context.preferences.filepaths.save_version=0
bpy.context.scene.cursor.location=(0,0,0)
view=(Vector((5,-8,5))-Vector((0,0,1.8))).to_track_quat('Z','Y')
for area in bpy.context.screen.areas:
	if area.type=='VIEW_3D':
		area.spaces.active.region_3d.view_rotation=view
		area.spaces.active.region_3d.view_location=(0,0,1.8)
		area.spaces.active.region_3d.view_distance=7
		area.spaces.active.shading.color_type='MATERIAL'
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'StylizedTower.blend'))
bpy.ops.export_scene.fbx(filepath=str(OUT/'StylizedTower.fbx'),object_types={'MESH'},bake_anim=False,bake_space_transform=True)
