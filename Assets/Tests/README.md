# Game tests

Automated NUnit and Unity Test Framework tests for the current Ad-Matai game.
The tests exercise the existing game components and saved scenes. No alternate
game implementation or public testing methods were added to the gameplay scripts.

Latest recorded run: **111 passed, 0 failed, 111 total** after correcting the
opening-video reference. See [the validation record](TEST_RESULTS.md).

## Running the tests in Unity

1. Save any open scenes and leave Play Mode.
2. Open **Window > General > Test Runner**.
3. Select **EditMode** and the project's fixtures under **Assembly-CSharp-Editor**.
4. Run the selected fixtures. All project fixtures have the **AdMatai** category.
5. Read the individual assertion and stack trace for any red result.

The runtime fixtures are listed under EditMode too. Their `UnitySetUp` enters
Play Mode, and `UnityTearDown` exits it. Let the runner finish these transitions.
The first run may take longer while Unity imports and compiles the tests.

With the Unity Pipeline CLI already configured for this project, the equivalent
asynchronous run is:

```powershell
unity command test run --mode editor --filter AdMatai --filter_type category --async_tests true --project-path "D:/Unity Projects/Ad-Matai"
unity command test status --project-path "D:/Unity Projects/Ad-Matai"
```

The Pipeline command writes its latest detailed result to
`Temp/pipeline_test_status.json`. This generated report is not a game asset.
The Test Runner can also export results through its own UI.

## Coverage by component

This is a behavioral coverage map, not a measured line-coverage percentage.

| Game component | Test fixture | Main behaviors and edge cases |
| --- | --- | --- |
| `GameProgress` | `GameProgressTests` | New player, completion, repeated completion, reset, unexpected saved values. |
| `RangeSession` | `RangeSessionTests`, `ArrivalTests` | All four modes, zero/negative return coordinates, preserving independent flags. |
| `TargetEvents` | `TargetEventsTests` | Correct event routing, payloads, removed listeners. |
| `ShootingRangeScore` | `ShootingRangeScoreTests`, `RuntimeGameplayTests` | Configured points, multiple hits, zero floor, disabled listener, real target hit. |
| `ShootingRangeTimer` | `ShootingRangeTimerTests`, `RuntimeGameplayTests` | Thirty-second configuration, invalid duration/penalty, stopped countdown, display, immediate penalty expiry, one expiry event, actual final score/goal. |
| `WaveSpawner` | `WaveSpawnerTests`, `RuntimeGameplayTests` | Configuration validation, red completion tracking, spawn bounds/clearance, saturated arena fallback, harmless green cleanup, cleanup at timeout. |
| `Target` | `RuntimeGameplayTests` | Red/green routing, double-click guard, collider disabled immediately, broken sprite, delayed destruction, missing broken sprite. |
| `ShootingRangeTutorial` | `RuntimeGameplayTests` | All three lessons, one green time deduction, requiring both reds, retry after wrong green hit, harmless final cleanup, one completion event, cancellation on disable. |
| `RangeDifficultySettings` | `RoundAndOpeningTests`, `SceneConfigurationTests` | Each mode selects its own Inspector values, duration stays thirty seconds, tutorial bypass, saved difficulty validity. |
| `ShootingRangeStart` | `RuntimeGameplayTests` | Standalone start panel, one-frame input deferral, duplicate start guard, enabling gameplay and HUD. |
| `ShootingRangeEnd` | `RoundAndOpeningTests`, `SceneConfigurationTests` | Below/equal/above goal, actual score text, disabling shooter, wired timer/UI. |
| `ShooterController` | `RuntimeGameplayTests` | Initial idle pose, firing sprite, rapid-shot restart, return to idle. |
| `RangeReturnController` | `RuntimeGameplayTests`, `SceneConfigurationTests` | Completion saved only at the final callback, repeated completion guard, real async return to the base, repeated return click. |
| `PlayerMovement` | `PlayerAndInteractionTests` | Four arrow keys, animation direction, horizontal priority, opposite-key cancellation, idle facing, immediate stop and input disable. |
| `StationInteraction` | `PlayerAndInteractionTests` | No distant interaction, nearby player, locked movement, leaving the trigger, non-player/child colliders, hiding prompt. |
| `CommanderDialogue` | `MenuAndDialogueTests` | Ordered Hebrew lines, RTL flag, movement lock/release, repeated trigger, empty dialogue, extra clicks. |
| `RangeMenuController` | `MenuAndDialogueTests`, `RuntimeGameplayTests` | Mandatory first tutorial, unlocked menu after completion, movement lock/release, missing optional menu, locked difficulties do not load. |
| `ArrivalController` | `ArrivalTests`, `RuntimeGameplayTests` | Remembered/fallback return position, velocity reset, gate and bus state, no replay, upward-turn regression, already-reached waypoint, actual return into the saved map. |
| `OpeningController` | `RoundAndOpeningTests`, `SceneConfigurationTests` | Initial video settings, hidden video display, error/retry behavior, ignoring late errors during transition, Play callback and media references. |
| `ScreenFade` | `CameraAndFadeTests`, `RuntimeGameplayTests` | Initial opacity, exact final values, zero-duration edge case, fading while gameplay time is paused. |
| `BackgroundMusicManager` | `RuntimeGameplayTests`, `SceneConfigurationTests` | One persistent music player, excluding the range, pause/resume, duplicate removal, saved audio reference. |
| `CameraFollow` | `CameraAndFadeTests` | Following, positive/negative map limits, oversized view, missing target. |
| `CameraOrientationSize` | `CameraAndFadeTests` | Camera size calculated from the current Game view's short side and Inspector size. |
| `MinimapLayout` | `CameraAndFadeTests` | Top-right placement, matching margins, 4:3 pixel aspect. |
| `FitBackgroundToCamera` | `CameraAndFadeTests` | Covering both camera axes without stretching, optional centering, preserving depth, missing sprite. |
| `RangeRemoteConfig` | `RoundAndOpeningTests` | Offline defaults and Remote/Cached/Default response bookkeeping without contacting a service. |
| Saved scenes and build configuration | `SceneConfigurationTests` | Scene order, required references, persistent UnityEvent callbacks, target prefabs, tutorial return connection, saved difficulty settings. |

