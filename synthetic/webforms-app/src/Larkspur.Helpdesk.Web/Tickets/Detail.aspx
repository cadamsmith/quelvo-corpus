<%@ Page Title="Ticket" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Detail.aspx.cs" Inherits="Larkspur.Helpdesk.Web.Tickets.Detail" MaintainScrollPositionOnPostback="true" %>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Ticket <asp:Literal ID="litTicketId" runat="server" /></h1>
    <p class="muted">
        From <asp:Literal ID="litRequester" runat="server" Mode="Encode" />, opened <asp:Literal ID="litOpened" runat="server" />
    </p>
    <pre class="description"><asp:Literal ID="litDescription" runat="server" Mode="Encode" /></pre>

    <div class="columns">
        <div class="column">
            <h2>Details</h2>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="txtSubject" Text="Subject" />
                <asp:TextBox ID="txtSubject" runat="server" MaxLength="140" Columns="50" />
                <asp:RequiredFieldValidator ID="rfvSubject" runat="server" ControlToValidate="txtSubject" ErrorMessage="Enter a subject." ValidationGroup="Ticket" Display="Dynamic" CssClass="invalid" />
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="ddlCategory" Text="Category" />
                <asp:DropDownList ID="ddlCategory" runat="server" DataTextField="Name" DataValueField="CategoryId" />
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="ddlPriority" Text="Priority" />
                <asp:DropDownList ID="ddlPriority" runat="server" />
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="ddlStatus" Text="Status" />
                <asp:DropDownList ID="ddlStatus" runat="server" />
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="ddlAssignee" Text="Assigned to" />
                <asp:DropDownList ID="ddlAssignee" runat="server" DataTextField="DisplayName" DataValueField="StaffId" AppendDataBoundItems="true">
                    <asp:ListItem Value="">Nobody</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="txtDueOn" Text="Due (dd/mm/yyyy)" />
                <asp:TextBox ID="txtDueOn" runat="server" MaxLength="10" Columns="12" />
                <asp:CustomValidator ID="cvDueOn" runat="server" ControlToValidate="txtDueOn" ErrorMessage="Use dd/mm/yyyy." ValidationGroup="Ticket" Display="Dynamic" CssClass="invalid" OnServerValidate="cvDueOn_ServerValidate" />
            </div>
            <asp:Button ID="btnSave" runat="server" Text="Save" ValidationGroup="Ticket" OnClick="btnSave_Click" />
            <asp:Button ID="btnAssignToMe" runat="server" Text="Assign to me" CausesValidation="false" OnClick="btnAssignToMe_Click" />

            <h2>Attachments</h2>
            <asp:Repeater ID="rptAttachments" runat="server">
                <HeaderTemplate><ul class="attachments"></HeaderTemplate>
                <ItemTemplate>
                    <li>
                        <a href='<%# ResolveUrl("~/Handlers/Attachment.ashx?id=" + Eval("AttachmentId")) %>'><%#: Eval("FileName") %></a>
                        <span class="muted"><%# Convert.ToInt32(Eval("SizeBytes")) / 1024 %> KB, <%# Eval("UploadedOn", "{0:dd/MM/yyyy}") %></span>
                    </li>
                </ItemTemplate>
                <FooterTemplate></ul></FooterTemplate>
            </asp:Repeater>
            <asp:Panel ID="pnlNoAttachments" runat="server" CssClass="muted" Visible="false">None.</asp:Panel>
        </div>

        <div class="column">
            <h2>Comments</h2>
            <asp:UpdatePanel ID="upComments" runat="server">
                <ContentTemplate>
                    <asp:Repeater ID="rptComments" runat="server">
                        <ItemTemplate>
                            <div class='<%# (bool)Eval("IsInternal") ? "comment internal" : "comment" %>'>
                                <div class="muted">
                                    <%#: Eval("DisplayName") %>, <%# Eval("CreatedOn", "{0:dd/MM/yyyy HH:mm}") %>
                                    <%# (bool)Eval("IsInternal") ? "(internal note)" : "" %>
                                </div>
                                <div><%#: Eval("Body") %></div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <div class="field">
                        <asp:TextBox ID="txtComment" runat="server" TextMode="MultiLine" Rows="4" Columns="50" />
                        <asp:RequiredFieldValidator ID="rfvComment" runat="server" ControlToValidate="txtComment" ErrorMessage="Write something first." ValidationGroup="Comment" Display="Dynamic" CssClass="invalid" />
                    </div>
                    <asp:CheckBox ID="chkInternal" runat="server" Text="Internal note (not for the requester)" />
                    <asp:Button ID="btnAddComment" runat="server" Text="Add comment" ValidationGroup="Comment" OnClick="btnAddComment_Click" />
                </ContentTemplate>
            </asp:UpdatePanel>
            <asp:UpdateProgress ID="progComments" runat="server" AssociatedUpdatePanelID="upComments">
                <ProgressTemplate><span class="muted">Saving...</span></ProgressTemplate>
            </asp:UpdateProgress>
        </div>
    </div>
</asp:Content>
