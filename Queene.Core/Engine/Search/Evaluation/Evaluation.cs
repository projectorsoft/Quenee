using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using System;

namespace Queene.Core.Engine.Search.Evaluation
{
    public static class Evaluation
    {
        public static readonly int[] SideToMoveMultiplier = [-1, 1];

        private const int MaxGamePhase = 24;
        private static readonly int[] PhaseValues = [1, 1, 2, 4, 0, 0];

        public static int Evaluate(BoardContext context)
        {
            var phase = Math.Min(MaxGamePhase, context.GamePhase);
            var score = (context.OpeningEvaluation * phase
                + context.EndgameEvaluation * (MaxGamePhase - phase)) / MaxGamePhase;
            Span<ulong> attacksBySquare = stackalloc ulong[64];
            var evaluationData = EvaluationData.Create(context, attacksBySquare);
            score += MaterialEvaluation.EvaluateBishopPair(context);
            score += MobilityEvaluation.Evaluate(context, evaluationData, phase);
            score += ConnectivityEvaluation.Evaluate(context, evaluationData);
            score += KingSafetyEvaluation.Evaluate(context, evaluationData, phase);
            score += PieceSquareEvaluation.EvaluateRookBonuses(context, evaluationData, phase);
            score += DevelopmentEvaluation.Evaluate(context, phase);

            return score * SideToMoveMultiplier[context.Player.Current];
        }

        public static void Initialize(BoardContext context)
        {
            context.OpeningEvaluation = 0;
            context.EndgameEvaluation = 0;
            context.GamePhase = 0;

            for (byte player = Player.Black; player <= Player.White; player++)
            {
                for (PieceTypeEnum pieceType = PieceTypeEnum.Knight; pieceType <= PieceTypeEnum.King; pieceType++)
                {
                    var pieces = context.PieceTypeList[player][(byte)pieceType];
                    for (int i = 0; i < pieces.Count(); i++)
                        AddPiece(context, player, pieceType, pieces.GetAtIndex(i));
                }
            }

            RecalculatePawnStructure(context);
        }

        public static void RecalculatePawnStructure(BoardContext context)
        {
            context.OpeningEvaluation -= context.OpeningPawnStructureEvaluation;
            context.EndgameEvaluation -= context.EndgamePawnStructureEvaluation;

            context.OpeningPawnStructureEvaluation = PawnStructureEvaluation.Evaluate(context, false);
            context.EndgamePawnStructureEvaluation = PawnStructureEvaluation.Evaluate(context, true);

            context.OpeningEvaluation += context.OpeningPawnStructureEvaluation;
            context.EndgameEvaluation += context.EndgamePawnStructureEvaluation;
        }

        public static int EvaluatePawnStructure(BoardContext context, bool endgame)
        {
            return PawnStructureEvaluation.Evaluate(context, endgame);
        }

        public static void ApplyMove(BoardContext context, ExtendedMove move, bool undo)
        {
            var player = context.Player.Current;
            var opponent = context.Player.Oponnent;
            var direction = undo ? 1 : -1;

            ApplyPiece(context, player, move.PieceType, move.From, direction);
            ApplyPiece(context, player, move.MoveType == MoveTypeEnum.Promotion ? move.PromotedTo.Value : move.PieceType, move.To, -direction);

            if (move.Captured.HasValue)
                ApplyPiece(context, opponent, move.Captured.Value, move.CaptureSquare.Value, direction);

            if (move.MoveType == MoveTypeEnum.Castle)
            {
                var rookFrom = move.IsCastleKingSideMove ? Rook.KingSideSourceSquare[player] : Rook.QueenSideSourceSquare[player];
                var rookTo = move.IsCastleKingSideMove ? Rook.KingSideDestinationSquare[player] : Rook.QueenSideDestinationSquare[player];
                ApplyPiece(context, player, PieceTypeEnum.Rook, rookFrom, direction);
                ApplyPiece(context, player, PieceTypeEnum.Rook, rookTo, -direction);
            }
        }

        private static void AddPiece(BoardContext context, byte player, PieceTypeEnum pieceType, byte square)
        {
            var sign = player == Player.White ? 1 : -1;
            context.OpeningEvaluation += sign * (GetMaterialValue(pieceType) + GetPieceSquareValue(player, pieceType, square, false));
            context.EndgameEvaluation += sign * (GetMaterialValue(pieceType) + GetPieceSquareValue(player, pieceType, square, true));
            context.GamePhase += PhaseValues[(byte)pieceType];
        }

        private static void ApplyPiece(BoardContext context, byte player, PieceTypeEnum pieceType, byte square, int direction)
        {
            var sign = (player == Player.White ? 1 : -1) * direction;
            context.OpeningEvaluation += sign * (GetMaterialValue(pieceType) + GetPieceSquareValue(player, pieceType, square, false));
            context.EndgameEvaluation += sign * (GetMaterialValue(pieceType) + GetPieceSquareValue(player, pieceType, square, true));
            context.GamePhase += direction * PhaseValues[(byte)pieceType];
        }

        private static int GetMaterialValue(PieceTypeEnum pieceType)
        {
            return MaterialEvaluation.GetPieceValue(pieceType);
        }

        private static int GetPieceSquareValue(byte player, PieceTypeEnum pieceType, byte square, bool endgame)
        {
            return PieceSquareEvaluation.GetValue(player, pieceType, square, endgame);
        }
    }
}
