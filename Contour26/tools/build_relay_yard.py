"""Build the original Relay Yard map and its navigation from an authored layout."""

import base64
from collections import deque
from dataclasses import dataclass
import json
from pathlib import Path


WIDTH, LENGTH, CEILING = 1728, 1152, 240


@dataclass(frozen=True)
class Box:
    low: tuple[int, int, int]
    high: tuple[int, int, int]
    material: str


def obstacle(x0, y0, x1, y1, height, material='steel'):
    return Box((x0, y0, 0), (x1, y1, height), material)


def arch(cross_axis, fixed, start):
    # Two tall piers with a stepped intrados. The vaulted parts leave the ground clear.
    parts = [(0, 42, 0), (42, 62, 132), (62, 88, 154), (88, 126, 174),
             (126, 164, 174), (164, 190, 154), (190, 210, 132), (210, 252, 0)]
    for near, far, bottom in parts:
        across = start + near, start + far
        along = fixed, fixed + 38
        x, y = (across, along) if cross_axis == 0 else (along, across)
        yield Box((x[0], y[0], bottom), (x[1], y[1], 222), 'stone')


OUTER = Box((0, 0, 0), (WIDTH, LENGTH, CEILING), 'steel')
BOXES = [
    obstacle(312, 396, 416, 652, 208, 'amber'),
    obstacle(442, 794, 590, 936, 98, 'amber'),
    obstacle(488, 238, 602, 418, 216),
    obstacle(728, 484, 960, 682, 208, 'reactor'),
    obstacle(710, 172, 866, 276, 192, 'blue'),
    obstacle(824, 846, 926, 924, 52, 'low'),
    obstacle(1048, 724, 1214, 926, 216),
    obstacle(1104, 280, 1218, 494, 218),
    obstacle(1290, 300, 1370, 378, 56, 'low'),
    obstacle(1330, 518, 1416, 770, 208, 'blue'),
    obstacle(1472, 292, 1560, 396, 104, 'blue'),
    *arch(1, 631, 452),
    *arch(0, 950, 546),
]

WEST_SPAWNS = [(216, 410), (144, 504), (214, 572), (144, 672), (206, 742)]
EAST_SPAWNS = [(1560, 840), (1620, 730), (1510, 645), (1632, 597), (1514, 492)]


@dataclass(frozen=True)
class Surface:
    axis: int
    level: int
    normal: int
    material: str
    points: tuple


def face(box, axis, high, interior=False, material=None):
    other = ((1, 2), (2, 0), (0, 1))[axis]
    a, b = other
    level = (box.high if high else box.low)[axis]
    normal = (1 if high else -1) * (-1 if interior else 1)
    corners = ((box.low[a], box.low[b]), (box.high[a], box.low[b]),
               (box.high[a], box.high[b]), (box.low[a], box.high[b]))
    points = []
    for u, v in corners if normal > 0 else reversed(corners):
        p = [0, 0, 0]
        p[axis], p[a], p[b] = level, u, v
        points.append(tuple(p))
    return Surface(axis, level, normal, material or box.material, tuple(points))


def cut(surface, axis, level, front):
    points = []
    sign = 1 if front else -1
    previous = surface.points[-1]
    distance = sign * (previous[axis] - level)
    for point in surface.points:
        next_distance = sign * (point[axis] - level)
        if distance * next_distance < 0:
            factor = distance / (distance - next_distance)
            middle = tuple(a + (b - a) * factor for a, b in zip(previous, point))
            points.append(middle)
        if next_distance >= 0:
            points.append(point)
        previous, distance = point, next_distance
    return Surface(surface.axis, surface.level, surface.normal, surface.material, tuple(points))


