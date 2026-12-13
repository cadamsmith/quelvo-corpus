using log4net;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace eShopLegacyWebForms
{
    // Was Contact.aspx. Legacy had no route for it, so it answers only at /Contact.aspx (see the @page directive).
    public class Contact : PageModel
    {
        private static readonly ILog _log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public void OnGet()
        {
            _log.Info("Now loading... /Contact.aspx");
        }
    }
}
