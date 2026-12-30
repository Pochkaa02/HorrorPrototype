"""Generate the binding, upholstery and woven throw textures from vector patterns."""
import ctypes as ct
from pathlib import Path
import math, random
random.seed(72)
out=Path('Assets/Resources/LivingRoom')
def paint(name,w,h,svg):
    r=ct.CDLL('librsvg-2.so.2')
    c=ct.CDLL('libcairo.so.2')
    r.rsvg_handle_new_from_data.restype=ct.c_void_p
    c.cairo_image_surface_create.restype=c.cairo_create.restype=ct.c_void_p
    data=f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}">{svg}</svg>'.encode()
    handle=ct.c_void_p(r.rsvg_handle_new_from_data(data,ct.c_size_t(len(data)),None))
    surface=ct.c_void_p(c.cairo_image_surface_create(0,w,h))
    context=ct.c_void_p(c.cairo_create(surface))
    assert r.rsvg_handle_render_cairo(handle,context)
    assert not c.cairo_surface_write_to_png(surface,str(out/(name+'.png')).encode())
    c.cairo_destroy(context);c.cairo_surface_destroy(surface)
titles=['THE LAST FERRY','FIELD NOTES','LETTERS','WILDFLOWERS','COLD RIVER','BIRDS OF PREY','ALMANAC','THE ORCHARD','HOME NURSING','SHORT STORIES','THE OLD HOUSE','WINTER LIGHT','GARDENING','NORTH WOODS','THE LONG WAY','CEDAR COUNTY']
titles += """SUMMER RAIN|THE QUARRY|HOMESTEAD|RIVER SONG|CITY LIGHTS|A SMALL TOWN|COOKERY|THE STORM|FOLK TALES|WILD HERBS|JOURNEYS|MORNING STAR|BIRCH LAKE|EVENING NEWS|THE HOLLOW|THE HARVEST
THE VOYAGE|ENGLISH ROSES|SEASONS|AT THE INN|UNDER SNOW|STILL WATERS|HIDDEN PATHS|THE RETURN|TALL GRASS|AUGUST|FARM LIFE|LATE BLOOM|SILENT HILLTOP|TREES|THE STATION|THE GUEST
OLD BRIDGES|WOODWORK|POETRY|LITTLE WINGS|HISTORY|THE COAST|LAKE HOUSE|WEST WIND|HANDCRAFT|PIANO STUDIES|HOME BAKING|THE VALLEY|MOONLIGHT|A BLUE DOOR|THE SISTERS|FAMILY RECIPES
EAST OF HERE|THE PARK|EVERGREEN|GOLDEN DAYS|ANNUAL 1982|NIGHT TRAIN|SEA GLASS|DARK PINES|DISTANT BELLS|MARINERS|FIRST FROST|IN THE ATTIC|THE FOX|A LONG NIGHT|EARLY SPRING|THE LIGHTHOUSE
HONEY BEES|DAYBREAK|THE ISLAND|FOREST TRAILS|RIVERSIDE|MY OLD TOWN|THE WINDOW|THE LOCKET|MOUNTAINS|THE WILLOW|DUSK|RED LEAVES|SOUTHBOUND|THE CELLAR|THE FIELD|BIRDSONG""".replace(chr(10),'|').split('|')
colors='573125 37483e 653332 47535e 863727 87603b 393c43 504134 50513a 714932 4c2b2a 384c55 565d39 5a3028 4f3c33 713836'.split()
pieces=[]
for i,title in enumerate(titles):
    pieces.append(f'<g transform="scale(.5) translate({i%32*128} {i//32*768})"><rect width="128" height="768" fill="#{colors[i%16]}"/>')
    for x in [5,8,120,123]:pieces.append(f'<path d="M{x} 0v768" stroke="#190d09" opacity=".38" stroke-width="3"/>')
    if i%3==0:pieces.append('<rect x="10" y="124" width="108" height="473" fill="#2e221e" opacity=".6"/>')
    for y in [[26,38,112,123,597,646,724,732],[57,64,678,712],[32,87,652,661,707]][i%3]:
        pieces.append(f'<path d="M8 {y}h112" stroke="#e6c991" stroke-width="3" opacity=".78"/>')
    pieces.append(f'<text transform="translate(75 363) rotate(-90)" text-anchor="middle" fill="#f2d7a5" font-family="Noto Serif" font-size="38">{title}</text>')
    pieces.append('<path d="M64 610l14 15-14 15-14-15Z" fill="none" stroke="#e8c78a" stroke-width="4"/>')
    for _ in range(310):
        pieces.append(f'<path d="M{random.randrange(128)} {random.randrange(768)}l1 {random.randint(1,12)}" stroke="#e0b97b" opacity=".19" stroke-width="2"/>')
    pieces.append('</g>')
svg=''.join(pieces)
paint('Bindings',2048,1152,svg)
svg='<rect width="512" height="512" fill="#8b4438"/>'
for angle in ['','transform="translate(512 0) rotate(90)"']:
    svg+=f'<g {angle}>'
    for x,w,col in [(8,96,'242e3a'),(35,40,'212826'),(130,15,'e4c084'),(201,8,'e4ac78'),(256,110,'344a41'),(292,38,'152531'),(381,17,'252929'),(429,6,'e9cfa1'),(448,6,'e9cfa1')]:
        svg+=f'<rect x="{x}" width="{w}" height="512" fill="#{col}" opacity=".68"/>'
    svg+='</g>'
for j in range(-512,512,4):svg+=f'<path d="M{j} 0l512 512" stroke="#f7e5c7" opacity=".16" stroke-width="1.6"/>'
paint('Tartan',512,512,svg)
svg='<rect width="512" height="512" fill="#dcd6b8"/>'
for i in range(-1,6):
    for j in range(-1,6):
        svg+=f'<g transform="translate({128*i+64*(j%2)} {128*j})" stroke="#736547" fill="none" stroke-width="3">'
        for a in range(0,360,90):
            svg+=f'<path transform="rotate({a})" d="M0 -5C-34 -8 -24 -43 0 -53C24 -43 34 -8 0 -5 M0 -45V-10 M0 -16Q-16 -23 -12 -32Q-2 -30 0 -16 M0 -16Q16 -23 12 -32Q2 -30 0 -16 M24 -22L33 -39L41 -41L39 -33Z"/>'
        svg+='</g>'
paint('Brocade',512,512,svg)
