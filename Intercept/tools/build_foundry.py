"""Foundry. Two open courts connected by a central gallery and two outer routes."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'Contour26' / 'tools'))
from build_relay_yard import Box, build_assets, obstacle

outer = Box((0, 0, 0), (1728, 1344, 346), 'quay')
west = [(112, 522), (196, 563), (110, 797), (198, 764), (164, 674), (76, 655), (231, 443), (221, 898)]
east = [(1728-x, 1344-y) for x, y in west]

# The open spine x=864 connects the courts. Cross-aisles at y=560 and 790
# also connect to the longer flanking paths on either side of the gallery.
boxes = [
    obstacle(315, 467, 435, 880, 204, 'hangar'),
    obstacle(1275, 510, 1395, 823, 194, 'frost'),
    obstacle(481, 155, 592, 340, 163, 'cargo'),
    obstacle(177, 251, 273, 310, 54, 'crate'),
    obstacle(493, 862, 594, 1182, 169, 'hangar'),
    obstacle(168, 1022, 287, 1112, 93, 'cargo'),
    obstacle(635, 434, 772, 499, 76, 'slate'),
    obstacle(602, 618, 789, 719, 213, 'hangar'),
    obstacle(947, 618, 1098, 719, 213, 'frost'),
    Box((598, 601, 213), (1110, 731, 236), 'canopy'),
    obstacle(962, 812, 1094, 859, 56, 'crate'),
    obstacle(655, 1031, 703, 1110, 94, 'cargo'),
    obstacle(755, 54, 973, 140, 240, 'signal'),
    obstacle(755, 1204, 973, 1290, 240, 'signal'),
    obstacle(1026, 276, 1104, 374, 78, 'crate'),
    obstacle(1170, 171, 1308, 395, 161, 'frost'),
    obstacle(1498, 268, 1602, 335, 83, 'slate'),
    obstacle(1174, 986, 1285, 1196, 176, 'cargo'),
    obstacle(1452, 970, 1527, 1053, 60, 'crate'),
]
if __name__ == '__main__':
    build_assets(name='Foundry', outer=outer, boxes=boxes, west=west, east=east,
                 ground='dock', ceiling='night', prefix='foundry-', step=48,
                 route=[(164,674,64.03), (199,401,64.03), (571,399,64.03),
                        (864,336,64.03), (864,672,64.03), (864,1008,64.03)],
                 labels=[['A', 'A', 864, 336], ['B', 'B', 864, 1008],
                         ['GALLERY', 'ГАЛЕРЕЯ', 818, 672], ['T', 'Т', 99, 690],
                         ['CT', 'КТ', 1542, 699]],
                 output_dir=Path(__file__).resolve().parents[1] / 'assets')
