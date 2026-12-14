<%@ Page Title="" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="OrderDetail.aspx.cs" Inherits="AwSales.WebForms.OrderDetail" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h2>訂單明細 <asp:Label ID="lblOrderNumber" runat="server" /></h2>
    <asp:Panel ID="pnlOrder" runat="server">
        <div class="box">
            <span class="label">客戶：</span><asp:Label ID="lblCustomer" runat="server" /><br />
            <span class="label">訂單日期：</span><asp:Label ID="lblOrderDate" runat="server" /><br />
            <span class="label">到期日：</span><asp:Label ID="lblDueDate" runat="server" /><br />
            <span class="label">出貨日：</span><asp:Label ID="lblShipDate" runat="server" /><br />
            <span class="label">送貨地址：</span><asp:Label ID="lblAddress" runat="server" /><br />
            <span class="label">運送方式：</span><asp:Label ID="lblShipMethod" runat="server" /><br />
            <span class="label">狀態：</span><asp:Label ID="lblStatus" runat="server" />
        </div>
        <asp:GridView ID="gvLines" runat="server" AutoGenerateColumns="False" CssClass="grid" GridLines="None" AlternatingRowStyle-CssClass="alt" PagerStyle-CssClass="pager">
            <Columns>
                <asp:BoundField DataField="ProductNumber" HeaderText="產品編號" />
                <asp:BoundField DataField="ProductName" HeaderText="產品名稱" />
                <asp:BoundField DataField="OrderQty" HeaderText="數量" ItemStyle-HorizontalAlign="Right" />
                <asp:BoundField DataField="UnitPrice" HeaderText="單價" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
                <asp:BoundField DataField="UnitPriceDiscount" HeaderText="折扣" DataFormatString="{0:P0}" ItemStyle-HorizontalAlign="Right" />
                <asp:BoundField DataField="LineTotal" HeaderText="小計" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
            </Columns>
        </asp:GridView>
        <div class="box" style="text-align:right">
            小計：<asp:Label ID="lblSubTotal" runat="server" /><br />
            稅額：<asp:Label ID="lblTax" runat="server" /><br />
            運費：<asp:Label ID="lblFreight" runat="server" /><br />
            <b>總金額：<asp:Label ID="lblTotal" runat="server" /></b>
        </div>
        <div class="filter">
            變更狀態：
            <asp:DropDownList ID="ddlNewStatus" runat="server">
                <asp:ListItem Value="1" Text="處理中" />
                <asp:ListItem Value="2" Text="已核准" />
                <asp:ListItem Value="3" Text="延後" />
                <asp:ListItem Value="4" Text="已拒絕" />
                <asp:ListItem Value="5" Text="已出貨" />
                <asp:ListItem Value="6" Text="已取消" />
            </asp:DropDownList>
            <asp:Button ID="btnUpdateStatus" runat="server" Text="更新狀態" OnClick="btnUpdateStatus_Click" />
            <asp:Label ID="lblResult" runat="server" CssClass="ok" />
        </div>
    </asp:Panel>
    <asp:Label ID="lblError" runat="server" CssClass="msg" />
    <p><a href="Orders.aspx">&laquo; 回訂單查詢</a></p>
</asp:Content>
