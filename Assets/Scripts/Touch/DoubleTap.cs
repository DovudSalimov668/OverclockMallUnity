using UnityEngine;

namespace OverclockMall
{
    /// <summary>Tells whether the same thing was tapped twice, one shortly after the other.</summary>
    public class DoubleTap
    {
        const float Longest = 0.45f; // seconds between the two taps

        object last;
        float at = -1;

        public bool IsSecond(object thing)
        {
            // Unscaled, because the time stands still behind some windows.
            bool isSecond = thing != null && thing == last && Time.unscaledTime - at < Longest;
            (last, at) = (isSecond ? null : thing, Time.unscaledTime); // a third tap starts again
            return isSecond;
        }
    }
}
