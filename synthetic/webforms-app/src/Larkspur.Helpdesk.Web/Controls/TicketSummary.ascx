<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="TicketSummary.ascx.cs" Inherits="Larkspur.Helpdesk.Web.Controls.TicketSummary" %>
<ul class="summary">
    <li><asp:HyperLink ID="lnkNew" runat="server" NavigateUrl="~/Tickets/Browse.aspx?status=New" /></li>
    <li><asp:HyperLink ID="lnkUnassigned" runat="server" NavigateUrl="~/Tickets/Browse.aspx?assignee=0" /></li>
    <li><asp:HyperLink ID="lnkMine" runat="server" NavigateUrl="~/Tickets/Browse.aspx?assignee=me" /></li>
    <li><asp:HyperLink ID="lnkOverdue" runat="server" NavigateUrl="~/Tickets/Browse.aspx?status=Active" CssClass="overdue" /></li>
</ul>
