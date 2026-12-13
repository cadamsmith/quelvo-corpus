<%@ Page Title="Categories" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Categories.aspx.cs" Inherits="Larkspur.Helpdesk.Web.Admin.Categories" %>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Categories</h1>

    <%-- The queries live in the markup: the grid reads and writes through this data source control. --%>
    <asp:SqlDataSource ID="dsCategories" runat="server"
        ConnectionString="<%$ ConnectionStrings:Helpdesk %>"
        SelectCommand="SELECT c.CategoryId, c.Name, c.IsActive, (SELECT COUNT(*) FROM dbo.Ticket t WHERE t.CategoryId = c.CategoryId) AS TicketCount FROM dbo.Category c ORDER BY c.Name"
        UpdateCommand="UPDATE dbo.Category SET Name = @Name, IsActive = @IsActive WHERE CategoryId = @CategoryId"
        InsertCommand="INSERT INTO dbo.Category (Name, IsActive) VALUES (@Name, 1)"
        OnUpdated="dsCategories_Changed" OnInserted="dsCategories_Changed">
        <UpdateParameters>
            <asp:Parameter Name="Name" Type="String" />
            <asp:Parameter Name="IsActive" Type="Boolean" />
            <asp:Parameter Name="CategoryId" Type="Int32" />
        </UpdateParameters>
        <InsertParameters>
            <asp:Parameter Name="Name" Type="String" />
        </InsertParameters>
    </asp:SqlDataSource>

    <asp:GridView ID="gvCategories" runat="server" DataSourceID="dsCategories" DataKeyNames="CategoryId" AutoGenerateColumns="False" CssClass="grid">
        <Columns>
            <asp:BoundField DataField="Name" HeaderText="Name" />
            <asp:CheckBoxField DataField="IsActive" HeaderText="In use" />
            <asp:BoundField DataField="TicketCount" HeaderText="Tickets" ReadOnly="true" />
            <asp:CommandField ShowEditButton="true" />
        </Columns>
    </asp:GridView>

    <div class="filters">
        <asp:TextBox ID="txtNewName" runat="server" MaxLength="60" placeholder="New category" />
        <asp:RequiredFieldValidator ID="rfvNewName" runat="server" ControlToValidate="txtNewName" ErrorMessage="Enter a name." ValidationGroup="NewCategory" Display="Dynamic" CssClass="invalid" />
        <asp:Button ID="btnAdd" runat="server" Text="Add category" ValidationGroup="NewCategory" OnClick="btnAdd_Click" />
    </div>
</asp:Content>
