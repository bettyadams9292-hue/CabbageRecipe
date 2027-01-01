"""The list of every made thing: what it is, where it sits, which rooms and shops it belongs in, what it costs and which inventory item it is. Writes Resources/Data/stock.json, read by Scripts/Game/Interiors/Stock.cs.
items.json comes out of the original game and is checked against it, so it isn't added to; a thing that's also in the inventory names its item here instead.
Lines: model | name | sits | use | rooms or shops | wealth from-to | price | item
  sits: floor wall top (on furniture) shelf ceiling      use: deco, search (opens: there's an _open model), steal (worth taking), sell (stock), gear (shop fitting), seat, bed, light, cook, wash
  rooms: front kitchen bath bed kid hall shed garage yard office pub      wealth 1 skint to 5 loaded"""
import os, struct, json, re
H = os.path.dirname(os.path.abspath(__file__)); R = H + '/../../Assets/HardGraft/Resources/'
L = '''
home.settee3_a|Grey settee|floor|seat|front|2-4|320
home.settee3_b|Leather settee|floor|seat|front|3-5|780
home.settee2_a|Two-seater, grey|floor|seat|front|2-4|240
home.settee2_b|Two-seater, oatmeal|floor|seat|front|3-5|420
home.settee2_c|Two-seater, wine|floor|seat|front|1-3|90
home.armchair_a|Grey armchair|floor|seat|front|2-4|150
home.armchair_b|Leather armchair|floor|seat|front|3-5|390
home.armchair_c|Oatmeal armchair|floor|seat|front bed|3-5|230
home.pouffe|Pouffe|floor|deco|front|1-5|35
home.coffeetable_a|Coffee table, dark|floor|deco|front|2-5|85
home.coffeetable_b|Coffee table, pine|floor|deco|front|1-3|35
home.nest|Nest of tables|floor|deco|front|1-4|45
home.telly_big|Big telly|top|steal|front|2-5|420
home.telly_small|Small telly|top|steal|bed kid kitchen|1-4|120
home.tvunit_a|Telly unit, oak|floor|deco|front|2-5|130
home.tvunit_b|Telly unit, white|floor|deco|front|1-4|60
home.console|Games console|top|steal|front kid|2-5|280|console
home.sideboard|Sideboard|floor|search|front|1-5|160
home.bookcase_a|Bookcase, pine|floor|deco|front bed|1-4|70
home.bookcase_b|Bookcase, dark|floor|deco|front|3-5|180
home.cabinet|China cabinet|floor|steal|front|3-5|260
home.fireplace_a|Gas fire and surround|wall|deco|front|1-4|0
home.fireplace_b|Old fireplace|wall|deco|front|3-5|0
home.radiator|Radiator|wall|deco|front bed hall kitchen|1-5|0
home.radiator_small|Small radiator|wall|deco|bath hall kitchen|1-5|0
home.standardlamp|Standard lamp|floor|light|front|1-5|55
home.tablelamp|Table lamp|top|light|front bed|1-5|25
home.pendant|Ceiling light|ceiling|light|front bed kitchen hall kid|1-5|15
home.plant|House plant|floor|deco|front hall|2-5|25
home.hoover|Hoover|floor|deco|hall bed|1-5|95
home.ironingboard|Ironing board|floor|deco|bed kitchen|1-5|22
home.hifi|Record player|top|steal|front|2-5|210
home.games|Board games|top|deco|front kid|1-5|15
home.rug_a|Red rug|floor|deco|front|2-5|140
home.rug_b|Rust rug|floor|deco|front|1-4|90
home.rug_c|Striped rug|floor|deco|front bed|1-4|40
home.rug_d|Cube rug|floor|deco|front bed kid|2-5|80
home.pic_sea|Lighthouse picture|wall|deco|front hall bath|1-5|15
home.pic_bridge|Bridge picture|wall|deco|front hall|2-5|40
home.pic_dog|Portrait of the dog|wall|deco|front hall|1-5|20
home.pic_ship|Steamer picture|wall|deco|front hall|2-5|60
home.pic_abst_a|Abstract, warm|wall|deco|front bed|3-5|90
home.pic_abst_b|Abstract, cool|wall|deco|front bed|3-5|90
home.pic_laugh|Live, laugh, hadaway|wall|deco|front kitchen hall|2-4|12
home.photos|Family photos|wall|deco|front hall|1-5|0
home.clock|Wall clock|wall|deco|front kitchen|1-5|18
home.mirror|Mirror|wall|deco|front bed hall bath|1-5|45
home.mirror_hall|Long mirror|wall|deco|hall bed|2-5|55
home.post_box|Boxing poster|wall|deco|kid bed|1-4|5
home.post_band|Band poster|wall|deco|kid bed|1-4|5
home.post_car|Car poster|wall|deco|kid garage|1-4|5
home.post_ball|Football poster|wall|deco|kid|1-4|5
home.unit_a|Base unit, green|floor|search|kitchen|3-5|0
home.unit_b|Base unit, oak effect|floor|search|kitchen|1-3|0
home.unit_c|Base unit, white|floor|search|kitchen|2-5|0
home.unit_a_drawers|Drawers, green|floor|search|kitchen|3-5|0
home.unit_b_drawers|Drawers, oak effect|floor|search|kitchen|1-3|0
home.unit_c_drawers|Drawers, white|floor|search|kitchen|2-5|0
home.unit_a_sink|Sink, green|floor|wash|kitchen|3-5|0
home.unit_b_sink|Sink, oak effect|floor|wash|kitchen|1-3|0
home.unit_c_sink|Sink, white|floor|wash|kitchen|2-5|0
home.unit_a_wall|Wall cupboard, green|wall|search|kitchen|3-5|0
home.unit_b_wall|Wall cupboard, oak effect|wall|search|kitchen|1-3|0
home.unit_c_wall|Wall cupboard, white|wall|search|kitchen|2-5|0
home.cooker|Gas cooker|floor|cook|kitchen|1-4|190
home.hood|Cooker hood|wall|deco|kitchen|2-5|60
home.fridge|Fridge freezer|floor|search|kitchen|1-5|180
home.washer|Washing machine|floor|wash|kitchen|1-5|160
home.kettle|Kettle|top|deco|kitchen|1-5|20
home.toaster|Toaster|top|deco|kitchen|1-5|20
home.microwave|Microwave|top|cook|kitchen|1-5|45
home.bin|Bin|floor|search|kitchen|1-5|15
home.drainer|Dishes on the rack|top|deco|kitchen|1-5|8
home.breadbin|Bread bin|top|search1|kitchen|1-5|12
home.table_a|Oak table|floor|deco|kitchen|2-5|150
home.table_b|Dark table|floor|deco|kitchen front|3-5|320
home.dropleaf|Drop-leaf table|floor|deco|kitchen|1-3|35
home.chair_a|Oak chair|floor|seat|kitchen|2-5|40
home.chair_b|Dark chair|floor|seat|kitchen|3-5|70
home.chair_c|Pine chair|floor|seat|kitchen|1-3|12
home.stool|Stool|floor|seat|kitchen pub|2-5|30
home.door_a|Inside door|floor|deco|hall|1-3|45
home.door_b|Oak inside door|floor|deco|hall|4-5|180
home.door_c|Flush inside door|floor|deco|hall|1-3|30
home.bath|Bath|floor|wash|bath|1-5|0
home.bath_shower|Bath with a shower|floor|wash|bath|2-5|0
home.toilet|Netty|floor|wash|bath|1-5|0
home.basin|Basin|floor|wash|bath|1-5|0
home.bathcabinet|Bathroom cabinet|wall|search|bath|1-5|25
home.towelrail|Towel rail|wall|deco|bath|2-5|40
home.loorollholder|Toilet roll|wall|deco|bath|1-5|6
home.laundry|Laundry basket|floor|search1|bath bed|1-5|18
home.bathmat|Bath mat|floor|deco|bath|1-5|8
home.bed_double_a|Double divan, stripes|floor|bed|bed|2-5|280
home.bed_double_b|Pine double bed|floor|bed|bed|1-3|120
home.bed_double_c|Double divan, green|floor|bed|bed|3-5|420
home.bed_single_a|Single divan|floor|bed|kid bed|1-4|110
home.bed_single_b|White single bed|floor|bed|kid|2-5|160
home.bunk|Bunk beds|floor|bed|kid|1-4|190
home.wardrobe_a|White wardrobe|floor|search|bed kid|1-4|110
home.wardrobe_b|Dark wardrobe|floor|search|bed|3-5|290
home.wardrobe_c|Pine wardrobe|floor|search|bed|1-3|90
home.drawers_a|Pine drawers|floor|search|bed kid|1-3|60
home.drawers_b|Dark drawers|floor|search|bed|3-5|170
home.drawers_c|White drawers|floor|search|bed kid|2-5|80
home.bedside_a|Pine bedside|floor|search|bed kid|1-3|25
home.bedside_b|White bedside|floor|search|bed kid|2-5|35
home.dresser|Dressing table|floor|steal|bed|2-5|130
home.desk|Desk and gaming PC|floor|steal|kid bed|2-5|650
home.deskchair|Gaming chair|floor|seat|kid|2-5|140
home.laptop|Laptop|top|steal|front bed kid|2-5|320
home.phone|Phone|top|steal|front bed kitchen kid|1-5|180|phone_cheap
home.toybox|Toy box|floor|search1|kid|1-5|30
home.socket|Double socket|wall|deco|front kitchen bed kid hall|1-5|0
home.socket_single|Single socket|wall|deco|front bed hall|1-5|0
home.switch|Light switch|wall|deco|front kitchen bed kid hall bath|1-5|0
home.coathooks|Coat hooks|wall|deco|hall|1-5|15
home.keyrack|Key rack|wall|steal|hall kitchen|1-5|8
home.fusebox|Fuse box and meter|wall|deco|hall kitchen garage|1-5|0
home.curtains_a|Wine curtains|wall|deco|front bed|1-4|30
home.curtains_b|Blue curtains|wall|deco|front bed kid|1-5|30
home.curtains_c|Cream curtains|wall|deco|front bed|2-5|60
home.blind|Blind|wall|deco|kitchen bath|1-5|20
home.doormat|Doormat|floor|deco|hall|1-5|8
furn.workbench|Workbench|floor|deco|shed garage|1-5|110
furn.bench_small|Shed bench|floor|deco|shed|1-5|35
furn.shelf_small|Shed shelves|floor|deco|shed garage|1-5|20
furn.pegboard|Tools on the wall|wall|steal|shed garage|2-5|90
furn.toolchest|Roller tool chest|floor|search|garage shed|2-5|260
furn.toolbox|Toolbox|top|search|shed garage|1-5|45
furn.paint|Tins of paint|top|deco|shed garage|1-5|20
furn.mower|Lawn mower|floor|steal|shed|2-5|170
furn.gardentools|Garden tools|floor|deco|shed yard|1-5|45
furn.wateringcan|Watering can|floor|deco|shed yard|1-5|12
furn.pots|Plant pots|floor|deco|shed yard|1-5|10
furn.compost|Bag of compost|floor|deco|shed yard|1-5|6
furn.bike|Mountain bike|floor|steal|shed garage hall|1-5|220
furn.bike_old|Old bike|floor|steal|shed garage|1-3|50
furn.motorwheel|Motorbike wheel|floor|steal|garage shed|1-4|90
furn.tyres|Tyres|floor|deco|garage|1-4|80
furn.engine|125 engine|floor|steal|garage shed|1-4|240
furn.jack|Trolley jack and stands|floor|steal|garage|1-5|70
furn.jerrycan|Jerry can|floor|deco|garage shed|1-5|20
furn.gasbottle|Gas bottle|floor|deco|shed yard|1-5|35
furn.stepladder|Stepladder|floor|deco|shed garage|1-5|40
furn.shelving|Steel shelves|floor|deco|shed garage|1-5|45
furn.boxes|Boxes|floor|deco|shed garage bed|1-5|0
furn.junkbox_open|Open box|floor|deco|shed garage|1-5|0
furn.crate|Bread crate|floor|deco|shed garage|1-4|5
furn.suitcase|Suitcase|floor|search|shed garage bed|1-5|25
furn.biscuittin|Biscuit tin|top|search|shed kitchen bed|1-5|4
furn.holdall|Holdall|floor|search1|shed garage bed|1-5|35
furn.safe|Safe|floor|search|garage bed office|3-5|400
furn.locker|Locker|floor|search|garage office|1-5|60
furn.freezer|Chest freezer|floor|search|garage shed|1-4|110
furn.telly|Old telly|floor|deco|shed garage|1-3|5
furn.radio|Site radio|top|steal|shed garage|1-5|60
furn.drill|Cordless drill|top|steal|shed garage|1-5|85
furn.battery|Car battery|floor|deco|garage shed|1-4|15
furn.oil|Motor oil|top|deco|garage|1-5|18
furn.fishing|Fishing rods|floor|steal|shed garage|2-5|130
furn.reel|Cable reel|floor|deco|shed garage|1-5|25
furn.deckchair|Deckchair|floor|seat|shed yard|1-5|18
furn.bbq|Barbecue|floor|cook|shed yard|1-5|70
'''
GOODS = dict(bread='Stottie Pride loaf|1|g_bread', butter='Churn Ower butter|2|g_butter', cheese='Cheddar Gan|3|g_cheese', eggs='Hen Party eggs|2|g_eggs', milk='Moo Canny semi-skimmed|1|g_milk', milk_b='Moo Canny whole milk|1|g_milk', cereal='Bairn Flakes|2|g_cereal', beans='Hadaway Beans|1|g_beans', bacon='Reet Rashers|3|g_bacon', pasta='Penne Canny|1|g_pasta', psauce='Dollop tomato and basil|2|g_sauce', curry='Hot Lot tikka masala|2|g_curry_sauce', peas='Whey Aye Peas|1|g_peas', chips='Oven Chippers|2|g_oven_chips', cr_salt='Gannin Crispy, ready salted|1|s_crisps', cr_onion='Gannin Crispy, cheese and onion|1|s_crisps', cr_vin='Gannin Crispy, salt and vinegar|1|s_crisps', cr_prawn='Gannin Crispy, prawn cocktail|1|s_crisps', marra='Choccy Marra|1|s_chocolate', ducker='Double Dunter|1|s_chocolate', nutty='Nutty As They Come|1|s_chocolate', biscuits="Dunkin' Hinnies|1|s_biscuits", energy='Howay Up|2|energy_drink', cola='Brack Cola|1|can_of_pop', cola_d='Diet Brack Cola|1|can_of_pop', belta='Pure Belta|1|can_of_pop', limey='Limey|1|can_of_pop', water='Burn Water|1|water', plasters='Minor Knocks plasters|3|plasters', soup="Hinny's tomato soup|1", jelly='Jelly Bairns|1', noodles='Pot Scran|1', tea='Proper Brew tea|3', coffee='Wide Awake coffee|4', sugar='Sweet As Owt sugar|1', flour="Self Raisin' flour|1", squash='Wor Juice|2', crackers='Cream Crackas|1', ketchup='Tommy Ket|2', brown="Gaffer's brown sauce|2", dogfood='Bark & Scran|1', ale='Brack Brown ale|3', lager='Radgie lager|2', cider='Scrumpy Jackie cider|4', washing='Clarts Off powder|6', bleach='Nee Germs bleach|1', looroll='Soft Lad toilet roll|5', washup='Bubble Man|1', shampoo='Wash & Gan shampoo|2', shower='Wash & Gan shower gel|2', tooth='Gnash toothpaste|2', scratch_a='Canny Win scratch card|2', echo='The Brack Echo|1', daily='Daily Clart|1', racing='Radgie Post|2', mag_car='Modded magazine|5', mag_dog='Good Dog magazine|4', mag_tv="What's On|2")
ITEM = {'trade.chips': 'chips', 'trade.kebabbox': 'kebab', 'trade.headphones': 'headphones', 'trade.tablet': 'tablet', 'trade.camera': 'camera', 'trade.watch_silver': 'watch_silver', 'trade.watch_gold': 'watch_gold', 'trade.watch_diver': 'watch_diver', 'trade.watch_cheap': 'watch_cheap', 'trade.ring_gold': 'ring_gold', 'trade.ring_diamond': 'ring_diamond', 'trade.chain_cuban': 'chain_cuban', 'trade.chain_rope': 'chain_rope', 'trade.bracelet': 'bracelet_silver', 'trade.cash': 'cash_bundle', 'trade.package': 'job_package', 'trade.coins': 'coin_silver'}
# the growing shop's prices and levels are the original game's (catalogue.ts)
HYDRO = 'tent_s:120:1 tent_m:180:1 tent_l:260:2 tent_xl:380:2 tent_d:480:2 module:2400:3 led_rig:180:1 cmh:260:1 led_array:520:2 hps:220:1 ballast:60:1 light_bars:950:3 fan:140:1 air_handler:280:2 air_system:650:3 clip_fan:25:1 cooler:400:1 climate:1600:3 control:450:2 sensor:120:1 duct:15:1 humidifier:40:1 dehumid:130:2 drying:25:1 trimbench:220:1 scales:20:1 cabinet:260:1 pallet_rack:950:3 pots_plastic:6:1 pot_fabric:5:1 soil_light:12:1 soil_all:14:1 coco:13:2 clay:11:2 rockwool:22:2 feed_grow:12:1 feed_bloom:12:1 feed_root:18:2 feed_calmag:10:2 feed_ph_up:7:1 feed_ph_down:7:1 feed_scour:9:1 spraybottle:8:1 reservoir:65:2 dwc:30:2 floodtray:120:3 propagator:25:1 mylar:18:1 driptray:9:1 meters:35:1 jug:5:1 loupe:8:1 traps:6:1 bulbs:25:1 timer:9:1 cctv:280:1 alarm:650:2 monitors:900:2'
PETS = 'dogbed_s:25:1 dogbed_m:40:1 dogbed_l:65:2 bowl_s:5:1 bowl_l:9:1 bowl_water:9:1 kibblebin:22:1 kib_pup:12:1 kib_adult:24:1 kib_big:42:2 carrier_s:28:1 carrier_l:75:2 crate:70:1 kennel:140:2 dogtoys:10:1 tugrope:8:1 flirtpole:18:2 hurdle:45:2 tyrejump:80:3 weave:60:2 tunnel:55:2 aframe:190:3 dogwalk:320:3 seesaw:210:3 springpole:160:3 weightsled:240:3 longjump:110:3 brush:7:1'
CARS = 'alloy_five:650:1 alloy_ten:550:1 alloy_mesh:850:2 alloy_split:700:2 alloy_rally:500:1 engine:1900:3 subbox:220:2 bucketseat:320:2 steering:140:1 brakes:150:1 bumper:750:2'
NAMES = dict(led_rig='200 W LED panel', cmh='315 W CMH lamp', led_array='480 W LED board', hps='600 W HPS lamp', light_bars='720 W LED bar light', fan='4-inch extractor and filter', air_handler='6-inch extractor and filter', air_system='8-inch extraction system', tent_s='2 x 2 grow tent', tent_m='3 x 3 grow tent', tent_l='4 x 4 grow tent', tent_xl='5 x 5 grow tent', tent_d='Twin tent', module='Walk-in grow room', cctv='CCTV camera', kib_pup='Puppy Scran', kib_adult='Proper Scran', kib_big='Big Lad Scran', juke='Jukebox', bandit='Nudge Nudge machine', dwc='Water bucket', subbox='Boom box', soil_light='Canny Light Mix', soil_all='All The Mix', coco='Coco Bonny', clay='Clarty Balls', rockwool='Rock Wor', traps='Sticky Wicket')
def size(m): b = open(R + 'Plant/' + m + '.bytes', 'rb').read(28); assert b[:4] == b'HGPL', m; return [round(q, 3) for q in struct.unpack('<3f', b[12:24])]
if __name__ == '__main__':
    have = {f[:-6] for f in os.listdir(R + 'Plant') if re.match(r'(fit|it|furn|home|trade)\.', f) and f.endswith('.bytes')}; items = json.load(open(R + 'Data/items.json'))['items']; out = {}
    def add(m, name, sits, use, where, w=(1, 5), price=0, item=None, level=0):
        assert m in have, 'no model ' + m; assert not item or item in items, item; e = dict(name=name, sits=sits, use=use, where=where, poorest=w[0], richest=w[1], price=price, size=size(m))
        if item: e['item'] = item
        if level: e['level'] = level
        if m + '_open' in have: e['open'] = m + '_open'
        out[m] = e
    for l in L.strip().split('\n'): q = l.split('|'); w = tuple(map(int, q[5].split('-'))); add(q[0], q[1], q[2], q[3].replace('search1', 'search'), q[4].split(), w, int(q[6]), q[7] if len(q) > 7 else None)
    for k, v in GOODS.items(): q = v.split('|'); add('it.' + k, q[0], 'shelf', 'sell', ['cornershop'] + (['offlicence'] if k in ('ale', 'lager', 'cider') else []), price=int(q[1]), item=q[2] if len(q) > 2 else None)
    for s, shop in ((HYDRO, 'hydroponics'), (PETS, 'pets'), (CARS, 'carmods')):
        for q in s.split(): m, p, l = q.split(':'); add('trade.' + m, NAMES.get(m, m.replace('feed_', '').replace('_', ' ').capitalize()), 'wall' if m in ('control', 'sensor', 'cctv', 'alarm') else 'ceiling' if m in ('led_rig', 'cmh', 'led_array', 'hps', 'light_bars') else 'floor' if size('trade.' + m)[1] > .35 or size('trade.' + m)[0] > .5 else 'shelf', 'sell', [shop], price=int(p), level=int(l))
    WALL = 'menu_chippy menu_kebab dartboard techwall barberstation barberpole betscreens whiteboard noticeboard alloywall spoilers exhausts plates decals shark paintrack hydro_post pet_post'.split(); SHOP = dict(chippy='chipcounter menu_chippy chips', kebab='kebabspit servery menu_kebab kebabbox grill', pizza='pizzaoven pizzaboxes servery', pub='bar pumps backbar bandit juke pooltable dartboard pubtable pubseat keg pint', gadgets='phonetable techwall headphones tablet camera', jeweller='watchcase watch_silver watch_gold watch_diver watch_cheap ring_gold ring_diamond chain_cuban chain_rope bracelet bust coins', barber='barberchair barberstation barberpole waitchairs', launderette='washers waitchairs', bakery='breadrack', butcher='butcher', greengrocer='vegstand', bookies='bookies betscreens cashpoint', office='officedesk officechair filing copier watercooler whiteboard noticeboard reception', public='reception vending waitchairs noticeboard cashpoint watercooler', gym='weightbench dumbbells punchbag vending', carmods='alloywall spoilers exhausts engine hoist lift compressor tyrechanger tintrolls plates decals shark paintrack waxshelf partsboxes waitchairs', pets='collarstand petshelf_a petshelf_b petshelf_c pen groomtable tagmachine pet_post kib_stack', hydroponics='feeds seedrack hydro_post soil_stack soil_stack_b coco_stack plant_0 plant_1 plant_2', stash='cash package')
    of = {}
    for s, v in SHOP.items():
        for m in v.split(): of.setdefault(m, []).append(s)
    small = 'pumps chips kebabbox pint headphones tablet camera coins cash package bust feeds seedrack petshelf_a petshelf_b petshelf_c waxshelf pizzaboxes'.split()
    for m, s in of.items():
        if 'trade.' + m in out: out['trade.' + m]['where'] += [q for q in s if q not in out['trade.' + m]['where']]; continue
        it = ITEM.get('trade.' + m); worth = it or m[:5] in ('watch', 'ring_', 'chain') or m in ('bracelet', 'cash', 'coins'); add('trade.' + m, NAMES.get(m, m.replace('_', ' ').capitalize()), 'wall' if m in WALL else 'top' if m in small or worth and m != 'watchcase' else 'floor', 'steal' if worth and m != 'watchcase' else 'seat' if m in ('pubseat', 'officechair', 'barberchair', 'waitchairs') else 'search' if m == 'filing' else 'gear', s, price=int(items[it]['value']) if it else 0, item=it)
    F = dict(gondola='Shelves, both sides', gondola_end='End shelves', wallbay='Wall shelves', drinks='Drinks fridge', multideck='Open chiller', icecream='Ice cream freezer', counter='Counter', counter_plain='Counter, boarded front', counter_small='Short counter', counter_small_plain='Short counter, boarded front', till='Till', tobacco='Tobacco cupboard', racking='Stockroom racking', rollcage='Roll cage', baskets='Baskets', newsrack='Paper rack')
    for m, n in F.items(): add('fit.' + m, n, 'top' if m == 'till' else 'floor', 'gear', ['cornershop'])
    GO = {'tins': 'gondola', 'cupboard': 'gondola', 'crisps': 'gondola', 'clean': 'gondola', 'wall_food': 'wallbay', 'wall_house': 'wallbay', 'wall_booze': 'wallbay', 'chiller': 'multideck', 'fridge': 'drinks', 'sweets': 'counter', 'frozen': 'icecream'}
    for m, f in GO.items(): add('it.stock.' + m, 'Stock for the ' + F[f].lower(), 'in', 'gear', ['cornershop']); out['it.stock.' + m]['inside'] = 'fit.' + f
    left = sorted(h for h in have if h not in out and not h.endswith('_open')); print(len(out), 'things; not listed:', left)
    with open(R + 'Data/stock.json', 'w') as f: f.write('{\n' + ',\n'.join(json.dumps(k) + ':' + json.dumps(v, ensure_ascii=False, separators=(',', ':')) for k, v in out.items()) + '\n}\n')
