"""Foundry / Dominion. Split-level mill with a central heat exchanger."""
from pathlib import Path
import sys
from collections import deque

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'Contour26' / 'tools'))
from build_relay_yard import Box, build_assets, obstacle

outer = Box((-1536, -1920, 0), (3456, 3264, 600), 'quay')
west = [(-1280,637),(-1210,488),(-1330,820),(-1132,775),
        (-1152,618),(-1408,650),(-1355,462),(-1243,901)]
east = [(3008,702),(2920,565),(3065,844),(2898,788),
        (2828,664),(3154,635),(3030,466),(2927,930)]
deck = 168
stairs = [(-384,96),(2592,3072)]
balcony = (1152,1920)
boxes, plan = [], []

def wall(x0,y0,x1,y1,h=308,mat='hangar',base=0):
    boxes.append(Box((x0,y0,base),(x1,y1,base+h),mat))
    plan.append(obstacle(x0,y0,x1,y1,h,mat))

def upper(x0,y0,x1,y1,h=262,mat='signal'):
    wall(x0,y0,x1,y1,h,mat,deck)

# Birth rooms. The eastern control room opens towards both workshops.
# The opposing crew can take maintenance, the upper line or the loading yard.
wall(-1536,-288,-900,180,302)
wall(-1536,1164,-1032,1584,292)
wall(-998,284,-832,784,247,'slate')
wall(-975,972,-832,1296,247,'slate')
wall(-642,20,-452,478,222)
wall(-642,882,-452,1424,222)
wall(3200,-672,3456,288,322,'slate')
wall(3200,1056,3456,1744,322,'slate')
wall(2728,424,2800,924,250)
# The central plant separates A from B from floor to roof. The broken
# cross-aisle connects the two bases but never opens directly into either site.
wall(-130,148,2448,480,600,'slate')
wall(-130,880,2448,1216,600,'slate')
wall(144,480,406,678,236,'hangar')
wall(972,702,1332,880,225,'signal')
wall(1936,480,2208,664,252,'hangar')
# Hot side. Stairs on opposite ends climb a full storey. A balcony
# overlooks the lower service passage, which continues underneath it.
boxes.append(Box((-1536,-1920,0),(3456,-672,deck),'dock'))
for left,right in stairs:
    for i in range(12):
        boxes.append(Box((left,-144-i*48,0),(right,-96-i*48,(i+1)*14),'dock'))
boxes.append(Box((1152,-672,143),(1920,-144,deck),'dock'))
boxes.append(Box((1152,-164,deck),(1920,-144,deck+40),'signal'))
wall(432,-672,688,-232,272,'hangar')
wall(2112,-672,2272,-282,272,'hangar')
wall(928,-84,1088,148,262,'slate')
wall(1776,-84,1936,148,262,'slate')
wall(-1536,-1920,-544,-288,516,'slate')
wall(3200,-1920,3456,-672,516,'slate')
upper(-544,-1920,314,-1464,294,'hangar')
upper(372,-1214,686,-672,240,'signal')
upper(820,-1920,994,-1440,260,'slate')
upper(1124,-1920,2140,-1640,382,'signal')
upper(2384,-1920,3200,-1500,290,'hangar')
upper(2272,-1214,2480,-672,280,'signal')
upper(1284,-1353,1364,-1102,145,'signal')
upper(1692,-1342,1932,-1119,37,'slate')
# Offset doors in the lower sorting hall. The dispatch lanes are long
# and shallow, while the two rows of shelving enclose the B loading bay.
wall(-1536,1584,-812,3264,334,'hangar')
wall(-562,1700,-340,2790,262,'slate')
wall(-340,2536,214,2790,262,'slate')
wall(-56,1216,193,2016,278,'hangar')
wall(435,1824,624,2592,212,'frost')
wall(-810,3024,994,3264,280)
wall(842,1460,2260,1718,308,'hangar')
wall(842,1718,1010,2020,290)
wall(2092,1718,2260,2020,290)
wall(1204,2330,1326,2697,202,'cargo')
wall(1692,2330,1814,2697,206,'cargo')
wall(1040,2976,2064,3264,300,'hangar')
wall(2290,2368,2520,3264,239,'frost')
wall(2774,2774,3456,3264,307)
wall(2774,1944,3456,2176,252)
wall(2456,1436,2700,1770,246,'slate')
boxes.extend([Box((1131,-1373,455),(2142,-1333,479),'slate'),
              Box((1131,-1125,455),(2142,-1085,479),'slate'),
              Box((1208,2378,209),(1787,2431,225),'canopy'),
              Box((1208,2606,209),(1787,2654,225),'canopy')])

def navigation():
    # The upper and lower balcony cells have separate IDs, even though
    # their X/Y bounds coincide. Adjacent cells connect only by walkable steps.
    cells={}
    for y in range(-1920,3264,48):
        for x in range(-1536,3456,48):
            if any(x<b.high[0]+16 and x+48>b.low[0]-16 and y<b.high[1]+16
                   and y+48>b.low[1]-16 for b in plan):
                continue
            z=deck if y<-672 else 0
            if -672<=y<-96 and any(x>=a and x+48<=b for a,b in stairs):
                z=(-96-y)//48*14
            levels=[z]
            if -672<=y<-192 and balcony[0]<=x<balcony[1]:
                levels.append(deck)
            for floor in levels:
                if x< -1488 or x>=3408 or y< -1872 or y>=3216:
                    continue
                # A wall of the platform is solid to the lower floor.
                if y==-672 and floor==0:
                    continue
                if -672<=y<-96 and floor==0 and any(x==a-48 or x==b for a,b in stairs):
                    continue
                cells[(x,y,floor)]={'id':len(cells)+1,'flags':0,
                    'box':[x,y,floor,x+48,y+48,floor],'heights':[floor,floor],'links':[]}
    for (x,y,z),cell in cells.items():
        for d,(dx,dy) in enumerate(((0,-48),(48,0),(0,48),(-48,0))):
            for rise in (0,-14,14):
                adj=cells.get((x+dx,y+dy,z+rise))
                if adj:
                    cell['links'].append([adj['id'],d])
                    break
    nodes=list(cells.values())
    connected={1}
    work=deque([1])
    while work:
        for target,_ in nodes[work.popleft()-1]['links']:
            if target not in connected:
                connected.add(target)
                work.append(target)
    assert len(connected)==len(nodes),[p for p,v in cells.items() if v['id'] not in connected][:12]
    return nodes

if __name__ == '__main__':
    build_assets(name='Foundry',outer=outer,boxes=boxes,west=west,east=east,
                 ground='dock',ceiling='night',prefix='foundry-',step=48,
                 route=[(-1280,637,64.03),(-1200,873,64.03),(-752,873,64.03),
                        (-752,653,64.03),(-276,653,64.03),(-276,-78,64.03),
                        (-276,-700,232.03),(24,-1340,232.03),(1080,-1340,232.03),
                        (1080,-954,232.03),(1536,-954,232.03),(1536,-1216,232.03)],
                 labels=[['A','A',1536,-1216],['B','B',1536,2448],
                         ['CASTING','ПЛАВКА',880,-1120],['DEPOT','СКЛАД',2014,2460],
                         ['ATTACK','АТАКА',-1220,690],['DEFENSE','ЗАЩИТА',2984,690]],
                 navigation=navigation(),plan_boxes=plan,
                 output_dir=Path(__file__).resolve().parents[1]/'assets')
