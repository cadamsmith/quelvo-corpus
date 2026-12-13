using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace Fenwick.Assets.Data.Repositories
{
    public class AssetRepository : IAssetRepository
    {
        private readonly AssetsEntities db;

        public AssetRepository(AssetsEntities db)
        {
            this.db = db;
        }

        public IList<Asset> Page(string search, int page, int pageSize, out int total)
        {
            var query = db.Assets.Include(a => a.Category).Include(a => a.Location).Where(a => a.Status != "Disposed");
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(a => a.AssetTag.Contains(search) || a.Description.Contains(search) || a.SerialNumber.Contains(search));
            }
            total = query.Count();
            return query.OrderBy(a => a.AssetTag).Skip((page - 1) * pageSize).Take(pageSize).ToList();
        }

        public Asset Find(int id)
        {
            return db.Assets
                .Include(a => a.Category)
                .Include(a => a.Location)
                .Include(a => a.Supplier)
                .Include(a => a.Assignments.Select(x => x.Employee))
                .SingleOrDefault(a => a.AssetId == id);
        }

        public IList<Employee> ActiveEmployees()
        {
            return db.Employees.Where(e => e.IsActive).OrderBy(e => e.FullName).ToList();
        }

        public void Assign(int assetId, int employeeId, string notes)
        {
            var open = db.Assignments.Where(x => x.AssetId == assetId && x.ReturnedOn == null).ToList();
            foreach (var assignment in open)
            {
                assignment.ReturnedOn = DateTime.Now;
            }
            db.Assignments.Add(new Assignment { AssetId = assetId, EmployeeId = employeeId, AssignedOn = DateTime.Now, Notes = notes });
            db.SaveChanges();
        }

        public IList<usp_AssetCountByLocation_Result> CountByLocation()
        {
            return db.usp_AssetCountByLocation().ToList();
        }

        public IList<Asset> DueForMaintenance(int withinDays)
        {
            return db.usp_AssetsDueForMaintenance(withinDays).ToList();
        }

        public IList<usp_DepreciationSchedule_Result> Depreciation(DateTime asOf)
        {
            return db.usp_DepreciationSchedule(asOf).ToList();
        }
    }
}
