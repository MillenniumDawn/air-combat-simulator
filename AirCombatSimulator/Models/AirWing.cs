namespace AirCombatSimulator.Models
{
    public class AirWing
    {
        public AirWing() : this(new Plane(), 0)
        {
        }

        public AirWing(Plane plane, int count)
        {
            Plane = plane;
            Count = count;
        }

        public Plane Plane { get; set; }
        public int Count { get; set; }
    }
}
