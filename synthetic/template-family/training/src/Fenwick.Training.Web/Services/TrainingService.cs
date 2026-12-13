using System.Collections.Generic;
using System.Data.Entity.Core.Objects;
using System.Linq;
using Fenwick.Training.Web.Data;

namespace Fenwick.Training.Web.Services
{
    public class TrainingService : ITrainingService
    {
        private readonly TrainingEntities db;

        public TrainingService(TrainingEntities db)
        {
            this.db = db;
        }

        public usp_TrainingDashboard_Result GetDashboard()
        {
            return db.usp_TrainingDashboard().Single();
        }

        public IList<usp_ExpiringCertifications_Result> ExpiringCertifications(int withinDays)
        {
            return db.usp_ExpiringCertifications(withinDays).ToList();
        }

        public IList<Employee> EmployeesWithoutCourse(int courseId)
        {
            var ids = db.usp_EmployeesWithoutCourse(courseId).Where(id => id.HasValue).Select(id => id.Value).ToList();
            return db.Employees.Where(e => ids.Contains(e.EmployeeId)).OrderBy(e => e.FullName).ToList();
        }

        public int Enrol(int courseSessionId, int employeeId)
        {
            var enrollmentId = new ObjectParameter("EnrollmentId", typeof(int));
            db.usp_EnrolEmployee(courseSessionId, employeeId, enrollmentId);
            return (int)enrollmentId.Value;
        }
    }
}
