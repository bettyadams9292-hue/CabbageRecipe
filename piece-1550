// The buildings the town may use (Docs/world/2-assets.md): W across the front, D deep, doors x from the middle (right as
// the model faces you out of its front, +x), own: brings its own little front wall, gap: the opening in it (middle, width, how far back from the front). And what each kind of street is built of.
export const H = {
  '1wziw98c': { W: 5.25, D: 6.3, d: [-1.65], own: 1, y: 0.3, gap: [-1.7, 0.98, 0.12] }, dfcrutfw: { W: 5.25, D: 6.3, d: [-1.63], own: 1, y: 0.3, gap: [-1.7, 0.98, 0.12] }, k6ilm3yo: { W: 5.26, D: 5.5, d: [1.73] },
  tyeutkk8: { W: 5.34, D: 6.9, d: [-1.61], own: 1, y: 0.85, gap: [-1.8, 0.8, 0.12] }, o7qvar85: { W: 5.84, D: 6.3, d: [1.81] }, qfn6cfjv: { W: 4.91, D: 5.9, d: [1.48] },
  ja6te2kh: { W: 5.68, D: 5.7, d: [-1.08] }, ypf7j95o: { W: 5.47, D: 5.5, d: [1.3] }, '4yptulcz': { W: 14.74, D: 5.9, d: [-4.71, -1.21, 2.37, 6.07], flats: 1 },
  q5992fok: { W: 13.2, D: 9, d: [-1.17, 1.17], pair: 1 }, u3y87se0: { W: 13.2, D: 9, d: [-1.08, 1.12], pair: 1 },
  ji1y3hr1: { W: 6.42, D: 6.2, d: [-1.49] }, '103qu7uv': { W: 6.59, D: 9.4, d: [-1.96] }, '38edw8ne': { W: 6.74, D: 6.1, d: [0] }, wp616slp: { W: 6.91, D: 5, d: [-0.53] }, kkm2fgkl: { W: 7.53, D: 4.3, d: [0] }, rx8tv15v: { W: 8.27, D: 5.6, d: [1.69] },
  '1g4et8iu': { W: 5.28, D: 5.7, d: [0], shop: 1 }, '1qjlcx68': { W: 6.53, D: 5.4, d: [1.97], shop: 1 }, '21xr9lyi': { W: 6.82, D: 5.7, d: [2.03], shop: 1 }, '4byg2qcs': { W: 6.16, D: 6.6, d: [-0.99], shop: 1 },
  lj3vm7lz: { W: 6.26, D: 4.9, d: [0.07], shop: 1 }, uy0rfqr3: { W: 4.41, D: 4.7, d: [1.25], shop: 1 }, ye9tf391: { W: 6.69, D: 6.3, d: [0], shop: 1 }, vfkgffjv: { W: 8.37, D: 8.1, d: [-0.35], shop: 1, corner: 1 },
  ghdoa2as: { W: 20.47, D: 6.6, d: [-8.24, -5, -1.7, 1.7, 5.06, 8.26], shop: 1, parade: 1 }, ny9fcu0w: { W: 11.39, D: 10.1, d: [0.28], shop: 1 }, '22j4dcdp': { W: 9.18, D: 9.2, d: [-3.29], shop: 1, pub: 1 },
  rl5wrk3s: { W: 18.61, D: 16.3, d: [-1.3], office: 1 }, xxjwcyov: { W: 10.73, D: 8, d: [0], office: 1 }, g2e4tqqu: { W: 33.01, D: 20.3, d: [1.1], flats: 1, tower: 1 }, cspmewtp: { W: 21.68, D: 23.4, d: [0], flats: 1, tower: 1 },
  unit: { W: 13, D: 9.5, d: [3.2], works: 1 }, // a small brick workshop, drawn by the town
  shed: { W: 22, D: 16, d: [5], works: 1 }, // drawn by the town itself: a steel or brick works unit
};
/**
 * kind: row (joined houses), pair (semis), single. n: houses in a row. set: front garden depth. rear: the whole plot's depth at most: front garden, house, and a yard or garden about as deep as the house itself.
 * front / side / back: boundaries (kind, height). drive: how many in ten have one.
 */
