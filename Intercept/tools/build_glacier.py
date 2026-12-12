"""White Quarter. Reuse the two production bays and fixed objective sockets only."""
import json
from build_port import Box, build_assets, obstacle, opposite, outer, west, east, half, bake, Path
from build_relay_yard import write_json

# Snow banks on the landward side of each block, leaving the frozen canal open.
drifts = [(-754, 109, 399, 179, 118), (-996, 1496, 468, 224, 112),
          (-180, 1305, 246, 417, 99), (-681, -697, 356, 170, 83),
          (332, -261, 229, 420, 108), (173, 2120, 518, 166, 87),
          (765, 1316, 200, 154, 74), (166, 782, 214, 261, 76),
          (476, 1096, 166, 183, 68), (-651, 1847, 233, 304, 90)]
structures = half[:5]

def ruin(x,y,h,skin="masonry",turn=False):
    """Two disconnected bays, a vault above a walkable breach and a broken parapet."""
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
    rooms.extend([[x,y,x+448,y+320],[1728-x-448,1344-y-320,1728-x,1344-y]])

hall(-960,896,"brick","station")
ruin(-429,144,216)
hall(-1088,-448,"masonry","depot",True)
ruin(316,406,269,"brick",True)
hall(192,1536,"masonry","ward")
ruin(1652,-743,210,"brick",True)
structures += [
    obstacle(-882,462,-840,620,128,"masonry"),
    obstacle(-808,475,-764,523,53,"rubble"),
    obstacle(-391,1868,-291,1996,94,"frost"),
    obstacle(151,432,250,475,48,"rubble"),
    obstacle(424,72,546,128,64,"slate"),
    obstacle(-41,-357,22,-110,148,"brick"),
    obstacle(687,718,768,755,55,"rubble"),
    obstacle(624,709,687,761,117,"masonry"),
    obstacle(1719,73,1774,324,129,"brick"),
]
if __name__=="__main__":
    directory=Path(__file__).resolve().parents[1]/"assets"
    build_assets(name="White Quarter",outer=outer,boxes=structures+[opposite(b) for b in structures],
        west=west,east=east,ground="dock",ceiling="night",prefix="glacier-",step=64,
        route=[(-1248,670,64.03),(-671,681,64.03),(30,648,64.03),(257,667,64.03)],
        labels=[["CANAL","КАНАЛ",857,587],["STATION","ВОКЗАЛ",-624,1068],
                ["BRIDGE","МОСТ",313,766],["HOSPITAL","БОЛЬНИЦА",418,1614]],
        output_dir=directory)
    bake(directory,"glacier",drifts)
    for name in ("scene","plan-vectors"):
        path=directory/f"glacier-{name}.json"
        data=json.loads(path.read_text(encoding="utf-8"))
        data["rooms"]=rooms
        write_json(path,data)
