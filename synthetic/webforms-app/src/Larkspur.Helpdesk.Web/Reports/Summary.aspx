<%@ Page Title="Summary" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Summary.aspx.cs" Inherits="Larkspur.Helpdesk.Web.Reports.Summary" %>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Summary</h1>
    <div class="filters">
        From <asp:TextBox ID="txtFrom" runat="server" MaxLength="10" Columns="12" />
        to <asp:TextBox ID="txtTo" runat="server" MaxLength="10" Columns="12" />
        <asp:Button ID="btnRun" runat="server" Text="Show" OnClick="btnRun_Click" />
        <asp:Button ID="btnExport" runat="server" Text="Download as CSV" OnClick="btnExport_Click" />
    </div>
    <p class="muted"><asp:Label ID="lblRange" runat="server" /></p>

    <h2>By category</h2>
    <asp:GridView ID="gvByCategory" runat="server" CssClass="grid" EmptyDataText="No tickets were opened in that period." />

    <h2>By assignee</h2>
    <asp:GridView ID="gvByAssignee" runat="server" CssClass="grid" EmptyDataText="No tickets were opened in that period." />
</asp:Content>
