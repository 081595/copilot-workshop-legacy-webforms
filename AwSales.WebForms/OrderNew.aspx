<%@ Page Title="" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="OrderNew.aspx.cs" Inherits="AwSales.WebForms.OrderNew" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h2>建立訂單</h2>
    <div class="filter">
        <table>
            <tr><td>客戶：</td><td><asp:DropDownList ID="ddlCustomer" runat="server" DataTextField="CustomerName" DataValueField="CustomerID" /></td></tr>
            <tr><td>運送方式：</td><td><asp:DropDownList ID="ddlShipMethod" runat="server" DataTextField="Name" DataValueField="ShipMethodID" /></td></tr>
            <tr><td>促銷折扣：</td><td><asp:DropDownList ID="ddlOffer" runat="server" DataTextField="Description" DataValueField="SpecialOfferID" AutoPostBack="True" OnSelectedIndexChanged="ddlOffer_SelectedIndexChanged" /></td></tr>
            <tr><td>產品：</td><td><asp:DropDownList ID="ddlProduct" runat="server" DataTextField="ProductText" DataValueField="ProductID" /></td></tr>
            <tr><td>數量：</td><td><asp:TextBox ID="txtQty" runat="server" Text="1" Width="50" /> <asp:Button ID="btnAdd" runat="server" Text="加入購物車" OnClick="btnAdd_Click" /></td></tr>
        </table>
    </div>
    <h2>購物車</h2>
    <asp:GridView ID="gvCart" runat="server" AutoGenerateColumns="False" OnRowDeleting="gvCart_RowDeleting" EmptyDataText="購物車是空的" CssClass="grid" GridLines="None" AlternatingRowStyle-CssClass="alt" PagerStyle-CssClass="pager">
        <Columns>
            <asp:BoundField DataField="ProductName" HeaderText="產品" />
            <asp:BoundField DataField="Qty" HeaderText="數量" ItemStyle-HorizontalAlign="Right" />
            <asp:BoundField DataField="UnitPrice" HeaderText="單價" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
            <asp:BoundField DataField="Discount" HeaderText="折扣" DataFormatString="{0:P0}" ItemStyle-HorizontalAlign="Right" />
            <asp:BoundField DataField="LineTotal" HeaderText="小計" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
            <asp:CommandField ShowDeleteButton="True" DeleteText="移除" />
        </Columns>
    </asp:GridView>
    <div class="box" style="text-align:right">
        小計：<asp:Label ID="lblSubTotal" runat="server" Text="0.00" /><br />
        稅額 (5%)：<asp:Label ID="lblTax" runat="server" Text="0.00" /><br />
        運費：<asp:Label ID="lblFreight" runat="server" Text="0.00" /><br />
        <b>總金額：<asp:Label ID="lblTotal" runat="server" Text="0.00" /></b>
    </div>
    <asp:Button ID="btnSubmit" runat="server" Text="送出訂單" OnClick="btnSubmit_Click" />
    <asp:Label ID="lblMessage" runat="server" CssClass="msg" />
</asp:Content>