class World:
    def __init__(self, outer, boxes, ground, ceiling):
        self.outer, self.boxes = outer, boxes
        self.planes, self.nodes, self.leaves, self.faces, self.clip = [], [], [], [], []
        self.plane_ids = {}
        stock = ['deck', 'ceiling', 'steel', 'blue', 'amber', 'low', 'reactor', 'stone']
        self.materials = list(dict.fromkeys(stock + [ground, ceiling, outer.material] + [box.material for box in boxes]))

    def plane(self, axis, level):
        key = (axis, level)
        if key not in self.plane_ids:
            self.plane_ids[key] = len(self.planes)
            self.planes.append([int(i == axis) for i in range(3)] + [level])
        return self.plane_ids[key]

    def record(self, surface):
        if surface.axis == 2:
            s, t = [1, 0, 0, 0], [0, 1, 0, 0]
        else:
            s, t = [int(i == 1 - surface.axis) for i in range(3)] + [0], [0, 0, 1, 0]
        return {'id': len(self.faces), 'points': surface.points,
                'normal': [surface.normal if i == surface.axis else 0 for i in range(3)],
                'texture': self.materials.index(surface.material), 's': s, 't': t}

    @staticmethod
    def classify(surfaces, axis, level):
        out = [[], [], [], []]  # coincident, front, back, intersecting
        for surface in surfaces:
            a = min(p[axis] for p in surface.points)
            b = max(p[axis] for p in surface.points)
            group = 0 if a == b == level else 1 if a >= level else 2 if b <= level else 3
            out[group].append(surface)
        return out

    def bsp(self, surfaces, low, high):
        if not surfaces:
            point = tuple((a + b) / 2 for a, b in zip(low, high))
            def contains(box):
                return all(a <= p < b for a, p, b in zip(box.low, point, box.high))
            solid = not contains(self.outer) or any(map(contains, self.boxes))
            self.leaves.append(-2 if solid else -1)
            return -len(self.leaves)

        best = None
        for axis, level in sorted({(s.axis, s.level) for s in surfaces}):
            on, front, back, split = self.classify(surfaces, axis, level)
            cost = len(split) * 7 + abs(len(front) - len(back))
            if best is None or cost < best[0]:
                best = (cost, axis, level, on, front, back, split)
        _, axis, level, on, front, back, split = best
        for surface in split:
            front.append(cut(surface, axis, level, True))
            back.append(cut(surface, axis, level, False))

        node = len(self.nodes)
        self.nodes.append(None)
        first = len(self.faces)
        for surface in on:
            self.faces.append(self.record(surface))
        front_low, back_high = list(low), list(high)
        front_low[axis] = back_high[axis] = level
        f = self.bsp(front, front_low, high)
        b = self.bsp(back, low, back_high)
        self.nodes[node] = [self.plane(axis, level), f, b, first, len(on)]
        return node

    def clip_node(self, axis, level, front, back):
        self.clip.append([self.plane(axis, level), front, back])
        return len(self.clip) - 1

    def hull(self, half_height):
        clearance = (16, 16, half_height)
        head = -1
        for box in self.boxes:
            chain = -2
            for axis, margin in enumerate(clearance):
                chain = self.clip_node(axis, box.high[axis] + margin, head, chain)
                chain = self.clip_node(axis, box.low[axis] - margin, chain, head)
            head = chain
        for axis, margin in enumerate(clearance):
            head = self.clip_node(axis, self.outer.high[axis] - margin, -2, head)
            head = self.clip_node(axis, self.outer.low[axis] + margin, head, -2)
        return head


def nav_grid(outer, boxes, step):
    cells = {}
    x0, y0, _ = outer.low
    x1, y1, _ = outer.high
    for y in range((y1 - y0 + step - 1) // step):
        for x in range((x1 - x0 + step - 1) // step):
            ax, ay = max(x0 + 24, x0 + x * step), max(y0 + 24, y0 + y * step)
            bx, by = min(x1 - 24, x0 + (x + 1) * step), min(y1 - 24, y0 + (y + 1) * step)
            if ax >= bx or ay >= by:
                continue
            if any(b.low[2] <= 72 and ax < b.high[0] + 20 and bx > b.low[0] - 20 and
                   ay < b.high[1] + 20 and by > b.low[1] - 20 for b in boxes):
                continue
            cells[x, y] = {'id': len(cells) + 1, 'flags': 0, 'box': [ax, ay, 0, bx, by, 0],
                           'heights': [0, 0], 'links': []}
    offsets = [(0, -1), (1, 0), (0, 1), (-1, 0)]
    for (x, y), area in cells.items():
        for direction, (dx, dy) in enumerate(offsets):
            adjacent = cells.get((x + dx, y + dy))
            if adjacent is not None:
                area['links'].append([adjacent['id'], direction])
    by_id = {area['id']: area for area in cells.values()}
    pending, connected = deque([1]), {1}
    while pending:
        current = by_id[pending.popleft()]
        for target, _ in current['links']:
            if target not in connected:
                connected.add(target)
                pending.append(target)
    if len(connected) != len(cells):
        raise ValueError(f'Navigation must be connected. {len(cells) - len(connected)} isolated cells.')
    return list(cells.values())


def walls_ring(box, depth):
    x0, y0, _ = box.low
    x1, y1, _ = box.high
    return {'points': [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], 'depth': depth}


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, separators=(',', ':')) + '\n', encoding='utf-8')


