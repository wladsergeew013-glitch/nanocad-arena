"""Port 17. All navigation, collision and rendering geometry share this layout."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'Contour26' / 'tools'))
from build_relay_yard import Box, build_assets, obstacle
from terrain import bake

# Each half is rotated by 180 degrees to give both sides the same approach options.
width, height = 1728, 1344
apron = 960
extension = 1728
outer = Box((-extension, -apron, 0), (width+extension, height + apron, 386), 'quay')
west = [(-1310, 488), (-1212, 561), (-1288, 820), (-1198, 764),
        (-1248, 670), (-1350, 876), (-1240, 407), (-1210, 944)]
east = [(width-x, height-y) for x, y in west]

def opposite(box):
    a, b = box.low, box.high
    return Box((width-b[0], height-b[1], a[2]), (width-a[0], height-a[1], b[2]), box.material)

half = [
    # The two objective plinths also block movement and line of sight.
    obstacle(-1522, 610, -1398, 734, 72, 'stronghold'),
    # Open vehicle works. The static walls belong to the same BSP as the terrain.
    obstacle(-1632, 322, -1616, 608, 148, 'slate'),
    obstacle(-1616, 322, -1409, 338, 148, 'hangar'),
    obstacle(-1616, 592, -1409, 608, 148, 'hangar'),
    Box((-1633, 321, 148), (-1402, 609, 164), 'canopy'),
    # Split departure lanes, a solar farm and an elevated loading dock.
    obstacle(-1095, 308, -1000, 476, 126, 'frost'),
    obstacle(-1022, 834, -905, 1002, 132, 'hangar'),
    obstacle(-776, 513, -657, 780, 114, 'signal'),
    obstacle(-428, 916, -363, 1002, 82, 'slate'),
    obstacle(-266, 270, -105, 369, 157, 'hangar'),
    Box((-320, 244, 157), (-60, 484, 174), 'canopy'),
    obstacle(-286, -626, -107, -540, 84, 'slate'),
    obstacle(-936, 1854, -752, 1952, 148, 'tower'),
    obstacle(129, 1285, 220, 1418, 108, 'frost'),
    obstacle(722, -747, 794, -625, 99, 'signal'),
    # Original industrial district.
    obstacle(336, 474, 440, 806, 200, 'hangar'),
    obstacle(754, 53, 974, 143, 254, 'signal'),
    obstacle(676, 314, 718, 387, 52, 'crate'),
    obstacle(1012, 276, 1084, 385, 88, 'crate'),
    # Cantilevered transit canopy above the west lane.
    Box((278, 464, 212), (588, 828, 234), 'canopy'),
    Box((345, 484, 200), (430, 794, 212), 'light'),
]
boxes = half + [opposite(box) for box in half] + [
    obstacle(775, 549, 953, 795, 273, 'tower'),
    Box((756, 530, 273), (972, 814, 289), 'light'),
    Box((743, 517, 289), (985, 827, 318), 'canopy'),
]

if __name__ == '__main__':
    build_assets(name='Port 17', outer=outer, boxes=boxes, west=west, east=east,
                 ground='dock', ceiling='night', prefix='port-', step=96,
                 route=[(-1248,670,64.03), (-864,548,64.03), (-824,433,64.03), (199,423,64.03), (531,403,64.03),
                        (625,406,64.03), (816,417,64.03), (864,336,64.03)],
                 labels=[['HQ', 'ШТАБ', -1460, 672], ['CORE', 'ЯДРО', 3188, 672],
                         ['RIDGE', 'ГРЕБЕНЬ', 364, -206], ['HEIGHTS', 'ВЫСОТА', 1240, 1528],
                         ['TOWER', 'ВЫШКА', 799, 672], ['PIER', 'ПИРС', 98, 869],
                         ['LOCK', 'ШЛЮЗ', 1492, 463]],
                 output_dir=Path(__file__).resolve().parents[1] / 'assets')
    bake(Path(__file__).resolve().parents[1] / 'assets')
