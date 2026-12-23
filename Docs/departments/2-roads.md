# Department 2 — UK road networks & world planning (status)

Governing texts: Docs/directives/agent-2-urban-planning.md, Docs/directives/town-redesign.md (user, overrides earlier
plans). Gate: no town map data landed and no 3D town work until the user approves a plan.

## Done
- Ground materials in BrackWorld switched to Dept 4's GroundMaterials (world-metre UVs, kerb UVs along/across);
  landed, compiled, checked in edit mode (scratchpad town/mat_eye.png, mat_air.png).
- Deliverables 1–6: Docs/departments/2-roads/1-research.md … 6-contract.md (v1-era; 3-streets and 4-adjacency still
  apply; 5-architecture to be revised for the staged generator).
- A: real samples measured from OSM — 2-roads/A-samples.md, A-samples.png, A-measures.json; tools
  Drafts/roads-archive/tools (measure.mjs, osmmap.mjs, samples.json). Raw OSM cache in session scratchpad/osm.
- B: 2-roads/B-rules.md.
- C step 1: structure v3 accepted as base; v4 (C-structure_v4.png) applies the seven review fixes; C-structure.md
  districts section redone against plan_v1.png.
- C trial streets (not landed, drawings only): 2-roads/C-trials.md, trial_saltmere.png, trial_crown.png (+ .json),
  tools Drafts/roads-plan/{fabric.mjs, trial.mjs, measure.mjs}. Sent for review.

## Parked (do not land)
- v1 ring/grid plan and its generators: rejected (Drafts/roads-archive/rejected-ring-plan, v1-parked).
- RoadMap (ITownMap/ITownFabric) C# drafts: Drafts/roads-archive/v1-parked/Roads — reusable once a plan is approved.

## Next
After review of the trials: remaining districts by B rules; D drawings (master ≥ 3000 px with every layer, three
detail views); E measurements of the plan beside the real samples + section 9 answers. Gate: nothing in 3D until
the user approves the plan.
