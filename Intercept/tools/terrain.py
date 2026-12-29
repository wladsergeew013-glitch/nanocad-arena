"""Bake rolling ground directly into the Port BSP and the two movement hulls."""
import json
from functools import lru_cache
from math import hypot, sqrt, floor
from build_relay_yard import write_json

STEP = 96
# x, y, lateral and longitudinal radii, height in game units.
HILLS = [(-688, -124, 471, 423, 144), (-516, 1491, 481, 453, 126),
         (-1345, 1325, 276, 298, 77), (-1339, -515, 372, 313, 96),
         (-180, 2070, 405, 224, 96), (336, -749, 353, 193, 72),
         (403, -207, 350, 392, 121), (1310, -334, 416, 405, 146),
         (535, 245, 248, 198, 70), (1195, 624, 191, 188, 63)]


def height(x, y, hills):
    def peak(cx, cy, rx, ry, h):
        r = hypot((x-cx)/rx, (y-cy)/ry)
        return h*(1-r*r)**2 if r < 1 else 0
    return round(max(peak(x0, y0, rx, ry, h)
                     for x0, y0, rx, ry, h in hills))


def cut(vertices, signed):
    out = []
    a = vertices[-1]
    da = signed(*a)
    for b in vertices:
        db = signed(*b)
        if da*db < 0:
            out.append(tuple(x+(y-x)*da/(da-db) for x, y in zip(a, b)))
        if db >= 0:
            out.append(b)
        a, da = b, db
    return out


