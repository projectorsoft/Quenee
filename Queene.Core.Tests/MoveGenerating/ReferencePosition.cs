using System;
using System.Collections.Generic;
using System.Linq;

namespace Queene.Core.Tests.MoveGenerating
{
    /// <summary>
    /// Slow and simple move generator used to verify the engine. It intentionally shares no code with it:
    /// no bitboards, no magics, no pin or check masks. A move is legal when the king is not attacked after it.
    /// Moves are written as "e2e4", "e7e8=q", "e5d6 ep" or "e1g1 castle".
    /// </summary>
    public class ReferencePosition
    {
        public record ReferenceMove(string Name, char Piece, int From, int To, bool IsCapture, char? Promotion = null, bool IsEnPassant = false, bool IsCastle = false);

        private static readonly (int, int)[] Straight = [(1, 0), (-1, 0), (0, 1), (0, -1)];
        private static readonly (int, int)[] Diagonal = [(1, 1), (1, -1), (-1, 1), (-1, -1)];
        private static readonly (int, int)[] Around = [.. Straight, .. Diagonal];
        private static readonly (int, int)[] Jumps = [(1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2)];

        //index is rank * 8 + file, a1 = 0. Upper case is white, '.' is empty
        private char[] _board;
        private bool _whiteToMove;
        private string _castling;
        private int _enPassant = -1;

        public static ReferencePosition FromFen(string fen)
        {
            var fields = fen.Split(' ');
            var position = new ReferencePosition
            {
                _board = Enumerable.Repeat('.', 64).ToArray(),
                _whiteToMove = fields[1] == "w",
                _castling = fields[2],
                _enPassant = fields[3] == "-" ? -1 : Index(fields[3].ToLowerInvariant())
            };

            var ranks = fields[0].Split('/');
            for (int i = 0; i < 8; i++)
            {
                int file = 0;
                foreach (var symbol in ranks[i])
                {
                    if (char.IsDigit(symbol))
                        file += symbol - '0';
                    else
                        position._board[(7 - i) * 8 + file++] = symbol;
                }
            }

            return position;
        }

        public IEnumerable<ReferenceMove> LegalMoves()
        {
            return PseudoLegalMoves().Where(m => !Apply(m).IsKingAttacked(_whiteToMove));
        }

        public ReferencePosition Apply(ReferenceMove move)
        {
            var next = new ReferencePosition
            {
                _board = (char[])_board.Clone(),
                _whiteToMove = !_whiteToMove,
                _castling = _castling
            };

            var piece = _board[move.From];
            next._board[move.From] = '.';
            next._board[move.To] = move.Promotion is char p ? (_whiteToMove ? char.ToUpperInvariant(p) : p) : piece;

            if (move.IsEnPassant)
                next._board[move.To + (_whiteToMove ? -8 : 8)] = '.';

            if (move.IsCastle)
            {
                var rank = move.From / 8 * 8;
                var kingSide = move.To % 8 == 6;
                next._board[rank + (kingSide ? 5 : 3)] = next._board[rank + (kingSide ? 7 : 0)];
                next._board[rank + (kingSide ? 7 : 0)] = '.';
            }

            if (char.ToLowerInvariant(piece) == 'p' && Math.Abs(move.To - move.From) == 16)
                next._enPassant = (move.From + move.To) / 2;

            //a right is lost once the king or the rook leaves its square or the rook is captured
            foreach (var (right, king, rook) in new[] { ('K', 4, 7), ('Q', 4, 0), ('k', 60, 63), ('q', 60, 56) })
            {
                if (move.From == king || move.From == rook || move.To == rook)
                    next._castling = next._castling.Replace(right.ToString(), string.Empty);
            }

            return next;
        }

        private IEnumerable<ReferenceMove> PseudoLegalMoves()
        {
            for (int from = 0; from < 64; from++)
            {
                var piece = _board[from];
                if (piece == '.' || char.IsUpper(piece) != _whiteToMove)
                    continue;

                var type = char.ToLowerInvariant(piece);

                if (type == 'p')
                {
                    foreach (var move in PawnMoves(from))
                        yield return move;

                    continue;
                }

                var (directions, sliding) = type switch
                {
                    'n' => (Jumps, false),
                    'k' => (Around, false),
                    'b' => (Diagonal, true),
                    'r' => (Straight, true),
                    _ => (Around, true)
                };

                foreach (var to in Reach(from, directions, sliding))
                {
                    if (_board[to] == '.' || char.IsUpper(_board[to]) != _whiteToMove)
                        yield return new ReferenceMove(Name(from) + Name(to), type, from, to, _board[to] != '.');
                }

                if (type == 'k')
                {
                    foreach (var move in CastleMoves(from))
                        yield return move;
                }
            }
        }

