using System;
using System.Web.UI.WebControls;
using Larkspur.Helpdesk.Web.Code;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web.Admin
{
    /// <summary>Leads only: Web.config denies everyone else access to the Admin folder.</summary>
    public partial class Categories : HelpdeskPage
    {
        protected void btnAdd_Click(object sender, EventArgs e)
        {
            if (!IsValid)
            {
                return;
            }

            dsCategories.InsertParameters["Name"].DefaultValue = txtNewName.Text.Trim();
            dsCategories.Insert();
            txtNewName.Text = string.Empty;
            gvCategories.DataBind();
        }

        protected void dsCategories_Changed(object sender, SqlDataSourceStatusEventArgs e)
        {
            if (e.Exception != null)
            {
                ShowMessage("The category could not be saved: " + e.Exception.Message, true);
                e.ExceptionHandled = true;
                return;
            }

            // Other pages cache the category list.
            LookupData.Forget();
            ShowMessage("Saved.");
        }
    }
}
