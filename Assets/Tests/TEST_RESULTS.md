# Validation record

Run date: **2026-12-01**  
Editor: **Unity 6000.3.25f1**  
Framework: **Unity Test Framework 1.6.0**  
Selection: **EditMode / AdMatai category**, including fixtures that enter Play Mode.

| Result | Test cases |
| --- | ---: |
| Total | 111 |
| Passed | 111 |
| Failed | 0 |
| Skipped / inconclusive | 0 |

These numbers come from an actual complete Test Runner execution, including
parameterized cases. They are a snapshot of the project state on the run date,
not a claim that future changes will pass automatically.

The complete rerun took **71.26 seconds**.

## Opening-video issue resolved

**`SceneConfigurationTests.Opening_VideoClipReferenceCanBeLoadedInEditor`**

The previous run found that IntroVideo's clip reference in
`Assets/Scenes/Opening.unity` pointed at `Assets/StreamingAssets/intro.mp4`.
Unity imports that location as a `DefaultAsset`, leaving `VideoPlayer.clip` null
in the Editor. The user corrected the scene reference to the imported clip at
`Assets/Videos/Cartoon Soldier Bus Scene Animation.mp4` before this rerun.

The same test now passes without changing or disabling any assertion.
The separate Web URL file under StreamingAssets remains in place.

## What passed

- Scoring, timer penalties and expiry, difficulty configuration, result UI.
- Four-way movement and animation parameters using a simulated keyboard.
- Station interaction, Hebrew dialogue, tutorial locks and unlocked menus.
- All guided tutorial lessons, retrying a failed mixed wave, and one completion.
- Target double-hit protection, shattering, green cleanup and timeout cleanup.
- Returning through the real scene loader to the saved base position.
- Music pause/resume and duplicate prevention, muzzle flash and paused-time fades.
- Camera bounds, background fitting, minimap layout and all scene wiring checks,
  including the corrected opening-video reference.

See [README.md](README.md) for the full component map, rerun instructions and
manual checks that this suite does not cover.

## Scope check

SHA-256 hashes of all **26 files under Assets/Scripts** matched the hashes taken
before adding this suite. Tests and documentation were added without changing
the gameplay scripts. This rerun also left the gameplay scripts unchanged and
restored the user's open saved scene outside Play Mode.

The detailed Pipeline JSON and a copy of Unity's NUnit XML are kept locally in
`Temp` as verification output. Regenerate/export results after subsequent runs;
the test source files and this readable record are the files intended for Git.
