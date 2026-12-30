# 🚲 臺南市 YouBike 2.0 即時使用情況監測與視覺化系統

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20(x64)-0078D6?logo=windows)](https://github.com/yuanwei89/WpfApp7/releases/latest)
[![Framework](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Data](https://img.shields.io/badge/Open%20Data-臺南市政府-16A34A)](https://data.tainan.gov.tw/DataSet/Detail/714a0552-177a-4a8e-afd8-e15756a3d87c)

一套以 **C# WPF** 開發的桌面監測與視覺化儀表板，直接串接臺南市政府資料開放平臺（Open Data）免金鑰即時 API。

針對一般地圖或查詢工具「找車時必須逐站點開確認車數」的操作痛點，本系統以 **「區域宏觀一覽」** 為核心設計，讓使用者無須反覆點擊，即可在單一視窗中一次總覽整個行政區或周圍 1～10 公里內所有站點的可借車數、空位與電輔車分布。

---

## 📥 立即下載與使用（免安裝環境）

一般 Windows 使用者**不需要安裝 Visual Studio 或 .NET**，直接下載打包好的執行檔即可開啟：

1. 前往本專案的 👉 **[Releases 最新版本下載頁面](https://github.com/yuanwei89/WpfApp7/releases/latest)**。
2. 點擊下方 **Assets** 清單中的 `TainanYouBike_v1.0_win-x64.zip` 下載至電腦。
3. 將壓縮檔解壓縮後，雙擊裡面的 `.exe` 執行檔即可啟動程式。

> **⚠️ Windows 首次執行提示**  
> 因本軟體為個人專題開發作品，尚未購買商業數位憑證，第一次開啟時若跳出「Windows 已保護您的電腦」藍色提示視窗，請點擊 **「其他資訊」➔「仍要執行」** 即可正常使用。

---

## ✨ 核心功能亮點

* **🌐 雙軌資料讀取（即時 API ＋ 離線備援）**  
  內建臺南市 YouBike 2.0 免金鑰即時 JSON API，點擊即可非同步更新全臺南逾 800 處站點；若遇斷網或 API 異常，可切換「開啟本地 JSON」載入預存檔案，並於左側分頁檢視縮排排版後的完整中文 JSON 內容。
* **🔍 多維度條件篩選與異常監測**  
  支援依「行政區」、「車輛狀態（正常有車／無車可借／無空位可還／暫停營運）」與「站名／地址關鍵字」即時過濾；全區模式下預設依行政區彙總，篩選特定條件時自動展開單站明細。
* **📍 GPS 定位搜尋與距離由近到遠排序**  
  優先呼叫 Windows 原生定位服務（`Geolocator`）並內建多層網路 IP 備援，透過 Haversine 球面公式計算與各站直線距離，支援「自動鎖定最近行政區」或「1 / 2 / 5 / 10 公里內」批次搜尋；亦支援直接貼上 Google 地圖經緯度手動套用。
* **📊 4 種互動統計圖表即時切換**  
  整合 `LiveCharts.Wpf`，一鍵切換 **直條圖（Column）**、**折線圖（Line）**、**堆疊長條圖（StackedColumn）** 與 **散佈圖（Scatter）**。
* **☑️ 動態資料欄位勾選**  
  圖表下方提供 5 組 CheckBox，可即時切換顯示 `總車位數 (tot)`、`可借車輛數 (sbi)`、`空位數量 (bemp)`、`YouBike 2.0 一般車 (yb2)` 與 `YouBike 2.0E 電輔車 (eyb)`。
* **📋 即時狀態列回饋**  
  底部 `StatusBar` 同步顯示資料來源、更新時間、符合站數、無車／無空位異常統計、目前圖表類型與勾選欄位。

---

## ⚖️ 與傳統單站查詢工具之定位差異

本系統與官方 App 為**功能互補**：官方 App 專注於單站掃碼借還與會員服務，本系統則專注於跨站比較與區域監測。

| 比較項目 | 官方 YouBike App / 一般地圖 | 本專題（臺南 YouBike 監測系統） |
| :--- | :--- | :--- |
| **查詢方式** | 地圖圖釘為主，細節多須逐站點開 | **免逐站點擊**，清單＋圖表一次攤開多站 |
| **涵蓋範圍** | 依地圖視窗檢視單點分布 | 支援**全行政區彙總**或**周圍 1～10 公里**批次篩選 |
| **數據比較** | 須在各站間來回切換記憶數量 | **4 種圖表並列視覺化**，可單獨篩選電輔車（2.0E） |
| **異常盤點** | 依圖釘顏色目視辨識 | 一鍵篩選「無車可借／無空位可還」並統計總數 |
| **離線能力** | 須保持網路連線 | 支援讀取本機 `.json` 檔案離線檢視與繪圖 |

---

## 🎬 操作示範與畫面預覽

<!-- 若有上傳 YouTube 操作影片，可取消下方註解並貼上影片連結 -->
<!-- * 🎥 **操作介紹影片**：[點此觀看 YouTube 5 分鐘功能示範](你的YouTube影片連結) -->

<!-- 之後在 GitHub 編輯此檔案時，可直接把主畫面截圖拖曳進來替換下行 -->
> *https://youtu.be/seZ1CfTJ6dA?si=WNQPcPtvICyuyjwA*

---

## 🛠️ 開發技術與專案架構

* **語言與框架**：C# / WPF（`.NET 10.0`、`net10.0-windows10.0.19041.0`）
* **圖表視覺化**：`LiveCharts.Wpf`
* **網路與資料處理**：`System.Net.Http.HttpClient`、`System.Text.Json`（自訂 `FlexibleIntConverter` / `FlexibleDoubleConverter`）
* **定位與演算法**：`Windows.Devices.Geolocation.Geolocator`、Haversine 地球表面距離公式

```text
WpfApp7/
├── YouBikeModels.cs        # 資料模型（對應臺南市 API 結構與彈性型別轉換器）
├── YouBikeDataService.cs   # API 非同步抓取、本地 JSON 讀取、定位服務與距離運算
├── MainWindow.xaml         # 視窗介面配置（DataGrid、篩選列、LiveCharts、讀取遮罩）
└── MainWindow.xaml.cs      # 事件處理、背景執行緒解析、動態 CheckBox 與圖表切換邏輯
```

---

## 💻 給開發者：從原始碼建置

```bash
git clone [https://github.com/yuanwei89/WpfApp7.git](https://github.com/yuanwei89/WpfApp7.git)
```

1. 使用 **Visual Studio 2022（或更新版本）** 開啟方案檔，並確認已安裝 **.NET 10 SDK** 與 **Windows 10/11 SDK**。
2. 還原 NuGet 套件（`LiveCharts.Wpf`）後，按 **F5** 即可執行除錯。
3. 如欲自行打包獨立執行檔，可對專案按右鍵 ➔「發行」➔ 選擇 `Release`、部署模式「獨立式（Self-contained）」、目標執行階段 `win-x64` 並勾選「產生單一檔案」。

---

## 📄 資料來源與專案資訊

* **資料來源**：[臺南市政府資料開放平臺－YouBike 2.0 公共自行車即時資訊](https://soa.tainan.gov.tw/Api/Service/Get/0d280777-a342-4047-aff7-a621bfa41bb6)
* **作者**：南臺科技大學 五專資工三甲 鍾濰遠（視窗程式設計期末專題）
