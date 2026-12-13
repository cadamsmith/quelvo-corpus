<%@ Page Title="Sign in" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="Larkspur.Helpdesk.Web.Account.Login" %>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Sign in</h1>
    <asp:Login ID="LoginForm" runat="server" DisplayRememberMe="true" RememberMeText="Keep me signed in" TitleText=""
        FailureText="The user name or password is wrong." DestinationPageUrl="~/Default.aspx"
        OnAuthenticate="LoginForm_Authenticate" OnLoggedIn="LoginForm_LoggedIn" CssClass="login" />
</asp:Content>
