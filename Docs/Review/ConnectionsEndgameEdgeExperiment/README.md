# Endgame edge geometry experiment

This is a Connections presentation experiment on the fixed Endgame board. The
node positions, footprints, physical graph, traffic recipes, LOAD allocation,
traversal timing, and other scenes are unchanged. It is not a topology
generation rule or a general diagonal-edge contract.

## Authored arrangements

- **E3 WEB–AUTH, offset orthogonal:** WEB's right face now carries E3 near its
  upper corner (y = 65) beside cardinal E2 at the center. E3 turns through the
  empty upper-left corridor and enters AUTH's bottom face at x = −190. It has
  three authored waypoints and four orthogonal sections. The existing physical
  link graphic was converted from a straight-line graphic to the production
  `PathGraphic` used for bent links.
- **E6 API–JOBS, short diagonal:** E6 leaves API's bottom face near its left
  corner at approximately (65, −96), beside cardinal E9 at x = 166. It ends
  near JOBS's upper-right corner. One collinear authored waypoint keeps the
  existing production `PathGraphic` active without a visual turn. It remains
  one physical link and has two rendered sections.

E9 is translated along the same vertical corridor to x = 166 at both ends.
This keeps its cardinal form while giving the E6 diagonal and its socket lanes
more space at API's shared bottom face. No node moved and E9's graph or
traversal behavior changed.

The narrow `NodePortPacking` changes apply independent endpoint packing to a
bent link even when its node centers are aligned, preserve an authored offset
when two attachments fit on one face, and avoid applying that offset twice to
a translated straight cardinal link. Straight cardinal links retain their
shared-offset behavior. The scene witness retains unrelated-card and
edge-crossing checks, with general segment intersection support for E6's
diagonal.

The reverse-socket plate exposed a separate endpoint mismatch: recomputing a
diagonal socket from the last segment angle can select the adjacent node face
instead of the rail's authored face. `LogicalPathView` and `PayloadPresenter`
now anchor their sockets to the same rendered card-border endpoint as the
rail. The production witness checks active E3/E6 sockets against that endpoint
and checks the reverse E6 Payload socket on API's bottom face.
The Payload check allows live lane packing to move that socket along API's
bottom face while requiring it to stay aligned with the current rail endpoint.

## Evidence and limits

`EndgameEdgeExperimentCapture.Run` captures one, three, and six identities per
tested edge; both directions of unequal neighboring congestion; a summary
pressure case; and PROBE with destination sockets. Its plates use the authored
scene and production link, rail, identity, summary, PROBE, and marker
components with injected identities. They are presentation diagnostics, not
generated gameplay screenshots. [Diagnostics](diagnostics.txt) record stage,
attachment budget, line width, and summary choice. [Captures](Captures/) show
1920×1080 and 1280×720 results. A separate reverse-socket plate puts
destinations on WEB and API, the two shared faces.

Representative plates: [one per edge](Captures/one-1920.png),
[three per edge](Captures/three-1920.png),
[six per edge](Captures/six-1920.png),
[unequal neighboring demand](Captures/unequal-offset-heavy-1920.png),
[PROBE](Captures/probe-1280.png),
[reverse sockets](Captures/reverse-sockets-1920.png), and
[extreme summary pressure](Captures/summary-pressure-1280.png).

The scripted plates recorded the same reference-space layout decisions at
both resolutions:

| Case | E3 offset route | E6 diagonal | Neighbor behavior |
| --- | --- | --- | --- |
| 1 per edge | Detailed, 12-unit rail | Detailed, 12-unit rail | E2 and E9 detailed |
| 3 per edge | Summary for pill obstruction, 12-unit rail | Detailed, 12-unit rail; one lane wraps to API's left face | E2 and E9 detailed |
| 6 per edge | Summary; 5.7-unit rail from a 44-unit endpoint budget | Summary for pill obstruction, 12-unit rail; left-face lanes collide with E2's face region | E2 and E9 summarize |
| E3/E9 heavy (6), E2/E6 light (1) | E3 summary; E2 budget drops to 37.4 | E6 budget drops to 41.8 | E9 summarizes |
| E2/E6 heavy (6), E3/E9 light (1) | E3 detailed | E6 detailed | E2 and E9 detailed |
| 12 per edge (extra pressure) | Summary; 1.8-unit rail | Summary; 6.3-unit rail | All four summarize |

