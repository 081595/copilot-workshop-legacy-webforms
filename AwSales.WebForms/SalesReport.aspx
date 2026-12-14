<%@ Page Title="" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="SalesReport.aspx.cs" Inherits="AwSales.WebForms.SalesReport" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h2>銷售報表</h2>
    <div class="filter">
        報表：
        <asp:DropDownList ID="ddlReport" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlReport_SelectedIndexChanged">
            <asp:ListItem Value="1" Text="業務員年度銷售 (會計年度 2002-2004)" />
            <asp:ListItem Value="2" Text="業務員業績與地區" />
            <asp:ListItem Value="3" Text="門市清單" />
        </asp:DropDownList>
    </div>
    <asp:GridView ID="gvReport" runat="server" AutoGenerateColumns="True" CssClass="grid" GridLines="None" AlternatingRowStyle-CssClass="alt" PagerStyle-CssClass="pager" />
</asp:Content>
