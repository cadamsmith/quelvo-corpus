using System.Collections.Generic;
using Fenwick.Training.Web.Data;

namespace Fenwick.Training.Web.Services
{
    public interface ITrainingService
    {
        usp_TrainingDashboard_Result GetDashboard();

        IList<usp_ExpiringCertifications_Result> ExpiringCertifications(int withinDays);

        IList<Employee> EmployeesWithoutCourse(int courseId);

        int Enrol(int courseSessionId, int employeeId);
    }
}
