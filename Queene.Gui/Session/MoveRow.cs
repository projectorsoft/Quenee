namespace Queene.Gui.Session
{
    /// <summary>
    /// One line of the move list, a move which was not made is empty
    /// </summary>
    public readonly record struct MoveRow(int Number, string White, string Black);
}
