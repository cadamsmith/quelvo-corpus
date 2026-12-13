using System;
using System.Collections.Generic;

namespace Fenwick.Assets.Data.Repositories
{
    public interface IAssetRepository
    {
        IList<Asset> Page(string search, int page, int pageSize, out int total);

        Asset Find(int id);

        IList<Employee> ActiveEmployees();

        void Assign(int assetId, int employeeId, string notes);

        IList<usp_AssetCountByLocation_Result> CountByLocation();

        IList<Asset> DueForMaintenance(int withinDays);

        IList<usp_DepreciationSchedule_Result> Depreciation(DateTime asOf);
    }
}
