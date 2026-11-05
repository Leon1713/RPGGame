/// <summary>
/// Anything that can be "solved" (frozen tile, lit brazier, defeated enemy group...).
/// PuzzleGate and LevelExit read these to decide when to open.
/// </summary>
public interface IPuzzleCondition
{
    bool IsSolved { get; }
}
