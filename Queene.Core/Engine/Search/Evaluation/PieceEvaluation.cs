using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using QueeneEngine.Engine.Magics;
using System;
using System.Numerics;

namespace Queene.Core.Engine.Search.Evaluation
{
    /// <summary>
    /// Rules for every piece from https://www.chessprogramming.org/Evaluation_of_Pieces
    /// Values marked "page" come from that page or the pages it links, the other ones are a choice of this engine.
    /// All scores are centipawns in favour of the given side.
    /// Bit 0 of a bitboard is h1: file index 0 is the h file, white pawns move towards higher squares.
    /// </summary>
    public static class PieceEvaluation
    {
        private const int BlockedCentralPawn = -15;

        private const int KnightPerPawn = 3; //knights lose value as pawns disappear, counted from five pawns
        private const int Outpost = 10; //page
        private const int OutpostDefendedTwice = 16; //page
        private const int TrappedKnight = -100;
        private const int BlockedCPawn = -10;
        private const int DefendedByPawn = 5;
        private const int UndefendedMinor = -5;

        private const int BishopPair = 50; //page: half a pawn
        private const int TrappedBishopOnSeventh = -150; //page
        private const int TrappedBishopOnSixth = -50; //page
        private const int BadBishopPawn = -3;
        private const int Fianchetto = 10;

        private const int RookPerPawn = 3; //rooks gain value as pawns disappear, counted from five pawns
        private const int RookOpenFile = 20; //page
        private const int RookSemiOpenFile = 10; //page: half of the open file
        private const int RookOnSeventh = 20;
        private const int RookBehindPassedPawn = 15; //Tarrasch rule
        private const int TrappedRook = -40; //page
        private const int RookOnQueenFile = 5;
        private const int ConnectedRooks = 5;

        private const int QueenLeftEarly = -5; //for every minor piece which has not moved yet
        private const int QueenTropism = 2; //for every square closer to the enemy king

        private const int ShieldPawn = 10;
        private const int DistantShieldPawn = 5;
        private const int CastlingRight = 10;
        private const int KingAwayFromPawns = -20;

        private const int KnightMobility = 4;
        private const int BishopMobility = 4;
        private const int RookMobility = 2;

        //page: weights of attacked squares next to the king, and percent of them by number of attackers
        private const int MinorAttack = 20;
        private const int RookAttack = 40;
        private const int QueenAttack = 80;
        private static readonly int[] AttackersPercent = [0, 0, 50, 75, 88, 94, 97, 99];

        private const ulong FileH = 0x0101010101010101;
        private const ulong FileA = FileH << 7;
        private const ulong DarkSquares = 0x55AA55AA55AA55AA;

        /// <summary>
        /// Bitboards of one side, computed once for all rules
        /// </summary>
        public readonly struct Side
        {
            public Side(BoardContext context, int player)
            {
                Context = context;
                Player = player;
                Pawns = Pieces(context, player, PieceTypeEnum.Pawn);
                EnemyPawns = Pieces(context, player ^ 1, PieceTypeEnum.Pawn);
                PawnAttacks = PawnStructure.Attacks(Pawns, player);
                EnemyPawnAttacks = PawnStructure.Attacks(EnemyPawns, player ^ 1);
            }

            public BoardContext Context { get; }
            public int Player { get; }
            public ulong Pawns { get; }
            public ulong EnemyPawns { get; }
            public ulong PawnAttacks { get; }
            public ulong EnemyPawnAttacks { get; }

            public ulong Own(PieceTypeEnum pieceType) => Pieces(Context, Player, pieceType);
            public ulong Enemy(PieceTypeEnum pieceType) => Pieces(Context, Player ^ 1, pieceType);
            public bool IsWhite => Player == Models.Player.White;

            /// <summary>
            /// Square as this side sees it, ranks counted from its own first one
            /// </summary>
            public int Relative(int square) => IsWhite ? square : square ^ 56;

            /// <summary>
            /// Bitboard of a square given as this side sees it, for example "c3"
            /// </summary>
            public ulong At(string name) => 1UL << Relative((name[1] - '1') * 8 + ('h' - name[0]));
        }

        /// <returns>Score of white minus score of black</returns>
        public static int Evaluate(BoardContext context, bool isEndGame) =>
            EvaluateSide(new Side(context, Player.White), isEndGame) - EvaluateSide(new Side(context, Player.Black), isEndGame);

        private static int EvaluateSide(in Side side, bool isEndGame)
        {
            var defended = DefendedSquares(side);

            var score = Pawns(side)
                + Knights(side, defended)
                + Bishops(side, defended)
                + Rooks(side)
                + King(side, isEndGame)
                + Mobility(side);

            //a queen near the kings matters only while there are enough pieces to attack with
            if (!isEndGame)
                score += Queens(side) + KingAttack(side);

            return score;
        }