def build_assets(*, name, outer, boxes, west, east, route, labels, prefix='', ground='deck', ceiling='ceiling', step=48,
                 output_dir=None, navigation=None, plan_boxes=None):
    assets = output_dir or Path(__file__).resolve().parents[1] / 'assets'
    assets.mkdir(exist_ok=True)
    world = World(outer, boxes, ground, ceiling)
    surfaces = [face(outer, axis, high, True, (ceiling if high else ground) if axis == 2 else outer.material)
                for axis in range(3) for high in (False, True)]
    for box in boxes:
        surfaces.extend(face(box, axis, high) for axis in range(3) for high in (False, True)
                        if axis != 2 or high or box.low[2] > 0)
    root = world.bsp(surfaces, tuple(min(-4096, v-64) for v in outer.low),
                     tuple(max(8192, v+64) for v in outer.high))
    stand, crouch = world.hull(36), world.hull(18)
    if navigation is None:
        navigation = nav_grid(outer, boxes, step)
    if plan_boxes is None:
        plan_boxes = boxes
    # This compact map loads the same conservative visibility set for every leaf.
    pvs = base64.b64encode(b'\xff' * ((len(world.leaves) + 7) // 8)).decode('ascii')
    leaf_faces = [[] for _ in world.leaves]
    leaf_faces[1] = list(range(len(world.faces)))
    spawns = [{'classname': tag, 'origin': f'{x} {y} 36'}
              for tag, team in [('info_player_deathmatch', west), ('info_player_start', east)]
              for x, y in team]
    write_json(assets / f'{prefix}scene.json', {
        'textures': [{'name': name} for name in world.materials], 'planes': world.planes,
        'nodes': world.nodes, 'leaves': world.leaves, 'root': root,
        'clipnodes': world.clip, 'playerClipRoots': [stand], 'duckClipRoots': [crouch], 'pointClipRoots': [root],
        'visibility': [pvs for _ in world.leaves], 'leafFaces': leaf_faces,
        'bounds': [outer.low, outer.high], 'navigation': navigation, 'entities': spawns, 'route': route,
        'worldFirstFace': 0, 'worldFaceCount': len(world.faces), 'faces': world.faces,
    })
    write_json(assets / f'{prefix}plan-vectors.json', {
        'bounds': [outer.low, outer.high], 'walls': [walls_ring(outer, 1)] + [walls_ring(b, 0) for b in plan_boxes if b.low[2] == 0],
        'labels': labels,
    })
    print(f'{name}: {len(world.faces)} world faces, {len(world.leaves)} BSP leaves, '
          f'{len(navigation)} linked navigation areas, {len(spawns)} spawns.')


if __name__ == '__main__':
    build_assets(name='Relay Yard', outer=OUTER, boxes=BOXES, west=WEST_SPAWNS, east=EAST_SPAWNS,
                 route=[(206, 742, 64.02), (410, 744, 64.02), (666, 748, 64.02), (744, 752, 64.02),
                        (965, 766, 64.02), (996, 636, 64.02), (1038, 538, 64.02)],
                 labels=[['GALLERY', 'ГАЛЕРЕЯ', 735, 1014], ['RELAY', 'УЗЕЛ', 790, 722],
                         ['SERVICE', 'СЕРВИС', 690, 106], ['WEST', 'ЗАПАД', 108, 316], ['EAST', 'ВОСТОК', 1514, 907]])
