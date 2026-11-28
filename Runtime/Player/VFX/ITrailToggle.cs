namespace Velum.Player.VFX
{
    public interface ITrailToggle
    {
        bool Active { get; set; }

        void ClearTrail();

        void ConfigureGap(float gapDistance, float referenceSpeed);
    }
}