export const P = {
  terrace: { kind: 'row', n: [6, 11], of: ['o7qvar85', 'qfn6cfjv', 'dfcrutfw', '1wziw98c', 'k6ilm3yo'], set: [0.15, 1.4], rear: 13.5, front: 'dwarf', side: ['wall', 1.8], back: ['wall', 2.0], yard: 1, corner: 0.4, bins: 1 },
  victorian: { kind: 'row', n: [5, 9], of: ['k6ilm3yo', 'dfcrutfw', '1wziw98c', 'o7qvar85', 'tyeutkk8'], set: [2.6, 3.6], rear: 16, front: 'lowwall', side: ['wall', 1.8], back: ['wall', 2.0], yard: 1, corner: 0.35, bins: 1 },
  edwardian: { kind: 'row', n: [3, 6], of: ['tyeutkk8', 'k6ilm3yo', '1wziw98c'], set: [3.4, 4.6], rear: 15, front: 'lowwall', side: ['wall', 1.8], back: ['fence', 1.8], corner: 0.15, bins: 1 },
  pitrow: { kind: 'row', n: [7, 12], of: ['qfn6cfjv', 'o7qvar85'], set: [2.2, 3.2], rear: 16.5, front: 'picket', side: ['fence', 1.6], back: ['wall', 1.8], yard: 1, corner: 0.15, bins: 1 },
  council: { kind: 'row', n: [2, 4], of: ['ja6te2kh', 'ja6te2kh', 'ypf7j95o'], set: [5, 6], rear: 20.5, front: 'hedge', side: ['fence', 1.6], back: ['fence', 1.8], end: 1.5, bins: 1 },
  postwar: { kind: 'row', n: [3, 6], of: ['ja6te2kh', 'ja6te2kh', 'ja6te2kh', '4yptulcz', 'ypf7j95o'], set: [4.5, 7], rear: 21, front: 'open', side: ['fence', 1.7], back: ['fence', 1.8], end: 1.5, bins: 1 },
  // alt: what else stands on such a street: [model, joined how many]; each street has its own share of them.
  interwar: { kind: 'pair', of: ['q5992fok', 'u3y87se0'], alt: [['ji1y3hr1', 1], ['ji1y3hr1', 1], ['k6ilm3yo', 2], ['ja6te2kh', 2], ['103qu7uv', 1], ['wp616slp', 1]], set: [6, 7.6], rear: 27, front: 'mixed', side: ['fence', 1.7], back: ['fence', 1.8], gap: 2.9, drive: 8, bins: 1 },
  villa: { kind: 'single', of: ['rx8tv15v', '103qu7uv', 'kkm2fgkl', '38edw8ne', 'wp616slp'], set: [7, 9], rear: 27, front: 'villa', side: ['wall', 1.8], back: ['wall', 1.9], gap: 3.2, near: 1.8, drive: 9, bins: 1 },
  modern: { kind: 'single', of: ['ji1y3hr1', '103qu7uv', 'wp616slp', 'ji1y3hr1'], set: [5.4, 6.4], rear: 23, front: 'open', side: ['fence', 1.8], back: ['fence', 1.8], gap: 3.0, near: 1.0, drive: 10, bins: 1 },
  shops: { kind: 'mix', n: [4, 8], of: ['1qjlcx68', '21xr9lyi', '4byg2qcs', 'lj3vm7lz', 'uy0rfqr3', '1g4et8iu', 'ye9tf391'], set: [0, 0], rear: 14, front: 'none', side: ['wall', 1.9], back: ['wall', 2.1], yard: 1, pub: 0.18 },
  highstreet: { kind: 'mix', n: [5, 10], of: ['1g4et8iu', 'ye9tf391', '1qjlcx68', '21xr9lyi', 'lj3vm7lz', '4byg2qcs', 'uy0rfqr3', 'xxjwcyov'], set: [0, 0], rear: 14, front: 'none', side: ['wall', 1.9], back: ['wall', 2.1], yard: 1, pub: 0.2 },
  offices: { kind: 'mix', n: [2, 4], of: ['rl5wrk3s', 'xxjwcyov', 'xxjwcyov', 'ye9tf391'], set: [0.4, 2], rear: 20, front: 'none', side: ['wall', 1.6], back: ['wall', 1.9], yard: 1 },
  workshops: { kind: 'single', of: ['unit'], set: [3.5, 5], rear: 24, front: 'palisade', side: ['wall', 2.2], back: ['wall', 2.2], gap: 3.6, near: 0.6, drive: 10, yard: 1 },
  works: { kind: 'single', of: ['shed'], set: [9, 12], rear: 38, front: 'palisade', side: ['palisade', 2.4], back: ['palisade', 2.4], gap: 5, near: 2.5, drive: 10 },
};
