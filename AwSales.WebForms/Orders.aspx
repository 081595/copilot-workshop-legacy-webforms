<%@ Page Title="" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Orders.aspx.cs" Inherits="AwSales.WebForms.Orders" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h2>訂單查詢</h2>
    <div class="filter">
        <table>
            <tr>
                <td>狀態：</td>
                <td>
                    <asp:DropDownList ID="ddlStatus" runat="server">
                        <asp:ListItem Value="" Text="(全部)" />
                        <asp:ListItem Value="1" Text="處理中" />
                        <asp:ListItem Value="2" Text="已核准" />
                        <asp:ListItem Value="3" Text="延後" />
                        <asp:ListItem Value="4" Text="已拒絕" />
                        <asp:ListItem Value="5" Text="已出貨" />
                        <asp:ListItem Value="6" Text="已取消" />
                    </asp:DropDownList>
                </td>
                <td>訂單日期：</td>
                <td><asp:TextBox ID="txtFrom" runat="server" Width="90" /> ~ <asp:TextBox ID="txtTo" runat="server" Width="90" /> (yyyy/mm/dd)</td>
            </tr>
            <tr>
                <td>客戶名稱：</td>
                <td><asp:TextBox ID="txtCustomer" runat="server" /></td>
                <td>業務員：</td>
                <td>
                    <asp:DropDownList ID="ddlSalesPerson" runat="server" DataSourceID="dsSalesPerson" DataTextField="FullName" DataValueField="BusinessEntityID" AppendDataBoundItems="true">
                        <asp:ListItem Value="" Text="(全部)" />
                    </asp:DropDownList>
                </td>
            </tr>
        </table>
        <asp:Button ID="btnSearch" runat="server" Text="查詢" OnClick="btnSearch_Click" />
        <asp:Button ID="btnClear" runat="server" Text="清除" OnClick="btnClear_Click" />
        <asp:Label ID="lblCount" runat="server" />
    </div>
    <asp:SqlDataSource ID="dsSalesPerson" runat="server" SelectCommand="SELECT sp.BusinessEntityID, p.FirstName + ' ' + p.LastName AS FullName FROM Sales.SalesPerson sp INNER JOIN Person.Person p ON p.BusinessEntityID = sp.BusinessEntityID ORDER BY p.LastName" />
    <asp:SqlDataSource ID="dsOrders" runat="server" OnSelected="dsOrders_Selected" />
    <asp:GridView ID="gvOrders" runat="server" DataSourceID="dsOrders" AutoGenerateColumns="False" AllowPaging="True" PageSize="20" AllowSorting="True" OnRowDataBound="gvOrders_RowDataBound" CssClass="grid" GridLines="None" AlternatingRowStyle-CssClass="alt" PagerStyle-CssClass="pager">
        <Columns>
            <asp:HyperLinkField DataTextField="SalesOrderNumber" HeaderText="訂單編號" SortExpression="SalesOrderNumber" DataNavigateUrlFields="SalesOrderID" DataNavigateUrlFormatString="OrderDetail.aspx?id={0}" />
            <asp:BoundField DataField="OrderDate" HeaderText="訂單日期" SortExpression="OrderDate" DataFormatString="{0:yyyy/MM/dd}" />
            <asp:BoundField DataField="CustomerName" HeaderText="客戶" SortExpression="CustomerName" />
            <asp:BoundField DataField="SalesPersonName" HeaderText="業務員" SortExpression="SalesPersonName" />
            <asp:TemplateField HeaderText="狀態" SortExpression="Status">
                <ItemTemplate><asp:Label ID="lblStatus" runat="server" Text='<%# Eval("Status") %>' /></ItemTemplate>
            </asp:TemplateField>
            <asp:BoundField DataField="TotalDue" HeaderText="總金額" SortExpression="TotalDue" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
        </Columns>
    </asp:GridView>
</asp:Content>