The short E3 entry from WEB's right face to its first bend leaves only a
44-unit budget at the AUTH corner, making the receiving face the limiting
section. At six, the E3 rail is thinner than the normal full-fidelity threshold;
the summary panel keeps its IDs legible. E6's reported 97.6-unit budget
includes adjacent-face space. At three, the first E6 lane ends at API's left
face, y = −39.5, instead of the authored bottom face; it comes close to E2's
lowest lane at y = −21. At six, E6 begins at left-face y = −22.5 while E2 spans
that region. Summary presentation preserves identities but does not remove
the bundle collision. This is a concrete limit of the current port packer for
near-corner diagonals, not an authored centerline crossing. The unequal cases
show how neighboring demand changes available attachment budgets. The PROBE
plate shows cyan coverage on E3's
four sections and E6's two sections while the E3 panel retains classification.
The production socket component keeps near-corner markers visible at low and
moderate density; at six the markers contract and crowd near AUTH and JOBS.

The 12-per-edge plate is a deliberate stress case beyond the observed generated
shift concurrency. There, summary panels and neighboring pills press against
adjacent corridors, and E3's 1.8-unit rails are extremely thin. The present
renderer handles one connection on each edge cleanly. E3 has a usable summary
fallback at three to six, but the E6/E2 face collision at six is not comfortable
for generated layouts. Diagonal footprint and face-occupancy rules need further
design before topology generation can assume this near-corner arrangement is
safe at higher concurrency.

## Validation run

Unity 6000.3.11f1 ran in an isolated copy of the project, leaving the
interactive Editor untouched:

- `EndgameSceneWitness.Run` passed on the final scene. It checked authored
  nodes and links, graph reachability, E3/E6 geometry and reversibility, no
  ordinary centerline crossing or unrelated-card intersection, production
  E3/E6 PROBE sections, logical destination socket alignment, the reverse E6
  Payload socket and route, and Worm route presentation. Its fixed-seed
  generated shift completed at 1,815.39 / 1,800 CREDIT after about 320
  simulation seconds. The seed-1701 route sample includes E3 and E6;
  presentation density is exercised by the injected plates above.
- `EndgameEdgeExperimentCapture.Run` produced all 16 plates and coordinate
  diagnostics at both requested 16:9 sizes.
- `EndgameRegressionBatch.Run` passed the existing Advanced bent-edge witness
  and `SummaryPresentationWitness` (28 canonical cases).

The six-connection E6/E2 bundle collision is an observed failed comfort case,
not an automated crossing-test pass. The witness's no-crossing rule concerns
the authored physical centerlines, which remain clear. Interactive Play Mode
was not run in the user's Editor.

## Manual Play Mode review

1. Open `Assets/Scenes/ConnectionsEndgame.unity` directly in the Unity Editor
   at both 1920×1080 and 1280×720. Check E3/E2 and E6/E9 face spacing, physical
   link labels, and the fixed board before traffic.
2. Run the generated shift. Watch E3 and E6 as ordinary connections arrive;
   inspect the IDs whose routes use those edges and verify terminal input focus.
3. Use `probe e3` and `probe e6` after their cooldowns. Check all four E3
   sections and both E6 sections. Inspect destination sockets at AUTH and JOBS
   while routes are active. Watch identity pills at one, three, and dense
   concurrency, especially as summary panels appear.
4. Check Small, Advanced, and Packet scenes independently before merging.

The scripted plates do not validate keyboard input, live route animation,
automatic summary recovery timing, or prolonged play balance.
