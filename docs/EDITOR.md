# The web editor

`web/index.html` is the main way to design a house: open it in a browser, no server. The house then goes into VRChat as a code to paste, and comes back the same way. `web/preview.html` is something else: a rehearsal of the VRChat controls.

## Parts

| File in `web/editor` | What | Talks to |
|---|---|---|
| `store.js` | the open house, selection, undo, events. **Every change goes through `commit`, `run` or `set`** | Core (`../kernel.js`) |
| `plan.js`, `plan/*.js` | the 2D plan on a canvas: drawing, hit testing, dragging, handles, snapping, dimensions, paper | store |
| `view3d.js` | the 3D view and the walk-through | store |
| `main.js`, `page.html`, `style.css`, `library.js`, `inspector.js`, `actions.js`, `codebox.js` | the page around it: tools, catalogue, properties, menus, code, files, keys, panels | store, plan, view3d, analysis |
| `analysis/flow.js`, `analysis/draft.js`, `analysis/wiring.js` | one overlay each, with its panel | store, Core |

Rules of the house live in Core (C#), never in the page: the page asks `HBPlace` and `HBRoom` for a batch and commits it. What Core cannot do yet is added to Core, then it works in VRChat as well.

## Contracts

`plan.js`: `createPlan(canvas, { overlay }) -> { draw(), fit(), zoom(factor), toScreen(x, y), toWorld(px, py), scale, destroy() }`. `overlay()` gives the analysis to draw or null. A click selects, and emits `menu` with the clicked thing and the place; the page shows the choices. A drag on a thing moves it; with the Select tool nothing is ever made.
- It also has `nudge(dx, dy)` in mm, `rotateSelection(by)`, `deleteSelection()`, `duplicateSelection()`, `look(x, y, scale)`, `toSvg()` and `toPng()` (a promise of a Blob) of `store.level` on an A4 sheet. `cancel()` ends what the hand is doing and says whether there was anything.
- Keys are the page's. `key(event)` is asked first: while a wall is being drawn it takes figures (a length), Backspace and Enter, and answers true. The plan itself only watches Space (hold to pan), Shift, Alt and Ctrl.
- `overlay()` gives `{ draw(ctx, view, result), result, animate }`. `draw` runs twice: `view.pass` is `'floor'` for colours under furniture and walls, then `'top'` for arrows and words over them, with `over: true` only `'top'`, and the plan leaves its own lines of wiring and pipes out; with `view.taken` the boxes `[x, y, w, h]` where room names stand; with `animate` it is painted again and again, `view.time` in ms.
- Colours are the CSS variables `--plan-bg, -wall, -line, -thin, -dim, -accent, -fill, -shade, -floor, -grid, -grid-strong, -text, -bad, -glass, -cold, -hot, -drain, -vent, -wire, -font`, else those of the page.
- `plan/rooms.js`: `rooms(table, level)` gives every closed room of any shape: `{ poly: [[x, y], ...], holes, line, area (mm2), x, y, use, guess, tagId, walls }`.
- `plan/symbols.js`: `source.read` takes a function that answers with shapes from Core instead of the ones drawn there.

`view3d.js`: `createView3d(element, { controls }) -> { show(on), mode('orbit' | 'walk'), walls('near' | 'cut' | 'full'), fit(), draw(), snapshot(), group, place(x, y, z), camera(), destroy() }`.
- Nothing is drawn before `show(true)`; `show(false)` stops all work. It draws only when something changed: after filling `group` call `draw()`.
- `group` is a three.js group overlays may fill. One unit is a metre: `place(x, y, z)` turns plan mm into a point of the scene.
- `controls: false` leaves out the buttons in the picture (walls, fit, walk). `store.walls3d` and `store.view3d` say what is on; the walk ends with Esc by itself, then `view` is emitted.
- A click selects and emits `menu` like the plan, with id 0 for a floor or the ground. Dragging selected furniture moves it, dragging anything else turns the view.
- `snapshot()` gives a PNG data URL without outlines, also while hidden if the element has a size.
- `--view-bg` on the element or above it is the colour round the house, light or dark.

`analysis/*.js`: `export default { id, title, about, async run(tick), draw(ctx, view, result), panel(el, result), draw3d?(THREE, group, result) }`.
- `run` works out a result for the whole house, `await tick()` now and then so the page stays alive; it stops quietly when `tick()` returns false (the house changed).
- `draw` paints over the plan in CSS pixels, `view` is what `createPlan` returned; use `store.level`.
- `panel` fills an empty element with findings; a finding selects what it is about.

`actions.js`: `actionsFor(ids, at) -> [{ id, label, icon, key?, danger?, run() }]`: what a menu, a key or the inspector offers for a selection.

Lengths are mm, y is up in the house and down on the screen. Angles: 0 looks along +x, counter-clockwise.