        public static int Pawns(in Side side)
        {
            var home = side.At("d2") | side.At("e2");
            var inFront = side.IsWhite ? (side.Pawns & home) << 8 : (side.Pawns & home) >> 8;

            return BlockedCentralPawn * BitOperations.PopCount(inFront & side.Context.OccupiedSquares);
        }

        public static int Knights(in Side side, ulong defended)
        {
            var score = 0;
            var pawnCount = BitOperations.PopCount(side.Pawns);

            for (var knights = side.Own(PieceTypeEnum.Knight); knights != 0; knights &= knights - 1)
            {
                var square = BitOperations.TrailingZeroCount(knights);
                var knight = 1UL << square;

                score += KnightPerPawn * (pawnCount - 5);

                if ((side.PawnAttacks & knight) != 0)
                {
                    score += DefendedByPawn;

                    if (IsOutpost(side, square))
                        score += IsDefendedByTwoPawns(side, square) ? OutpostDefendedTwice : Outpost;
                }

                if ((defended & knight) == 0)
                    score += UndefendedMinor;

                if (IsTrappedKnight(side, knight))
                    score += TrappedKnight;

                //in closed openings the knight should not stand in the way of the c pawn
                if (knight == side.At("c3") && (side.Pawns & side.At("c2")) != 0 && (side.Pawns & side.At("d4")) != 0
                    && (side.Pawns & side.At("e4")) == 0)
                    score += BlockedCPawn;
            }

            return score;
        }

        public static int Bishops(in Side side, ulong defended)
        {
            var bishops = side.Own(PieceTypeEnum.Bishop);
            var score = 0;

            //two bishops which move on squares of both colours
            if ((bishops & DarkSquares) != 0 && (bishops & ~DarkSquares) != 0)
                score += BishopPair;

            for (var left = bishops; left != 0; left &= left - 1)
            {
                var bishop = left & (0 - left);
                var sameColor = (bishop & DarkSquares) != 0 ? DarkSquares : ~DarkSquares;

                score += BadBishopPawn * BitOperations.PopCount(side.Pawns & sameColor);
                score += TrappedBishopPenalty(side, bishop);

                if ((bishop == side.At("g2") && (side.Pawns & side.At("g3")) != 0)
                    || (bishop == side.At("b2") && (side.Pawns & side.At("b3")) != 0))
                    score += Fianchetto;

                if ((defended & bishop) == 0)
                    score += UndefendedMinor;
            }

            return score;
        }

        public static int Rooks(in Side side)
        {
            var rooks = side.Own(PieceTypeEnum.Rook);
            var pawnCount = BitOperations.PopCount(side.Pawns);
            var score = 0;

            for (var left = rooks; left != 0; left &= left - 1)
            {
                var square = BitOperations.TrailingZeroCount(left);
                var rook = 1UL << square;
                var file = FileH << (square % 8);
                var relative = side.Relative(square);

                score += RookPerPawn * (5 - pawnCount);

                if ((side.Pawns & file) == 0)
                    score += (side.EnemyPawns & file) == 0 ? RookOpenFile : RookSemiOpenFile;

                //it matters when there is something to attack there
                if (relative / 8 == 6)
                {
                    var seventh = 0xFFUL << (square - square % 8);
                    var eighth = side.IsWhite ? seventh << 8 : seventh >> 8;

                    if ((side.EnemyPawns & seventh) != 0 || (side.Enemy(PieceTypeEnum.King) & eighth) != 0)
                        score += RookOnSeventh;
                }

                if (IsBehindPassedPawn(side, square, file))
                    score += RookBehindPassedPawn;

                if ((side.Enemy(PieceTypeEnum.Queen) & file) != 0)
                    score += RookOnQueenFile;

                if ((Slider.GetAttacks(side.Context.OccupiedSquares, MovesContainer.RookMagics[square]) & rooks & ~rook) != 0)
                    score += ConnectedRooks;
            }

            return score + TrappedRookPenalty(side);
        }

        public static int Queens(in Side side)
        {
            var score = 0;
            var enemyKing = BitOperations.TrailingZeroCount(side.Enemy(PieceTypeEnum.King));
            var home = side.At("b1") | side.At("g1") | side.At("c1") | side.At("f1");
            var undeveloped = BitOperations.PopCount(home & (side.Own(PieceTypeEnum.Knight) | side.Own(PieceTypeEnum.Bishop)));

            for (var queens = side.Own(PieceTypeEnum.Queen); queens != 0; queens &= queens - 1)
            {
                var square = BitOperations.TrailingZeroCount(queens);
                var distance = Math.Max(Math.Abs(square / 8 - enemyKing / 8), Math.Abs(square % 8 - enemyKing % 8));

                score += QueenTropism * (7 - distance);

                if (1UL << square != side.At("d1"))
                    score += QueenLeftEarly * undeveloped;
            }

            return score;
        }

