"""Walkable ruins and the two broken ends of the White Quarter tram line.

All dimensions are model units. These are solid brushes, so doors, steps and
firing lanes are present in the rendered geometry and in the movement hulls.
"""


def upper_storey(add, stairs, variant):
    """Local X ascends the stairs. The firing bay looks along local +Y."""
    # The landing and the foot of the stairs sit just beyond the first-floor
    # windows. Keep the existing east–west door line clear underneath.
    if stairs:
        for i in range(10):
            x = 36 + i * 30
            add(x, -166 + (i*3+variant)%6, 0, x+30, -80, (i+1)*15, "rubble")
        add(336, -166, 134, 450, -6, 150, "vault")
        add(422, -160, 110, 445, -6, 134, "beam")
        add(439, -166, 150, 450, -67, 181, "rubble")
        add(348, -166, 150, 439, -154, 168, "rubble")

    # The side farthest from the landing has either fallen away or lost its
    # outer corner. Retain the intact slab above the through route and bay.
    cut = (78, 111, 63, 135)[variant % 4]
    add(-7, -6, 134, 455, 205, 150, "vault")
    add(cut, 205, 134, 455, 326, 150, "vault")
    add(-7, 205, 134, cut, 236, 150, "rubble")
    add(cut-26, 236, 134, cut, 267, 150, "rubble")
    add(-7, 295, 134, cut, 326, 150, "rubble")

    # Cover behind which a crouching player disappears. The sill stays low
    # enough to aim downhill when standing. Alternate the surviving lintel.
    add(127, 297, 150, 318, 321, 187, "ruinpanel")
    add(127, 297, 187, 165, 321, 254, "ruinpanel")
    add(285, 297, 187, 318, 321, 238, "ruinpanel")
    if variant % 3 == 1:
        add(136, 297, 254, 184, 321, 269, "rubble")
        add(275, 299, 238, 318, 321, 251, "rubble")
    else:
        add(285, 297, 238, 318, 321, 254, "ruinpanel")
        add(127, 297, 254, 318, 321, 269, "lintel")
    add(318, 297, 150, 420, 321, 171, "rubble")
    add(397, 296, 171, 441, 321, 206+variant*3, "rubble")
    add(421, 229, 150, 442, 296, 178, "ruinpanel")

    # Opposite the exposed stairs, a surviving wing and portions of its
    # upper floors make an asymmetric silhouette. Each opening is real.
    width = (257, 192, 315, 225)[variant % 4]
    floor = 150
    for level in range(1 + variant % 3):
        sill = floor+36
        lintel = floor+101
        add(0, 0, floor, width, 22, sill, "ruinpanel")
        add(0, 0, sill, 32, 22, lintel, "ruinpanel")
        add(115, 0, sill, 147, 22, lintel, "ruinpanel")
        if width >= 225:
            add(width-31, 0, sill, width, 22, lintel-16*level, "ruinpanel")
        add(0, 0, lintel, width, 22, lintel+9, "lintel")
        depth = max(55, 190 - level*43 - (variant % 3)*23)
        add(0, 22, floor, 22, depth, floor+51, "ruinpanel")
        add(0, 22, floor+51, 22, depth-22, lintel+9, "ruinpanel")
        add(-6, -6, lintel+9, width+6, depth-20, lintel+19, "vault")
        add(-5, depth-20, lintel+9, width//2, depth+4, lintel+19, "rubble")
        floor += 120
        width = max(148, width-43)
    add(0, 0, floor, width, 22, floor+24, "rubble")
    add(0, 0, floor+24, width//3+8, 22, floor+55, "ruinpanel")
    add(0, 22, floor, 22, 53, floor+42, "rubble")
    add(24, 6, floor+55, 46, 22, floor+67, "rubble")


def connect_lookouts(areas, rooms, stairs):
    """Attach the ten raised bays to their streets after the terrain bake.

    The ordinary 64-unit grid only describes the ground. Above a hall the
    actors need a second, independent set of portals at the correct height.
    The single ground connection prevents routes across the roof being
    selected as shortcuts between two unrelated streets.
    """
    ground = {tuple(a["box"][:2]): a for a in areas}
    for x, y, _, landing, _, height in stairs:
        (center,) = [(b+d)//2 for a,b,c,d in rooms
                     if x in (a,c) and y in (b-122,d+122)]
        dx = 1 if landing>x else -1
        dy = 1 if center>y else -1
        uphill = 1 if dx>0 else 3
        forward = 2 if dy>0 else 0

        def link(source, direction, left, bottom, right, top, z=height):
            x0,x1 = sorted((x+dx*left, x+dx*right))
            y0,y1 = sorted((y+dy*(bottom+122), y+dy*(top+122)))
            index = len(areas)+1
            area = {"id":index, "flags":0, "box":[x0,y0,z,x1,y1,z],
                    "heights":[z,z], "links":[[source["id"],direction^2]]}
            source["links"].append([index, direction])
            areas.append(area)
            return area

        street = ground[min(x,x-64*dx), (y+32)//64*64-32]
        # A standing hull touches the next riser 16 units before its centre.
        step = link(street, uphill, 0,-142,20,-102,0)
        for i in range(10):
            start = 20 + i*30
            step = link(step, uphill, start,-142,start+30,-102,(i+1)*15)
        landing_area = link(step, uphill, 320,-134,420,-104)
        entry = link(landing_area, forward, 354,-104,404,120)
        door = link(entry, forward, 354,120,392,210)
        bay = link(door, uphill^2, 157,120,354,210)
        link(bay, forward, 185,210,266,280)
        link(bay, forward^2, 157,52,334,120)
        link(bay, uphill^2, 45,120,157,191)


def broken_wing(add, width, depth, floor, levels, wall, variant):
    """A load-bearing corner. Each intact floor carries less of the next."""
    for level in range(levels):
        # Alternate missing mullions. A wall is never painted over an opening.
        sill, lintel = floor+32, floor+98
        add(0, 0, floor, width, 24, sill, wall)
        add(0, 0, sill, 32, 24, lintel, wall)
        for x in range(108, width-21, 107):
            if x>108 and (level+variant+x)%5==0:
                continue
            add(x, 0, sill, x+22, 24, lintel, wall)
        if depth>=110 and (variant+level)%3!=1:
            add(0, 24, floor, 24, depth, sill, wall)
            add(0, depth-22, sill, 24, depth, lintel, wall)
            add(0, 24, lintel, 24, depth, lintel+12, "lintel")
        else:
            add(0, 24, floor, 24, depth, lintel+12, wall)
        if width>218 and (variant+level)%2==0:
            add(width-31, 24, floor, width-7, min(depth-24,75), lintel+12, "beam")
        elif depth>110:
            add(24, 31, floor, 78, 64, floor+21+variant%19, "rubble")
        add(0, 0, lintel, width, 24, lintel+12, "lintel")
        # A few broken floorboards projecting beyond the ceiling edge make a
        # different silhouette at each height, seen from either end of a lane.
        shelf = min(width, 120 + (level*71+variant)%121)
        add(-3, -3, lintel+12, width+3, depth-22, lintel+22, "vault")
        add(-3, depth-22, lintel+12, shelf, depth+3, lintel+22, "rubble")
        floor += 120
        width = max(139, width-42-(level*17+variant)%53)
        depth = max(66, depth-13-(level+variant)%20)

    # Stumps of the next bay carry the snow cap. Avoid a continuous cornice.
    peak = 19 + variant%35
    add(0, 0, floor, width, 24, floor+17, "rubble")
    add(0, 0, floor+17, width//2, 24, floor+peak, wall)
    if variant%2:
        add(0, 24, floor, 24, depth-15, floor+peak+21, wall)
        add(0, 0, floor+peak, 39, 24, floor+peak+47, "rubble")
    else:
        add(width-27, 0, floor+17, width, 24, floor+peak+28, wall)
        add(0, 24, floor, 24, depth-12, floor+25, "rubble")


def shattered_front(add, height, wall, breach):
    # Keep the original ground footprint. This leaves an unobstructed
    # 182 x 107 opening even where the match adds destructible masonry.
    add(0, 0, 0, 112, 37, 107, wall)
    add(0, 37, 0, 34, 168, 107, wall)
    add(112, 0, 0, 148, 37, 107, "rubble")
    add(330, 0, 0, 416, 37, 107, wall)
    add(416, 0, 0, 459, 37, 46+height%28, "rubble")
    add(80, 108, 0, 140, 151, 36, "rubble")
    add(0, 37, 107, 34, 168, 129, "lintel")
    across = breach or height%3!=0
    end = 416 if across else 194
    add(0, 0, 107, end, 37, 129, "lintel")
    add(34, 37, 107, 138, 88, 129, "vault")
    if not across:
        add(312, 0, 107, 416, 37, 129, "lintel")

    # Lower walls retain broken columns. The denser downtown rows also retain
    # one to three hollow upper storeys behind the collapsed front.
    levels = int(height>=207)+int(height>=231)+int(height>=251)
    width = min(end, 147+(height*17)%211)
    broken_wing(add, width, 155-height%37, 129, levels, wall, height)
    add(354, 0, 129, 416, 37, 149+height%62, "rubble")
    if height%4==0:
        add(379, 0, 149+height%62, 416, 37, 194+height%62, wall)


def tenement(add, length, depth, levels, wall, variant):
    """An open-ended arcade with staggered windows screening the rear bases."""
    # The full ground-floor centre line lies on the 64-unit navigation grid.
    # Both sides have firing bays, offset so they do not form a firing lane
    # clear across the house towards its own headquarters.
    front,back = [(64,168)],[(length-168,length-64)]
    if length>=500:
        front.append((206,277))
    if length>=600:
        back.insert(0,(length-274,length-205))
    for side, windows in ((0, front), (depth-18, back)):
        start = 0
        for a,b in windows:
            add(start, side, 0, a, side+18, 115, wall)
            add(a, side, 0, b, side+18, 41, wall)
            add(a, side, 94, b, side+18, 115, "beam")
            start = b
        add(start, side, 0, length, side+18, 115, wall)
    # The roof has fallen in between the two remaining wings.
    cut = length*2//3
    for x in (23, cut-32):
        add(x, 18, 97, x+23, depth-18, 115, "beam")
    add(cut-32, 18, 82, cut-9, depth//2, 97, "rubble")
    add(0, 0, 115, cut, depth, 132, "vault")
    add(cut, 0, 115, length, 18, 132, "lintel")
    add(cut, depth-18, 115, length, depth, 132, "lintel")
    add(length-82, 18, 115, length, depth-18, 132, "vault")
    add(cut, 18, 115, cut+28, depth//2, 132, "rubble")
    broken_wing(add, cut, depth, 132, levels, wall, variant)
    # A blast removed the centre, leaving a chimney above a low back wall.
    add(length-64, depth-60, 132, length-8, depth-7, 176, "rubble")
    add(length-57, depth-51, 176, length-21, depth-14, 201+variant%71, wall)
    add(length-26, 0, 132, length, depth-60, 157+variant%41, wall)
    add(max(cut, length-154), 0, 132, length-26, 18, 149+variant%22, "rubble")


def broken_viaduct(add):
    """The west car stopped at the break. The east car lost its front bogie."""
    # The four original foundations are deliberately the only ground solids.
    # Preserve the wide canal crossing and the two neighbouring archways.
    for x in (296, 568, 1104, 1472):
        add(x, 810, 0, x+72, 932, 142, "pier")
        add(x-18, 804, 142, x+90, 938, 166, "lintel")
        add(x-47, 811, 166, x+119, 928, 190, "beam")
    for a,b in ((206, 739), (1052, 1595)):
        add(a, 789, 190, b, 951, 222, "viaduct")
        for y in (802, 928):
            add(a, y, 172, b, y+9, 190, "tramsteel")
            add(a, y, 222, b, y+9, 229, "rubble")
        for y in (839, 895):
            add(a, y, 222, b, y+5, 227, "tramsteel")

    # The deck tears away unevenly. One tooth still covers the edge of the
    # canal, so a capsule cannot drop through the narrow tip of the break.
    add(739, 789, 184, 814, 922, 216, "viaduct")
    add(814, 789, 175, 883, 867, 205, "viaduct")
    add(739, 922, 182, 770, 951, 209, "rubble")
    add(814, 867, 160, 849, 886, 185, "rubble")
    add(796, 801, 150, 865, 811, 175, "tramsteel")
    add(853, 799, 119, 865, 814, 150, "tramsteel")
    add(883, 822, 181, 913, 828, 186, "tramsteel")
    add(883, 843, 190, 898, 847, 194, "tramsteel")
    add(734, 925, 160, 791, 934, 172, "tramsteel")
    add(785, 925, 129, 791, 934, 160, "tramsteel")
    add(1006, 810, 182, 1052, 951, 213, "viaduct")
    add(977, 876, 156, 1006, 951, 194, "rubble")
    add(1005, 802, 175, 1052, 811, 182, "tramsteel")
    add(962, 928, 142, 1006, 938, 156, "tramsteel")
    add(949, 889, 167, 977, 894, 172, "tramsteel")

    # Supports for the surviving catenary. The last pole has lost its arm.
    for x,top in ((251,363), (704,359), (1156,352), (1544,314)):
        add(x, 801, 229, x+9, 810, top, "tramsteel")
        if top>320:
            add(x, 810, top-9, x+9, 907, top, "tramsteel")
            add(x, 861, top-16, x+9, 879, top-9, "tramsteel")

    def chassis(a,b,y,z):
        add(a, y, z, b, y+98, z+12, "tramsteel")
        for side in (y, y+90):
            add(a, side, z+12, b, side+8, z+44, "tram")
        add(a+3, y+8, z+12, a+11, y+90, z+44, "tram")
        add(b-11, y+8, z+12, b-3, y+90, z+44, "tram")

    def bogie(x,y):
        add(x, y+4, 232, x+58, y+94, 242, "tramsteel")
        for a in (x+4, x+39):
            add(a, y+9, 227, a+15, y+87, 232, "tramsteel")

    # A gutted passenger car. The light passes through both rows of broken
    # windows. Snow has collected on the clerestory and inside the torn end.
    bogie(488, 820)
    bogie(664, 820)
    chassis(464, 753, 820, 242)
    for y in (820, 910):
        for x in (468, 514, 559, 601, 647, 692):
            if (x,y)==(601,910):
                continue
            add(x, y, 286, x+8, y+8, 320, "tram")
    add(468, 865, 286, 476, 873, 320, "tram")
    add(740, 910, 286, 749, 918, 302, "tramsteel")
    add(460, 816, 320, 714, 922, 331, "tramsteel")
    add(714, 862, 320, 737, 922, 328, "tramsteel")
    add(470, 821, 331, 707, 917, 338, "vault")
    add(478, 833, 338, 594, 909, 343, "vault")
    add(622, 842, 338, 693, 911, 342, "vault")
    add(690, 835, 254, 741, 896, 282, "rubble")
    add(753, 857, 242, 781, 871, 254, "tramsteel")

    # An offset rear coach with a crushed roof and a sheared nose hanging
    # below the track. Exposed cross-members anchor it to the surviving span.
    bogie(1184, 834)
    chassis(1057, 1265, 834, 242)
    for y in (834, 924):
        for x in (1103, 1151, 1207, 1253):
            add(x, y, 286, x+8, y+8, 313, "tram")
    add(1253, 877, 286, 1261, 885, 313, "tram")
    add(1089, 831, 313, 1269, 935, 323, "tramsteel")
    add(1104, 839, 323, 1220, 930, 331, "vault")
    add(1173, 848, 331, 1214, 913, 336, "vault")
    add(1068, 850, 254, 1096, 917, 293, "rubble")
    add(1065, 832, 293, 1101, 922, 304, "tramsteel")
    add(1006, 831, 213, 1052, 932, 239, "tramsteel")
    add(1057, 834, 227, 1107, 924, 242, "tramsteel")
    chassis(961, 1006, 828, 201)
    add(968, 829, 245, 1001, 915, 256, "rubble")
    add(986, 824, 256, 1057, 908, 267, "tramsteel")
    add(1001, 848, 267, 1045, 905, 277, "vault")
    add(946, 841, 191, 995, 853, 201, "tramsteel")
    add(980, 828, 164, 993, 863, 191, "tramsteel")
