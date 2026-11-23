public interface IScrubbable
{
    /// <summary>Called while the mouse is held and moving over the object. distance is meters of travel.</summary>
    void Scrub(float distance);
}