        /// <summary>
        /// Safety in the middle game, position among the pawns in the end game.
        /// Centralization of the king comes from its end game piece-square table.
        /// </summary>
        public static int King(in Side side, bool isEndGame)
        {
            var king = side.Own(PieceTypeEnum.King);
            var square = BitOperations.TrailingZeroCount(king);

            if (isEndGame)
            {
                var queenSide = FileA | FileA >> 1 | FileA >> 2 | FileA >> 3;
                var wing = (king & queenSide) != 0 ? queenSide : ~queenSide;
                var pawns = side.Pawns | side.EnemyPawns;

                return pawns != 0 && (pawns & wing) == 0 ? KingAwayFromPawns : 0;
            }

            var score = 0;

            if (side.Context.CanCastleKingSide(side.Player))
                score += CastlingRight;

            if (side.Context.CanCastleQueenSide(side.Player))
                score += CastlingRight;

            //pawns in front of a king which has not left its first two ranks
            if (side.Relative(square) / 8 <= 1)
            {
                var row = king | ((king << 1) & ~FileH) | ((king >> 1) & ~FileA);
                var near = side.IsWhite ? row << 8 : row >> 8;
                var far = side.IsWhite ? near << 8 : near >> 8;

                score += ShieldPawn * BitOperations.PopCount(side.Pawns & near)
                    + DistantShieldPawn * BitOperations.PopCount(side.Pawns & far);
            }

            return score;
        }

        /// <summary>
        /// Attack of this side on the squares around the enemy king
        /// </summary>
        public static int KingAttack(in Side side)
        {
            var enemyKing = side.Enemy(PieceTypeEnum.King);
            var square = BitOperations.TrailingZeroCount(enemyKing);
            var around = MovesContainer.KingMoves[square] | enemyKing;
            //and the next rank towards the attacker
            var zone = around | (side.IsWhite ? around >> 8 : around << 8);
            var occupied = side.Context.OccupiedSquares;
            int attackers = 0, value = 0;

            for (var type = PieceTypeEnum.Knight; type <= PieceTypeEnum.Queen; type++)
                for (var pieces = side.Own(type); pieces != 0; pieces &= pieces - 1)
                {
                    var attacked = BitOperations.PopCount(AttacksOf(type, BitOperations.TrailingZeroCount(pieces), occupied) & zone);

                    if (attacked == 0)
                        continue;

                    attackers++;
                    value += attacked * (type == PieceTypeEnum.Queen ? QueenAttack
                        : type == PieceTypeEnum.Rook ? RookAttack : MinorAttack);
                }

            return value * AttackersPercent[Math.Min(attackers, AttackersPercent.Length - 1)] / 100;
        }

        /// <summary>
        /// Squares which pieces can move to, without those of own pieces and those attacked by enemy pawns.
        /// Counted from an average number, so it is negative for passive pieces.
        /// </summary>
        public static int Mobility(in Side side)
        {
            var occupied = side.Context.OccupiedSquares;
            var free = ~(side.Context.Pieces[BoardContext.Index(side.Player, PieceTypeEnum.All)] | side.EnemyPawnAttacks);
            var score = 0;

            for (var pieces = side.Own(PieceTypeEnum.Knight); pieces != 0; pieces &= pieces - 1)
                score += KnightMobility * (BitOperations.PopCount(MovesContainer.KnightMoves[BitOperations.TrailingZeroCount(pieces)] & free) - 4);

            for (var pieces = side.Own(PieceTypeEnum.Bishop); pieces != 0; pieces &= pieces - 1)
                score += BishopMobility * (BitOperations.PopCount(AttacksOf(PieceTypeEnum.Bishop, BitOperations.TrailingZeroCount(pieces), occupied) & free) - 6);

            for (var pieces = side.Own(PieceTypeEnum.Rook); pieces != 0; pieces &= pieces - 1)
                score += RookMobility * (BitOperations.PopCount(AttacksOf(PieceTypeEnum.Rook, BitOperations.TrailingZeroCount(pieces), occupied) & free) - 7);

            return score;
        }

        public static ulong DefendedSquares(in Side side)
        {
            var occupied = side.Context.OccupiedSquares;
            var defended = side.PawnAttacks
                | MovesContainer.KingMoves[BitOperations.TrailingZeroCount(side.Own(PieceTypeEnum.King))];

            for (var type = PieceTypeEnum.Knight; type <= PieceTypeEnum.Queen; type++)
                for (var pieces = side.Own(type); pieces != 0; pieces &= pieces - 1)
                    defended |= AttacksOf(type, BitOperations.TrailingZeroCount(pieces), occupied);

            return defended;
        }

