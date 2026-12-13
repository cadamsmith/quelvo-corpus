<%@ Page Title="New ticket" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Create.aspx.cs" Inherits="Larkspur.Helpdesk.Web.Tickets.Create" %>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <h1>New ticket</h1>

    <asp:MultiView ID="mvWizard" runat="server" ActiveViewIndex="0">
        <asp:View ID="viewRequester" runat="server">
            <h2>Step 1 of 3: who is asking</h2>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="txtRequesterName" Text="Name" />
                <asp:TextBox ID="txtRequesterName" runat="server" MaxLength="80" />
                <asp:RequiredFieldValidator ID="rfvRequesterName" runat="server" ControlToValidate="txtRequesterName" ErrorMessage="Enter the requester's name." ValidationGroup="Step1" Display="Dynamic" CssClass="invalid" />
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="txtRequesterEmail" Text="Email" />
                <asp:TextBox ID="txtRequesterEmail" runat="server" MaxLength="120" />
                <asp:RequiredFieldValidator ID="rfvRequesterEmail" runat="server" ControlToValidate="txtRequesterEmail" ErrorMessage="Enter an email address." ValidationGroup="Step1" Display="Dynamic" CssClass="invalid" />
                <asp:RegularExpressionValidator ID="revRequesterEmail" runat="server" ControlToValidate="txtRequesterEmail" ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" ErrorMessage="That does not look like an email address." ValidationGroup="Step1" Display="Dynamic" CssClass="invalid" />
            </div>
            <asp:Button ID="btnNext1" runat="server" Text="Next" ValidationGroup="Step1" OnClick="btnNext1_Click" />
        </asp:View>

        <asp:View ID="viewDetails" runat="server">
            <h2>Step 2 of 3: what is wrong</h2>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="txtSubject" Text="Subject" />
                <asp:TextBox ID="txtSubject" runat="server" MaxLength="140" Columns="60" />
                <asp:RequiredFieldValidator ID="rfvSubject" runat="server" ControlToValidate="txtSubject" ErrorMessage="Enter a subject." ValidationGroup="Step2" Display="Dynamic" CssClass="invalid" />
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="txtDescription" Text="Description" />
                <asp:TextBox ID="txtDescription" runat="server" TextMode="MultiLine" Rows="6" Columns="60" />
                <asp:RequiredFieldValidator ID="rfvDescription" runat="server" ControlToValidate="txtDescription" ErrorMessage="Describe the problem." ValidationGroup="Step2" Display="Dynamic" CssClass="invalid" />
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="ddlCategory" Text="Category" />
                <asp:DropDownList ID="ddlCategory" runat="server" DataTextField="Name" DataValueField="CategoryId" />
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="rblPriority" Text="Priority" />
                <asp:RadioButtonList ID="rblPriority" runat="server" RepeatDirection="Horizontal" RepeatLayout="Flow" />
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="txtDueOn" Text="Due (dd/mm/yyyy, optional)" />
                <asp:TextBox ID="txtDueOn" runat="server" MaxLength="10" Columns="12" />
                <asp:CustomValidator ID="cvDueOn" runat="server" ControlToValidate="txtDueOn" ErrorMessage="Use dd/mm/yyyy, and not a date in the past." ValidationGroup="Step2" Display="Dynamic" CssClass="invalid" OnServerValidate="cvDueOn_ServerValidate" />
            </div>
            <div class="field">
                <asp:Label runat="server" AssociatedControlID="fuAttachment" Text="Attachment (optional, 2 MB at most)" />
                <asp:FileUpload ID="fuAttachment" runat="server" />
                <asp:CustomValidator ID="cvAttachment" runat="server" ErrorMessage="The attachment is larger than 2 MB." ValidationGroup="Step2" Display="Dynamic" CssClass="invalid" OnServerValidate="cvAttachment_ServerValidate" />
            </div>
            <asp:Button ID="btnBack2" runat="server" Text="Back" CausesValidation="false" OnClick="btnBack2_Click" />
            <asp:Button ID="btnNext2" runat="server" Text="Next" ValidationGroup="Step2" OnClick="btnNext2_Click" />
        </asp:View>

        <asp:View ID="viewConfirm" runat="server">
            <h2>Step 3 of 3: check and create</h2>
            <dl class="facts">
                <dt>Requester</dt><dd><asp:Literal ID="litSummaryRequester" runat="server" Mode="Encode" /></dd>
                <dt>Subject</dt><dd><asp:Literal ID="litSummarySubject" runat="server" Mode="Encode" /></dd>
                <dt>Category</dt><dd><asp:Literal ID="litSummaryCategory" runat="server" Mode="Encode" /></dd>
                <dt>Priority</dt><dd><asp:Literal ID="litSummaryPriority" runat="server" Mode="Encode" /></dd>
                <dt>Due</dt><dd><asp:Literal ID="litSummaryDue" runat="server" Mode="Encode" /></dd>
                <dt>Attachment</dt><dd><asp:Literal ID="litSummaryAttachment" runat="server" Mode="Encode" /></dd>
            </dl>
            <asp:Button ID="btnBack3" runat="server" Text="Back" CausesValidation="false" OnClick="btnBack3_Click" />
            <asp:Button ID="btnCreate" runat="server" Text="Create ticket" OnClick="btnCreate_Click" />
        </asp:View>
    </asp:MultiView>
</asp:Content>
