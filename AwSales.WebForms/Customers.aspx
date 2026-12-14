<%@ Page Title="" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Customers.aspx.cs" Inherits="AwSales.WebForms.Customers" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h2>客戶查詢</h2>
    <div class="filter">
        姓名：<asp:TextBox ID="txtName" runat="server" />
        Email：<asp:TextBox ID="txtEmail" runat="server" />
        城市：<asp:TextBox ID="txtCity" runat="server" />
        <asp:Button ID="btnSearch" runat="server" Text="搜尋" OnClick="btnSearch_Click" />
    </div>
    <p><asp:Literal ID="litMessage" runat="server" /></p>
    <asp:GridView ID="gvCustomers" runat="server" AutoGenerateColumns="False" CssClass="grid" GridLines="None" AlternatingRowStyle-CssClass="alt" PagerStyle-CssClass="pager">
        <Columns>
            <asp:BoundField DataField="BusinessEntityID" HeaderText="編號" />
            <asp:BoundField DataField="FirstName" HeaderText="名" />
            <asp:BoundField DataField="LastName" HeaderText="姓" />
            <asp:BoundField DataField="EmailAddress" HeaderText="Email" />
            <asp:BoundField DataField="PhoneNumber" HeaderText="電話" />
            <asp:BoundField DataField="City" HeaderText="城市" />
            <asp:BoundField DataField="CountryRegionName" HeaderText="國家" />
        </Columns>
    </asp:GridView>
</asp:Content>
