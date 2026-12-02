# Architecture note

Short technical note for engineers reading the code. It describes what the code does; the original design note that some Turkish docs and code comments cite by section number (§) is not part of this repository. Paths are relative to the repository root. Results discussed elsewhere are simulated and are not real player data.

## 1. Assemblies and dependency direction

```
SweetSpot.View   -> SweetSpot.Core
SweetSpot.Sim    -> SweetSpot.Core
SweetSpot.Cohort -> SweetSpot.Core
SweetSpot.Core   -> (nothing)
```

| Assembly | Folder | `noEngineReferences` |
|---|---|---|
| `SweetSpot.Core` | `Assets/SweetSpot/Core` | true |
| `SweetSpot.Sim` | `Assets/SweetSpot/Sim` | true |
| `SweetSpot.Cohort` | `Assets/SweetSpot/Cohort` | true |
| `SweetSpot.View` | `Assets/SweetSpot/View` | false (UI Toolkit) |
| `SweetSpot.Sim.Editor` | `Assets/SweetSpot/Editor/Sim` | editor only; `SimCli` batch entry (references Core, Sim) |
| `SweetSpot.ViewEditor` | `Assets/SweetSpot/View/Editor` | editor only; scene builder (references Core, View) |
| `SweetSpot.<X>.Tests` | `Assets/SweetSpot/Tests/<X>` | editor only, EditMode; X is Core, Sim, Cohort, Levels or View |

