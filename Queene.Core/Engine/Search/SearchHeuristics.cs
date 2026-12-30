using Queene.Core.Models;
using Queene.Core.MovesGenerating;

namespace Queene.Core.Engine.Search
{
    public sealed class SearchHeuristics
    {
        private const int MaximumHistoryScore = 16_384;
        private readonly Move[,] _killerMoves = new Move[SearchEngine.MaxDepth + 1, 2];
        private readonly int[,,] _historyScores = new int[2, 6, 64];

        public Move GetKillerMove(int ply, int index)
        {
            if ((uint)ply >= _killerMoves.GetLength(0) || (uint)index >= 2)
                return default;

            return _killerMoves[ply, index];
        }

        public int GetHistoryScore(Move move, BoardContext context)
        {
            var player = context.Player.Current;
            var piece = context.GetPieceType(move.GetFromSquare(), player);
            return _historyScores[player, (byte)piece, move.GetToSquare()];
        }

        public void RecordQuietCutoff(Move move, BoardContext context, int ply, int depth)
        {
            if (!MoveOrdering.IsQuiet(move, context))
                return;

            if ((uint)ply < _killerMoves.GetLength(0) && _killerMoves[ply, 0] != move)
            {
                _killerMoves[ply, 1] = _killerMoves[ply, 0];
                _killerMoves[ply, 0] = move;
            }

            var boundedDepth = System.Math.Clamp(depth, 1, SearchEngine.MaxDepth);
            AdjustHistory(move, context, boundedDepth * boundedDepth);
        }

        public void RecordQuietFailure(Move move, BoardContext context, int depth)
        {
            if (MoveOrdering.IsQuiet(move, context))
            {
                var boundedDepth = System.Math.Clamp(depth, 1, SearchEngine.MaxDepth);
                AdjustHistory(move, context, -(boundedDepth * boundedDepth));
            }
        }

        public bool IsKillerMove(Move move, int ply)
        {
            return (uint)ply < _killerMoves.GetLength(0)
                && (_killerMoves[ply, 0] == move || _killerMoves[ply, 1] == move);
        }

        private void AdjustHistory(Move move, BoardContext context, int bonus)
        {
            var player = context.Player.Current;
            var piece = context.GetPieceType(move.GetFromSquare(), player);
            var destination = move.GetToSquare();
            var current = _historyScores[player, (byte)piece, destination];
            var adjustment = bonus - current * System.Math.Abs(bonus) / MaximumHistoryScore;
            _historyScores[player, (byte)piece, destination] =
                System.Math.Clamp(current + adjustment, -MaximumHistoryScore, MaximumHistoryScore);
        }
    }
}
