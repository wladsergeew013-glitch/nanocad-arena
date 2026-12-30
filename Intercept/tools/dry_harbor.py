"""Authored Port 17 layout. North is the retreating sea, south the industrial hinterland.

Coordinates are world units. The wrecks, loading frames, refinery, quay walls
and half-open sheds are physical brushes. Small trim is added by HarborSet at
scene load, never used as cover. Ground polygons are convex, in paint order.
"""
from math import hypot
from build_relay_yard import Box


class DryHarbor:
    labels = [
        ('HQ', 'ШТАБ', -3476, 672), ('HQ', 'ШТАБ', 5204, 672),
        ('SALT FLAT', 'СОЛОНЧАК', -1580, 3820), ('BEACH', 'ПЛЯЖ', 3430, 3310),
        ('WEST MOLE', 'МОЛ', -1260, 1730), ('PIER 17', 'ПИРС 17', 440, 2380),
        ('SHIP', 'СУДНО', 1740, 1360), ('CRANE', 'КРАН', 1506, 948),
        ('BREAKERS', 'ВЕРФЬ', 2470, 2490), ('WRECK', 'ОСТОВ', -570, 2460),
        ('BEACON', 'МАЯК', 5605, 3350), ('SHED', 'АНГАР', -966, -342),
        ('RIDGE', 'ГРЕБЕНЬ', 364, -206), ('TERMINAL', 'ТЕРМИНАЛ', 2960, -485),
        ('TANK FARM', 'НЕФТЕБАЗА', 950, -2150), ('RAIL', 'ДЕПО', -3090, -1900),
        ('CUSTOMS', 'ТАМОЖНЯ', -1980, 620), ('LIFT', 'ПОДЪЁМНИК', 3420, 1500),
    ]
    route = [(x, y, 64.03) for x, y in (
        (-2976, 670), (-2380, 144), (-1812, 115), (-1490, 409),
        (-790, 558), (-394, 482), (76, 528), (576, 521), (857, 503))]
    # Lateral approach via F, shattered terminal B, beach G and the pier at C.
    # Do not raise a generator approach or the gate-to-core route.
    dunes = [
        (403, -207, 350, 392, 121), (-495, 1491, 481, 453, 126),
        (-1339, -515, 372, 313, 96), (-388, -751, 488, 289, 106),
        (562, 236, 186, 152, 49), (1136, 849, 197, 271, 78),
        (1817, 443, 297, 146, 54), (1300, -400, 392, 300, 120),
        (2368, 1458, 385, 186, 57), (2660, -152, 342, 255, 98),
        (-2525, 1699, 390, 568, 149), (-1724, 1412, 306, 340, 95),
        (-2952, 2540, 488, 367, 154), (-3483, 1844, 532, 451, 139),
        (-3977, 2248, 632, 328, 102), (-4643, 2754, 446, 590, 175),
        (-3900, 3380, 650, 337, 125), (-2578, 3422, 515, 366, 110),
        (-1920, 3660, 704, 388, 121), (-308, 3932, 590, 365, 108),
        (-180, 2772, 321, 374, 96), (1060, 2297, 319, 448, 97),
        (1008, 3675, 330, 362, 96), (1778, 3888, 668, 406, 127),
        (3148, 2837, 396, 543, 127), (3607, 2281, 446, 292, 94),
        (3923, 3482, 504, 441, 145), (4418, 2343, 384, 359, 102),
        (4702, 1742, 400, 296, 101), (5090, 2125, 454, 558, 153),
        (5442, 3757, 605, 483, 168), (6366, 2961, 617, 407, 149),
        (5918, 1439, 528, 432, 138), (5910, -107, 425, 543, 148),
        (6528, -2335, 524, 550, 170), (5198, -2235, 588, 413, 145),
        (4538, -853, 522, 512, 157), (3102, 770, 366, 410, 145),
        (3238, -1446, 371, 473, 140), (2372, -1052, 522, 374, 122),
        (2253, -2460, 461, 410, 135), (593, -2658, 604, 378, 128),
        (615, -1282, 421, 256, 91), (-600, -1730, 289, 372, 101),
        (-1245, -1274, 538, 383, 135), (-2128, -2344, 478, 385, 126),
        (-2251, -353, 438, 362, 98), (-3130, -819, 423, 358, 109),
        (-4194, -2007, 406, 461, 122), (-4833, -280, 400, 577, 150),
        (-4467, 1000, 444, 314, 106), (4179, 1435, 273, 282, 89),
    ]

    def __init__(self, compounds):
        self.boxes = list(compounds)
        self.ground = []
        self.details = []

    def steel(self, x, y, z, X, Y, Z, skin):
        assert x < X and y < Y and z < Z, (x, y, z, X, Y, Z)
        self.boxes.append(Box((x, y, z), (X, Y, Z), skin))

    def block(self, x, y, w, d, h, skin):
        self.steel(x, y, 0, x+w, y+d, h, skin)

    def rect(self, skin, x, y, X, Y):
        self.ground.append([skin, x, y, X, y, X, Y, x, Y])

    def roadway(self, width, *path):
        """Near the terminal the old roadway disappears into the drifts."""
        for (x, y), (a, b) in zip(path, path[1:]):
            scale = width * .5 / hypot(a-x, b-y)
            dx, dy = round((b-y)*scale), round((x-a)*scale)
            self.ground.append(['road', x+dx, y+dy, a+dx, b+dy, a-dx, b-dy, x-dx, y-dy])
            self.details.append(['road', x, y, a, b, width])

    def shore(self):
        # Runs of a broken tide mark. Three partially buried fingers reach over
        # the sand. The sea floor and the land are connected on both flanks.
        coast = [(-5184, 2470), (-4550, 2310), (-3850, 1750), (-3440, 1720),
                 (-2990, 1430), (-2460, 1470), (-2020, 1160), (-1230, 1040),
                 (-740, 955), (0, 1020), (680, 863), (1260, 945), (2220, 1070),
                 (2750, 996), (3360, 1190), (4010, 1420), (4390, 1885),
                 (4860, 2115), (5510, 2040), (6090, 2495), (6912, 2690)]
        # Adjacent polygons share their edges so the salt never draws three times.
        def tide(j, offset):
            return offset + ((j * 171) % 387 - 171 if offset else 0)
        for offset, end, skin in [(0, 635, 'strand'), (635, 1170, 'silt'), (1170, None, 'salt')]:
            for i, ((x, a), (X, b)) in enumerate(zip(coast, coast[1:])):
                self.ground.append([skin, x, a+tide(i, offset), X, b+tide(i+1, offset),
                                    X, b+tide(i+1, end) if end else 4512,
                                    x, a+tide(i, end) if end else 4512])
        # Inland freight areas. The flank roads are unevenly spaced; no
        # symmetric lines of cover face each other across the harbour.
        for r in [(-3940, -8, -2330, 1146), (4060, 181, 5700, 1450),
                  (-2380, 71, -1500, 1162), (-1550, -786, -393, 368),
                  (1830, -821, 3040, 260), (3310, 83, 4100, 1182),
                  (-4270, -2575, -2688, -1206), (454, -2500, 1970, -1474),
                  (4566, -1673, 5860, -1154)]:
            self.rect('yard', *r)
        self.roadway(254, (-4006, 702), (-1973, 661), (-1203, 596),
                     (6, 615), (1502, 622), (3230, 633), (5638, 681))
        self.roadway(190, (-3750, 714), (-3880, -886), (-3526, -1471),
                     (-2112, -1514), (-1020, -1523), (30, -1094),
                     (1431, -1049), (1950, -1585), (3055, -1922),
                     (4259, -1526), (4816, -750), (4934, 670))
        self.roadway(164, (2084, -1594), (2211, -328), (2326, 672))
        self.roadway(154, (-1660, -1531), (-1637, -519), (-1692, 672))
        self.rect('apron', -2255, 413, 3344, 1011)
        for x, X, end in [(-1534, -928, 2720), (148, 683, 3574), (2226, 2736, 3012)]:
            self.rect('pier', x, 978, X, end)
            self.details.append(['pier', x, 1011, X, end])
        self.rect('apron', -1495, 2225, -682, 2580)
        self.rect('apron', 70, 1800, 833, 2190)
        self.rect('apron', 2172, 2292, 2954, 2626)
        self.rect('apron', 1107, 946, 1671, 1182)
        self.rect('apron', 229, 3093, 926, 3527)
        self.rect('apron', 4652, 2776, 5652, 3223)
        # Broken quay faces. Voids 230 to 550 units wide serve as beach exits.
        for x, y, w, d, h in [
            (-2220, 989, 352, 36, 53), (-1529, 1172, 42, 331, 73),
            (-1529, 1840, 42, 350, 46), (-962, 1581, 36, 372, 60),
            (-834, 990, 263, 35, 38), (-242, 989, 270, 37, 69),
            (150, 1266, 41, 301, 57), (645, 1024, 35, 403, 54),
            (652, 1820, 35, 222, 42), (157, 2413, 36, 342, 61),
            (644, 2488, 40, 350, 77), (923, 982, 222, 37, 34),
            (1844, 990, 229, 36, 42), (2255, 1510, 41, 139, 59),
            (2714, 1127, 38, 243, 43), (2711, 1982, 38, 198, 83),
            (2864, 990, 285, 42, 61), (4510, 2650, 252, 39, 49)]:
            self.block(x, y, w, d, h, 'coping')

    def freighter(self):
        # The number 17 and the open space under the trolley are gameplay
        # landmarks. Keep the shot-blocking keel at its original berth.
        put = self.steel
        put(1360, 1270, 0, 2040, 1450, 114, 'keel')
        put(1294, 1305, 0, 1360, 1415, 114, 'keel')
        put(1252, 1335, 0, 1294, 1385, 106, 'keel')
        put(1796, 1284, 114, 2008, 1436, 191, 'bridge')
        put(1775, 1271, 191, 2029, 1449, 243, 'bridge')
        put(1810, 1290, 243, 2000, 1430, 253, 'awning')
        put(1888, 1350, 253, 1904, 1366, 352, 'spar')
        put(1851, 1355, 314, 1941, 1362, 318, 'spar')
        put(1884, 1346, 352, 1908, 1370, 364, 'bridge')
        put(1752, 1332, 114, 1796, 1388, 268, 'oxide')
        put(1746, 1328, 245, 1798, 1392, 258, 'spar')
        for x in (1452, 1550, 1648):
            put(x, 1280, 114, x+90, 1440, 164, 'cargo' if x != 1550 else 'frost')
        self.details.append(['freighter', 1360, 1270, 2040, 1450, 114])
        # Portainer legs, spreader and a suspended load. Clear headroom below.
        for x in (1438, 1548):
            for y in (970, 1618):
                put(x, y, 0, x+35, y+40, 267, 'gantry')
                put(x-12, y-10, 0, x+47, y+50, 43, 'spar')
            put(x, 765, 267, x+35, 1700, 302, 'gantry')
        for y in (788, 1105, 1470, 1643):
            put(1438, y, 268, 1583, y+22, 297, 'gantry')
        put(1425, 992, 302, 1596, 1090, 343, 'bridge')
        for x in (1466, 1550):
            put(x, 877, 182, x+4, 881, 279, 'spar')
        put(1450, 854, 172, 1572, 902, 186, 'gantry')
        put(1444, 831, 124, 1579, 925, 172, 'cargo')
        self.details.append(['gantry', 1438, 970, 1583, 1658, 302])

    def wreck(self, x, y, length, width, deck, heading, bridge):
        """Longitudinal coordinate starts at the stern. Wrecks have a pinched
        bow; one is split into two solid halves with a real breach between."""
        def part(a, b, z, c, d, h, skin):
            points = [(x + heading[0]*i - heading[1]*j, y + heading[1]*i + heading[0]*j)
                      for i, j in ((a, b), (c, d))]
            xx, yy = zip(*points)
            self.steel(min(xx), min(yy), z, max(xx), max(yy), h, skin)
        r = width//2
        part(0, -r, 0, length-126, r, deck, 'wreck')
        part(length-126, -r+21, 0, length-65, r-21, deck+10, 'wreck')
        part(length-65, -r+44, 0, length-14, r-44, deck+22, 'wreck')
        if bridge:
            part(34, -r+23, deck, 193, r-23, deck+100, 'cab')
            part(14, -r-7, deck+100, 201, r+7, deck+144, 'cabin')
            part(8, -r-12, deck+144, 209, r+12, deck+153, 'spar')
            part(50, -9, deck+153, 64, 9, deck+242, 'oxide')
            part(218, -21, deck, 269, 21, deck+127, 'oxide')
            for i in range(300, length-249, 119):
                part(i, -r+8, deck, i+110, r-26, deck+65, 'frost' if i % 2 else 'cargo')
        self.details.append(['wreck', x, y, length, r, deck, *heading, int(bridge)])

    def crane(self, x, y, side, h, jib):
        # The two paths cross below the slewing platform.
        for a in (-111, 77):
            for b in (-117, 83):
                self.block(x+a, y+b, 34, 34, h, 'hoist')
                self.block(x+a-8, y+b-8, 50, 50, 43, 'spar')
        self.steel(x-128, y-130, h, x+128, y+130, h+32, 'hoist')
        self.steel(x-80, y-71, h+32, x+80, y+71, h+99, 'oxide')
        self.steel(x-135, y-80, h+99, x+135, y+80, h+128, 'hoist')
        self.steel(x+side*87-36, y-90, h+128, x+side*87+36, y-23, h+189, 'cabin')
        self.steel(x-side*101-52, y-48, h+128, x-side*101+52, y+49, h+204, 'spar')
        # The main jib blocks air traffic and shots across the lift.
        a, b = sorted((x-side*237, x+side*jib))
        self.steel(a, y-28, h+202, b, y+28, h+231, 'gantry')
        self.details.append(['crane', x, y, side, h, jib])

    def dockside(self):
        self.freighter()
        self.wreck(-730, 1699, 770, 196, 146, (0, 1), True)
        self.wreck(-735, 3080, 384, 186, 98, (0, -1), False)
        self.wreck(1452, 3140, 708, 202, 166, (0, -1), True)
        self.wreck(3758, 2942, 655, 194, 109, (-1, 0), False)
        self.wreck(-2593, 2937, 796, 211, 121, (1, 0), False)
        self.wreck(3000, 3998, 848, 212, 144, (-1, 0), True)
        self.crane(-1232, 2165, 1, 179, 498)
        self.crane(419, 1513, -1, 228, 603)
        self.crane(2479, 2100, -1, 203, 237)
        # Approaches to C/G, two breached bulkheads and the tilting hulk.
        for item in [
            (-1238, 1272, 79, 205, 87, 'cargo'), (-1400, 2610, 262, 90, 105, 'oxide'),
            (-2312, 2225, 131, 77, 58, 'coping'), (-3309, 3026, 251, 61, 97, 'oxide'),
            (233, 2039, 165, 94, 98, 'frost'), (543, 2377, 125, 64, 52, 'crate'),
            (86, 3447, 165, 61, 71, 'coping'), (700, 3197, 135, 64, 58, 'coping'),
            (1874, 2016, 73, 216, 79, 'cargo'), (2048, 3286, 279, 53, 63, 'coping'),
            (2429, 1599, 208, 39, 93, 'oxide'), (2600, 2460, 259, 94, 97, 'cargo'),
            (2784, 3250, 82, 291, 98, 'spar'), (3888, 1815, 95, 246, 122, 'cargo'),
            (4306, 2897, 84, 210, 89, 'oxide'), (5257, 3136, 101, 100, 97, 'frost'),
            (5491, 3232, 201, 202, 119, 'spar'), (5861, 2503, 100, 272, 138, 'oxide'),
            (-4373, 3615, 92, 443, 135, 'oxide'), (-987, 3764, 349, 96, 93, 'cargo')]:
            self.block(*item)
        # Stranded tug. Deck house, keel and bow are solid, with room for
        # infantry and ground vehicles between the hull and the capture ring.
        self.block(4638, 3506, 299, 117, 68, 'trawler')
        self.block(4937, 3519, 64, 92, 75, 'trawler')
        self.block(5001, 3537, 49, 56, 83, 'trawler')
        self.steel(4769, 3524, 68, 4872, 3606, 142, 'cabin')
        self.steel(4759, 3518, 142, 4879, 3612, 151, 'spar')
        self.details.append(['tug', 4638, 3565])
        # Striped, disused light on a rock east of the beach.
        self.steel(5547, 3288, 119, 5635, 3376, 371, 'beacon')
        self.steel(5520, 3263, 371, 5664, 3403, 388, 'spar')
        self.steel(5550, 3292, 388, 5632, 3372, 448, 'cabin')
        self.details.append(['light', 5591, 3332, 448])

    def shed(self, x, y, w, d, h, roof):
        # Both ends are open. Split a side wall and expose the roof trusses.
        # Alternating eaves avoid a single flat skyline behind the quays.
        self.block(x, y, w//3, 32, h, 'warehouse')
        self.block(x+w-107, y, 107, 32, h-33, 'warehouse')
        self.block(x, y+d-32, w//2, 32, h, 'warehouse')
        self.block(x+w-94, y+d-32, 94, 32, h, 'warehouse')
        self.steel(x-8, y-13, h, x+roof, y+d+13, h+14, 'awning')
        # Solid ridge behind the sloping sheets of the half-collapsed roof.
        for j in range(1, 4):
            self.steel(x, y+d*j//8, h+14+(j-1)*23, x+roof, y+d-d*j//8,
                       h+14+j*23, 'gable')
        self.steel(x+w-94, y, h-33, x+w, y+32, h, 'spar')
        self.steel(x+w-42, y, h, x+w, y+d, h+17, 'oxide')
        self.details.append(['shed', x, y, w, d, h, roof])

    def customs(self, x, y, w, d, h, gap):
        # Opposite breaches are deliberately offset. The lower storey is
        # passable in both directions. The remaining crossbeam stops fire.
        a, b = y+gap, y+gap+254
        self.block(x, y, w, gap, h, 'warehouse')
        self.steel(x-8, y-11, h, x+w+8, a+11, h+11, 'awning')
        self.block(x, b, w, y+d-b, h-61, 'warehouse')
        self.steel(x-4, b-6, h-61, x+w+9, y+d, h-48, 'awning')
        self.block(x, a, 62, 41, h-44, 'spar')
        self.block(x+62, a, w-62, 30, 45, 'coping')
        self.block(x+w-66, b-40, 66, 40, 91, 'warehouse')
        self.steel(x+19, a, 143, x+46, b, 163, 'oxide')
        self.details.append(['ruin', x, a, w, b, h])

    def inland(self):
        self.shed(-1482, -372, 747, 514, 156, 465)
        self.shed(1111, -115, 487, 330, 143, 257)
        self.shed(2294, -677, 755, 461, 180, 548)
        self.shed(-3520, -2327, 705, 474, 164, 475)
        self.shed(2069, 110, 612, 323, 177, 251)
        self.shed(4544, -1636, 739, 392, 161, 397)
        # Remnants of customs, conveyor galleries and the lifted bridge.
        self.customs(-2152, 284, 264, 744, 240, 249)
        self.customs(3612, 373, 296, 738, 235, 280)
        for x, y, w, d, h in [(-1560, 1056, 261, 322, 184),
                              (-2160, -760, 474, 202, 164), (3198, -428, 212, 580, 204),
                              (3500, 1960, 427, 165, 155)]:
            self.block(x, y, w, d, h, 'warehouse')
            self.steel(x-9, y-9, h, x+w+9, y+d+9, h+13, 'awning')
            self.steel(x+22, y+21, h+13, x+w-22, y+44, h+31, 'oxide')
        self.steel(-2080, 972, 192, -1392, 1138, 216, 'gantry')
        for x in (2968, 3670):
            self.block(x, 1452, 72, 108, 262, 'hoist')
        # The loading bridge collapsed. The opening is also clear to air traffic.
        self.steel(2968, 1452, 262, 3263, 1560, 287, 'gantry')
        self.steel(3480, 1452, 262, 3742, 1560, 287, 'gantry')
        self.steel(3104, 1464, 209, 3232, 1548, 262, 'cargo')
        self.details.append(['truss', 2988, 1463, 3263, 1549, 287, 1])
        self.details.append(['truss', 3480, 1463, 3710, 1549, 287, -1])
        self.details.append(['truss', -2080, 997, -1392, 1114, 216, 0])
        # Warped rear loading platforms and a fuel storage circuit, with gaps
        # on the old access roads. No generator is represented by scenery.
        for x, y, w, h in [(771, -2039, 240, 182), (1158, -2170, 220, 241),
                            (2050, -1880, 166, 119), (-3961, -904, 234, 176),
                            (3294, -812, 232, 198), (5422, -1271, 268, 248),
                            (-2858, -2302, 188, 131), (-2318, 3960, 198, 102)]:
            r = w//2
            # A stepped collision footprint under the circular catwalk.
            for a, b in ((r, int(r*.6)), (int(r*.6), r)):
                self.block(x-a, y-b, 2*a, 2*b, h, 'cistern')
            self.details.append(['tank', x, y, r, h])
        for item in [
            (-4312, 219, 274, 89, 113, 'warehouse'), (-3855, 1072, 179, 276, 144, 'oxide'),
            (-4584, -1596, 377, 92, 83, 'cargo'), (-3503, -2840, 508, 115, 143, 'warehouse'),
            (-2376, 263, 178, 98, 102, 'frost'), (-1217, 249, 137, 106, 100, 'cargo'),
            (-696, 562, 105, 252, 114, 'warehouse'), (-428, 916, 65, 86, 82, 'spar'),
            (-266, 270, 161, 99, 138, 'warehouse'), (129, 1285, 91, 133, 108, 'frost'),
            (336, 474, 104, 64, 178, 'warehouse'), (336, 734, 104, 72, 178, 'warehouse'),
            (754, 53, 220, 90, 180, 'warehouse'),
            (442, 830, 142, 139, 218, 'cab'), (1718, 876, 42, 160, 80, 'oxide'),
            (1232, 420, 96, 64, 73, 'frost'), (2584, 555, 112, 126, 125, 'cargo'),
            (2537, 848, 39, 176, 88, 'coping'), (2400, 1118, 88, 142, 118, 'frost'),
            (1856, 213, 154, 64, 87, 'cargo'), (3957, -271, 309, 83, 91, 'cargo'),
            # Keep full navigation cells between the ruined warehouse and the
            # Collective lab. Upgrades need access from the works to the west.
            (5828, 372, 236, 180, 133, 'warehouse'), (6264, 810, 212, 48, 101, 'coping'),
            (1653, -650, 214, 93, 141, 'warehouse'), (1166, -1585, 138, 82, 72, 'oxide'),
            (-1168, -2053, 166, 476, 161, 'warehouse'), (-84, -2487, 368, 86, 103, 'cargo'),
            (-2456, -1317, 239, 93, 116, 'oxide'), (3041, -2453, 419, 112, 154, 'warehouse'),
            (4068, -2102, 169, 337, 114, 'oxide'), (216, -927, 415, 96, 100, 'warehouse')]:
            self.block(*item)
        self.steel(421, 809, 218, 603, 988, 280, 'cabin')
        self.steel(407, 799, 280, 617, 1001, 294, 'awning')
        # Pier scales. Keep a direct infantry passage onto the central apron
        # rather than making the entire lead squad go behind the depot.
        self.steel(336, 538, 118, 440, 734, 178, 'cabin')
        self.steel(336, 474, 178, 440, 806, 192, 'spar')
        self.steel(278, 464, 192, 588, 828, 214, 'canopy')
        self.steel(-320, 244, 139, -60, 484, 155, 'canopy')
        self.details.append(['watch', 512, 901, 294])

    def layout(self):
        self.shore()
        self.dockside()
        self.inland()
