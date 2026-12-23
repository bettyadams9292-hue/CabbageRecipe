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
- C step 1: 2-roads/C-structure_v2.png + C-structure.md (Drafts/roads-plan/structure.mjs). Sent for review.

## Parked (do not land)
- v1 ring/grid plan and its generators: rejected (Drafts/roads-archive/rejected-ring-plan, v1-parked).
- RoadMap (ITownMap/ITownFabric) C# drafts: Drafts/roads-archive/v1-parked/Roads — reusable once a plan is approved.

## Next
C stages 2–6 (streets per district by B rules), plots and footprints for the detail views; D drawings (master ≥ 3000 px
with every layer, three detail views); E measurements of the plan beside the real samples + section 9 answers.
