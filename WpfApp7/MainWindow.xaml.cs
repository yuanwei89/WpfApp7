using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LiveCharts;
using LiveCharts.Wpf;
using Microsoft.Win32;

namespace WpfApp7
{
    public partial class MainWindow : Window
    {
        private const string DefaultTainanUrl = "https://soa.tainan.gov.tw/Api/Service/Get/0d280777-a342-4047-aff7-a621bfa41bb6";

        private List<YouBikeStation> _allStations = new List<YouBikeStation>();
        private List<YouBikeStation> _filteredStations = new List<YouBikeStation>();
        private string _lastUpdatedAt = string.Empty;

        private readonly List<CheckBox> _fieldCheckBoxes = new List<CheckBox>();
        private bool _isUpdatingFilters = false;

        // 圖表類型狀態
        private string _selectedChartType = "Column";
        private string _selectedChartTypeName = "直條圖 (Column)";

        // GPS 定位狀態
        private double? _userLat = null;
        private double? _userLng = null;

        private readonly List<ChartFieldOption> _chartFieldOptions = new List<ChartFieldOption>
        {
            new ChartFieldOption
            {
                FieldKey = "tot",
                DisplayName = "總車位數 (tot)",
                IsDefaultChecked = false,
                SeriesColor = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                ValueSelector = s => s.TotalSpaces
            },
            new ChartFieldOption
            {
                FieldKey = "sbi",
                DisplayName = "可借車輛數 (sbi)",
                IsDefaultChecked = true,
                SeriesColor = new SolidColorBrush(Color.FromRgb(34, 197, 94)),
                ValueSelector = s => s.AvailableBikes
            },
            new ChartFieldOption
            {
                FieldKey = "bemp",
                DisplayName = "空位數量 (bemp)",
                IsDefaultChecked = true,
                SeriesColor = new SolidColorBrush(Color.FromRgb(249, 115, 22)),
                ValueSelector = s => s.EmptySpaces
            },
            new ChartFieldOption
            {
                FieldKey = "yb2",
                DisplayName = "YouBike 2.0 一般車 (yb2)",
                IsDefaultChecked = false,
                SeriesColor = new SolidColorBrush(Color.FromRgb(59, 130, 246)),
                ValueSelector = s => s.GeneralBikes
            },
            new ChartFieldOption
            {
                FieldKey = "eyb",
                DisplayName = "YouBike 2.0E 電輔車 (eyb)",
                IsDefaultChecked = false,
                SeriesColor = new SolidColorBrush(Color.FromRgb(168, 85, 247)),
                ValueSelector = s => s.ElectricBikes
            }
        };

        public MainWindow()
        {
            InitializeComponent();
            UrlTextBox.Text = DefaultTainanUrl;
            InitializeFieldCheckBoxes();
        }

        private void InitializeFieldCheckBoxes()
        {
            FieldWrapPanel.Children.Clear();
            _fieldCheckBoxes.Clear();

            foreach (ChartFieldOption option in _chartFieldOptions)
            {
                CheckBox cb = new CheckBox
                {
                    Content = option.DisplayName,
                    IsChecked = option.IsDefaultChecked,
                    Tag = option,
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = option.SeriesColor,
                    Margin = new Thickness(0, 4, 18, 4),
                    VerticalContentAlignment = VerticalAlignment.Center
                };

                cb.Checked += FieldCheckBox_Changed;
                cb.Unchecked += FieldCheckBox_Changed;

                _fieldCheckBoxes.Add(cb);
                FieldWrapPanel.Children.Add(cb);
            }
        }

        private async void GetYouBikeButton_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlTextBox.Text.Trim();
            SetLoadingState(true, "資料讀取中.....");
            StatusTextBlock.Text = "正在連線讀取臺南市 YouBike 即時 JSON 資料.....";

            try
            {
                string rawJson = await YouBikeDataService.FetchJsonFromUrlAsync(url);
                await LoadAndDisplayJsonAsync(rawJson, "臺南市即時 API");
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"網址讀取失敗：{ex.Message}";

                MessageBoxResult result = MessageBox.Show(
                    $"無法從網址讀取資料：\n{ex.Message}\n\n是否要改為「開啟本機下載的 .json 檔案」？",
                    "即時連線失敗",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    SetLoadingState(false);
                    OpenLocalJsonFile();
                    return;
                }
            }
            finally
            {
                SetLoadingState(false);
            }
        }

