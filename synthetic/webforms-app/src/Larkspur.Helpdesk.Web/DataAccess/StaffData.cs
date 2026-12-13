using System.Data;

namespace Larkspur.Helpdesk.Web.DataAccess
{
    public static class StaffData
    {
        public static DataRow ByUserName(string userName)
        {
            return Db.Row("SELECT * FROM dbo.Staff WHERE UserName = @UserName AND IsActive = 1", Db.P("@UserName", userName));
        }

        public static void RecordSignIn(int staffId)
        {
            Db.Execute("UPDATE dbo.Staff SET LastSignInOn = GETDATE() WHERE StaffId = @StaffId", Db.P("@StaffId", staffId));
        }
    }
}
