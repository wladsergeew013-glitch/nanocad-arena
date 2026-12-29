"""White Quarter. Reuse the two production bays and fixed objective sockets only."""
import json
from build_port import Box, build_assets, obstacle, opposite, outer, west, east, half, bake, Path, expand, check_bases
from build_relay_yard import write_json

# West is a compact rail district, east is a broad, wind-scoured escarpment.
# The shared bay is rotated. All civil structures are authored independently.
drifts = [(-754,109,399,179,118),(-1034,1508,464,225,112),
          (-180,1305,246,417,99),(-681,-697,356,170,83),
          (332,-261,229,420,108),(173,2120,518,166,87),
          (165,782,214,261,76),(476,1096,166,183,68),(-651,1847,233,304,90),
          (1455,1565,367,349,119),(2000,1310,372,253,105),
          (3104,1664,165,286,65),(2170,-424,357,565,146),
          (2558,-635,257,288,118),(1360,158,240,279,98),
          (2801,2017,281,175,79),(1770,950,198,231,69)]
structures = half[:6]+[opposite(b) for b in half[:6]]

def ruin(x,y,h,skin="masonry",turn=False,original=True):
    """Two disconnected bays, a vault above a walkable breach and a broken parapet."""
    if original:x,y=expand(x,y)
    def add(a,b,z,c,d,r,m):
        if turn: a,b,c,d=b,a,d,c
        structures.append(Box((x+a,y+b,z),(x+c,y+d,r),m))
    add(0,0,0,112,37,h,skin)
    add(0,37,0,34,168,h-62,skin)
    add(112,0,0,148,37,h-67,"rubble")
    add(330,0,0,416,37,h-96,skin)
    add(416,0,0,459,37,72,"rubble")
    add(94,0,107,361,37,129,"lintel")
    add(125,2,129,186,35,162,"rubble")
    add(13,2,h,53,31,h+20,"rubble")
    add(1,1,h-62,115,143,h-52,"lintel")
    add(80,108,0,140,151,36,"rubble")

# Tram station, row houses, collapsed central viaduct, and the north hospital.
# Co-ordinates on 64-unit navigation cells. Keep a through route between both
# side doors. Each facade has an intact sill and a lower, breached window.
rooms=[]
def hall(x,y,skin,wall,reverse=False):
    def add(a,b,z,c,d,r,m=wall):
        structures.append(Box((x+a,y+b,z),(x+c,y+d,r),m))
    for a in (0,428):
        add(a,20,0,a+20,70,134)
        add(a,250,0,a+20,300,134)
        add(a,70,103,a+20,250,134,"beam")
    for b in (0,300):
        add(0,b,0,49,b+20,134)
        add(199,b,0,249,b+20,134)
        add(399,b,0,448,b+20,134)
        for a in (49,249):
            sill=46 if (a==49)^(b>0)^reverse else 22
            add(a,b,0,a+150,b+20,sill)
            add(a,b,96,a+150,b+20,134,"beam")
    add(-7,-6,134,455,326,150,"vault")
    # Keep part of the bombed-out second storey along one side.
    edge=0 if reverse else 294
    add(0,edge,150,279,edge+26,233,skin)
    add(279,edge,150,336,edge+26,184,"rubble")
    add(20,25 if reverse else 175,150,51,144 if reverse else 294,205,skin)
    rooms.append([x,y,x+448,y+320])

hall(-960,896,"brick","station")
ruin(-429,144,216)
hall(-1088,-448,"masonry","depot",True)
ruin(316,406,269,"brick",True)
hall(192,1536,"masonry","ward")
hall(1216,-704,"brick","station",True)
hall(2368,128,"masonry","depot")
hall(2368,1344,"brick","station",True)
ruin(1832,252,239,"brick",True)
ruin(1090,1180,222,"masonry")
ruin(1984,1888,253,"brick")
ruin(2682,950,207,"masonry")
# Three spans with a frozen vehicle underpass and two narrower arcades.
# Tram is stranded above the channel. The broken east end opens onto the ridge.
def beam(x,y,z,X,Y,Z,m):
    structures.append(Box((x,y,z),(X,Y,Z),m))
