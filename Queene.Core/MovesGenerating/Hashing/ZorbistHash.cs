using Queene.Core.Enums;
using System.Numerics;
using QueeneEngine.Common;
using System;

namespace Queene.Core.MovesGenerating.Hashing
{
    public class ZorbistHash
    {
        public ulong[][][] Pieces { get; private set; } = []; //[player][pieceType][square]
        public ulong[][] EnPassante { get; private set; } = []; //[player][square]
        public ulong[] Player { get; private set; } = [];
        public ulong[] KingSideCastle { get; private set; } = [];
        public ulong[] QueenSideCastle { get; private set; } = [];
        public ulong[] CastlingKeys { get; private set; } = []; //[castling rights mask]

        private readonly Random _rnd = new();

        public ZorbistHash()
        {
            Init();
        }

        public void Init()
        {
            Pieces = new ulong[2][][];

            for (PlayerEnum player = PlayerEnum.Black; player <= PlayerEnum.White; player++)
            {
                Pieces[(byte)player] = new ulong[6][];
                for (PieceTypeEnum piece = PieceTypeEnum.Knight; piece <= PieceTypeEnum.King; piece++)
                {
                    Pieces[(byte)player][(byte)piece] = new ulong[64];

                    for (int square = 0; square < 64; square++)
                        Pieces[(byte)player][(byte)piece][square] = _rnd.NextULong();
                }
            }

            KingSideCastle = new ulong[2];
            KingSideCastle[0] = _rnd.NextULong();
            KingSideCastle[1] = _rnd.NextULong();

            QueenSideCastle = new ulong[2];
            QueenSideCastle[0] = _rnd.NextULong();
            QueenSideCastle[1] = _rnd.NextULong();

            CastlingKeys = new ulong[16];

            for (int rights = 0; rights < CastlingKeys.Length; rights++)
                for (int player = 0; player < 2; player++)
                {
                    if ((rights & BoardContext.KingSideRight(player)) != 0)
                        CastlingKeys[rights] ^= KingSideCastle[player];

                    if ((rights & BoardContext.QueenSideRight(player)) != 0)
                        CastlingKeys[rights] ^= QueenSideCastle[player];
                }

            EnPassante = new ulong[2][];

            for (PlayerEnum player = PlayerEnum.Black; player <= PlayerEnum.White; player++)
            {
                EnPassante[(byte)player] = new ulong[8];
                for (int i = 0; i < 8; i++)
                    EnPassante[(byte)player][i] = _rnd.NextULong();
            }

            Player = new ulong[2];

            for (PlayerEnum player = PlayerEnum.Black; player <= PlayerEnum.White; player++)
                Player[(byte)player] = _rnd.NextULong();
        }

        public ulong CreateHash(BoardContext context)
        {
            ulong hash = 0;

            hash ^= Player[context.Player.Current];

            for (PlayerEnum player = PlayerEnum.Black; player <= PlayerEnum.White; player++)
            {
                for (PieceTypeEnum piece = PieceTypeEnum.Knight; piece <= PieceTypeEnum.King; piece++)
                    for (ulong mask = context.Pieces[BoardContext.Index((int)player, (PieceTypeEnum)(byte)piece)]; mask != 0; mask &= mask - 1)
                        hash ^= Pieces[(byte)player][(byte)piece][BitOperations.TrailingZeroCount(mask)];

            }

            hash ^= CastlingKey(context);

            if (context.EnPassantSquare.HasValue)
                hash ^= EnPassantKey(context.Player.Current, context.EnPassantSquare.Value);

            return hash;
        }

        /// <summary>
        /// Key of the en passant square
        /// </summary>
        /// <param name="sideToMove">Player who can capture en passant</param>
        /// <param name="square">En passant square</param>
        public ulong EnPassantKey(byte sideToMove, byte square)
        {
            return EnPassante[sideToMove][square & 7];
        }

        /// <summary>
        /// Combined key of all castling rights which are still available
        /// </summary>
        public ulong CastlingKey(BoardContext context) => CastlingKeys[context.CastlingRights];
    }
}
