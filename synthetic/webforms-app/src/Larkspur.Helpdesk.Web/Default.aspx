<%@ Page Title="Home" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="Larkspur.Helpdesk.Web._Default" %>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <h1><asp:Label ID="lblWelcome" runat="server" /></h1>

    <asp:UpdatePanel ID="upCounts" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <asp:Timer ID="tmrRefresh" runat="server" Interval="60000" OnTick="tmrRefresh_Tick" />
            <hd:TicketSummary ID="summary" runat="server" />
            <p class="muted">Counts refreshed at <asp:Label ID="lblRefreshed" runat="server" /></p>
        </ContentTemplate>
    </asp:UpdatePanel>

    <h2>Assigned to me</h2>
    <asp:GridView ID="gvMine" runat="server" AutoGenerateColumns="False" CssClass="grid" EmptyDataText="Nothing is assigned to you." OnRowDataBound="gvMine_RowDataBound">
        <Columns>
            <asp:HyperLinkField DataNavigateUrlFields="TicketId" DataNavigateUrlFormatString="~/Tickets/Detail.aspx?id={0}" DataTextField="TicketId" HeaderText="No." />
            <asp:BoundField DataField="Subject" HeaderText="Subject" />
            <asp:BoundField DataField="RequesterName" HeaderText="Requester" />
            <asp:BoundField DataField="Priority" HeaderText="Priority" />
            <asp:BoundField DataField="Status" HeaderText="Status" />
            <asp:BoundField DataField="DueOn" HeaderText="Due" DataFormatString="{0:dd/MM/yyyy HH:mm}" NullDisplayText="-" />
        </Columns>
    </asp:GridView>
</asp:Content>
