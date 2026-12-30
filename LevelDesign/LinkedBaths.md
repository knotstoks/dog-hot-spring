# Linked baths

Drag either bath to move the pair. Each bath collects its own colour and keeps
its own counter. The chain disappears when either counter reaches zero. The
remaining bath keeps any movement restriction it had before linking.

## Authoring

[Worlds-81-90.tsv](Worlds-81-90.tsv) contains ten rows without a header. Paste
the whole rectangle at **E86** in DWorld. World IDs 81 through 90 are in B86:B95.
The Unity importer reads these levels from E through O when given full A:O
rows. Column C can stay blank for linked levels. An A:C export alone cannot
carry the links. As before, a leading `#` in A excludes a row from import.
Check that all earlier playable IDs are enabled before replacing the catalog.

In O, write one `(rowA:colA:rowB:colB)` per chain. Concatenate pairs without
commas. Use the bottom-left anchors from the bath entries, even on shapes
whose bottom-left cell is empty. Rows count up from the bottom, columns count
right from the left, and both start at 1.

* World 81 uses `(1:2:1:3)`. Its red and blue baths start side by side.
* World 84 uses `(5:3:3:3)(3:5:2:5)`. The two chains release independently.
* Use distinct anchors for every endpoint. Empty blockers cannot be linked.
  Keep paired shapes next to each other so that the chain is easy to read.
* A frozen partner holds both baths still. A fogged bath can move but cannot
  collect until revealed. An axis restriction applies to the whole pair while
  connected. Avoid linking baths with conflicting axes.

## Playtest checks

| World | What to check |
| --- | --- |
| 81 | Drag blue up one square. Red collects. Drag red up one more square. Blue collects. Move up once more, wait for red to clear, then move blue left two squares. |
| 82–83 | Check that both footprints fit around corners. Neither bath should pass through a dog of the other colour. |
| 84 | Clear one pair and verify the second remains joined. |
| 85 | Check that each queue feeds the matching bath, including the follower. |
| 86 | Drag yellow vertically while linked to red. The pair should only move horizontally. |
| 87 | Red cannot pull frozen white until two other baths clear. |
| 88 | Move the empty blocker to make room for the three pairs. |
| 89 | Check the horizontal pair and frozen pair together. |
| 90 | Clear four pairs and the fogged pink bath. The final victory screen should offer level select without a next level. |
