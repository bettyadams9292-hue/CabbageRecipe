// Every other street in Brack, placed by hand district by district, oldest first. (metres, x east, z north)
// t: class, n: name, p: profile of the houses on it ('left/right' if its two sides differ, '-' for an open side).
// An end marked with > or < reaches on to the next road it meets (within 45 m); ends given a junction use its exact spot.
import { add, mul, dir, left, ribbon, densify } from './geo.mjs';
import { BURN } from './skeleton.mjs';
/** The burn's wooded valley between two of its points, w metres across. */
const dene = (z1, z0, w) => ribbon(densify(BURN, 30).filter((p) => p[1] <= z1 && p[1] >= z0), w);

/** Terrace streets side by side: n streets `sp` apart (to the right of heading h), back lanes down the middle of each block. */
function rows(names, at, h, len, sp, p, { lanes = true, t = 'Residential', ends = '<>', outer = false } = {}) {
  const u = dir(h), r = mul(left(u), -1), out = [];
  names.forEach((n, k) => {
    const a = add(at, mul(r, sp * k)), L = Array.isArray(len) ? len[k] : len;
    out.push({ n, t, p, ends, pts: [a, add(a, mul(u, L))] });
    if (lanes && (k < names.length - 1 || outer)) { const c = add(a, mul(r, sp / 2)); out.push({ n: `${n} back lane`, t: 'BackLane', ends, pts: [c, add(c, mul(u, L))] }); }
  });
  return out;
}
/** Closes off one road: each from a point, a heading and a length. */
const closes = (p, list) => list.map(([n, x, z, h, L, head]) => ({ n, t: 'Close', p, ends: '<', head, pts: [[x, z], add([x, z], mul(dir(h), L))] }));
const S = (n, t, p, pts, ends = '') => ({ n, t, p, pts, ends });

