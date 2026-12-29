"""Port 17. All navigation, collision and rendering geometry share this layout."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'Contour26' / 'tools'))
from build_relay_yard import Box, build_assets, obstacle
from terrain import bake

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
]
half = [translate(b, -flank) for b in half]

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

# Port has its own coast, districts and silhouettes. Only the two compounds
# above and the expansion transform are shared with the winter generator.
def generate(directory):
    import json
    from dry_harbor import DryHarbor

    port = DryHarbor(half + [opposite(box) for box in half])
    port.layout()
    check_bases(port.boxes)
    build_assets(name='Port 17', outer=outer, boxes=port.boxes, west=west, east=east,
                 ground='dock', ceiling='night', prefix='port-', step=96,
                 route=port.route, labels=port.labels, output_dir=directory)
    bake(directory, 'port', port.dunes, port.boxes, full_extent=True)
    for name in ('scene', 'plan-vectors'):
        path = directory / f'port-{name}.json'
        data = json.loads(path.read_text(encoding='utf-8'))
        # Map, minimap and world all use the same irregular shoreline.
        data['harbor'] = {'ground': port.ground}
        if name == 'scene':
            data['harbor']['details'] = port.details
        else:
            # Keep short severed sections in the overview as well as long spans.
            data['spans'] = [[*s.low[:2], *s.high[:2]] for s in port.boxes
                             if s.material in ('gantry', 'canopy') and s.low[2] > 96
                             and max(s.high[i]-s.low[i] for i in (0, 1)) >= 225]
            # Mark solid parts, never the gap between the two halves of the wreck.
            solids = (b for b in port.boxes if b.low[2] == 0)
            for wall, solid in zip(data['walls'][1:], solids, strict=True):
                assert tuple(wall['points'][0]) == solid.low[:2]
                if solid.material in ('wreck', 'keel', 'trawler'):
                    wall['hull'] = True
        # These resources are binary in Git. Use the same LF on every OS.
        path.write_bytes((json.dumps(data, ensure_ascii=False, separators=(',', ':')) + '\n').encode('utf-8'))


if __name__ == '__main__':
    from tempfile import TemporaryDirectory
    assets = Path(__file__).resolve().parents[1] / 'assets'
    with TemporaryDirectory(dir=assets) as stage:
        generate(Path(stage))
        for path in Path(stage).glob('port-*.json'):
            path.replace(assets / path.name)