## How the tests stay isolated

- Test code is under `Editor`, so Unity excludes it from Web/Android player builds.
- NUnit and Unity Test Framework are already available in the project.
- Tests create temporary scene objects and destroy them during teardown.
- The open saved scenes, tutorial PlayerPrefs key, and range session values are
  restored after each isolated test. Save scenes before running the suite.
- Player input tests add and remove a test keyboard. Binding overrides apply
  only to the test player. Temporary input-focus settings are restored in teardown;
  the saved controller and input settings asset are not edited.
- Spawn tests use a fixed random seed and restore Unity's previous random state.
- Tests access private Inspector fields through the small `GameTestTools` helper.
  A renamed field produces a clear test failure instead of requiring gameplay
  code to expose implementation details publicly.
- `RuntimeGameTests` and `GameTestTools` belong to the permanent test suite.
  They are not runtime game components and should be committed with the tests.

## Limits and manual checks

These tests do not replace playing the exported build:

- Test intro-video decoding, sound, browser autoplay rules, and the fade into
  the base in the actual Web build. Scene-reference tests do not decode video.
- Test actual touch input, EventSystem raycasting, and screen rotation on the
  target device. The automated target test calls the shared pointer handler;
  the camera calculation test uses the current Game view resolution.
- Check Hebrew text layout, readability, animation quality, audio quality,
  and whether the difficulty feels fair by playing.
- Cloud authentication and the asynchronous Remote Config fetch/error path
  require a service/network integration check. Offline callback tests do not
  establish that the server is configured correctly.
- Play through the complete bus-arrival route and the normal replay button.
  Arrival unit tests check route calculations and return behavior, rather than
  treating the entire opening sequence as a unit test.
- The spawner currently falls back to a random in-bounds position after a
  bounded number of failed attempts. An entirely blocked arena can therefore
  still produce overlaps. The saturation test documents this existing behavior;
  it does not claim a hard non-overlap guarantee.

## Git

Commit this folder, its `.meta` file, and the `.meta` files Unity generates for
the test sources. Keep `Temp`, `Library`, and build output out of Git.
No new package or runtime assembly definition is needed for these tests.
