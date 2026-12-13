namespace Marlowe.Fleet.Web.Models
{
    /// <summary>What the work order dialog posts.</summary>
    public class WorkOrderInput
    {
        public int WorkOrderId { get; set; }
        public int VehicleId { get; set; }
        public int? TechnicianId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Priority { get; set; }
        public string DueOn { get; set; }
        public int? OdometerKm { get; set; }
        public decimal LabourHours { get; set; }
    }
}
