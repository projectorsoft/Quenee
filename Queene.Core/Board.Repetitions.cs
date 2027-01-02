using Queene.Core.Enums;
using System.Collections.Generic;

namespace Queene.Core
{
    public partial class Board
    {
        //keys of the positions before every made move
        private readonly List<ulong> _history = [];
        //positions from before a null move can not be repeated, they are not looked at
        private readonly Stack<int> _barriers = new();

        /// <summary>
        /// How many times the position has been on the board before, see https://www.chessprogramming.org/Repetitions
        /// </summary>
        public int CountRepetitions()
        {
            //a capture or a pawn move can not be taken back, so nothing before it comes again
            var first = _history.Count - BoardContext.HalfMoveNumber;

            if (_barriers.Count > 0 && _barriers.Peek() > first)
                first = _barriers.Peek();

            if (first < 0)
                first = 0;

            var key = RepetitionKey();
            var count = 0;

            //the same side is on turn every second move, and it takes four to come back
            for (var i = _history.Count - 4; i >= first; i -= 2)
                if (_history[i] == key)
                    count++;

            return count;
        }

        internal void CopyHistory(Board source)
        {
            _history.Clear();
            _history.AddRange(source._history);
        }

        //the hash has the en passant square after every double move, but it changes the position
        //only when there is a pawn which can capture there
        private ulong RepetitionKey()
        {
            var context = BoardContext;

            if (context.EnPassantSquare is not { } square)
                return context.Hash;

            var player = context.Player.Current;
            var pawns = context.Pieces[MovesGenerating.BoardContext.Index(player, PieceTypeEnum.Pawn)];
            //the moved pawn stands next to the ones which can take it
            var moved = player == Models.Player.White ? square - 8 : square + 8;
            var file = moved % 8;
            var neighbours = (file > 0 ? 1UL << (moved - 1) : 0) | (file < 7 ? 1UL << (moved + 1) : 0);

            return (pawns & neighbours) != 0 ? context.Hash : context.Hash ^ _zorbistHash.EnPassantKey(player, square);
        }
    }
}
