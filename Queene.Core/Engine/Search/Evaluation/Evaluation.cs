using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using System;
using System.Numerics;

namespace Queene.Core.Engine.Search.Evaluation
{
    public static class Evaluation
    {
        public static readonly int[] SideToMoveMultiplier = [-1, 1];
        public static int Evaluate(BoardContext context)
        {
            var random = new Random();

            var pawnsScore = Pawn.Value * (BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Pawn)]) - BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Pawn)]));
            var rooksScore = Rook.Value * (BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Rook)]) - BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Rook)]));
            var queensScore = Queen.Value * (BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Queen)]) - BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Queen)]));
            var knightsScore = Knight.Value * (BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Knight)]) - BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Knight)]));
            var bishopsScore = Bishop.Value * (BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Bishop)]) - BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Bishop)]));
            var kingScore = King.Value * (BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.King)]) - BitOperations.PopCount(context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.King)]));

            return (pawnsScore + rooksScore + queensScore + knightsScore + bishopsScore) * SideToMoveMultiplier[context.Player.Current];
        }
    }
}
