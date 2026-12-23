namespace OverclockMall
{
    /// <summary>
    /// A metal skeleton with red eyes. It searches the shop, and when it sees you it runs after you
    /// and punches. You can outrun it, but it remembers you longer than the other robots.
    /// </summary>
    public class Terminator : Robot
    {
        const float PunchSeconds = 0.7f;

        protected override float MemoryFactor => 2.5f;

        protected override void Attack()
        {
            base.Attack();
            var look = GetComponentInChildren<RobotLook>();
            if (look != null) look.Play("Punch", PunchSeconds);
        }
    }
}
