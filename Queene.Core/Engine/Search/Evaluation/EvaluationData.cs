using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using System;
using System.Numerics;
using QueeneEngine.Engine.Magics;

namespace Queene.Core.Engine.Search.Evaluation
{
    internal readonly ref struct EvaluationData
    {
        public ReadOnlySpan<ulong> AttacksBySquare { get; }
        public byte WhitePawnFiles { get; }
        public byte BlackPawnFiles { get; }
        public int WhiteNonPawnMaterial { get; }
        public int BlackNonPawnMaterial { get; }

        private EvaluationData(
            ReadOnlySpan<ulong> attacksBySquare,
            byte whitePawnFiles,
            byte blackPawnFiles,
            int whiteNonPawnMaterial,
            int blackNonPawnMaterial)
        {
            AttacksBySquare = attacksBySquare;
            WhitePawnFiles = whitePawnFiles;
            BlackPawnFiles = blackPawnFiles;
            WhiteNonPawnMaterial = whiteNonPawnMaterial;
            BlackNonPawnMaterial = blackNonPawnMaterial;
        }

        public byte GetPawnFiles(byte player) => player == Player.White ? WhitePawnFiles : BlackPawnFiles;

        public int GetNonPawnMaterial(byte player) =>
            player == Player.White ? WhiteNonPawnMaterial : BlackNonPawnMaterial;

        public static EvaluationData Create(BoardContext context, Span<ulong> attacksBySquare)
        {
            attacksBySquare.Clear();
            byte whitePawnFiles = 0;
            byte blackPawnFiles = 0;
            var whiteNonPawnMaterial = 0;
            var blackNonPawnMaterial = 0;

            for (byte player = Player.Black; player <= Player.White; player++)
            {
                var pieces = context.Pieces[player];
                for (PieceTypeEnum pieceType = PieceTypeEnum.Knight;
                    pieceType <= PieceTypeEnum.King; pieceType++)
                {
                    if (pieceType == PieceTypeEnum.Pawn)
                        continue;

                    var pieceSquares = pieces[(byte)pieceType];
                    if (pieceType == PieceTypeEnum.Knight || pieceType == PieceTypeEnum.Bishop
                        || pieceType == PieceTypeEnum.Rook || pieceType == PieceTypeEnum.Queen)
                    {
                        var material = BitOperations.PopCount(pieceSquares)
                            * MaterialEvaluation.GetPieceValue(pieceType);
                        if (player == Player.White)
                            whiteNonPawnMaterial += material;
                        else
                            blackNonPawnMaterial += material;
                    }

                    while (pieceSquares != 0)
                    {
                        var square = BitOperations.TrailingZeroCount(pieceSquares);
                        pieceSquares &= pieceSquares - 1;
                        attacksBySquare[square] = GetAttacks(context, pieceType, square);
                    }
                }

                var pawns = pieces[(byte)PieceTypeEnum.Pawn];
                while (pawns != 0)
                {
                    var square = BitOperations.TrailingZeroCount(pawns);
                    pawns &= pawns - 1;
                    attacksBySquare[square] = player == Player.White
                        ? MovesContainer.PawnWhiteCaptures[square]
                        : MovesContainer.PawnBlackCaptures[square];
                    var file = BoardConsts.FILE_FROM_SQUARE[square];
                    if (player == Player.White)
                        whitePawnFiles |= (byte)(1 << file);
                    else
                        blackPawnFiles |= (byte)(1 << file);
                }
            }

            return new EvaluationData(attacksBySquare, whitePawnFiles, blackPawnFiles,
                whiteNonPawnMaterial, blackNonPawnMaterial);
        }

        private static ulong GetAttacks(BoardContext context, PieceTypeEnum pieceType, int square)
        {
            return pieceType switch
            {
                PieceTypeEnum.Knight => MovesContainer.KnightMoves[square],
                PieceTypeEnum.Bishop => Slider.GetAttacks(context.OccupiedSquares,
                    MovesContainer.BishopMagics[square]),
                PieceTypeEnum.Rook => Slider.GetAttacks(context.OccupiedSquares,
                    MovesContainer.RookMagics[square]),
                PieceTypeEnum.Queen => Slider.GetAttacks(context.OccupiedSquares,
                        MovesContainer.BishopMagics[square])
                    | Slider.GetAttacks(context.OccupiedSquares,
                        MovesContainer.RookMagics[square]),
                PieceTypeEnum.King => MovesContainer.KingMoves[square],
                _ => 0UL
            };
        }
    }
}
