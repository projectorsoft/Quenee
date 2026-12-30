# Position Evaluation Plan

## Goal

Replace the current material-only/random evaluation with a deterministic score from White's perspective, then convert it to the side-to-move perspective at the search boundary.

## Phase 1: Establish evaluation contracts

- Define the score convention: positive values favor White, negative values favor Black.
- Keep mate scores separate from ordinary positional scores.
- Remove all random values from evaluation and quiescence search.
- Add unit tests for symmetry, material balance, and side-to-move conversion.

## Phase 2: Material and game-state foundation

- Evaluate every non-king piece using the existing piece values.
- Use bitboard population counts or maintained piece counts rather than repeatedly enumerating piece lists in hot paths.
- Add draw and terminal handling at the search layer for checkmate and stalemate.
- Preserve the existing perft behavior; evaluation must not mutate `BoardContext`.

## Phase 3: Piece-square and pawn structure terms

Add tapered midgame/endgame terms for:

- Piece-square tables for pawns, knights, bishops, rooks, queens, and kings.
- Passed pawns, doubled pawns, isolated pawns, and backward pawns.
- Open and semi-open files for rooks and queens.
- Bishop pair and minor-piece mobility.

Each term should have an isolated test position and a bounded weight.

## Phase 4: Mobility, king safety, and threats

- Count pseudo-legal mobility using existing attack tables without generating and making moves.
- Add king shelter, exposed-king, attacked-square, and castling-rights terms.
- Add hanging-piece and defended-piece terms only after tactical correctness is covered.
- Avoid double-counting material or mobility already represented by another term.

## Phase 5: Search integration

- Use one shared evaluator from `SearchEngine` and `QuiescenceSearch`.
- Make quiescence evaluate the stand-pat score, search captures/check evasions, and return the best score rather than a random value.
- Add alpha-beta tests for fail-high, fail-low, checkmate, stalemate, and quiet positions.
- Integrate transposition-table bounds only after score conventions and mate-distance handling are stable.

## Phase 6: Tuning and regression validation

- Add a small fixed suite of labelled positions with expected evaluation direction and score ranges.
- Benchmark evaluator latency and allocations separately from move generation.
- Tune weights using a reproducible position set; do not tune against a single position.
- Run all existing perft tests after every move-generation or board-state change.
- Confirm evaluation is deterministic, symmetric under color reversal, and does not change board hash or FEN.

## Suggested implementation order

1. Introduce immutable evaluation constants and score helpers.
2. Implement deterministic material plus piece-square evaluation.
3. Add evaluator unit tests and remove the random quiescence fallback.
4. Add pawn structure and mobility terms.
5. Add king safety and tactical terms.
6. Add search and transposition-table integration.
7. Benchmark and tune using the fixed validation suite.
