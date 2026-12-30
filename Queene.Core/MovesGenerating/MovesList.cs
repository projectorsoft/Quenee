using Queene.Core.Consts;
using Queene.Core.Models;
using System;

namespace Queene.Core.MovesGenerating
{
    public class MovesList : IList<Move>
	{
		private Move[] _moves;
		private int _count;

        public int Count => _count;

        public MovesList()
		{
			_count = 0;
			_moves = new Move[BoardConsts.MAX_MOVES_NUMBER];

			for (int i = 0; i < BoardConsts.MAX_MOVES_NUMBER; i++)
				_moves[i] = new Move();
		}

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

		public Move[] CopyTo(Move[] buffer, out int count)
		{
			count = _count;
			if (count == 0)
				return buffer;

			if (buffer.Length < count)
				buffer = new Move[count];

			Array.Copy(_moves, buffer, count);
			return buffer;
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