        private IEnumerable<ReferenceMove> PawnMoves(int from)
        {
            var step = _whiteToMove ? 1 : -1;
            var targets = new List<(int To, bool IsCapture, bool IsEnPassant)>();

            var forward = Offset(from, 0, step);
            if (_board[forward] == '.')
            {
                targets.Add((forward, false, false));

                if (from / 8 == (_whiteToMove ? 1 : 6) && _board[forward + step * 8] == '.')
                    targets.Add((forward + step * 8, false, false));
            }

            foreach (var side in new[] { -1, 1 })
            {
                var to = Offset(from, side, step);
                if (to < 0)
                    continue;

                if (_board[to] != '.' && char.IsUpper(_board[to]) != _whiteToMove)
                    targets.Add((to, true, false));
                else if (to == _enPassant)
                    targets.Add((to, true, true));
            }

            foreach (var (to, isCapture, isEnPassant) in targets)
            {
                var name = Name(from) + Name(to);

                if (to / 8 == 0 || to / 8 == 7)
                {
                    foreach (var promotion in "nbrq")
                        yield return new ReferenceMove($"{name}={promotion}", 'p', from, to, isCapture, promotion);
                }
                else
                    yield return new ReferenceMove(isEnPassant ? name + " ep" : name, 'p', from, to, isCapture, IsEnPassant: isEnPassant);
            }
        }

        private IEnumerable<ReferenceMove> CastleMoves(int from)
        {
            var rank = _whiteToMove ? 0 : 56;
            if (from != rank + 4 || IsAttacked(from, !_whiteToMove))
                yield break;

            var rook = _whiteToMove ? 'R' : 'r';

            //right, rook file, files which must be empty, files the king passes
            foreach (var (right, rookFile, empty, path) in new[]
            {
                (_whiteToMove ? 'K' : 'k', 7, new[] { 5, 6 }, new[] { 5, 6 }),
                (_whiteToMove ? 'Q' : 'q', 0, new[] { 1, 2, 3 }, new[] { 2, 3 })
            })
            {
                if (_castling.Contains(right)
                    && _board[rank + rookFile] == rook
                    && empty.All(f => _board[rank + f] == '.')
                    && !path.Any(f => IsAttacked(rank + f, !_whiteToMove)))
                {
                    var to = rank + (rookFile == 7 ? 6 : 2);
                    yield return new ReferenceMove($"{Name(from)}{Name(to)} castle", 'k', from, to, false, IsCastle: true);
                }
            }
        }

        private bool IsKingAttacked(bool whiteKing)
        {
            return IsAttacked(Array.IndexOf(_board, whiteKing ? 'K' : 'k'), !whiteKing);
        }

        private bool IsAttacked(int square, bool byWhite)
        {
            bool Has(int at, string types) =>
                _board[at] != '.' && char.IsUpper(_board[at]) == byWhite && types.Contains(char.ToLowerInvariant(_board[at]));

            //a pawn attacks the square when it stands one rank behind it
            var pawnRank = byWhite ? -1 : 1;

            return new[] { -1, 1 }.Select(side => Offset(square, side, pawnRank)).Any(at => at >= 0 && Has(at, "p"))
                || Reach(square, Jumps, false).Any(at => Has(at, "n"))
                || Reach(square, Around, false).Any(at => Has(at, "k"))
                || Reach(square, Straight, true).Any(at => Has(at, "rq"))
                || Reach(square, Diagonal, true).Any(at => Has(at, "bq"));
        }

        private IEnumerable<int> Reach(int from, (int, int)[] directions, bool sliding)
        {
            foreach (var (file, rank) in directions)
            {
                var to = Offset(from, file, rank);

                while (to >= 0)
                {
                    yield return to;

                    if (!sliding || _board[to] != '.')
                        break;

                    to = Offset(to, file, rank);
                }
            }
        }

        private static int Offset(int square, int files, int ranks)
        {
            var file = square % 8 + files;
            var rank = square / 8 + ranks;

            return file is >= 0 and < 8 && rank is >= 0 and < 8 ? rank * 8 + file : -1;
        }

        private static int Index(string name) => (name[1] - '1') * 8 + (name[0] - 'a');

        private static string Name(int square) => $"{(char)('a' + square % 8)}{square / 8 + 1}";
    }
}
