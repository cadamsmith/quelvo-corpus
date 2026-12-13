<%@ Page Title="Tickets" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Browse.aspx.cs" Inherits="Larkspur.Helpdesk.Web.Tickets.Browse" %>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="proxy" runat="server">
        <Services>
            <asp:ServiceReference Path="~/Services/TicketLookup.asmx" />
        </Services>
    </asp:ScriptManagerProxy>

    <h1>Tickets</h1>

    <div class="filters">
        <asp:DropDownList ID="ddlStatus" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed" />
        <asp:DropDownList ID="ddlCategory" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed" DataTextField="Name" DataValueField="CategoryId" AppendDataBoundItems="true">
            <asp:ListItem Value="">Any category</asp:ListItem>
        </asp:DropDownList>
        <asp:DropDownList ID="ddlAssignee" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed" DataTextField="DisplayName" DataValueField="StaffId" AppendDataBoundItems="true">
            <asp:ListItem Value="">Anyone</asp:ListItem>
            <asp:ListItem Value="0">Unassigned</asp:ListItem>
        </asp:DropDownList>
        <asp:TextBox ID="txtSearch" runat="server" placeholder="Subject or requester" autocomplete="off" />
        <asp:Button ID="btnSearch" runat="server" Text="Search" OnClick="btnSearch_Click" />
        <asp:LinkButton ID="btnClear" runat="server" Text="Clear" OnClick="btnClear_Click" CausesValidation="false" />
        <span id="suggestions" class="suggestions"></span>
    </div>

    <p class="muted"><asp:Label ID="lblCount" runat="server" /> <span id="open-count"></span></p>

    <asp:GridView ID="gvTickets" runat="server" AutoGenerateColumns="False" DataKeyNames="TicketId" CssClass="grid"
        AllowPaging="True" PageSize="15" AllowSorting="True" EmptyDataText="No tickets match those filters."
        OnPageIndexChanging="gvTickets_PageIndexChanging" OnSorting="gvTickets_Sorting"
        OnRowCommand="gvTickets_RowCommand" OnRowDataBound="gvTickets_RowDataBound">
        <Columns>
            <asp:HyperLinkField DataNavigateUrlFields="TicketId" DataNavigateUrlFormatString="~/Tickets/Detail.aspx?id={0}" DataTextField="TicketId" HeaderText="No." SortExpression="TicketId" />
            <asp:BoundField DataField="Subject" HeaderText="Subject" SortExpression="Subject" />
            <asp:BoundField DataField="RequesterName" HeaderText="Requester" SortExpression="RequesterName" />
            <asp:BoundField DataField="CategoryName" HeaderText="Category" SortExpression="CategoryName" />
            <asp:BoundField DataField="Priority" HeaderText="Priority" SortExpression="Priority" />
            <asp:BoundField DataField="Status" HeaderText="Status" SortExpression="Status" />
            <asp:BoundField DataField="AssignedTo" HeaderText="Assigned to" SortExpression="AssignedTo" />
            <asp:BoundField DataField="OpenedOn" HeaderText="Opened" DataFormatString="{0:dd/MM/yyyy HH:mm}" SortExpression="OpenedOn" />
            <asp:BoundField DataField="DueOn" HeaderText="Due" DataFormatString="{0:dd/MM/yyyy HH:mm}" NullDisplayText="-" SortExpression="DueOn" />
            <asp:BoundField DataField="CommentCount" HeaderText="Comments" />
            <asp:TemplateField>
                <ItemTemplate>
                    <asp:LinkButton ID="lnkAssign" runat="server" CommandName="AssignToMe" CommandArgument='<%# Eval("TicketId") %>'
                        Text="Assign to me" CausesValidation="false" Visible='<%# Eval("AssignedTo").ToString().Length == 0 %>' />
                </ItemTemplate>
            </asp:TemplateField>
        </Columns>
        <PagerSettings Mode="NumericFirstLast" />
    </asp:GridView>

    <script type="text/javascript">
        Sys.Application.add_load(function () {
            helpdesk.wireSubjectSuggestions('<%= txtSearch.ClientID %>', 'suggestions');
            PageMethods.OpenCount(function (count) {
                document.getElementById('open-count').innerHTML = '(' + count + ' open in total)';
            });
        });
    </script>
</asp:Content>
