// Crown Heights, drawn by hand: the council's interwar estate on the farms either side of Crown Lane, the old lane
// from the station to the moor. Three phases, each started from a road that was already there:
//   A (1926) west of Crown Lane, entered from Station Road: Elm Avenue as its spine, a small grid of short rows off
//     Station Road, Oak Road closing it on the east, closes into the deep corners.
//   B (1931) between Crown Lane and the canal, entered from Bridge Lane: rows following the lane and the canal, tied
//     across by short roads, closes into the wide blocks, a road along the canal bank.
//   C (1936) round the new school, entered from Moor Lane and closed by Fieldway, the rim road along the fields.
// x east, z north, metres. Streets meet the street they join exactly (from/to name it).
export const MASK = [[-236, 322], [-150, 358], [-40, 412], [-17, 362], [50, 321], [180, 293], [300, 258], [350, 300], [600, 470], [850, 622], [700, 692], [520, 722], [330, 762], [100, 702], [-30, 770], [-60, 688], [-210, 705], [-262, 692], [-240, 480]];
/** A rectangle centred at (x, z), w along its heading, d across, heading in degrees from east. */
const rect = (x, z, w, d, a = 0) => { const c = Math.cos(a * Math.PI / 180), s = Math.sin(a * Math.PI / 180); return [[-w / 2, -d / 2], [w / 2, -d / 2], [w / 2, d / 2], [-w / 2, d / 2]].map(([u, v]) => [x + u * c - v * s, z + u * s + v * c]); };
export default {
  id: 'crown', mask: MASK, window: [300, 460, 1250, 0.6],
  profile: { plotW: [10.4, 11.8], depth: [26, 34], minDepth: 13, cornerDepth: 18, cornerLook: 26, setback: 6, houseD: 8.5, sideGap: 3.0, headDepth: 22, groups: [2, 2, 2, 2, 2, 2, 4, 1] },
  streets: [
    // Old roads first: their frontage is cut first.
    { name: 'Station Road', cls: 'Main', pts: [[-212, 190], [-230, 320], [-236, 480], [-240, 640], [-250, 800]], open: 'left' },
    { name: 'Crown Lane', cls: 'Avenue', pts: [[-230, 320], [-150, 360], [-40, 415], [80, 490], [170, 570], [240, 660], [290, 800]] },
    { name: 'Bridge Lane', cls: 'Avenue', from: 'Crown Lane', pts: [[-40, 415], [-15, 365], [50, 325], [180, 297], [300, 262]] },
    { name: 'Moor Lane', cls: 'Avenue', from: 'Crown Lane', pts: [[128, 533], [175, 500], [260, 488], [430, 468], [562, 446], [700, 420]] },
    // A: west of Crown Lane, set out square to Station Road: streets north from Crown Lane to Leazes Road, the estate's
    // edge road along the farm; short rows between them, staggered from one block to the next.
    { name: 'Oak Road', cls: 'Residential', from: 'Crown Lane', to: 'Leazes Road', pts: [[-150, 360], [-148, 450], [-152, 560], [-150, 665]] },
    { name: 'Lime Road', cls: 'Residential', from: 'Crown Lane', to: 'Leazes Road', pts: [[-60, 405], [-58, 500], [-62, 600], [-60, 669]] },
    { name: 'Elm Avenue', cls: 'Residential', from: 'Crown Lane', to: 'Leazes Road', pts: [[45, 469], [35, 540], [30, 610], [32, 675]] },
    { name: 'Cherry Road', cls: 'Residential', from: 'Crown Lane', to: 'Leazes Road', pts: [[128, 533], [122, 600], [122, 682]] },
    { name: 'Hawthorn Road', cls: 'Residential', from: 'Station Road', to: 'Oak Road', pts: [[-237, 450], [-149, 452]] },
    { name: 'Laburnum Road', cls: 'Residential', from: 'Station Road', to: 'Oak Road', pts: [[-238, 530], [-151, 530]] },
    { name: 'Holly Road', cls: 'Residential', from: 'Station Road', to: 'Oak Road', pts: [[-239, 605], [-151, 605]] },
    { name: 'Sycamore Road', cls: 'Residential', from: 'Oak Road', to: 'Lime Road', pts: [[-148, 490], [-58, 492]] },
    { name: 'Rowan Road', cls: 'Residential', from: 'Oak Road', to: 'Lime Road', pts: [[-152, 575], [-61, 577]] },
    { name: 'Walnut Road', cls: 'Residential', from: 'Lime Road', to: 'Elm Avenue', pts: [[-59, 525], [37, 527]] },
    { name: 'Juniper Road', cls: 'Residential', from: 'Lime Road', to: 'Elm Avenue', pts: [[-62, 605], [30, 607]] },
    { name: 'Chestnut Road', cls: 'Residential', from: 'Elm Avenue', to: 'Cherry Road', pts: [[33, 580], [122, 582]] },
    { name: 'Leazes Road', cls: 'Residential', from: 'Station Road', to: 'Crown Lane', pts: [[-240, 662], [-120, 666], [0, 672], [120, 682], [245, 676]] },
    // B: between Crown Lane and the canal. Closes first, so their houses come before the corners of the road they leave.
    { name: 'Larch Close', cls: 'Close', from: 'Canal Road', pts: [[315, 313], [281, 367]], head: 3 },
    { name: 'Poplar Close', cls: 'Close', from: 'Canal Road', pts: [[372, 344], [337, 398]], head: 3 },
    { name: 'Willow Close', cls: 'Close', from: 'Canal Road', pts: [[432, 385], [400, 430]], head: 3 },
    { name: 'Hazel Road', cls: 'Residential', from: 'Crown Lane', to: 'Ash Grove', pts: [[45, 469], [85, 400]] },
    // Ash Grove follows Crown Lane a field's depth behind it, then turns up to Moor Lane at the old field corner.
    { name: 'Ash Grove', cls: 'Residential', from: 'Bridge Lane', to: 'Moor Lane', pts: [[40, 331], [55, 365], [105, 410], [160, 447], [180, 470], [195, 497]] },
    // Beech Crescent sweeps from Bridge Lane round to Moor Lane, inside the line of the canal.
    { name: 'Beech Crescent', cls: 'Residential', from: 'Bridge Lane', to: 'Moor Lane', pts: [[120, 312], [140, 360], [200, 402], [290, 430], [350, 438], [378, 450], [392, 474]] },
    { name: 'Canal Road', cls: 'Residential', from: 'Bridge Lane', to: 'Moor Lane', pts: [[255, 275], [290, 305], [340, 322], [470, 410], [505, 436], [518, 452]] },
    // C: round the school, closed by the rim road.
    { name: 'Fieldway', cls: 'Residential', from: 'Crown Lane', to: 'Moor Lane', pts: [[245, 676], [310, 680], [380, 705], [520, 692], [650, 665], [730, 630], [760, 600], [688, 551], [590, 497], [535, 475], [518, 452]] },
    { name: 'Mayfield Road', cls: 'Residential', from: 'Moor Lane', to: 'Fieldway', pts: [[445, 466], [448, 560], [452, 640], [455, 703]] },
    { name: 'Laurel Road', cls: 'Residential', from: 'Mayfield Road', to: 'Fieldway', pts: [[450, 585], [560, 582], [628, 562], [655, 531]] },
    { name: 'Rose Close', cls: 'Close', from: 'Laurel Road', pts: [[540, 582], [536, 522]], head: 3 },
    // Paths: from the closes through to the next street, and down to the towpath.
    { name: 'path', cls: 'Footpath', pts: [[470, 410], [482, 393]] },
    { name: 'path', cls: 'Footpath', pts: [[-195, 530], [-195, 605]] },
    { name: 'path', cls: 'Footpath', pts: [[281, 367], [268, 421]] },
    { name: 'path', cls: 'Footpath', pts: [[337, 398], [331, 437]] },
    { name: 'path', cls: 'Footpath', pts: [[536, 522], [534, 452]] },
  ],
  // Buildings that aren't houses: the school on its field, a parade of shops with flats over where Moor Lane leaves
  // Crown Lane, the church by Leazes Road, the pub at the canal bridge. pad = land they take from plots.
  buildings: [
    { kind: 'school', pts: rect(335, 560, 70, 14, -10) },
    { kind: 'school', pts: rect(305, 578, 12, 34, -10) },
    { kind: 'shops', pts: rect(78, 515, 42, 11, 32), pad: rect(78, 507, 48, 30, 32) },
    { kind: 'church', pts: rect(205, 640, 26, 12, 62), pad: rect(195, 645, 40, 34, 62) },
    { kind: 'pub', pts: rect(550, 475, 18, 12, 30), pad: rect(553, 480, 30, 28, 30) },
  ],
};
