namespace Marlowe.Fleet.Web.Models
{
    public class VehicleInput
    {
        public int VehicleId { get; set; }
        public int DepotId { get; set; }
        public string FleetNumber { get; set; }
        public string Registration { get; set; }
        public string Make { get; set; }
        public string Model { get; set; }
        public string VehicleType { get; set; }
        public int YearBuilt { get; set; }
        public int OdometerKm { get; set; }
        public string AcquiredOn { get; set; }
        public string Notes { get; set; }
    }
}
