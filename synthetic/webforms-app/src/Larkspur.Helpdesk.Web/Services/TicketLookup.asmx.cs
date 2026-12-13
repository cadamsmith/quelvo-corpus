using System.Data;
using System.Linq;
using System.Web.Script.Services;
using System.Web.Services;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web.Services
{
    /// <summary>Called from page script through the proxy the ScriptManager generates.</summary>
    [WebService(Namespace = "http://larkspur.example/helpdesk/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [ScriptService]
    public class TicketLookup : WebService
    {
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string[] SearchSubjects(string prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix) || prefix.Trim().Length < 2)
            {
                return new string[0];
            }

            return TicketData.SubjectsStartingWith(prefix.Trim(), 8)
                .Rows.Cast<DataRow>()
                .Select(r => (string)r["Subject"])
                .Distinct()
                .ToArray();
        }
    }
}