        private void OpenJsonButton_Click(object sender, RoutedEventArgs e)
        {
            OpenLocalJsonFile();
        }

        private async void OpenLocalJsonFile()
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "JSON 檔案 (*.json)|*.json|所有檔案 (*.*)|*.*",
                Title = "選擇本機臺南市 YouBike JSON 檔案"
            };

            if (openFileDialog.ShowDialog() != true)
            {
                StatusTextBlock.Text = "已取消開啟本地 JSON 檔案。";
                return;
            }

            SetLoadingState(true, "資料讀取中.....");
            StatusTextBlock.Text = $"正在讀取本地檔案：{openFileDialog.FileName}";

            try
            {
                string rawJson = await YouBikeDataService.ReadJsonFromFileAsync(openFileDialog.FileName);
                await LoadAndDisplayJsonAsync(rawJson, $"本地檔案 ({System.IO.Path.GetFileName(openFileDialog.FileName)})");
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"本地 JSON 解析失敗：{ex.Message}";
                MessageBox.Show($"讀取本地 JSON 檔案發生錯誤：\n{ex.Message}", "解析失敗", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetLoadingState(false);
            }
        }

        private async Task LoadAndDisplayJsonAsync(string rawJson, string sourceLabel)
        {
            var result = await Task.Run(() => YouBikeDataService.ParseTainanJson(rawJson));

            _allStations = result.Stations;
            _lastUpdatedAt = result.UpdatedAt;

            ContentTextBox.Text = result.PrettyJson;

            _isUpdatingFilters = true;
            var districts = _allStations.Select(s => s.District).Where(d => !string.IsNullOrWhiteSpace(d))
                                        .Distinct().OrderBy(d => d).ToList();
            districts.Insert(0, "全部行政區");
            DistrictComboBox.ItemsSource = districts;
            DistrictComboBox.SelectedIndex = 0;
            StatusFilterComboBox.SelectedIndex = 0;
            SearchTextBox.Text = string.Empty;
            GroupByDistrictCheckBox.IsChecked = true;
            _isUpdatingFilters = false;

            // 若原本已有定位座標，重新載入資料後自動重新計算距離
            if (_userLat.HasValue && _userLng.HasValue)
            {
                ApplyUserLocation(_userLat.Value, _userLng.Value, "已保留定位座標");
                return;
            }

            string timeNote = string.IsNullOrWhiteSpace(_lastUpdatedAt) ? "" : $"（更新時間：{_lastUpdatedAt}）";
            ApplyFilterAndRefreshUI($"讀取完成！來源：{sourceLabel}，共 {_allStations.Count:N0} 筆站點{timeNote}");
        }

        // ====== GPS 定位搜尋相關功能 ======

        /// <summary>
        /// 自動取得使用者位置，並搜尋最近行政區或指定半徑內的 YouBike 站點
        /// </summary>
        private async void GpsLocateButton_Click(object sender, RoutedEventArgs e)
        {
            SetLoadingState(true, "正在定位使用者位置.....");
            StatusTextBlock.Text = "正在讀取使用者目前位置並計算距離.....";

            try
            {
                // 若尚未載入 YouBike 資料，先自動抓取一次即時資料
                if (_allStations.Count == 0)
                {
                    LoadingTextBlock.Text = "資料讀取中.....";
                    string rawJson = await YouBikeDataService.FetchJsonFromUrlAsync(UrlTextBox.Text.Trim());
                    await LoadAndDisplayJsonAsync(rawJson, "臺南市即時 API");
                    LoadingTextBlock.Text = "正在定位使用者位置.....";
                }

                UserLocation loc = await YouBikeDataService.GetCurrentLocationAsync();
                ApplyUserLocation(loc.Latitude, loc.Longitude, loc.Source);
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"定位失敗：{ex.Message}";
                MessageBox.Show(ex.Message, "定位提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            finally
            {
                SetLoadingState(false);
            }
        }

        /// <summary>
        /// 手動輸入「緯度, 經度」（例如從 Google 地圖複製）並套用搜尋
        /// </summary>
        private void ApplyCoordsButton_Click(object sender, RoutedEventArgs e)
        {
            if (_allStations.Count == 0)
            {
                MessageBox.Show("請先點擊「即時取得資料」或「開啟本地 JSON」載入站點資料！", "尚未載入資料", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string[] parts = UserCoordsTextBox.Text.Split(new[] { ',', '，', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 ||
                !double.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out double lat) ||
                !double.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out double lng))
            {
                MessageBox.Show("座標格式不正確，請輸入「緯度, 經度」（例如：23.0226, 120.2266）。", "格式錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ApplyUserLocation(lat, lng, "手動輸入座標");
        }

        /// <summary>
        /// 切換定位範圍模式（最近行政區 / 1~10 公里內 / 不限距離排序）時即時重新套用
        /// </summary>
        private void RadiusComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || _isUpdatingFilters || !_userLat.HasValue || !_userLng.HasValue || _allStations.Count == 0)
                return;

            ApplyUserLocation(_userLat.Value, _userLng.Value, "切換定位搜尋範圍");
        }

        /// <summary>
        /// 清除定位與距離篩選，恢復全部行政區彙總畫面
        /// </summary>
        private void ClearGpsButton_Click(object sender, RoutedEventArgs e)
        {
            _userLat = null;
            _userLng = null;
            UserCoordsTextBox.Text = string.Empty;

            foreach (YouBikeStation s in _allStations)
                s.DistanceKm = null;

            if (_allStations.Count == 0)
            {
                StatusTextBlock.Text = "已清除定位座標。";
                return;
            }

            _isUpdatingFilters = true;
            DistrictComboBox.SelectedIndex = 0;
            GroupByDistrictCheckBox.IsChecked = true;
            _isUpdatingFilters = false;

            ApplyFilterAndRefreshUI("已清除 GPS 定位，恢復臺南市全區顯示");
        }

        private void ApplyUserLocation(double lat, double lng, string sourceLabel)
        {
            _userLat = lat;
            _userLng = lng;
            UserCoordsTextBox.Text = $"{lat:F5}, {lng:F5}";

            // 計算每一站與使用者位置的距離
            foreach (YouBikeStation s in _allStations)
            {
                if (s.Latitude != 0 && s.Longitude != 0)
                    s.DistanceKm = YouBikeDataService.CalculateDistanceKm(lat, lng, s.Latitude, s.Longitude);
                else
                    s.DistanceKm = null;
            }

            YouBikeStation? nearest = _allStations
                .Where(s => s.DistanceKm.HasValue)
                .OrderBy(s => s.DistanceKm!.Value)
                .FirstOrDefault();

            string radiusMode = (RadiusComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "NearestDistrict";

            _isUpdatingFilters = true;
            GroupByDistrictCheckBox.IsChecked = false; // 定位後自動切換為單站明細，由近到遠顯示

            if (radiusMode == "NearestDistrict" && nearest != null)
            {
                DistrictComboBox.SelectedItem = nearest.District;
            }
            else
            {
                DistrictComboBox.SelectedIndex = 0; // 半徑搜尋時不限行政區，跨區找最近站點
            }
            _isUpdatingFilters = false;

            string nearestInfo = nearest != null
                ? $"最近站點：{ShortenName(nearest.StationName, 14)}（{nearest.District}，{nearest.DistanceDisplay}）"
                : "";

            ApplyFilterAndRefreshUI($"{sourceLabel} ({lat:F4}, {lng:F4}) {nearestInfo}");
        }

        // ====== 一般篩選與圖表切換事件 ======

        private void FilterControl_Changed(object sender, RoutedEventArgs e)
        {
            if (_isUpdatingFilters || _allStations.Count == 0) return;

            if (sender == DistrictComboBox || sender == StatusFilterComboBox)
            {
                string dist = DistrictComboBox.SelectedItem?.ToString() ?? "全部行政區";
                string statusText = (StatusFilterComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "全部站點";

                _isUpdatingFilters = true;
                GroupByDistrictCheckBox.IsChecked = (dist == "全部行政區" && statusText == "全部站點" && !_userLat.HasValue);
                _isUpdatingFilters = false;
            }

            ApplyFilterAndRefreshUI("已套用篩選條件");
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isUpdatingFilters || _allStations.Count == 0) return;

            if (!string.IsNullOrWhiteSpace(SearchTextBox.Text) && GroupByDistrictCheckBox.IsChecked == true)
            {
                _isUpdatingFilters = true;
                GroupByDistrictCheckBox.IsChecked = false;
                _isUpdatingFilters = false;
            }

            ApplyFilterAndRefreshUI($"搜尋關鍵字「{SearchTextBox.Text.Trim()}」");
        }

        private void FieldCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (_allStations.Count == 0)
            {
                UpdateStatusWithFields("已調整欄位勾選（尚未載入資料）");
                return;
            }

            UpdateChart();
            UpdateStatusWithFields("已即時更新圖表欄位");
        }

        private void ChartTypeRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;

            if (sender is RadioButton rb && rb.Tag is string chartType)
            {
                _selectedChartType = chartType;
                _selectedChartTypeName = rb.Content?.ToString() ?? chartType;

                if (_allStations.Count > 0)
                    UpdateChart();

                UpdateStatusWithFields($"已切換圖表為「{_selectedChartTypeName}」");
            }
        }

        private void ApplyFilterAndRefreshUI(string actionPrefix)
        {
            string selectedDistrict = DistrictComboBox.SelectedItem?.ToString() ?? "全部行政區";
            string selectedStatus = (StatusFilterComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "全部站點";
            string keyword = SearchTextBox.Text.Trim();
            string radiusMode = (RadiusComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "NearestDistrict";

            IEnumerable<YouBikeStation> query = _allStations;

            if (selectedDistrict != "全部行政區")
                query = query.Where(s => s.District == selectedDistrict);

            if (selectedStatus != "全部站點")
                query = query.Where(s => s.AvailabilityStatus == selectedStatus);

            if (!string.IsNullOrWhiteSpace(keyword))
                query = query.Where(s => s.StationName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                                      || s.Address.Contains(keyword, StringComparison.OrdinalIgnoreCase));

            // 若目前處於定位狀態，套用半徑過濾並由近到遠排序
            if (_userLat.HasValue && _userLng.HasValue)
            {
                if (double.TryParse(radiusMode, NumberStyles.Any, CultureInfo.InvariantCulture, out double maxKm))
                {
                    query = query.Where(s => s.DistanceKm.HasValue && s.DistanceKm.Value <= maxKm);
                }

                query = query.OrderBy(s => s.DistanceKm ?? double.MaxValue);
            }

            _filteredStations = query.ToList();
            RecordDataGrid.ItemsSource = null;
            RecordDataGrid.ItemsSource = _filteredStations;

            UpdateChart();

            int noBikeCount = _filteredStations.Count(s => s.AvailableBikes <= 0);
            int noSpaceCount = _filteredStations.Count(s => s.EmptySpaces <= 0);
            UpdateStatusWithFields($"{actionPrefix} ｜ 符合 {_filteredStations.Count} 站（無車 {noBikeCount} 站、無空位 {noSpaceCount} 站）");
        }

        private void UpdateChart()
        {
            List<ChartFieldOption> selectedFields = GetSelectedFieldOptions();
            SeriesCollection newSeries = new SeriesCollection();

            if (_filteredStations.Count == 0 || selectedFields.Count == 0)
            {
                YouBikeChart.Series = newSeries;
                ChartAxisX.Labels = Array.Empty<string>();
                ChartAxisX.MinValue = double.NaN;
                ChartAxisX.MaxValue = double.NaN;
                return;
            }

            int labelCount;

            if (GroupByDistrictCheckBox.IsChecked == true)
            {
                var grouped = _filteredStations
                    .GroupBy(s => s.District)
                    .OrderByDescending(g => g.Sum(x => x.TotalSpaces))
                    .Take(25)
                    .ToList();

                ChartAxisX.Title = "臺南市行政區（依總車位排序）";
                ChartAxisX.Labels = grouped.Select(g => $"{g.Key}({g.Count()}站)").ToArray();
                labelCount = grouped.Count;
                bool showLabels = grouped.Count <= 15;

                foreach (ChartFieldOption field in selectedFields)
                {
                    var values = grouped.Select(g => g.Sum(field.ValueSelector));
                    newSeries.Add(CreateSeries(field, values, showLabels));
                }
            }
            else
            {
                const int maxDisplayStations = 25;
                var displayList = _filteredStations.Take(maxDisplayStations).ToList();

                string sortNote = _userLat.HasValue ? "依距離由近到遠" : "站點名稱";
                ChartAxisX.Title = _filteredStations.Count > maxDisplayStations
                    ? $"{sortNote}（顯示前 {maxDisplayStations} 站，共 {_filteredStations.Count} 站）"
                    : sortNote;

                ChartAxisX.Labels = displayList.Select(s =>
                    s.DistanceKm.HasValue
                        ? $"{ShortenName(s.StationName, 10)} ({s.DistanceDisplay})"
                        : ShortenName(s.StationName, 12)).ToArray();

                labelCount = displayList.Count;
                bool showLabels = displayList.Count <= 15;

                foreach (ChartFieldOption field in selectedFields)
                {
                    var values = displayList.Select(field.ValueSelector);
                    newSeries.Add(CreateSeries(field, values, showLabels));
                }
            }

            // 修正散佈圖左右留白：讓第 1 站與最後 1 站的點和底部站名完整顯示、不被切掉
            if (_selectedChartType == "Scatter")
            {
                ChartAxisX.MinValue = -0.5;
                ChartAxisX.MaxValue = labelCount - 0.5;
            }
            else
            {
                ChartAxisX.MinValue = double.NaN;
                ChartAxisX.MaxValue = double.NaN;
            }

            YouBikeChart.Series = newSeries;
        }

        private Series CreateSeries(ChartFieldOption field, IEnumerable<double> rawValues, bool showDataLabels)
        {
            var values = new ChartValues<double>(rawValues);

            switch (_selectedChartType)
            {
                case "Line":
                    Brush lineFill = field.SeriesColor.Clone();
                    lineFill.Opacity = 0.15;
                    return new LineSeries
                    {
                        Title = field.DisplayName,
                        Values = values,
                        Stroke = field.SeriesColor,
                        Fill = lineFill,
                        PointGeometrySize = 8,
                        DataLabels = showDataLabels
                    };

                case "StackedColumn":
                    return new StackedColumnSeries
                    {
                        Title = field.DisplayName,
                        Values = values,
                        Fill = field.SeriesColor,
                        DataLabels = showDataLabels
                    };

                case "Scatter":
                    return new ScatterSeries
                    {
                        Title = field.DisplayName,
                        Values = values,
                        Fill = field.SeriesColor,
                        Stroke = Brushes.White,
                        StrokeThickness = 1,
                        MinPointShapeDiameter = 10,
                        MaxPointShapeDiameter = 12,
                        // 散佈圖固定關閉 DataLabels（避免多欄位長文字重疊），改由滑鼠懸停 Tooltip 檢視詳細數值
                        DataLabels = false
                    };

                case "Column":
                default:
                    return new ColumnSeries
                    {
                        Title = field.DisplayName,
                        Values = values,
                        Fill = field.SeriesColor,
                        DataLabels = showDataLabels
                    };
            }
        }

        private List<ChartFieldOption> GetSelectedFieldOptions()
        {
            return _fieldCheckBoxes
                .Where(cb => cb.IsChecked == true && cb.Tag is ChartFieldOption)
                .Select(cb => (ChartFieldOption)cb.Tag)
                .ToList();
        }

        private void UpdateStatusWithFields(string prefix)
        {
            var fieldNames = GetSelectedFieldOptions().Select(f => f.DisplayName).ToList();
            string fieldSummary = fieldNames.Count > 0 ? string.Join("、", fieldNames) : "（未勾選）";
            StatusTextBlock.Text = $"{prefix} ｜ 圖表：{_selectedChartTypeName} ｜ 顯示欄位：{fieldSummary}";
        }

        private void SetLoadingState(bool isLoading, string message = "資料讀取中.....")
        {
            LoadingTextBlock.Text = message;
            LoadingOverlay.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;
            GetYouBikeButton.IsEnabled = !isLoading;
            OpenJsonButton.IsEnabled = !isLoading;
            GpsLocateButton.IsEnabled = !isLoading;
        }

        private static string ShortenName(string text, int maxLength)
        {
            string cleaned = text.Replace("YouBike2.0_", "");
            return cleaned.Length <= maxLength ? cleaned : cleaned.Substring(0, maxLength) + "…";
        }
    }
}