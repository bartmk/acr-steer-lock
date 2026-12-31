namespace AcrSteerLock
{
    public class StopState
    {
        public int Angle;       // the hard stop now, full degrees
        public int MaxAngle;    // the largest stop the base takes now
        public int Firmness;    // index into IWheelBase.FirmnessLevels
    }

    /// <summary>
    /// One kind of wheel base. The only part that knows a brand: to support another one, implement this
    /// and add it to <see cref="WheelBases.All"/>. When to write, and restoring, is up to the Controller.
    /// Methods throw, with a message for the user, if the base is gone or its answer doesn't look right.
    /// </summary>
    public interface IWheelBase
    {
        /// <summary>Shown to the user, and the key the original stop is saved under. Don't change it later.</summary>
        string Name { get; }

        /// <summary>Softest first. Empty if the base has no such setting.</summary>
        string[] FirmnessLevels { get; }

        /// <summary>Only looks for the device. Doesn't throw or write.</summary>
        bool IsConnected();

        StopState Read();

        /// <summary>Degrees from the centre. Writes are only made near 0.</summary>
        double WheelDegrees();

        /// <summary>Sets the stop and its firmness and nothing else. Returns when Read() shows the result.</summary>
        void WriteStop(int angle, int firmness);
    }

    public static class WheelBases
    {
        public static readonly IWheelBase[] All = { new SimagicAlphaEvo() };
    }
}
