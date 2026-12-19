# The Sixth Chime · 12/19 stability handoff

- Base `a5d1289e813cfe8cc6317fa663ab6d9125d7635f` from `origin/main`, clean checkout, Unity 6000.3.25f1. 922 LFS objects, `git lfs fsck OK`. The previous independent branch `sixth-chime-immersion-20261218` was reviewed against the newer branch, which independently addresses several of its changes. All group revisions remain the baseline for this round.
- Read all 8 pages of `V12.19.1.pdf` (including figures, equations, tables and references), plus the current `Docs/Playtest-1219.md`, handoff and earlier progress. The PDF describes the snapshot `b9818a7`, while `a5d1289` adds further localization, opening audio, pause, guidance and architectural changes. The academic report remains a historical snapshot; no report edits.
- Evidence in `Logs/TheSixthChime/stability-20261219/` uses isolated profiles. Selected runtime evidence is included in this folder. Automated keyboard/mouse, position fixtures, direct callbacks, code checks, and Windows build verification will be described individually.

## Priority 1 · Stable physical catalogue addresses

The report's count enumeration established 3,655 combinations and 204,680 assignments but 66/83 successive TXT additions relocated at least one earlier book. Retain the exact historical addresses when loading an old catalogue. New entries fill vacant addresses on their own format side. New saved catalogues persist the one-based address with the document. Existing document identities, search titles, original text, reading progress, format capacity, and the 3/7 gallery boundary remain. The gallery side count now reflects actual occupied slots. A corrupted versioned address record is rejected without rewriting the original.


### Verification

- Unity batch: 3,655 count pairs, 204,680 placements, uniqueness, format side, minimal gallery count for a new catalogue. Both 83-step sequences (TXT-only and mixed-format) retain all earlier addresses. Migration, duplicate and corrupt-address rejection pass. See `Evidence/placement-verification.txt`.
- Isolated Unity Play Mode: synthetic import callbacks and actual registration/terminal input. All earlier world coordinates and slot IDs retain their positions when the fourth and eleventh TXT books open galleries. Reopening the 13-book library restores all positions. Partial imports present every rejected file and reason in a scrollable report. Same-name distinct documents, duplicate and cancelled import persistence checks pass. See `Evidence/visitor-report-import.txt` and the four corresponding PNGs.
- Existing layout version 0 is assigned the previous centred addresses on read, with no file rewrite. A successful append persists the addresses in version 1. Incremental placement no longer balances sparse shelves across rooms, so the original PDF's balanced address formula remains a historical baseline and its count/capacity invariants remain valid.

## Priority 2 · Main story, progression and recovery

- Preserve selectable healthy stories when the selected ID or another story is unreadable. Save failures display localized feedback while durable checkpoint state remains available for retry. The final signature requires both progress and story completion to commit. A failed completion leaves the pre-signature pollution at 10 and a retry commits zero. Cold loads reconcile the final flag with the story checkpoint; unreadable progression cannot be silently overwritten.
- Escape now pauses comic/cinematic playback, preserves the current page through settings, returns to the current story, and does not advance the core tracing sequence. The cinematic button and Space skip the current scene. F6 ignores paused/settings input; the first fight's shortcut and resumed victory preserve the required physical north-console action.
- Recovered white hall registration now includes a read-only repair report when the selected completed story has one. Both localized content and unchanged saved report bytes were verified with actual registration input.
- Unity checkpoint regression PASS with deterministic isolated write-failure injection (the platform-specific Windows exclusive file lock test is skipped on macOS). New-slot isolation, corruption, retry, fail/reload/retry completion and practice separation verified: `Evidence/slot-verification.txt`.
- English mainline Play Mode route PASS before the new illustrations: synthetic key input, position fixtures, UI callbacks, and F6 shortcuts for all three fights. It traversed the real Well interaction, console, carried-record archive, relays and final confirmation. Pollution 100 → 70 → 40 → 10 → 0, ending disk state, and recovered registration all verified. `Evidence/mainline-en-route-before-art.txt`. This is a story route regression using skips.

## Priority 3 · Specific comic illustrations

Nine new original vector-style plates extend the group's existing ink and muted paper palette. Their source is in `Docs/TheSixthChime/KnockPreview/scenes.js` with the existing exporter updated for selective export. The panels show the three connected well anchors, burned manual, repeated report, guarded gate, core repair station, approaching avatar, incomplete and completed ledger strokes, and the dawn desk. They are linked to the appropriate existing comic captions. Existing illustrations and page order are preserved. `Evidence/new-comic-plates-preview.jpg` shows the full set; these are selective redesigns rather than every comic panel individually redrawn.