for x in (296,568,1104,1472):
    beam(x,810,0,x+72,932,162,"pier")
    beam(x-18,804,138,x+90,938,166,"lintel")
    beam(x-47,804,164,x+119,938,193,"beam")
beam(206,789,190,1595,951,222,"viaduct")
for y in (802,924):
    beam(206,y,222,1595,y+9,230,"beam")
for x in (251,704,1156,1544):
    beam(x,801,228,x+9,810,360,"beam")
    beam(x,801,354,x+9,907,363,"beam")
beam(251,870,353,1553,874,356,"beam")
for x in (464,798):
    for bogie in (x+24,x+226):beam(bogie,826,227,bogie+62,913,244,"beam")
    beam(x,820,242,x+310,918,332,"tram")
    beam(x+18,830,332,x+292,908,341,"vault")
beam(774,842,252,798,899,302,"beam")
# Track approaches and bombed substation, outside the two flag aprons.
beam(1193,478,0,1241,624,151,"station")
beam(1241,478,0,1390,510,73,"rubble")
beam(1514,-99,0,1700,-61,93,"brick")
beam(1632,1659,0,1664,1797,167,"masonry")
beam(2520,674,0,2576,853,119,"frost")
structures += [
    obstacle(-862,346,-820,504,128,"masonry"),
    obstacle(-808,380,-764,426,53,"rubble"),
    obstacle(-391,1868,-291,1996,94,"frost"),
    obstacle(151,432,250,475,48,"rubble"),
    obstacle(424,72,546,128,64,"slate"),
    obstacle(-41,-357,22,-110,148,"brick"),
    obstacle(687,718,768,755,55,"rubble"),
    obstacle(624,709,687,761,117,"masonry"),
    obstacle(1762,26,1818,122,93,"brick"),
]
# A western rail terminus, narrow cuttings and a northern civic district.
ruin(-2432,-293,260,"brick")
ruin(-1510,-1042,188,"masonry",True)
ruin(-2214,1233,221,"masonry",True)
ruin(-1709,2332,252,"brick")
ruin(-448,2553,223,"masonry")
ruin(802,2130,212,"brick",True)
ruin(1776,2422,184,"masonry")
ruin(3510,1710,271,"brick",True)
ruin(3912,1138,263,"brick")
ruin(3620,26,191,"masonry")
ruin(2769,-1220,253,"brick")
ruin(1058,-1314,229,"masonry",True)
ruin(30,-1050,238,"brick")
drifts.extend([(-2340,-1060,371,469,119),(-1922,389,351,231,124),
    (-2200,1767,361,436,136),(-1330,2620,551,339,130),
    (-116,2272,346,293,89),(1150,2656,409,317,147),
    (2450,2560,430,300,126),(3940,2170,300,450,98),
    (3974,1439,366,306,132),(4078,-361,393,464,151),
    (3245,-1239,515,318,133),(2307,-1284,339,268,108),
    (558,-1219,245,426,77),(-852,-1173,446,392,167)])
# Snowed-in outer blocks create two oblique approaches to the rear workshops.
# Shelled facades leave gaps for infantry and a vehicle-wide service street.
for x,y,h,skin,turn in [
    (-3190,-1290,191,"masonry",True),(-2970,-388,175,"brick",False),
    (-3075,834,164,"brick",True),(-3195,1870,236,"masonry",False),
    (-1300,3005,190,"brick",False),(460,3025,148,"masonry",False),
    (2870,3010,176,"brick",False),(4640,2120,219,"masonry",False),
    (4810,1100,186,"brick",True),(4535,40,198,"masonry",False),
    (4780,-900,171,"masonry",True),(3500,-1800,174,"brick",False),
    (1250,-1800,173,"brick",True),(-1360,-1800,217,"masonry",True)]:
    ruin(x,y,h,skin,turn)
