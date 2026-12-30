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

            var pawnsScore = Pawn.Value * (BitOperations.PopCount(context.Pieces[Player.White][(byte)PieceTypeEnum.Pawn]) - BitOperations.PopCount(context.Pieces[Player.Black][(byte)PieceTypeEnum.Pawn]));
            var rooksScore = Rook.Value * (BitOperations.PopCount(context.Pieces[Player.White][(byte)PieceTypeEnum.Rook]) - BitOperations.PopCount(context.Pieces[Player.Black][(byte)PieceTypeEnum.Rook]));
            var queensScore = Queen.Value * (BitOperations.PopCount(context.Pieces[Player.White][(byte)PieceTypeEnum.Queen]) - BitOperations.PopCount(context.Pieces[Player.Black][(byte)PieceTypeEnum.Queen]));
            var knightsScore = Knight.Value * (BitOperations.PopCount(context.Pieces[Player.White][(byte)PieceTypeEnum.Knight]) - BitOperations.PopCount(context.Pieces[Player.Black][(byte)PieceTypeEnum.Knight]));
            var bishopsScore = Bishop.Value * (BitOperations.PopCount(context.Pieces[Player.White][(byte)PieceTypeEnum.Bishop]) - BitOperations.PopCount(context.Pieces[Player.Black][(byte)PieceTypeEnum.Bishop]));
            var kingScore = King.Value * (BitOperations.PopCount(context.Pieces[Player.White][(byte)PieceTypeEnum.King]) - BitOperations.PopCount(context.Pieces[Player.Black][(byte)PieceTypeEnum.King]));

            return (pawnsScore + rooksScore + queensScore + knightsScore + bishopsScore) * SideToMoveMultiplier[context.Player.Current];
        }
    }
}
