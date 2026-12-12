"""Blender background authoring tool for the rigid torso of the Prism chassis.
blender -b --factory-startup --python-exit-code 1 --python prism_blender.py -- Prism.blend
blender -b Prism.blend --python-exit-code 1 --python prism_blender.py -- --export
The named P_ objects use game units, +Z up, +Y forward. Rename optional details P_hi_*.
"""
import math
from pathlib import Path
import struct
import sys
import bpy
import bmesh

args = sys.argv[sys.argv.index("--") + 1:]
palette = dict(ink=0x101d30, shadow=0x20344e, slate=0x41607a, silver=0x95b5c5,
               ice=0xcbecf3, teal=0x118084, neon=0x50f9e3, white=0xeaffff, copper=0xff8055)
mats = {}

def surface(name, points, faces, colors, detail=False):
    key = ("P_hi_" if detail else "P_") + name
    shape = bpy.data.meshes.new(key)
    shape.from_pydata(points, [], faces)
    shape.update()
    obj = bpy.data.objects.new(key, shape)
    bpy.context.collection.objects.link(obj)
    for k in dict.fromkeys(colors):
        shape.materials.append(mats[k])
    for f, color in zip(shape.polygons, colors):
        f.material_index = shape.materials.find(color)
    mesh = bmesh.new()
    mesh.from_mesh(shape)
    bmesh.ops.recalc_face_normals(mesh, faces=list(mesh.faces))
    mesh.to_mesh(shape)
    mesh.free()

def body(name, sections, colors, n=8, detail=False):
    verts, faces, shades = [], [], []
    for i, (z, r, depth, y, x) in enumerate(sections):
        for j in range(n):
            angle = (j + .5) * math.tau / n
            verts.append((x + r * math.sin(angle), y + depth * math.cos(angle), z))
        if i:
            for j in range(n):
                u, v = (i-1)*n+j, (i-1)*n+(j+1)%n
                faces.append((u, v, v+n, u+n))
                shades.append(colors[i-1])
    end = len(verts)
    faces += [tuple(range(n)), tuple(range(end-n, end))]
    surface(name, verts, faces, shades + [colors[0],colors[-1]], detail)

def facet(name, polygon, color, depth=1.1, detail=False):
    # Closed plate with a bevel toward the back.
    x,y,z = [sum(a)/len(a) for a in zip(*polygon)]
    n = len(polygon)
    back = [(.86*(u-x)+x, v-depth, .86*(w-z)+z) for u,v,w in polygon]
    faces = [tuple(range(n)),tuple(range(n,2*n))]
    for j in range(n):
        k = (j+1)%n
        faces.append((j,k,k+n,j+n))
    surface(name, polygon+back, faces, [color,"ink"]+["shadow"]*n,detail)

def make():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for name,rgb in palette.items():
        m = bpy.data.materials.new(name)
        m.diffuse_color = [(((rgb >> shift) & 255)/255.)**2.2 for shift in (16,8,0)]+[1]
        mats[name] = m
    body("Core",[(-13,4.2,4,0,0),(-7,6,5.4,0,0),(-5,7.3,5.8,0,0),
         (2,12.5,8,0,0),(6,11.9,6.6,-1,0),(8,6,5,-1,0)],["shadow","teal","ink","slate","shadow"])
    body("Cowl",[(5,4.5,5.1,5,0),(10,7.2,7.3,4,0),(16,7.3,6.7,3,0),
         (19.8,4.3,5.6,1,0),(20.8,2.1,3,0,0)],["ink","shadow","slate","silver"])
    facet("Glass",[(-6,10.6,14),(0,12.7,16.9),(6,10.6,14),(0,14.4,6.1)],"ink",4)
    facet("Eye",[(0,13.43,15.4),(1.6,13.6,13.2),(0,14.55,9.3),(-1.6,13.6,13.2)],"neon",1.3)
    facet("Pupil",[(0,14.3,14.8),(.65,14.6,13),(0,15,11.4),(-.65,14.6,13)],"white",1.0,True)
    for s, side in ((1,"R"),(-1,"L")):
        def plate(name, corners, color, depth=1.4, hi=False):
            facet(side+"_"+name,[(s*x,y,z) for x,y,z in corners],color,depth,hi)
        plate("Brow",[(.2,12.4,16.1),(3,9.8,20.1),(8.2,5.8,15.5),(6.1,10.2,12.6)],"ice",2.4)
        plate("Lid",[(1.8,13.7,13.25),(6.1,10.8,12.6),(5,11,11.6)],"neon",1.2)
        plate("Jaw",[(1.5,14,7.2),(6.4,10,11.2),(7.7,8,9.7),(3.8,11,3.8)],"slate",2.2)
        plate("Keel",[(.8,8.4,2.8),(11.3,5.6,6.8),(9.2,6.4,-1.7),(2.3,7,-7.4)],"slate",2)
        plate("Chevron",[(1.4,9,-2.7),(9,7,3.8),(6.8,8,0),(1.5,8.4,-4.8)],"neon",1)
        plate("Shrug",[(7,6,4),(12,4,8),(18,1,5),(11,6,1)],"silver",5)
        plate("Crest",[(6,-3,6),(15,-7,7),(20,-13,19),(11,-8,14)],"teal",3)
        plate("CrestEdge",[(9,-3,8),(12,-4,14),(20,-12,19)],"neon",1,True)
        plate("Vane",[(4,-5,2),(11,-6,3),(16,-12,-12),(9,-8,-6)],"shadow",3)
        plate("Joint",[(9,6,4.3),(13,5.7,6.5),(11,6,4)],"copper",.8,True)
        plate("Vent",[(3,-7,-1),(8,-8,0),(9,-9,4),(3,-9,3)],"neon",1.8,True)
        body(side+"_Ear",[(9,1,1.8,0,s*6),(17,1.4,2.5,-1,s*7),
             (23,.16,.3,-6,s*9)],["shadow","teal"],5,True)
    bpy.context.scene.name="PRISM | torso"
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(args[0]).resolve()),compress=True)

def export():
    objects=sorted((o for o in bpy.context.scene.objects if o.type=="MESH" and o.name.startswith("P_")),key=lambda o:o.name)
    polygons=[]
    deps=bpy.context.evaluated_depsgraph_get()
    for obj in objects:
        obj=obj.evaluated_get(deps)
        mesh=obj.data
        mesh.calc_loop_triangles()
        for tri in mesh.loop_triangles:
            p=[obj.matrix_world @ mesh.vertices[i].co for i in tri.vertices]
            color=mesh.materials[tri.material_index].diffuse_color
            code=sum(round(min(1,max(0,c))**(1/2.2)*255)<<s for c,s in zip(color,(16,8,0)))
            if (p[1]-p[0]).cross(p[2]-p[0]).length<1e-5:continue
            polygons.append((obj.name.startswith("P_hi_"),code,p))
    assert 20<len(polygons)<=700,"Keep both hosts within the torso budget"
    data=bytearray(struct.pack("<4sI",b"PRS1",len(polygons)))
    for hi,code,pts in polygons:
        data.extend(struct.pack("<BI9f",hi,code,*(a for p in pts for a in p)))
    dest=Path(__file__).resolve().parents[1]/"assets"/"prism.mesh"
    dest.write_bytes(data)
    print("PRISM",len(objects),"objects",len(polygons),"triangles,",sum(not hi for hi,_,_ in polygons),"standard")

if args!=["--export"]:make()
export()
