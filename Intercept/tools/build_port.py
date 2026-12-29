"""Port 17. All navigation, collision and rendering geometry share this layout."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'Contour26' / 'tools'))
from build_relay_yard import Box, build_assets, obstacle
from terrain import HILLS, bake

# Opposed bases share the same service bays, with different terrain beyond the gates.
width, height = 1728, 1344
flank = 1728
apron = 3168
extension = 5184
outer = Box((-extension, -apron, 0), (width+extension, height + apron, 2304), 'quay')
west = [(-1310, 488), (-1212, 561), (-1288, 820), (-1198, 764),
        (-1248, 670), (-1350, 876), (-1240, 407), (-1210, 944)]
west = [(x-flank,y) for x,y in west]
east = [(width-x, height-y) for x, y in west]

# Keep whole buildings together and the central districts on their authored grid.
# The two 1728-unit expansion bands and outer shorelines use whole 64/96 cells.
def expand(x,y):
    return (x+(-flank if x<-1800 else flank if x>3400 else 0),
            y+(-768 if y<=-750 else 768 if y>=1880 else 0))

def translate(box,dx):
    def move(p):return (p[0]+dx,p[1],p[2])
    return Box(move(box.low),move(box.high),box.material)

def opposite(box):
    a, b = box.low, box.high
    return Box((width-b[0], height-b[1], a[2]), (width-a[0], height-a[1], b[2]), box.material)

half = [
    # Separate headquarters and shielded core. Both foundations are solid.
    obstacle(-1810, 610, -1686, 734, 72, 'stronghold'),
    obstacle(-1124, 903, -1000, 1027, 72, 'stronghold'),
    # Open vehicle works. The static walls belong to the same BSP as the terrain.
    obstacle(-1632, 322, -1616, 608, 148, 'motorpool'),
    obstacle(-1616, 322, -1409, 338, 148, 'motorpool'),
    obstacle(-1616, 592, -1409, 608, 148, 'motorpool'),
    Box((-1633, 321, 148), (-1402, 609, 164), 'canopy'),
    # Split departure lanes, a solar farm and an elevated loading dock.
    obstacle(-1180, 238, -1080, 344, 126, 'frost'),
    obstacle(-926, 961, -800, 1112, 132, 'hangar'),
    obstacle(-696, 562, -591, 814, 114, 'signal'),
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
half[:6]=[translate(b,-flank) for b in half[:6]]

def check_bases(solids):
    """Reserve the same ground as Strongholds.CoreClearance, including overhangs."""
    for core in (half[1], opposite(half[1])):
        x,y=((core.low[i]+core.high[i])/2 for i in range(2))
        for box in solids:
            if box==core:
                continue
            dx=max(box.low[0]-x,0,x-box.high[0])
            dy=max(box.low[1]-y,0,y-box.high[1])
            if dx*dx+dy*dy<144**2:
                raise ValueError(f'Obstruction at core {(x,y)}: {box}')

# The west warehouse district gives way to a dry dock and container crane.
# Short roofed routes run through the shipping shed. Vehicles skirt the hull.
boxes = half + [opposite(box) for box in half[:6]] + [
    obstacle(442,830,584,969,248,'tower'),
    Box((428,816,248),(598,983,266),'light'),
    Box((416,804,266),(610,995,287),'canopy'),
    obstacle(2584,362,2696,488,125,'hangar'),
    obstacle(2537,848,2576,1024,141,'slate'),
    obstacle(2400,1118,2488,1260,118,'frost'),
    obstacle(1856,213,2010,277,115,'hangar'),
    obstacle(1718,876,1760,1036,80,'slate'),
    obstacle(1232,420,1328,484,73,'frost'),
    obstacle(1660,-650,1864,-556,141,'hangar'),
    obstacle(2454,-622,2516,-344,126,'signal'),
    obstacle(2501,1723,2632,1795,127,'hangar'),
]
def steel(x,y,z,X,Y,Z,m):
    boxes.append(Box((x,y,z),(X,Y,Z),m))

# Three tiers of the grounded survey ship and a raised wheelhouse.
steel(1360,1270,0,2040,1450,114,'keel')
steel(1294,1305,0,1360,1415,114,'keel')
steel(1252,1335,0,1294,1385,106,'keel')
steel(1796,1284,114,2008,1436,191,'bridge')
steel(1775,1271,191,2029,1449,243,'bridge')
steel(1810,1290,243,2000,1430,253,'canopy')
steel(1888,1350,253,1904,1366,352,'signal')
steel(1851,1355,314,1941,1362,318,'light')
steel(1884,1346,352,1908,1370,364,'light')
steel(1752,1332,114,1796,1388,268,'canopy')
steel(1746,1328,245,1798,1392,258,'cargo')
# Deck rails and bow fairleads.
for y in (1274,1441):
    for x in range(1364,1788,78):
        steel(x,y,114,x+4,y+4,142,'canopy')
    steel(1364,y,142,1758,y+4,145,'bridge')
for y in (1311,1394):steel(1310,y,114,1332,y+14,131,'signal')
for x in (1452,1560,1668):steel(x,1280,114,x+90,1440,164,'cargo' if x!=1560 else 'frost')
# Loading gantry straddles the east service lane next to the ship.
for x in (1438,1548):
    for y in (970,1618):
        steel(x,y,0,x+35,y+40,267,'gantry')
        steel(x-12,y-10,0,x+47,y+50,43,'slate')
    steel(x,765,267,x+35,1700,302,'gantry')
for y in (788,1105,1470,1643):
    steel(1438,y,268,1583,y+22,297,'gantry')
steel(1425,992,302,1596,1090,343,'bridge')
for x in (1466,1550):steel(x,877,182,x+4,881,279,'canopy')
steel(1450,854,172,1572,902,186,'gantry')
steel(1444,831,124,1579,925,172,'cargo')
# The south approach has a protected footpath along the loading shed.
for x in (1090,1498):
    for y in (-72,137):steel(x,y,0,x+36,y+36,123,'slate')
steel(1080,-86,123,1546,185,141,'canopy')
steel(1204,-78,0,1320,-23,77,'cargo')
steel(1364,84,0,1482,148,91,'frost')

# Staggered breakwaters, rear train yards and an open ore loading route.
for x,y,w,d,h,skin in [
    (-2376,263,278,98,112,'hangar'),(-2110,946,92,332,184,'signal'),
    (-2491,-644,331,113,84,'frost'),(-1899,-1250,162,94,105,'cargo'),
    (-1577,-421,95,122,147,'signal'),(-2250,2008,207,323,162,'slate'),
    (-1410,2470,272,92,120,'hangar'),(-636,2263,82,350,185,'signal'),
    (22,2140,150,108,77,'frost'),(858,2464,109,340,141,'hangar'),
    (1612,2250,370,119,164,'slate'),(2459,2390,492,113,130,'hangar'),
    (3600,1932,207,105,82,'frost'),(3892,956,100,308,148,'signal'),
    (3760,12,386,94,119,'hangar'),(3520,-717,267,112,151,'cargo'),
    (2782,-1171,311,148,133,'slate'),(2109,-1330,117,322,135,'hangar'),
    (1140,-1208,71,272,111,'slate'),(307,-1345,405,124,145,'hangar'),
    (-852,-1147,180,158,109,'signal')]:
    x,y=expand(x,y)
    boxes.append(obstacle(x,y,x+w,y+d,h,skin))
ridges=HILLS[1:7]+[(1300,-400,392,300,120),(1932,-222,283,257,92),
                 (2280,1513,440,186,73),(2562,1494,302,181,64),
                 (543,254,217,178,61),(1161,888,192,272,81),
                 (1825,442,307,142,58),(2655,-105,347,274,99),
                 (2804,2050,245,145,54),(3021,-246,273,208,78),
    (-593,-173,354,330,105),(-2385,-190,387,331,115),(-2248,1599,472,416,147),
    (-1136,2535,448,426,141),(-351,2059,318,306,95),(1249,2442,332,530,115),
    (2271,2380,482,372,136),(3970,2560,371,315,120),(4146,1449,336,380,112),
    (3945,-528,460,316,128),(3177,-1226,530,327,142),(2285,-999,458,498,178),
    (708,-1280,277,353,103),(-557,-1170,346,363,102),(-1554,-1305,359,280,112)]

# The outer roads reach the rear of either HQ. Break up sightlines with a
# gantry at the salt quay and long shipyard slipways at the east dry dock.
for x,y,w,d,h,skin in [
    (-3180,-1060,156,650,142,'hangar'),(-3000,-1060,185,76,83,'slate'),
    (-2816,125,105,281,104,'frost'),(-3108,940,208,122,82,'frost'),
    (-3060,2030,310,119,147,'signal'),(-1724,2995,466,102,105,'cargo'),
    (232,2960,482,131,82,'slate'),(2742,2980,124,206,150,'signal'),
    (4530,2260,117,344,136,'hangar'),(4760,1370,162,398,78,'slate'),
    (4550,252,117,270,119,'hangar'),(4770,-685,130,573,112,'hangar'),
    (4316,-1504,414,154,92,'cargo'),(3250,-1790,510,108,147,'hangar'),
    (1190,-1714,308,105,70,'frost'),(-1838,-1780,225,164,101,'signal')]:
    x,y=expand(x,y)
    boxes.append(obstacle(x,y,x+w,y+d,h,skin))
for x in (-3240-flank,-2752-flank):
    steel(x,1360,0,x+56,1440,224,'signal')
steel(-3240-flank,1360,224,-2696-flank,1440,253,'slate')
ridges.extend([(-3050,-1490,369,402,103),(-3090,580,314,238,66),
    (-937,3100,415,230,101),(1580,3090,553,246,103),
    (4800,880,299,324,78),(4780,-1170,356,385,124),
    (2400,-1730,390,236,75),(-365,-1732,495,246,106)])

ridges=[(*expand(x,y),rx,ry,h) for x,y,rx,ry,h in ridges]

# West: two long grain bunkers staggered across the rail throat. The bridge
# between grain sheds is high enough for drivers to use the north cross street.
for x,y,w,d,h in [(-2152,284,264,744,252),(-1560,1056,261,612,218),
                  (-2160,-760,534,202,166),(3180,-428,232,580,207),
                  (3612,373,296,738,247),(3500,1960,427,165,155)]:
    steel(x,y,0,x+w,y+d,h,'hangar')
    steel(x-9,y-9,h,x+w+9,y+d+9,h+14,'canopy')
    steel(x+22,y+21,h+14,x+w-22,y+44,h+31,'signal')
steel(-2080,972,192,-1392,1138,216,'gantry')
# Eastern lifting bridge with a shipping lane between its piers.
for x in (2968,3670):
    steel(x,1452,0,x+72,1560,262,'signal')
steel(2968,1452,262,3742,1560,287,'gantry')
steel(3104,1464,209,3232,1548,262,'cargo')
# Strips of hard cover on the long fire lanes. These also break sight lines
# from the old shoreline towards the defended exits at A and D.
for x,y,w,d,h,m in [
    (-2250,2053,268,131,154,'frost'),(-1308,-1855,352,165,116,'hangar'),
    (-2970,3120,139,663,157,'slate'),(-3970,2270,523,152,113,'cargo'),
    (-3408,-2440,742,188,153,'hangar'),(-443,-2673,659,182,156,'cargo'),
    (3006,-2450,180,505,164,'signal'),(3954,-1215,433,158,168,'frost'),
    (4809,-2155,536,148,177,'hangar'),(4255,3588,446,119,133,'slate'),
    (2854,3879,119,377,182,'hangar'),(-60,3869,161,301,172,'signal')]:
    boxes.append(obstacle(x,y,x+w,y+d,h,m))
ridges.extend([(-2534,1698,408,591,151),(-1522,342,440,326,118),
    (-1150,-1154,620,439,155),(-3030,-1012,530,331,122),
    (-2900,2570,502,419,163),(-1952,3600,661,522,184),
    (-2313,-2481,525,514,162),(4370,-618,590,465,170),
    (3120,772,369,420,163),(3894,2606,604,456,163),
    (3320,-1560,564,479,145),(1854,3836,495,462,161),
    (681,-2496,512,447,166),(5572,3670,674,521,148)])

if __name__ == '__main__':
    check_bases(boxes)
    build_assets(name='Port 17', outer=outer, boxes=boxes, west=west, east=east,
                 ground='dock', ceiling='night', prefix='port-', step=96,
                 route=[(-2976,670,64.03),(-2340,68,64.03),(-1752,60,64.03),(-864,548,64.03), (-824,433,64.03), (199,423,64.03), (531,403,64.03),
                        (625,406,64.03), (816,417,64.03), (864,336,64.03)],
                 labels=[['HQ', 'ШТАБ', -3476, 672], ['HQ', 'ШТАБ', 5204, 672],
                         ['SILOS','ЭЛЕВАТОР',-1980,585],['LIFT','ПОДЪЁМНИК',3420,1500],
                         ['RIDGE', 'ГРЕБЕНЬ', 364, -206], ['SHIP', 'СУДНО', 1740, 1360],
                         ['TOWER', 'ВЫШКА', 510, 900], ['PIER', 'ПИРС', 98, 869],
                         ['CRANE', 'КРАН', 1506, 948], ['SHED', 'НАВЕС', 1300, 55]],
                 output_dir=Path(__file__).resolve().parents[1] / 'assets')
    bake(Path(__file__).resolve().parents[1] / 'assets','port',ridges,boxes)
