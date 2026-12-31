using Queene.Core.Models;

namespace Queene.Core.Engine.Search
{
    /// <summary>
    /// Quiet moves which caused a cut off, two for every ply. A move which refutes one line
    /// often refutes its sister lines too, see https://www.chessprogramming.org/Killer_Heuristic
    /// Not thread safe.
    /// </summary>
    public sealed class KillerMoves
    {
        private readonly (Move First, Move Second)[] _moves;

        /// <param name="plies">Number of plies to keep moves for</param>
        public KillerMoves(int plies)
        {
            _moves = new (Move, Move)[plies];
        }

        /// <returns>The newest move first, null moves when there are none</returns>
        public (Move First, Move Second) Get(int ply) => _moves[ply];

        public void Add(int ply, Move move)
        {
            var (first, _) = _moves[ply];

            //both slots have to hold different moves
            if (first != move)
                _moves[ply] = (move, first);
        }
    }
}
