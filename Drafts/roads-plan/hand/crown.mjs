// Crown Heights, drawn by hand: the council's interwar estate on the farms either side of Crown Lane, the old lane
// from the station to the moor. Three phases, each started from a road that was already there:
//   A (1926) west of Crown Lane, entered from Station Road; B (1931) between Crown Lane and the canal, entered from
//   Bridge Lane; C (1936) round the new school, entered from Moor Lane and closed by a rim road along the fields.
// x east, z north, metres. Streets meet the street they join exactly (from/to name it).
export const MASK = [[-236, 322], [-150, 358], [-40, 412], [-17, 362], [50, 321], [180, 293], [300, 258], [350, 300], [600, 470], [850, 622], [700, 692], [520, 722], [330, 762], [100, 702], [-30, 770], [-60, 688], [-210, 705], [-262, 692], [-240, 480]];
export default {
  id: 'crown', mask: MASK, window: [300, 460, 1250, 0.6],
  profile: { plotW: [7.2, 8.4], depth: [26, 36], minDepth: 14, setback: 6, houseD: 8.5, sideGap: 1.6, groups: [2, 2, 2, 2, 4] },
  streets: [
    // Old roads first: their frontage is cut first.
    { name: 'Station Road', cls: 'Main', pts: [[-212, 190], [-230, 320], [-236, 480], [-240, 640], [-250, 800]], open: 'left' },
    { name: 'Crown Lane', cls: 'Avenue', pts: [[-230, 320], [-150, 360], [-40, 415], [80, 490], [170, 570], [240, 660], [290, 800]] },
    { name: 'Bridge Lane', cls: 'Avenue', from: 'Crown Lane', pts: [[-40, 415], [-15, 365], [50, 325], [180, 297], [300, 262]] },
    { name: 'Moor Lane', cls: 'Avenue', from: 'Crown Lane', pts: [[128, 533], [175, 500], [260, 488], [430, 468], [562, 446], [700, 420]] },
    // Short links between parallel streets: cut before them, so the corner houses face the link.
    { name: 'Rowan Road', cls: 'Residential', from: 'Crown Lane', to: 'Elm Avenue', pts: [[-5, 437], [-50, 501]] },
    { name: 'Cherry Road', cls: 'Residential', from: 'Crown Lane', to: 'Elm Avenue', pts: [[100, 508], [60, 573]] },
    { name: 'Larch Road', cls: 'Residential', from: 'Canal Road', to: 'Beech Road', pts: [[398, 362], [354, 425]] },
    { name: 'Hawthorn Gardens', cls: 'Residential', from: 'Elm Avenue', to: 'Oak Crescent', pts: [[-150, 451], [-142, 563]] },
    // A: west of Crown Lane.
    { name: 'Leazes Road', cls: 'Residential', from: 'Station Road', to: 'Crown Lane', pts: [[-240, 662], [-120, 666], [0, 672], [120, 682], [245, 676]] },
    { name: 'Elm Avenue', cls: 'Residential', from: 'Station Road', to: 'Leazes Road', pts: [[-236, 445], [-150, 450], [-85, 480], [35, 552], [105, 612], [140, 680]] },
    { name: 'Oak Crescent', cls: 'Residential', from: 'Station Road', to: 'Leazes Road', pts: [[-237, 560], [-140, 563], [-60, 592], [-15, 630], [-2, 672]] },
    // B: between Crown Lane and the canal.
    { name: 'Ash Grove', cls: 'Residential', from: 'Bridge Lane', to: 'Moor Lane', pts: [[10, 350], [125, 420], [185, 465], [210, 494]] },
    { name: 'Beech Road', cls: 'Residential', from: 'Bridge Lane', to: 'Moor Lane', pts: [[172, 298], [190, 330], [245, 358], [330, 410], [385, 445], [400, 472]] },
    { name: 'Canal Road', cls: 'Residential', from: 'Bridge Lane', to: 'Moor Lane', pts: [[255, 275], [290, 305], [340, 322], [470, 410], [505, 436], [518, 452]] },
    { name: 'Birch Close', cls: 'Close', from: 'Beech Road', pts: [[245, 358], [216, 406]] },
    // C: round the school, closed by the rim road.
    { name: 'Fieldway', cls: 'Residential', from: 'Crown Lane', to: 'Moor Lane', pts: [[245, 676], [310, 680], [380, 705], [520, 692], [650, 665], [730, 630], [760, 600], [688, 551], [590, 497], [535, 475], [518, 452]] },
    { name: 'Mayfield Road', cls: 'Residential', from: 'Moor Lane', to: 'Fieldway', pts: [[445, 466], [448, 560], [452, 640], [455, 703]] },
    { name: 'Rose Close', cls: 'Close', from: 'Laurel Road', pts: [[540, 582], [536, 522]] },
    { name: 'Laurel Road', cls: 'Residential', from: 'Mayfield Road', to: 'Fieldway', pts: [[450, 585], [560, 582], [628, 562], [655, 531]] },
  ],
};