Sim and Cohort do not reference each other: `Cohort` reads the Sim output as a CSV (`RecordTable`), so the CSV schema in `docs/results/records.csv` is the contract between them. `Core/AssemblyInfo.cs` exposes `internal` members to Sim, Sim.Editor and the test assemblies through `InternalsVisibleTo` (for example `GameSession.GrantMoves`, which skips the offer flow and exists for the simulation's raw records).

Namespace equals folder. A namespace part must not equal a type or Unity namespace name (CS0118), so there is no `Board`, `Input`, `Motion` or `UI` namespace; `View/Layout/` holds only UXML and USS.

## 2. Core

`Assets/SweetSpot/Core/` folders: `Model` (`GridPos`, `Piece`, `Board`, `BoardSnapshot`), `Pieces` (`PieceDefinition`, `IPieceBehavior`, `PieceRegistry`, `DefaultPieces`, `Behaviors/`), `Boosters` (`IBoosterRecipe`, `BoosterRecipeRegistry`, `MatchGroup`, `Recipes/`), `Rules` (`MatchFinder`, `GravityResolver`, `MoveValidator`, `Shuffler`), `Rng` (`CounterRng`, `RefillQueue`), `Goals`, `Levels` (`LevelDefinition`, `LevelTextParser`), `Session` (`GameSession`, `CascadeResolver`, `InitialBoardBuilder`), `Events` (`BoardEvent`, `BoardReplay`), `Rescue`.

**Determinism.** No `float` in game logic; no `System.Random`, `DateTime`, `Guid`; no logic that depends on `Dictionary` or `HashSet` ordering; no mutable static state. `CounterRng` is a stateless counter-based SplitMix64: `Hash(seed, stream, a, b)` with streams `Refill`, `Initial`, `Shuffle`, `Bot`, so consuming one stream never moves another. All formatting and parsing is `InvariantCulture`; comparisons are `Ordinal`.

**Data-driven pieces, boosters and goals.**
- A piece is data (`PieceDefinition`: `Id`, `Glyph`, `BehaviorKey`, `ColorId`, `MaxHp`, `FallsWithGravity`, `Swappable`) plus a shared stateless strategy (`IPieceBehavior`) looked up by `BehaviorKey` in `PieceRegistry`. The board stores the type number assigned at registration, not the id. Registries are passed to `GameSession` by constructor; there is no static registry, so a test assembly can register its own pieces.
- A booster is produced by an `IBoosterRecipe` (`Priority`, `TryCreate(in MatchGroup, out BoosterSpawn)`) held in `BoosterRecipeRegistry`; recipes are tried by priority, the first match wins. Default recipe: `Line4RocketRecipe`. `MatchFinder`, `Board` and `GameSession` do not change when a recipe is added; `Tests/Core/Extension/ExtensionProofTests.cs` demonstrates this with a two-hit crate and an L/T-five bomb registered from the test assembly only.
- **Limits of the extension model.** The `MatchGroup` shape set is fixed (`MatchShape.Line`, `MatchShape.LOrT`); a booster needing a new shape (for example a 2x2 square) requires a `MatchFinder` change. A new goal type is not data-only either: `GoalProgressView` maps goals to the `GoalKind` enum (`CollectColor`, `ClearBlocker`) and throws for an unmapped goal type, so a new goal needs a `GoalKind` mapping.
- Levels are plain text (`Assets/SweetSpot/Levels/*.level.txt`), parsed by `LevelTextParser`; letters resolve through the `Glyph` field of the registry. Format: [docs/level-format.md](level-format.md).

## 3. Session flow: out of moves, rescue, paid continue

`GameSession` (constructor: `level, seed, pieces, recipes, policy, signals`, or the 8-parameter form with `AttemptHistory` and an optional `IRefillSource`) resolves a move completely and synchronously. `TrySwap(a, b)` returns a `MoveResult` (`Accepted`, ordered `Events`, `After`). States: `Playing`, `OutOfMoves`, `Won`, `Lost`.

After each resolved move (`GameSession.Conclude`):
1. Goals complete: `Won`; the policy is not called.
2. No valid move on the board: deterministic reshuffle (`Shuffle` stream, `ShuffleEvent`).
3. Moves left: `Playing`.
4. Otherwise `OutOfMoves`. If no rescue has been asked in this attempt (`RescueLimits.MaxRescuesPerAttempt = 1`), `IRescuePolicy.Decide` is called. A contract-violating offer (empty `Reason`, or `ExtraMoves` inconsistent with `Kind`) is normalised to a `Decline` that names the violation (no exception). `ExtraMoves` is clamped to `RescueLimits.MaxExtraMoves`. A real offer waits for `RespondToRescue(accept)`: accepted adds the moves and returns to `Playing`; declined falls through to step 5.
5. Paid continue: if it has not been taken in this attempt and the level's `continue` is above 0, a `ContinueOffer` waits for `RespondToContinue(accept)`; otherwise `Lost`.

Consequences: at most one rescue and one paid continue per attempt; a paid continue is offered after a rescue as well; **no policy can remove the paid continue** (it is a fixed step of the session, outside `IRescuePolicy`); only level data (`continue: 0`) turns it off. The total extra moves are bounded by `E_max = RescueLimits.MaxExtraMoves + N` with N the level's `continue` value. If an exception is thrown mid-move the session marks itself faulted (`IsFaulted`) and rejects further calls.

`IRescuePolicy` and its context, as in `Assets/SweetSpot/Core/Rescue/` (doc comments omitted):

```csharp
public interface IRescuePolicy
{
    string Name { get; }

    RescueOffer Decide(in RescueContext context);
}

public readonly struct RescueContext
{
    public readonly string LevelId;
    public readonly int TotalMoves, MovesLeft;
    public readonly int TotalGoalUnits;
    public readonly int RemainingGoalUnits;
    public readonly int AttemptIndex;
    public readonly int ConsecutiveLossesOnLevel, ConsecutiveLossesOverall;
    public readonly int RescuesGrantedThisAttempt;
    public readonly int FreeRescuesInWindow;
    public readonly int PaidContinuesOnLevel;
    public readonly int FrustrationScore;
}
```

The context carries only what the player can also see (no board, no seed, no RNG, no clock), so a policy is a pure function of the context. Reference policies: `NoRescuePolicy`, `FixedExtraMovesPolicy` (naive baseline), `FrustrationGatedPolicy`, `RewardedAdRescuePolicy`, and `AdaptiveRescuePolicy` (a near-miss rule: a free offer for a frustrated player who has not paid on this level, a rewarded-ad offer otherwise; rule and rationale in [docs/adaptive-policy.md](adaptive-policy.md)). Constants (all assumptions) are in `RescueLimits`.

## 4. Events and replay

`MoveResult.Events` is the ordered list of `BoardEvent` subtypes (swap, match, damage, destroy, booster created and activated, fall, spawn, shuffle, goal progress, rescue offered, continue offered, extra moves granted, session ended; `Core/Events/BoardEvent.cs`). The contract: applying the events in order to the starting snapshot yields the core's final board. `BoardReplay.Apply(Board, IEnumerable<BoardEvent>)` is the reference implementation, and the session tests (`Tests/Core/Session/SessionContractTests.cs`, `GameSessionTests.cs`) check the equality; `Tests/Core/Events/BoardReplayTests.cs` tests each event type. The view plays the event list; `GameSession.MoveResolved` publishes each result. The core never animates and never waits.

## 5. Open Refill

`RefillQueue` implements `IRefillSource` with one counter per column. The k-th refill piece of column c is `colors[Hash(seed, Refill, c, k) mod colorCount]`: a function of (seed, c, k) only. The player's moves decide how many pieces of a column have been consumed, never which piece comes next. `Peek(column, offset)` returns upcoming pieces without advancing the counter; the view shows `level.Preview` of them above each column (`preview: 0` turns the mechanic off, which is the control condition in the simulation). Tests: `KthPieceOfColumn_DoesNotDependOnConsumptionOrder` (`Tests/Core/Rng/RngTests.cs`) and `ThePreview_IsHonest_TheNextSpawnsAreExactlyWhatWasShown` (`Tests/Core/Session/OpenFillTests.cs`). The initial board uses a separate stream (`Initial`) and has no ready match and at least one valid move.

## 6. Sim: the information boundary

`SweetSpot.Sim` runs bots headlessly (`HeadlessRunner`, `ExperimentConfig`) and writes policy-free raw records: the bot plays without rescue, and when moves run out the session is cloned and the same bot continues for up to `E_max` extra moves, recording the remaining goal units for each count (`remainingByExtra`) and the minimum extra moves needed to win. Bots do not read `MovesLeft` when choosing a move, so "rescue then continue" and "one combined grant" produce the same game.

`GreedyBot` evaluates moves on clones. A clone made from the real session would let the bot read future refill pieces, so clones are built by `MaskedOracle.CloneMasked`: the refill source of the clone knows only what `GetPreview` shows; anything beyond is a registered "unknown" piece that matches nothing. The boundary is kept by code review and tests, including a twin-queue test (`Tests/Sim/Bots/TwinQueueTests.cs`), not by the type system (`IBot` receives the whole `GameSession`). Known modelling cost, recorded in `docs/results/hypothesis.md`: beyond the preview the bot is pessimistic, and its effect was not measured.

Outputs: `records.csv` (schema fixed in `tools/run-sim.ps1`) and `summary.md`, with Wilson intervals (`WilsonInterval`). The same configuration run twice gives byte-identical output, also under `tr-TR`.

## 7. Cohort model

`SweetSpot.Cohort` reads `records.csv` (`RecordTable`) and simulates a cohort of players over days. For each attempt, a record is drawn by seed from the records of that level and skill profile. On a loss, `PolicyReplay` calls the real `IRescuePolicy` implementation (there is no copy of policy logic in Cohort), applies assumed acceptance probabilities for the rescue and the paid continue, then decides whether the player leaves. The leave rule is the model's formula (section 10.2 of the original design note):

`P(ayrıl) = min(1, (q0 + δ·üstÜsteKayıp)·(1 − g·[telafi alındı]))`

(P(leave) = min(1, (q0 + delta x consecutive losses) x (1 - g x [rescue taken])).) A player makes `A` attempts per day; a daily natural leave `lambda` also applies. In the code this is `CohortModel` (the `leave` computation). Every parameter lives in `Assets/SweetSpot/Cohort/CohortParams.cs` and is an assumption: a sweep range, not an estimate. Revenue is a relative unit (paid continue = 1). Cohort probabilities are `double`; randomness comes only from `CounterRng` through keyed streams (`CohortRng`: seed, player, attempt, purpose), so runs repeat from their seeds and all policies share the same random numbers (paired design). `SensitivitySweep` runs the heat map and single-axis sweeps; `BreakpointFinder` finds sign changes by linear interpolation; `CohortReportWriter` writes the report and CSVs; `SatisfactionMetrics` computes the proxies. Pre-registered rules: `docs/results/hypothesis-cohort.md`.

## 8. View

`SweetSpot.View` plays the event list with UI Toolkit (`View/Layout/Main.uxml`, `Theme.uss`; `BoardView/BoardPresenter`, `BeatPlanner` and `BeatSequencer` turn events into animation beats; `Hud/` holds the HUD, the home and settings pages, the tutorial and the rescue sheet; `InputHandling/` holds pointer and keyboard input).

- **Layout: the board is the focus.** On a portrait screen the logo sits at the top and the group [chips, preview strip, board] is centred in the remaining height; the board takes the column width. On a landscape window (width at least 1.2 x height, `GameController.ApplyOrientation`) the chips move into a column left of the board (`.screen--wide`) and the board fills the height. The HUD grows with the board's cell size in two steps (`.hud-l`, `.hud-xl`, with hysteresis). While playing, a flat translucent veil (`.veil`, one colour per theme) dims the background image; it fades in on "Oyna" on a spring (instantly with reduced motion) and is absent on the home screen and in settings.
- **Font.** All text uses Fredoka (SIL OFL 1.1; `View/Fonts`, `THIRD_PARTY_NOTICES.md`), set once on `.screen` and inherited. Fredoka was chosen because its rounded letterforms match the sweet-shop art and the rounded logo lettering without imitating it, and it stays readable at small sizes; body text is the Medium instance and bold text the real SemiBold instance of the variable font, loaded by FreeType named-instance index (`FontAssetBuilder`). Fredoka lacks ğ Ğ ş Ş İ; these are composed in the SDF atlas from the font's own glyphs (union of distance fields), and the atlas is static (`FontTests` checks every UI character).
- **Text on plates.** The flat inner area of each plate (measured from the PNG by the slicer, `ui-metrics.json` `inner*`) is not centred in the image (the bottom rim is thicker), so button and chip padding is computed from it in one place (`UiPlates.FitContent`); `PlateTextFitTests` checks the centre offset is at most 2 px and that every label fits.
- **Tutorial.** It runs on a practice copy of the level: step 1 waits until the player swaps the two ringed tiles (other swaps bounce back with a short hint and cost nothing), the real match and fall play, and the next steps describe that move's real result (`TutorialLesson`: goal progress, how many fallen tiles had been shown in the strip, verified against the preview recorded before the move, moves left). Afterwards the interrupted game resumes or the level starts fresh. "Oyna" resumes a game in progress (button text "Devam et") instead of restarting it.

- **Motion comes from a spring model, not durations.** `Springs/Spring.cs` is a single-axis spring stepper in plain C# (`m*x'' = -k*(x - target) - c*v`, RK4 with sub-steps of at most 1/240 s) that settles by an energy threshold. No duration and no easing curve is chosen by hand; parameters come from mass, frequency and damping ratio (`SpringParams.FromFeel`) named by words in `Springs/FeelWords.cs` (for example the fall spring is described as "heavy but quick").
- **Grabbing mid-flight.** Giving a spring a new target keeps its position and velocity; while a move is still playing, a new touch speeds up the remaining events and tiles keep their velocity toward their final cells.
- **Reduced motion.** An in-game switch in the settings page (`MotionSettings.ReducedMotion`, persisted): springs become critically damped, position and scale changes become instant, only opacity transitions remain (the play veil is set instantly too). The operating system's setting is not read (a way to read it from Unity could not be verified).
- **Keyboard.** Arrow keys move the board cursor, Enter or Space selects and swaps; Esc first cancels a selection, otherwise it opens the settings page (closes it when open, skips the tutorial when open); Tab reaches the switches and buttons of the front page only.
- The rescue sheet shows the core's `Reason` text, then the free offer, the paid continue (with an explicit price, a placeholder) and "leave", at equal size, with no countdown. The free button differs only by its mint-green fill; the paid continue and "leave" use the same plate (`ButtonEqualityTests`).
- Tile skins sit behind `ITileSkin`. The default skin (`SpriteTileSkin`) maps the eight `DefaultPieces` ids and the view-only `hole` id to sprites loaded from `Assets/SweetSpot/View/Resources/Art/Tiles` (a damaged box shows the cracked sprite); an unknown id or a missing sprite falls back to `PlaceholderTileSkin` (flat-colour tile with a shape glyph). The sprites, board frame, background, UI plates and logo are cut from the images in `art-source/` by `ArtSlicer` (`Assets/SweetSpot/View/Editor/ArtSlicer.cs`; notes in `art-source/README.md`). Plates are 9-slice backgrounds in `Theme.uss`; their slice edges come from `ui-metrics.json` and a test checks that they match.

Manual checks that tests cannot cover (real keyboard and pointer, motion feel) are in `Assets/SweetSpot/Tests/View/MANUAL_CHECKLIST.txt`; they have not been run on real devices.

## 9. Test strategy

- EditMode tests, Unity Test Framework 1.6.0, one test assembly per layer (`Assets/SweetSpot/Tests/<X>/SweetSpot.<X>.Tests.asmdef`).
- **Per-assembly gate.** Each `Tests/<X>/MIN_TESTS.txt` holds the minimum number of passing tests for that assembly. `tools/run-tests.ps1` reads the result XML per assembly and passes only if the root `failed` is 0 and every assembly with a `MIN_TESTS.txt` appears in the XML with `total > 0`, `failed == 0` and `passed >= MIN_TESTS`. An assembly that silently produces zero tests (wrong asmdef, test framework not enabled) cannot be hidden by the surplus of another.
- **`[Explicit]` tests** are excluded from `passed` and run only when selected by name: the full-scale cohort runs (`CohortMvpFixtureRunTests`, `CohortOfficialRunTests`), and the capture tests (`ScreenshotTests`, `CaptureTests`; need graphics).
- **Mutation checks.** A passing test is not evidence by itself: a fix is reverted and the test must turn red. The project's rule is at least 3 hand-made mutants per work package; per-package outcomes were recorded in the merge commit messages of the original development history, which this repository does not include.
- **Determinism and culture tests.** Golden values for RNG, board digests and replays; the same output under `tr-TR` (and `de-DE` for the cohort outputs); byte-identical CSV on repeated runs; source hygiene tests (`Tests/Sim/Hygiene`, `Tests/Cohort/SourceHygieneTests.cs`).
- Counts of the last full run are in the README (Reproduce section).
