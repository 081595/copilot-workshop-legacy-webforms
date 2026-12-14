<%@ Page Title="" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="AwSales.WebForms._Default" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h2>首頁 - 近期訂單摘要</h2>
    <div class="box">
        <span class="label">訂單總數：</span><asp:Label ID="lblOrderCount" runat="server" /><br />
        <span class="label">處理中訂單：</span><asp:Label ID="lblOpenCount" runat="server" /><br />
        <span class="label">最近訂單日期：</span><asp:Label ID="lblLastDate" runat="server" />
    </div>
    <h2>最近 10 筆訂單</h2>
    <asp:GridView ID="gvRecent" runat="server" AutoGenerateColumns="False" CssClass="grid" GridLines="None" AlternatingRowStyle-CssClass="alt" PagerStyle-CssClass="pager">
        <Columns>
            <asp:HyperLinkField DataTextField="SalesOrderNumber" HeaderText="訂單編號" DataNavigateUrlFields="SalesOrderID" DataNavigateUrlFormatString="OrderDetail.aspx?id={0}" />
            <asp:BoundField DataField="OrderDate" HeaderText="訂單日期" DataFormatString="{0:yyyy/MM/dd}" />
            <asp:BoundField DataField="CustomerName" HeaderText="客戶" />
            <asp:BoundField DataField="StatusText" HeaderText="狀態" />
            <asp:BoundField DataField="TotalDue" HeaderText="總金額" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
        </Columns>
    </asp:GridView>
    <asp:Label ID="lblError" runat="server" CssClass="msg" />
</asp:Content>
