using Queene.Core.Consts;
using Queene.Core.Models;
using System;

namespace Queene.Core.MovesGenerating
{
    public sealed class MovesList
	{
		private Move[] _moves;
		private int _count;

        public int Count => _count;

        /// <summary>
        /// Moves added from a mask are only counted, not written to the buffer
        /// </summary>
        public bool CountOnly { get; set; }

        public MovesList()
		{
			_count = 0;
			_moves = new Move[BoardConsts.MAX_MOVES_NUMBER];
		}

		public Move[] Buffer => _moves;

		public void SetCount(int count) => _count = count;

		public void Add(Move move)
		{
			_moves[_count++] = move;
		}

		public void Clear()
		{
			_count = 0;
		}

		public Move[] Get()
		{
            if (_count == 0)
                return Array.Empty<Move>();

            if (_count == _moves.Length)
                return _moves;

            Span<Move> span = new Span<Move>(_moves);

            return span.Slice(0, _count).ToArray();
		}

        public void CopyTo(Span<Move> destination)
        {
            new ReadOnlySpan<Move>(_moves, 0, _count).CopyTo(destination);
        }

        public void RemoveAtIndex(int index)
        {
			_count--;
        }

        public void SetAtIndex(int index, Move value)
        {
        }

        public Move GetAtIndex(int index)
        {
			return _moves[index];
        }
    }
}