export default (J) => [
  // ---------------------------------------------------------------- through-roads
  S('High Street West', 'Main', 'victorian', [[-1500, -108], [-1152, -90], [-890, -69], J.stadium.ja]),
  S('High Street East', 'Main', 'highstreet', [J.high_street.jb, [15, -90], [150, -103], [290, -118], [420, -133], [590, -150], [643, -158], J.territory.ja]),
  S('Saltmere Turnpike', 'Main', '-', [J.t4d4.jb, [1290, -152], [1420, -145]]),
  S('Station Road', 'Main', 'victorian', [J.estate.jb, [-214, 45], J.t1d1.ja, [-214, 260], J.t3d1.ja]),
  S('Station Road South', 'Main', 'victorian', [J.estate.jb, [-212, -200], [-203, -338], [-190, -400], [-184, -470], [-180, -548]]),
  S('West Lane', 'Avenue', '-', [[-1152, -90], J.t2d1.ja]),
  S('West Lane North', 'Avenue', 'pitrow', [J.t2d4.jb, [-1160, 640], [-1172, 795]]),
  S('Kirk Lane', 'Avenue', 'victorian', [[-890, -69], [-903, -200], [-893, -340], [-886, -420], [-880, -532]]),
  S('Riverside Road', 'Main', 'works', [[-880, -532], [-600, -535], [-300, -540], [-180, -548], [-62, -570], [50, -594], J.docks.ja]),
  S('Quayside Road', 'Main', '-', [J.nightlife.ja, [650, -520], J.t5d1.ja]),
  S('Hollins Lane', 'Avenue', 'postwar', [J.leisure.ja, [-528, 60], [-556, 165], [-650, 215], [-760, 330], [-850, 470], [-930, 620], [-1000, 790]]),
  S('Crown Lane', 'Avenue', 'interwar', [J.t3d1.ja, J.t6d1.ja]),
  S('Crown Lane North', 'Avenue', 'interwar', [J.t6d4.jb, [270, 700], [292, 797]]),
  S('Bridge Lane', 'Avenue', 'interwar', [J.t6d1.ja, [-10, 352], J.t1d4.jb, [230, 305], [310, 268], [430, 180], [560, 135], [700, 95], J.hq.jb]),
  S('Moor Lane', 'Avenue', 'interwar', [J.t6d4.ja, [260, 502], [430, 468], [562, 446], [700, 400], [840, 300]]),
  S('Church Bank', 'Avenue', 'interwar', [J.hq.jb, [842, 170], [840, 300], [960, 420], [1080, 540], [1180, 640], [1290, 735]]),
  S('Quay Road', 'Avenue', 'postwar', [J.t4d4.ja, [1086, -330], J.t5d4.ja]),
  S('Quay Road East', 'Main', 'works', [J.t5d4.jb, [1288, -535]]),
  S('Coast Road', 'Main', '-', [[-1500, 770], [-1172, 795], [-1000, 790], [-600, 806], J.t3d4.jb, [292, 797], [700, 800], [1290, 795], [1420, 790]]),
  S('Brack Bypass', 'Main', '-', [[1290, 795], [1290, 735], [1282, 450], [1292, 100], [1290, -152], [1288, -535], [1288, -640]]),
  // ---------------------------------------------------------------- links to the game's side streets
  S('Mill Road', 'Residential', 'council', [J.terrace_walk.jb, [-528, 45], J.tanner_footpath.jb, J.mill_lane.jb, [-214, 45]]),
  S('Viaduct Street', 'Residential', 'victorian/-', [[-893, -340], J.railway_arches.ja]),
  S('Arches End', 'Residential', '-', [J.railway_arches.jb, [-203, -338]]),
  S('Harrow Street', 'Residential', '-', [J.harrow_cut.ja, [643, -158]]),
  // ---------------------------------------------------------------- Kirkgate: terraces off the High Street, 1880s
  S('Albion Road', 'Residential', 'victorian', [[-905, -200], [-640, -203], [-526, -204], [-422, -204], [-212, -200]]),
  ...rows(['Percy Street', 'Clayton Street', 'Dean Street', 'Grey Street', 'Grainger Street'], [-845, -75], -90, 125, -40, 'terrace'),
  // Behind Albion Road the west field was let as garden terraces, running the other way to the streets either side of it.
  S('Lambton Terrace', 'Residential', 'victorian', [[-901, -249], [-760, -250], [-634, -249]]),
  S('Hylton Terrace', 'Residential', 'victorian', [[-897, -294], [-760, -295], [-634, -294]]),
  S('Lambton Terrace north lane', 'BackLane', '-', [[-902, -226], [-634, -227]], '<>'),
  S('Lambton Terrace south lane', 'BackLane', '-', [[-899, -271.5], [-634, -271.5]], '<>'),
  S('Swan Street', 'Residential', 'terrace', [[-634, -203], [-634, -340]]),
  S('Ground Lane', 'Residential', 'terrace', [J.leisure.ja, [-526, -204]]),
  S('Leisure Way', 'Residential', 'terrace/-', [J.residential.ja, [-422, -204]]),
  ...closes('terrace', [['Hood Street', -634, -203, 90, 104], ['Blandford Street', -586, -203.5, 90, 104]]),
  S('Hood Street back lane', 'BackLane', '-', [[-659.5, -202.9], [-659.5, -100]]),
  S('Blandford Street back lane', 'BackLane', '-', [[-610, -203.3], [-610, -100]]),
  ...closes('council', [['Garth Close', -361, -203, 90, 98], ['Tenter Close', -270, -201, 90, 92], ['Viaduct Close', -331, -203, -90, 92]]),
  S('Copenhagen Street', 'Close', 'terrace', [[-270, -202], [-270, -300]]),
  S('Nelson Street', 'Residential', 'terrace', [J.estate.ja, [-312, -202]]),
  ...rows(['Raby Street', 'Vernon Street', 'Collingwood Street', 'Nile Street', 'Camperdown Street', 'Trafalgar Street'], [-586, -206], -90, 132, -41, 'terrace'),
  S('Embankment Road', 'Residential', '-/victorian', [[-886, -412], [-600, -412], [-400, -412], [-188, -412]]),
  // Below the railway: the old churchyard, then three fields built by three builders, each its own way.
  ...rows(['Staith Street', 'Keel Street', 'Ballast Street', 'Wherry Street', 'Collier Street'], [-768, -414], -92, 121, -40, 'terrace'),
  S('Hoy Street', 'Residential', 'terrace', [[-572, -412], [-566, -536]]),
  S('Brig Terrace', 'Residential', 'victorian', [[-570, -458], [-396, -459]]),
  S('Sluice Terrace', 'Residential', 'victorian', [[-568, -503], [-394, -504]]),
  S('Brig Terrace north lane', 'BackLane', '-', [[-571, -435.5], [-397, -436]], '<>'),
  S('Brig Terrace south lane', 'BackLane', '-', [[-569, -480.5], [-395, -481.5]], '<>'),
  S('Anchor Street', 'Residential', 'terrace', [[-398, -412], [-392, -538]]),
  ...rows(['Capstan Street', 'Windlass Street', 'Bollard Street'], [-346, -414], -87, 126, -40, 'terrace'),
  // ---------------------------------------------------------------- Back Alleys and the Industrial Quarter
  S('Albion Road East', 'Residential', 'workshops', [[-212, -200], J.industrial.ja]),
  S('Foundry Road', 'Residential', 'workshops', [[-203, -338], [-140, -354], J.ind_estate.ja]),
  S('Smelter Street', 'Residential', 'workshops', [[-146, -196], [-142, -354]]),
  S('Staithes Road', 'Residential', 'works', [J.ind_estate.ja, [-72, -460], [-62, -570]]),
  S('Basin Street', 'Residential', 'workshops', [[-8, -88], [-2, -160], J.canal_towpath.jb]),
  S('Gasworks Cut', 'Residential', '-', [J.canal_towpath.jb, [26, -249], [19, -257.5], J.gasworks_road.ja]),
  // ---------------------------------------------------------------- City Centre
  S('Market Lane', 'Residential', 'shops', [[150, -103], [162, -230], J.subway.ja]),
  S('Corporation Street', 'Avenue', 'offices', [J.subway.ja, [290, -374], J.neon_alley.jb, [500, -362], J.factory.ja]),
  S('Assembly Street', 'Residential', 'shops', [[290, -118], [288, -240], [290, -374]]),
  S('Kingsway', 'Avenue', 'offices', [[420, -133], [404, -250], J.neon_alley.jb]),
  S('Theatre Street', 'Residential', 'shops', [[508, -141], [504, -250], [500, -362]]),
  S('Neon Lane', 'Residential', 'shops', [[590, -150], [594, -240], J.factory.ja]),
  S('Exchange Street', 'Residential', 'offices', [[162, -234], [288, -240], [404, -248], [504, -248], [594, -240]]),
  S('Chandler’s Row', 'Residential', 'shops', [[290, -374], J.chandlers_lane.jb, [262, -492], J.coopers_yard.jb]),
  // South of Corporation Street: warehouses, print works and bonded stores, cut up into streets as the docks grew.
  S('Fish Quay Lane', 'Residential', 'shops/offices', [[189, -477], [122, -474], [108, -486], [104, -530], [100, -580]], '>'),
  S('Bonded Street', 'Residential', 'offices', [J.factory.jb, [727, -362], [696, -398], [650, -436], [617, -488]]),
  S('Printworks Close', 'Close', 'offices', [[500, -362], [508, -428]]),
  S('Ropery Close', 'Close', 'offices', [[284.5, -409], [362, -412]], '<'),
  // The old coal wharf, along the canal.
  S('Wharf Street', 'Residential', 'offices/-', [[102, -98], [98, -160], [104, -212], [120, -232], [162, -234]], '<'),
  // Service lanes: every shop's yard is reached from behind.
  S('Shambles Lane', 'BackLane', '-', [[157, -178], [289, -180]], '<>'),
  S('Assembly Yard', 'BackLane', '-', [[289, -188], [411, -190]], '<>'),
  S('Kingsway Mews', 'BackLane', '-', [[411, -196], [506, -197]], '<>'),
  S('Stage Door Lane', 'BackLane', '-', [[506, -190], [592, -192]], '<>'),
  S('Market Yard', 'BackLane', '-', [[176, -305], [289, -306]], '<>'),
  S('Exchange Yard', 'BackLane', '-', [[289, -312], [397, -312]], '<>'),
  S('Theatre Yard', 'BackLane', '-', [[397, -304], [502, -304]], '<>'),
  S('Factory Yard', 'BackLane', '-', [[594, -222], [672, -232]]),
  S('Riverside Yard', 'BackLane', '-', [[452, -366], [458, -412]]),
  S('Alleys Yard', 'BackLane', '-', [[-152, -196], [-154, -116]]),
  S('Staithes Yard', 'BackLane', '-', [[-72, -462], [0, -468]]),
  S('Park View Garages', 'BackLane', '-', [[-335, 432], [-288, 420]]),
  // Footpaths to the land behind the houses.
  ...[['Elsdon Allotments path', [[-560, 370], [-563, 340], [-552, 313]]], ['Kielder Green path', [[-684, 542], [-722, 506], [-736, 434]]], ['Byron Green path', [[-761, 244], [-790, 290], [-852, 304]]],
    ['Festival School path', [[440, 6], [440, 34]]], ['Ash Grove Allotments path', [[108, 440], [58, 424]]], ['Beech Green path', [[289, 371], [298, 440]]], ['Colliery Allotments path', [[1000, 460], [1002, 410]]],
    ['Canal Wharf path', [[99, -160], [66, -166]]], ['Staithes Allotments path', [[-126, -356], [-128, -420]]], ['Riverside Walk path', [[-600, -535], [-602, -562]]]].map(([n, pts]) => S(n, 'Footpath', '-', pts)),
  // ---------------------------------------------------------------- Dunc's Territory: council estate, 1950s-60s
  S('Coronation Road', 'Residential', 'postwar', [[290, -118], [288, -20], [330, 60], [430, 110], [470, 163]]),
  S('Jubilee Road', 'Residential', 'postwar', [[508, -141], [512, -40], [560, 40], [600, 122]]),
  S('Festival Road', 'Residential', 'postwar', [[289, -66], [400, -58], [512, -62]]),
  S('Attlee Road', 'Residential', 'postwar', [[150, -103], [152, -30], [220, -10], [288, -14]]),
  ...closes('postwar', [['Bevan Close', 350, -61, 88, 60], ['Bevin Close', 440, -60, 90, 66], ['Morrison Close', 510, -100, 2, 52]]),
  ...closes('postwar', [['Wilson Close', 380, 85, 122, 76], ['Smithy Close', 592, 13.5, -90, 68]]),
  // A 1970s road on the old goods yard, and the 2000s estate on the pottery wharf.
  S('Bessemer Road', 'Residential', 'postwar', [[545, 15], [640, 12], [692, -30], [684, -88], [626, -98], [618, -155]]),
  S('Wharf Drive', 'Residential', 'modern', [[195, -18], [200, 50], [240, 120], [300, 190], [346, 243]]),
  ...closes('modern', [['Towline Close', 203, 55, 172, 58], ['Narrowboat Close', 243, 124, 156, 62], ['Mooring Close', 268, 150, -32, 62]]),
  // ---------------------------------------------------------------- Hale: villas round the old park
  S('Hale Road', 'Residential', 'villa/-', [[470, 163], [490, 240], [530, 330], [640, 362], [700, 400]]),
  S('Park Terrace', 'Residential', '-/villa', [[700, 95], [728, 190], [735, 300], [746, 366]]),
  S('Hall Drive', 'Residential', 'villa', [[735, 260], [842, 250]]),
  ...closes('villa', [['Hall Gardens', 788, 254, -93, 112]]),
  S('Lock Road', 'Residential', 'villa', [[492, 245], [410, 225]], ''),
  // ---------------------------------------------------------------- The Pit: colliery rows
  S('Colliery Road', 'Avenue', 'pitrow', [J.t4d3.ja, [952, 0], [940, 180], [905, 365]]),
  S('Hetton Road', 'Avenue', 'pitrow', [J.t4d4.ja, [1088, 60], [1092, 300], [1080, 540]]),
  ...rows(['Davy Street', 'Lamp Street', 'Tub Street', 'Fan Street'], [955, 268], 0, 128, 44, 'pitrow'),
  ...rows(['Hewer Street', 'Putter Street', 'Keeker Street', 'Marra Street'], [955, 42], 0, 128, 44, 'pitrow'),
  ...closes('pitrow', [['Heapstead Close', 938, 200, -178, 52], ['Engine Close', 943, 137, -178, 52], ['Screen Close', 947.5, 74, -178, 52], ['Pulley Close', 950.5, 22, -178, 50]]),
  S('Pithead Road', 'Avenue', 'works', [[1087, 38], [1190, 46], [1291, 60]]),
  S('Kingsbarrow Rise', 'Residential', 'villa', [J.t4d2.ja, [850, -60], [856, 66], [846, 96], [822, 98]]),
  ...closes('villa', [['Rise Gardens', 850, -40, 2, 60]]),
  // ---------------------------------------------------------------- Deep Line and Quay Works
  S('Deep Line Road', 'Avenue', 'postwar', [J.t4d2.ja, [850, -310], [848, -420], J.t5d2.ja]),
  S('Gantry Road', 'Residential', 'postwar', [J.t4d3.ja, [958, -320], [960, -430], J.t5d3.ja]),
  S('Works Lane', 'Avenue', 'postwar/works', [J.underground.ja, [850, -314], [958, -322], [1086, -330]]),
  S('Slipway Road', 'Residential', 'works', [[848, -430], [960, -432], [1083, -436]]),
  S('Quayside Way', 'Residential', 'works', [[790, -308], [776, -420], [704, -496], [690, -529]]),
  S('Cage Road', 'Avenue', 'works', [[1226, 50], [1226, -150], [1230, -330], [1230, -536]]),
  S('Dry Dock Road', 'Residential', 'works', [[1086, -330], [1180, -326], [1289, -330]]),
  ...closes('workshops', [['Chain Street', 1150, -328, -90, 160], ['Anvil Street', 1150, -328, 90, 118], ['Forge Street', 1150, 42, -90, 128]]),
  ...closes('postwar', [['Semaphore Close', 905, -318, 90, 88], ['Signal Close', 852, -245, 178, 58], ['Points Close', 956, -250, 0, 62]]),
  // ---------------------------------------------------------------- Ironbridge Fields: new estate, 2000s
  S('Ironbridge Way', 'Residential', 'modern', [[792, 335], [812, 440], [885, 525], [990, 590], [1080, 540]]),
  S('Girder Road', 'Residential', 'modern', [[905, 540], [925, 470], [945, 400]], '>'),
  ...closes('modern', [['Rivet Close', 806, 425, 172, 55], ['Truss Close', 940, 565, 118, 60], ['Caisson Close', 846, 482, -45, 55], ['Trestle Close', 1000, 582, 60, 60]]),
  // Trading estate by the bypass.
  S('Enterprise Way', 'Avenue', 'works', [[1180, 640], [1130, 700], [1040, 700]], ''),
  S('Bypass Trade Park', 'Avenue', 'works', [[1282, 450], [1190, 440], [1092, 380]], '>'),
  // ---------------------------------------------------------------- Home Estate: council semis, 1930s
  S('Victoria Road', 'Residential', 'interwar', [J.t1d1.ja, [-330, 184], [-440, 178], [-556, 165]]),
  S('Tanner Avenue', 'Residential', 'interwar', [J.mill_lane.jb, [-340, 110], [-343, 176]], '>'),
  S('Fairclough Road', 'Residential', 'interwar', [J.tanner_footpath.jb, [-444, 110], [-440, 178]]),
  S('Ashcombe Road', 'Residential', 'interwar', [[-340, 112], [-443, 112]]),
  S('Mill Gardens', 'Residential', 'interwar', [[-340, 116], [-212, 118]]),
  S('Elsdon Road', 'Residential', 'interwar', [[-480, 173], [-486, 260], [-470, 372], [-450, 470], [-440, 560]]),
  S('Park View', 'Residential', 'interwar', [[-332, 470], [-336, 408], [-464, 408]]),
  S('Rothbury Avenue', 'Residential', 'interwar', [J.t3d2.ja, [-330, 470], [-452, 460]]),
  S('Alnwick Avenue', 'Residential', 'interwar', [J.t3d3.ja, [-340, 552], [-440, 556]]),
  S('Wooler Road', 'Residential', 'interwar', [[-440, 556], [-540, 540], [-640, 500], [-720, 440], [-810, 408]]),
  S('Kielder Road', 'Residential', 'interwar', [J.t3d4.ja, [-340, 670], [-460, 668], [-600, 640], [-760, 580], [-906, 575]]),
  S('Bellingham Road', 'Residential', 'interwar', [[-470, 372], [-560, 370], [-640, 330], [-706, 274]]),
  S('Otterburn Road', 'Residential', 'interwar', [[-564, 536], [-566, 646]], '<>'),
  S('Redesdale Road', 'Residential', 'interwar', [[-340, 552], [-344, 670]]),
  S('Simonside Road', 'Residential', 'interwar', [[-560, 370], [-556, 450], [-564, 530]], '>'),
  S('Rothley Road', 'Residential', 'council', [[-565, 604], [-460, 611], [-342, 610]], '<>'),
  ...closes('postwar', [['Harehope Close', -507, 371, 90, 124]]),
  ...closes('interwar', [['Harbottle Close', -650, 492, -65, 62], ['Cambo Close', -700, 602, -75, 62], ['Bolam Close', -450, 612, 180, 0]].slice(0, 2)),
  // ---------------------------------------------------------------- Hollins: post-war estate west of the lane
  S('Hollins Road', 'Residential', 'postwar', [[-640, 208], [-690, 130], [-750, 60], [-784, -20], [-789, -62]]),
  S('Chaucer Road', 'Residential', 'postwar', [[-532, 90], [-600, 104], [-690, 130]], '<'),
  S('Milton Road', 'Residential', 'postwar', [[-690, 130], [-770, 170], [-840, 250], [-858, 350], [-852, 404], [-828, 434]]),
  S('Burnside', 'Residential', 'postwar/-', [[-840, 250], [-862, 130], [-866, 20], [-845, -66]]),
  ...closes('postwar', [['Keats Close', -757, 45, 185, 62], ['Shelley Close', -777, -15, 178, 52], ['Byron Close', -800, 205, 45, 55], ['Tennyson Close', -720, 144, 72, 60], ['Browning Close', -862.5, 108, 0, 86], ['Dryden Close', 0, 0, 0, 0]].filter((c) => c[4])),
  // ---------------------------------------------------------------- Saltmere: Edwardian terraces
  S('Saltmere Road', 'Residential', 'edwardian', [[-216, 268], [-90, 262], [20, 256]], ''),
  S('Ferry Street', 'Residential', 'edwardian', [J.t1d2.ja, [-90, 262], [-92, 340], [-86, 380]], '>'),
  S('Glasshouse Street', 'Residential', 'edwardian', [J.t1d3.ja, [22, 180], [20, 256], [18, 350]], '>'),
  ...rows(['Pottery Street', 'Kiln Street'], [-150, 266], 90, [100, 0], 54, 'edwardian', { lanes: false }).slice(0, 1),
  ...closes('edwardian', [['Kiln Street', -150, 265, -90, 60], ['Furnace Street', -36, 259, -90, 84], ['Currier Street', -120, 85, -90, 58]]),
  S('Saddler Street', 'Residential', 'edwardian', [[-214, 90], [-100, 84], [22, 60]], ''),
  S('Tanpit Street', 'Residential', 'edwardian', [[-92, 84], J.t1d2.ja]),
  S('Weaver Street', 'Residential', 'edwardian', [[-214, 0], [-110, -8], [-40, -20], [22, 60], J.t1d3.ja]),
  // ---------------------------------------------------------------- Crown Heights: the interwar estate
  S('Oak Road', 'Residential', 'interwar', [J.t6d1.ja, [-128, 470], [-132, 560], [-130, 662]]),
  S('Lime Road', 'Residential', 'interwar', [J.t6d2.ja, [-32, 530], [-34, 600], [-32, 668]]),
  S('Elm Avenue', 'Residential', 'interwar', [J.t6d3.ja, [62, 580], [62, 674]]),
  S('Leazes Road', 'Residential', 'interwar', [J.t3d4.ja, [-130, 664], [0, 670], [120, 684], [262, 684]], ''),
  S('Sycamore Road', 'Residential', 'interwar', [J.t3d2.ja, [-128, 448]]),
  S('Holly Road', 'Residential', 'interwar', [J.t3d3.ja, [-132, 552]]),
  S('Rowan Road', 'Residential', 'interwar', [[-131, 520], [-32, 524]]),
  S('Walnut Road', 'Residential', 'interwar', [[-132, 598], [-34, 600]]),
  S('Chestnut Road', 'Residential', 'interwar', [[-33, 580], [62, 582]]),
  S('Canal Road', 'Residential', 'interwar/-', [[255, 294], [330, 322], [470, 410], [506, 430], [512, 457]]),
  S('Beech Crescent', 'Residential', 'interwar', [J.t1d4.jb, [150, 400], [215, 432], [300, 440], [390, 438], [424, 446], [430, 468]]),
  S('Ash Grove', 'Residential', 'interwar', [J.t6d3.ja, [110, 440], [160, 404]]),
  ...closes('interwar', [['Hazel Close', 155, 684, -90, 84], ['Hawthorn Close', 200, 425, 78, 58], ['Cherry Close', 545, 587.5, -90, 74]]),
  ...closes('interwar', [['Larch Close', 322, 318, 122, 62], ['Poplar Close', 405, 368, 122, 50]]),
  S('Fieldway', 'Residential', 'interwar', [[262, 680], [330, 690], [420, 712], [540, 698], [660, 668], [730, 630], [752, 596], [690, 556], [590, 500], [545, 450]]),
  S('Mayfield Road', 'Residential', 'interwar', [[466, 463], [467, 560], [469, 640], [470, 708]]),
  S('Laurel Road', 'Residential', 'interwar', [[467, 585], [560, 588], [660, 592], [700, 562]]),
  // ---------------------------------------------------------------- Ashby Moor: pit rows either side of West Lane
  ...rows(['Granville Street', 'Durham Street', 'Easington Street'], [-1200, 129], 90, 239, -56, 'pitrow'),
  S('Moor Row', 'Residential', 'pitrow', [J.t2d2.ja, [-1312, 129]]),
  S('Welfare Row', 'Residential', 'pitrow', [J.t2d3.ja, [-1312, 242]]),
  S('Chapel Row', 'Residential', 'pitrow', [J.t2d4.ja, [-1312, 369]]),
  S('Allotment Lane', 'Residential', 'council', [J.t2d3.ja, [-1040, 238], [-1030, 330], [-1040, 372], J.t2d4.ja]),
  ...closes('council', [['Welfare Close', -1090, 239, -92, 60]]),
];
/** What the land behind the houses is, by a point in it (the patch's shape is whatever the plots leave). */
export const BEHIND = [
  ['Elsdon Allotments', 'allotments', -580, 270], ['Kielder Green', 'green', -725, 512], ['Byron Green', 'green', -780, 285], ['Festival Road School', 'school', 440, 45], ['Ash Grove Allotments', 'allotments', 45, 420], ['Beech Green', 'green', 292, 390],
  ['Colliery Allotments', 'allotments', 1000, 395], ['Canal Wharf', 'canalside', 74, -236], ['Staithes Allotments', 'allotments', -128, -430], ['Riverside Walk', 'riverside', -602, -570], ['Factory Car Park', 'carpark', 672, -245], ['Chandler’s Car Park', 'carpark', 306, -470],
  ['Riverside Car Park', 'carpark', 490, -420], ['Quayside Car Park', 'carpark', 646, -350], ['Staithes Yard', 'yard', 5, -475], ['Park View Garages', 'garages', -290, 405], ['Quay', 'quay', 700, -575], ['Pit Heap Common', 'common', 1190, 430],
  ['Saltmere Strip Car Park', 'carpark', 78, 246], ['Kingsbarrow Car Park', 'carpark', 802, -62], ['Old Market Car Park', 'carpark', 122, -474], ['Canal Docks Car Park', 'carpark', 241, -535],
  ['Shambles Car Park', 'carpark', 213, -151], ['Assembly Car Park', 'carpark', 342, -205], ['Kingsway Car Park', 'carpark', 459, -172], ['Stage Door Car Park', 'carpark', 547, -203],
  ['Market Lane Car Park', 'carpark', 230, -326], ['Exchange Car Park', 'carpark', 342, -288], ['Theatre Car Park', 'carpark', 455, -284], ['Neon Lane Car Park', 'carpark', 547, -280],
  ['Saltmere Wood', 'dene', 72, 100], ['Wharf Wood', 'dene', 147, 62], ['Hale Wood', 'dene', 463, 322], ['Bessemer Wood', 'dene', 692, 30],
];
/** Open land: parks, pitches, the burn's dene, allotments, cemetery. Streets and plots keep off it. */
export const OPEN = [
  { n: 'Victoria Park', k: 'park', pts: [[-440, 212], [-335, 222], [-244, 232], [-246, 290], [-276, 350], [-336, 380], [-440, 380], [-456, 300]] },
  { n: 'Hale Park', k: 'park', pts: [[520, 172], [600, 152], [690, 120], [712, 200], [718, 300], [690, 372], [640, 340], [548, 312], [508, 236]] },
  { n: 'Kirkgate Ground', k: 'pitch', pts: [[-752, -28], [-630, -28], [-630, 46], [-712, 50], [-745, 30]] },
  { n: 'Hollins Rec', k: 'pitch', pts: [[-798, 392], [-690, 300], [-640, 352], [-588, 392], [-720, 420]] },
  { n: 'Burn Dene', k: 'dene', pts: dene(780, -56, 64) },
  { n: 'Dene Foot', k: 'dene', pts: dene(-100, -556, 64) },
  { n: 'Kirk Lane Churchyard', k: 'churchyard', pts: [[-872, -424], [-798, -424], [-802, -522], [-866, -522]] },
  { n: 'Pit Welfare Green', k: 'park', pts: [[958, 66], [1078, 66], [1078, 118], [954, 118]] },
  { n: 'Brack Cemetery', k: 'cemetery', pts: [[-1130, 390], [-1010, 390], [-1000, 520], [-1010, 620], [-1130, 620], [-1140, 520]] },
  { n: 'Ashby Welfare Ground', k: 'pitch', pts: [[-1010, 220], [-990, 100], [-1060, 60], [-1110, 80], [-1108, 218]] },
  { n: 'Crown Heights School', k: 'school', pts: [[290, 520], [420, 492], [426, 690], [330, 672], [286, 640]] },
  { n: 'Leazes Allotments', k: 'allotments', pts: [[-215, 700], [-60, 706], [-60, 782], [-215, 786]] },
  { n: 'Pit Heap Common', k: 'common', pts: [[1112, 90], [1268, 96], [1262, 370], [1190, 412], [1112, 350]] },
  { n: 'Station Forecourt', k: 'carpark', pts: [[-300, -405], [-206, -405], [-206, -385], [-300, -385]] },
  { n: 'Leisure Park car park', k: 'carpark', pts: [[-512, -92], [-436, -92], [-436, -190], [-512, -190]] },
];