        private static ulong AttacksOf(PieceTypeEnum type, int square, ulong occupied) => type switch
        {
            PieceTypeEnum.Knight => MovesContainer.KnightMoves[square],
            PieceTypeEnum.Bishop => Slider.GetAttacks(occupied, MovesContainer.BishopMagics[square]),
            PieceTypeEnum.Rook => Slider.GetAttacks(occupied, MovesContainer.RookMagics[square]),
            _ => Slider.GetAttacks(occupied, MovesContainer.BishopMagics[square])
                | Slider.GetAttacks(occupied, MovesContainer.RookMagics[square])
        };

        private static ulong Pieces(BoardContext context, int player, PieceTypeEnum pieceType) =>
            context.Pieces[BoardContext.Index(player, pieceType)];

        //all squares of the ranks ahead of the square
        private static ulong Ahead(in Side side, int square)
        {
            var rank = square / 8;

            if (side.IsWhite)
                return rank == 7 ? 0 : ulong.MaxValue << (8 * (rank + 1));

            return (1UL << (8 * rank)) - 1;
        }

        private static ulong AdjacentFiles(int square)
        {
            var file = FileH << (square % 8);

            return ((file << 1) & ~FileH) | ((file >> 1) & ~FileA);
        }

        //a central square in the enemy half which no enemy pawn can attack any more
        private static bool IsOutpost(in Side side, int square)
        {
            var file = square % 8;
            var rank = side.Relative(square) / 8;

            return file is >= 2 and <= 5 && rank is >= 3 and <= 5
                && (side.EnemyPawns & AdjacentFiles(square) & Ahead(side, square)) == 0;
        }

        private static bool IsDefendedByTwoPawns(in Side side, int square)
        {
            var behind = side.IsWhite ? square - 8 : square + 8;

            return BitOperations.PopCount(side.Pawns & AdjacentFiles(behind) & (0xFFUL << (behind - behind % 8))) == 2;
        }

        //behind an own passed pawn, or behind an enemy one, seen from the direction the pawn moves
        private static bool IsBehindPassedPawn(in Side side, int rookSquare, ulong file)
        {
            var enemy = new Side(side.Context, side.Player ^ 1);
            var own = PawnStructure.PassedPawns(side.Pawns, side.EnemyPawns, side.Player) & Ahead(side, rookSquare);
            var other = PawnStructure.PassedPawns(side.EnemyPawns, side.Pawns, enemy.Player) & Ahead(enemy, rookSquare);

            return ((own | other) & file) != 0;
        }

        //a knight in the corner of the enemy side, whose ways out are covered by pawns
        private static bool IsTrappedKnight(in Side side, ulong knight)
        {
            var own = side;
            bool Enemy(string name) => (own.EnemyPawns & own.At(name)) != 0;

            return (knight == side.At("a8") && (Enemy("a7") || Enemy("c7")))
                || (knight == side.At("h8") && (Enemy("h7") || Enemy("f7")))
                || (knight == side.At("a7") && Enemy("b7") && (Enemy("a6") || Enemy("c6")))
                || (knight == side.At("h7") && Enemy("g7") && (Enemy("h6") || Enemy("f6")));
        }

        private static int TrappedBishopPenalty(in Side side, ulong bishop)
        {
            var own = side;
            bool Enemy(string name) => (own.EnemyPawns & own.At(name)) != 0;

            if ((bishop == side.At("h7") && Enemy("g6") && Enemy("f7")) || (bishop == side.At("a7") && Enemy("b6") && Enemy("c7")))
                return TrappedBishopOnSeventh;

            if ((bishop == side.At("h6") && Enemy("g5") && Enemy("f6")) || (bishop == side.At("a6") && Enemy("b5") && Enemy("c6")))
                return TrappedBishopOnSixth;

            return 0;
        }

        //a king which can not castle any more shuts its own rook in the corner
        private static int TrappedRookPenalty(in Side side)
        {
            var king = side.Own(PieceTypeEnum.King);
            var rooks = side.Own(PieceTypeEnum.Rook);

            var kingSide = (king & (side.At("f1") | side.At("g1"))) != 0
                && (rooks & (side.At("g1") | side.At("h1") | side.At("g2") | side.At("h2"))) != 0;
            var queenSide = (king & (side.At("b1") | side.At("c1"))) != 0
                && (rooks & (side.At("a1") | side.At("b1") | side.At("a2") | side.At("b2"))) != 0;

            return kingSide || queenSide ? TrappedRook : 0;
        }
    }
}
