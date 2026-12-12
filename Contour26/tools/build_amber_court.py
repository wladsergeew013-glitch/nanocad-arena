"""Authored Amber Court layout for compact team rounds."""

from build_relay_yard import Box, arch, build_assets, obstacle


OUTER = Box((0, 0, 0), (1440, 1056, 285), 'plaster')
BOXES = [
    obstacle(324, 380, 456, 691, 219, 'plaster'),
    obstacle(490, 595, 738, 752, 231, 'plaster'),
    obstacle(520, 278, 805, 460, 216, 'plaster'),
    obstacle(185, 162, 256, 210, 54, 'cedar'),
    obstacle(607, 55, 704, 117, 45, 'cedar'),
    obstacle(978, 279, 1047, 353, 57, 'cedar'),
    obstacle(888, 571, 1018, 664, 66, 'ochre'),
    obstacle(1144, 505, 1240, 690, 224, 'plaster'),
    obstacle(1056, 775, 1136, 903, 192, 'plaster'),
    obstacle(1285, 554, 1360, 627, 54, 'cedar'),
    *arch(1, 835, 92),
    *arch(1, 725, 775),
]

WEST = [(124, 340), (205, 346), (136, 438), (230, 447), (240, 253)]
EAST = [(1328, 825), (1265, 902), (1350, 937), (1220, 906), (1280, 775)]


if __name__ == '__main__':
    build_assets(name='Amber Court', outer=OUTER, boxes=BOXES, west=WEST, east=EAST,
                 prefix='amber-', ground='sand', ceiling='sky',
                 route=[(240, 253, 64.02), (408, 224, 64.02), (715, 199, 64.02), (908, 198, 64.02),
                        (1086, 204, 64.02), (1103, 425, 64.02), (1098, 604, 64.02)],
                 labels=[['LONG GALLERY', 'ДЛИННАЯ ГАЛЕРЕЯ', 360, 178], ['SIDE PASSAGE', 'БОКОВОЙ ХОД', 480, 950],
                         ['COURTYARD', 'ДВОР', 846, 724], ['WEST', 'ЗАПАД', 102, 560], ['EAST', 'ВОСТОК', 1215, 990]])