drifts.extend([(-3048,-886,379,365,136),(-3090,361,305,398,106),
    (-2780,2553,508,414,151),(-40,3070,314,242,73),
    (1840,3040,533,296,106),(4730,640,345,358,125),
    (4710,-1288,429,363,108),(2416,-1712,488,236,67),(-524,-1720,459,284,119)])
drifts=[(*expand(x,y),rx,ry,h) for x,y,rx,ry,h in drifts]

# The rail cut and the thermal station are separate, occupiable districts.
# Stagger the boiler halls so the open doorways cannot see into an enemy HQ.
hall(-2176,512,"brick","depot",True)
hall(3264,640,"masonry","station")
hall(-2688,2688,"masonry","station",True)
hall(3648,-1792,"brick","depot")
# A and D moved away from the original tram terminus. Each outer gate
# gets a real lookout across its flag, clear of the vehicle lane, support
# sockets and the two independent doors. Opposite facades face the advance.
hall(-2624,1024,"masonry","station",True)
hall(3968,-64,"brick","depot",True)
for x,y,w,d,h,skin in [
    (-1616,385,176,708,272,"brick"),(-2352,1350,442,168,195,"masonry"),
    (3840,292,183,632,276,"masonry"),(3030,1255,363,153,148,"brick"),
    (-2200,-785,483,156,176,"brick"),(3468,-521,495,158,168,"masonry")]:
    beam(x,y,0,x+w,y+d,h,skin)
    beam(x+9,y+8,h,x+w//2,y+d-9,h+41,"rubble")
    beam(x-6,y-7,h-53,x+w+6,y+d+7,h-37,"lintel")

for x,y,h,skin,turn in [
    (-3055,-1000,201,"brick",False),(-2020,-1904,195,"brick",True),
    (4240,2040,189,"masonry",True),(3040,2665,221,"masonry",False),
    (3832,3540,240,"brick",False),(-3007,3674,202,"masonry",True),
    (4532,-2235,196,"brick",False),(-3700,-2520,229,"masonry",False)]:
    ruin(x,y,h,skin,turn,False)
drifts.extend([(-2603,1920,550,456,175),(-1397,1907,456,310,134),
    (-1860,-1156,465,408,161),(-2840,-624,481,486,176),
    (-1567,3667,625,513,171),(-2051,-2513,614,477,155),
    (4019,-539,447,355,142),(3145,2017,491,555,184),
    (4268,2620,512,450,159),(2792,-1596,470,356,152),
    (1984,3673,530,561,170),(438,-2570,602,423,164),
    (-3771,3636,605,401,147),(5880,-2332,607,526,168)])

if __name__=="__main__":
    check_bases(structures)
    directory=Path(__file__).resolve().parents[1]/"assets"
    build_assets(name="White Quarter",outer=outer,boxes=structures,
        west=west,east=east,ground="dock",ceiling="night",prefix="glacier-",step=64,
        route=[(-2976,670,64.03),(-2250,198,64.03),(-1420,179,64.03),(-671,681,64.03),(30,648,64.03),(257,667,64.03)],
        labels=[["CANAL","КАНАЛ",857,587],["STATION","ВОКЗАЛ",-624,1068],
                ["WEST POST","КАРАУЛ",-2400,1184],["EAST POST","ДОЗОР",4192,96],
                ["RAIL CUT","РАЗЪЕЗД",-1934,692],["BOILER","КОТЕЛЬНАЯ",3547,825],
                ["VIADUCT","ВИАДУК",887,879],["HOSPITAL","БОЛЬНИЦА",418,1614],
                ["QUARRY","КАРЬЕР",2150,-400],["DEPOT","ДЕПО",2578,290],
                ["RIDGE","ХРЕБЕТ",1638,1450]],
        output_dir=directory)
    bake(directory,"glacier",drifts,structures)
    for name in ("scene","plan-vectors"):
        path=directory/f"glacier-{name}.json"
        data=json.loads(path.read_text(encoding="utf-8"))
        data["rooms"]=rooms
        write_json(path,data)
