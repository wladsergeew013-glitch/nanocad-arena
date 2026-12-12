"""Port 17. All navigation, collision and rendering geometry share this layout."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'Contour26' / 'tools'))
from build_relay_yard import Box, build_assets, obstacle

# Each half is rotated by 180 degrees to give both sides the same approach options.
width, height = 1728, 1344
apron = 288
outer = Box((0, -apron, 0), (width, height + apron, 386), 'quay')
west = [(112, 522), (196, 563), (110, 797), (198, 764), (164, 674), (76, 655), (231, 443), (221, 898)]
east = [(width-x, height-y) for x, y in west]

def opposite(box):
    a, b = box.low, box.high
    return Box((width-b[0], height-b[1], a[2]), (width-a[0], height-a[1], b[2]), box.material)

half = [
    # North and south service lanes wrap around the old dock.
    obstacle(210, -160, 390, -68, 96, 'cargo'),
    obstacle(599, -93, 675, 4, 57, 'slate'),
    obstacle(980, -186, 1114, -98, 102, 'frost'),
    obstacle(1324, -45, 1547, 45, 168, 'hangar'),
    Box((970, -197, 200), (1140, 0, 220), 'canopy'),
    obstacle(336, 474, 440, 806, 200, 'hangar'),
    obstacle(140, 269, 291, 350, 60, 'slate'),
    obstacle(431, 150, 588, 298, 125, 'cargo'),
    obstacle(497, 899, 604, 1152, 166, 'frost'),
    obstacle(251, 1031, 347, 1095, 65, 'slate'),
    obstacle(604, 488, 710, 598, 82, 'slate'),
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
                 ground='dock', ceiling='night', prefix='port-', step=48,
                 route=[(164,674,64.03), (199,423,64.03), (531,403,64.03),
                        (625,406,64.03), (816,417,64.03), (864,336,64.03)],
                 labels=[['A', 'A', 864, 336], ['B', 'B', 864, 1008],
                         ['TOWER', 'ВЫШКА', 799, 672], ['PIER', 'ПИРС', 98, 869],
                         ['LOCK', 'ШЛЮЗ', 1492, 463]],
                 output_dir=Path(__file__).resolve().parents[1] / 'assets')