## Test boundaries

The automation exercises a macOS Unity 6000.3.25f1 editor with isolated save profiles. Native Windows execution, native picker interaction, physical mouse and keyboard, subjective listening quality, unaided full-route blind play and exhaustive collision review remain outstanding. Unity Quick Search threw an editor-only indexing exception during some interactive runs; those runs recorded zero game errors. The PDF describes the baseline and does not report the new verification.

### First-hall follow-up

English opening played to completion in actual Play Mode. Synthetic keyboard and mouse completed the real archive interaction, reverse-side inspection (rotation, zoom limits, reset and cancel), collection, backpack selection and shelf restoration. A collision-checked central aisle position fixture placed the player more than three metres away facing away from the shelf; the active path had two corners and 51 particles, with direction dot −1.00. Actual mouse aim and movement approached the highlighted shelf; intermediate visual progress reached 1.0, the shard was consumed, and pollution reached 97. PASS, 0 game errors, 1 Unity editor Search indexing exception. See `Evidence/first-hall-en-runtime.txt` and the five screenshots, including the far guidance and before/after shelf highlight.

### Mainline final retest

The second English route ran after the new illustrations and the retry improvement. In a normal first-arena trial, real W input moved the player; a collision-checked close position fixture and actual left mouse input reduced boss HP from 1800 to 1770. Escape paused the encounter and stopped its simulation clock; Escape resumed. The ordinary enemy AI eventually defeated the player (100 → 0). The first arena now explicitly supports Enter at the defeat panel. Actual Enter input retried the encounter, restoring player HP to 100 and all three anchors. For chapters 2 and 3 the probe deliberately injected defeat then exercised their existing retry UI callbacks; both reactivated the encounter. The route subsequently used F6 for all three victories. Settings suppressed F6, the north console still required real E, final pollution was zero, and the persisted completed story reopened the original white-hall registration choices including the repair report.

The live comic pages loaded their imported panel textures and were captured; the final dawn desk appears in the real 06:01 handover. See `Evidence/final-mainline-mainline_log.txt`, the combat and comic PNGs, and the final registration PNG. The first attempt's synthetic Input System mouse click could not drive the legacy IMGUI retry button; the retest verified the newly added keyboard route. The mouse button remains available, but physical mouse acceptance for that first arena is pending. Normal-input contact, death and retry are verified; full normal-input victory in all three battles remains outstanding.

### Final storage rechecks

Unity batch placement verification reran successfully after adding per-file overflow reporting. It verifies the full 84-book capacity names every rejected file and retains prior catalogue bytes. Phase 0 storage migration also passed again on the final source. See `Evidence/placement-verification.txt` and `Evidence/phase-zero-final.txt` for isolated legacy catalogue, report, bindings, preferences and progress verification.

### Final white-hall visit

PASS in isolated Play Mode, zero game errors and one editor Search exception. The current group build's Continue Paper Bridge automatically adds the fourth TXT; the old probe incorrectly expected three books to remain. The corrected probe confirmed one gallery, body-text search (fixture keyword because TMP did not consume queued text input), physical book reading, four-note cue, seating, and full English farewell playback. Unity's AudioSource advanced through the song, English verse two and three, farewell line, title and open-library prompt all appeared, and the film cleaned up. A second completed fixture slot used the visible Skip button and preserved the first story. Reading again did not replay the farewell, standing and return to the title/library worked. See `Evidence/white-hall-final-runtime.txt` and seven white-hall PNGs. Native text entry and subjective audio listening remain manual checks.

At 22:36 China Standard Time the primary quota reached 85% used (15% remaining). Feature changes stopped. The remaining steps are source handoff, Windows x64 build, archive verification and GitHub upload.

## 本轮打包交接

- Windows x64 构建 `win64-20261219-223702` 成功，0 Errors。完整 ZIP `TheSixthChime_Stability_Windows_x64_WIP_20261219.zip`，1053736327 bytes，完整性与中文 TXT 文件名检查通过。SHA-256 `01a29a488f4c1b1a858b5013fec1b60c73507ce5d64244a508ce128fa4f2313f`。macOS 无原生 Windows 运行环境，正式 Windows 实机和人工作业仍待验收。