def bake(directory, prefix, hills, structures, *, full_extent=False):
    path = directory / f'{prefix}-scene.json'
    data = json.loads(path.read_text(encoding='utf-8'))
    nodes, planes = data['nodes'], data['planes']
    clip, faces = data['clipnodes'], data['faces']
    indices = {tuple(p): i for i, p in enumerate(planes)}
    ground = len(data['textures'])
    data['textures'].append({'name': 'heath'})

    def plane(values):
        key = tuple(round(v, 9) for v in values)
        if key not in indices:
            indices[key] = len(planes)
            planes.append(key)
        return indices[key]

    @lru_cache(maxsize=None)
    def cell(x, y):
        return [(x+dx,y+dy,height(x+dx,y+dy,hills))
                for dx,dy in [(0,0),(STEP,0),(STEP,STEP),(0,STEP)]]

    def z_at(x, y):
        x0, y0 = floor(x/STEP)*STEP, floor(y/STEP)*STEP
        a,b,c,d = [p[2] for p in cell(x0, y0)]
        u,v = (x-x0)/STEP, (y-y0)/STEP
        return a+(b-a)*u+(d-a)*v if u+v<=1 else c+(d-c)*(1-u)+(b-c)*(1-v)

    low, high = data['bounds']
    cells = [(x,y,cell(x,y)) for x in range(low[0],high[0],STEP)
             for y in range(low[1],high[1],STEP)
             if any(p[2] for p in cell(x,y))]

    # Reuse the same piecewise planar surface for rendering, movement, and
    # line-of-sight. Each original open BSP leaf receives only its own pieces.
    def tree(lo, hi, items, air, solid, lift=None):
        def branch(eq, front, back, first=0, count=0):
            if front == back and count == 0:
                return front
            if lift is None:
                nodes.append([plane(eq),front,back,first,count])
                return len(nodes)-1
            clip.append([plane(eq),front,back])
            return len(clip)-1

        if not items:
            return air
        for axis in sorted((0,1),key=lambda i:lo[i]-hi[i]):
            cuts = sorted({n for item in items for n in (item[axis],item[axis]+STEP)
                           if lo[axis] < n < hi[axis]})
            if not cuts:
                continue
            edge = cuts[len(cuts)//2]
            left, right = list(hi),list(lo)
            left[axis] = right[axis] = edge
            front = tree(right,hi,[it for it in items if it[axis]>=edge],air,solid,lift)
            back = tree(lo,left,[it for it in items if it[axis]<edge],air,solid,lift)
            return branch([1-axis,axis,0,edge],front,back)
        x,y,(a,b,c,d) = items[0]

        def slope(vs):
            if max(p[2] for p in vs) <= lo[2]:
                return air
            if min(p[2] for p in vs) >= hi[2]:
                return solid
            p,q,r = vs
            dx,dy,dz = (q[i]-p[i] for i in range(3))
            u,v,w = (r[i]-p[i] for i in range(3))
            n = dy*w-dz*v,dz*u-dx*w,dx*v-dy*u
            length = sqrt(sum(i*i for i in n))
            nx,ny,nz = [i/length for i in n]
            dist = nx*p[0]+ny*p[1]+nz*(p[2]+(lift or 0))
            first = len(faces)
            if lift is None:
                for i in range(3):
                    if vs: vs=cut(vs,lambda *pt: pt[i]-lo[i])
                    if vs: vs=cut(vs,lambda *pt: hi[i]-pt[i])
                if len(vs)>=3:
                    faces.append(dict(id=first,points=vs,normal=[nx,ny,nz],texture=ground,
                                      s=[1,0,0,0],t=[0,1,0,0]))
            return branch([nx,ny,nz,dist],air,solid,first,len(faces)-first)

        return branch([1,1,0,x+y+STEP],slope([b,c,d]),slope([a,b,d]))

    solid = -data['leaves'].index(-2)-1

    peak = max(hill[4] for hill in hills) if full_extent else 150

    def visit(i,lo,hi):
        if i<0:
            if data['leaves'][-i-1]!=-1 or lo[2]>=peak:
                return i
            relevant=[it for it in cells if all(it[j]<hi[j] and it[j]+STEP>lo[j] for j in (0,1))
                      and max(p[2] for p in it[2])>lo[2]]
            return tree(lo,hi,relevant,i,solid)
        node=nodes[i]
        pl=planes[node[0]]
        axis=pl[:3].index(1)
        front,back=list(lo),list(hi)
        front[axis]=back[axis]=pl[3]
        node[1]=visit(node[1],front,hi)
        node[2]=visit(node[2],lo,back)
        return i

    # The western tidal flats extend beyond the original root cell. Older
    # levels preserve their baked leaf indexing, including the snow district.
    start, end = [-4096]*3, [8192]*3
    if full_extent:
        start = [min(-4096,v-64) for v in low]
        end = [max(8192,v+64) for v in high]
    visit(data['root'],start,end)
    # Dynamic patches are indexed by leaf. Separate disjoint air cells even
    # when their contents are identical, otherwise actors would be drawn twice.
    import base64
    seen = set()
    for node in nodes:
        for index in (1, 2):
            leaf = node[index]
            if leaf >= 0 or data['leaves'][-leaf-1] != -1:
                continue
            if leaf in seen:
                data['leaves'].append(-1)
                data['leafFaces'].append([])
                node[index] = -len(data['leaves'])
            seen.add(leaf)
    n = len(data['leaves'])
    # One shared bitset for the open world, instead of O(leaves squared) copies.
    data['visibility'] = [base64.b64encode(bytes([255])*((n+7)//8)).decode('ascii')]
    for field,lift in [('playerClipRoots',36),('duckClipRoots',18)]:
        data[field].append(tree(low,high,cells,-1,-2,lift))
    for area in data['navigation']:
        x,y,_,u,v,_=area['box']
        area['box'][2],area['box'][5]=z_at(x,y),z_at(u,v)
        area['heights']=[z_at(u,y),z_at(x,v)]
    for p in data['route']:
        p[2]=64.03+z_at(*p[:2])
    data['worldFaceCount']=len(faces)
    data['leafFaces'][1]=list(range(len(faces)))
    write_json(path,data)
    plan_path=directory/f'{prefix}-plan-vectors.json'
    plan=json.loads(plan_path.read_text(encoding="utf-8"))
    plan["hills"]=hills
    # Dashed roof outlines on the tactical map come from the collision solids.
    plan["spans"]=[[*b.low[:2],*b.high[:2]] for b in structures
                   if b.material in ("viaduct","gantry","canopy") and b.low[2]>96
                   and max(b.high[i]-b.low[i] for i in (0,1))>=440]
    write_json(plan_path,plan)
    print(f'{prefix} terrain: {len(cells)} graded cells, {len(faces)} final surfaces')
