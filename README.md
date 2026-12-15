# AwSales（舊版 WebForms 銷售系統）

淡江大學（TKU）GitHub Copilot 舊系統遷移實作工作坊用的舊版專案。

## 這是什麼

這是一個 以 .NET Framework 4.8 ASP.NET WebForms 寫的銷售管理網站，方案檔是 `AwSales.sln`。它的用途是當作遷移素材：能開啟、能操作資料、看得到原本的樣子。

## 工作坊要做什麼

學員會用 GitHub Copilot 這類 coding agent，把這個舊系統遷移到 ASP.NET Core MVC（.NET 10）。遷移的細節由學員和他們的 coding agent 自己決定。

## 分支

| 分支 | 用途 |
|---|---|
| start | 起始版：舊版 WebForms 網站 |
| complete | 完成版，給學員比對 |
| main | 主分支，和 start 同步 |

## 執行環境

- Windows 10、Visual Studio 2017（含 ASP.NET 與網頁程式開發工作負載）、.NET Framework 4.8
- 本機 SQL Server 2017，已啟用混合驗證

## 建立資料庫

1. 執行 AdventureWorks-2017-patched.sql（在 GitHub Release 附件），建立 `AdventureWorks` 資料庫。
2. 執行 `db/lab-extras.sql`，建立網站用的自訂預存程序（`uspLab` 開頭）。

## 連線設定

網站從 User 層級的環境變數讀取連線資訊：

| 環境變數 | 內容 |
|---|---|
| `_DB_HOST` | SQL Server 位址，例如 `localhost` |
| `_DB_NAME` | 資料庫名稱，預設 `AdventureWorks` |
| `_DB_USER` | 登入帳號，例如 `sa` |
| `_DB_PASS` | 登入密碼，設為教室的 sa 密碼（不放在 repo） |

可用 `docs/lab-env-prepare.ps1` 準備環境並設定這些環境變數；執行時會詢問 sa 密碼。

設定環境變數後要重開 Visual Studio。沒有設定 `_DB_HOST`、`_DB_NAME`、`_DB_USER` 時，分別預設為 `localhost`、`AdventureWorks`、`sa`。`_DB_PASS` 沒有預設值，一定要設定。

## 執行

用 Visual Studio 2017 開啟 `AwSales.sln`，按 F5 以 IIS Express 執行。

## 頁面

| 頁面 | 功能 |
|---|---|
| Default.aspx | 首頁、近期訂單摘要 |
| Orders.aspx | 訂單查詢：狀態、日期、客戶、業務員篩選，排序與分頁 |
| OrderDetail.aspx | 訂單明細與變更狀態 |
| OrderNew.aspx | 建立訂單：選客戶、產品、數量、折扣、運送方式 |
| Customers.aspx | 客戶查詢：姓名、Email、城市 |
| SalesReport.aspx | 銷售報表：業務員年度銷售、業務員業績、門市清單 |
