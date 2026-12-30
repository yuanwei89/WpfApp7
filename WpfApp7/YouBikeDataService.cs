using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading.Tasks;

namespace WpfApp7
{
    public static class YouBikeDataService
    {
        private static readonly HttpClient _httpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(20)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 WpfTainanYouBike/1.0");
            return client;
        }

        public static async Task<string> FetchJsonFromUrlAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentException("請先輸入臺南市 YouBike JSON 網址。");

            using HttpResponseMessage response = await _httpClient.GetAsync(url);

            if (response.StatusCode == (HttpStatusCode)429)
                throw new HttpRequestException("API 讀取次數超過上限（HTTP 429），請改用本地 JSON 檔案。");

            response.EnsureSuccessStatusCode();

            string content = await response.Content.ReadAsStringAsync();
            if (content.TrimStart().StartsWith("<", StringComparison.Ordinal))
                throw new InvalidDataException("此網址回傳的是網頁 (HTML) 而非 JSON 檔案，請確認是否為 API 端點。");

            return content;
        }

        public static async Task<string> ReadJsonFromFileAsync(string filePath)
        {
            return await File.ReadAllTextAsync(filePath);
        }

        public static (List<YouBikeStation> Stations, string UpdatedAt, string PrettyJson) ParseTainanJson(string rawJson)
        {
            var readOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            List<YouBikeStation>? stations = null;
            string updatedAt = string.Empty;

            if (rawJson.TrimStart().StartsWith("{", StringComparison.Ordinal))
            {
                TainanApiResponse? apiResponse = JsonSerializer.Deserialize<TainanApiResponse>(rawJson, readOptions);
                if (apiResponse?.Data?.RetVal != null && apiResponse.Data.RetVal.Count > 0)
                {
                    stations = apiResponse.Data.RetVal;
                    updatedAt = apiResponse.Data.UpdatedAt;
                }
            }

            if (stations == null && rawJson.TrimStart().StartsWith("[", StringComparison.Ordinal))
            {
                stations = JsonSerializer.Deserialize<List<YouBikeStation>>(rawJson, readOptions);
            }

            if (stations == null || stations.Count == 0)
                throw new JsonException("找不到有效的臺南市 YouBike 站點資料（retVal 為空）。");

            using JsonDocument doc = JsonDocument.Parse(rawJson);
            var prettyOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
            };
            string prettyJson = JsonSerializer.Serialize(doc.RootElement, prettyOptions);

            return (stations, updatedAt, prettyJson);
        }

        /// <summary>
        /// 優先使用 Windows 系統原生定位 (Wi-Fi / 系統預設位置)，失敗才退回網路 IP 定位
        /// </summary>
        public static async Task<UserLocation> GetCurrentLocationAsync()
        {
            // 優先來源：Windows 原生定位服務 (Geolocator)
            try
            {
                var accessStatus = await Windows.Devices.Geolocation.Geolocator.RequestAccessAsync();
                if (accessStatus == Windows.Devices.Geolocation.GeolocationAccessStatus.Allowed)
                {
                    var geolocator = new Windows.Devices.Geolocation.Geolocator
                    {
                        DesiredAccuracyInMeters = 100
                    };

                    var pos = await geolocator.GetGeopositionAsync(
                        maximumAge: TimeSpan.FromMinutes(5),
                        timeout: TimeSpan.FromSeconds(10));

                    return new UserLocation
                    {
                        Latitude = pos.Coordinate.Point.Position.Latitude,
                        Longitude = pos.Coordinate.Point.Position.Longitude,
                        City = "臺南市",
                        Source = "Windows 系統精準定位"
                    };
                }
            }
            catch
            {
                // 若未開啟 Windows 定位權限或環境不支援，往下改用 IP 定位備援
            }

            // 備援來源 1：ipwho.is
            try
            {
                string json = await _httpClient.GetStringAsync("https://ipwho.is/");
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                if (root.TryGetProperty("success", out var ok) && ok.GetBoolean())
                {
                    return new UserLocation
                    {
                        Latitude = root.GetProperty("latitude").GetDouble(),
                        Longitude = root.GetProperty("longitude").GetDouble(),
                        City = root.TryGetProperty("city", out var c) ? (c.GetString() ?? "") : "",
                        Source = "網路 IP 定位 (ipwho.is，可能有誤差)"
                    };
                }
            }
            catch
            {
            }

            // 備援來源 2：ip-api.com
            try
            {
                string json = await _httpClient.GetStringAsync("http://ip-api.com/json/?fields=status,lat,lon,city");
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                if (root.TryGetProperty("status", out var st) && st.GetString() == "success")
                {
                    return new UserLocation
                    {
                        Latitude = root.GetProperty("lat").GetDouble(),
                        Longitude = root.GetProperty("lon").GetDouble(),
                        City = root.TryGetProperty("city", out var c) ? (c.GetString() ?? "") : "",
                        Source = "網路 IP 定位 (ip-api，可能有誤差)"
                    };
                }
            }
            catch
            {
            }

            throw new Exception("無法取得目前位置，請確認 Windows 定位服務已開啟，或手動輸入「緯度, 經度」後點擊套用。");
        }

        /// <summary>
        /// 使用 Haversine 公式計算兩組經緯度之間的地球表面直線距離（公里）
        /// </summary>
        public static double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double earthRadiusKm = 6371.0;
            double dLat = DegreesToRadians(lat2 - lat1);
            double dLon = DegreesToRadians(lon2 - lon1);

            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return earthRadiusKm * c;
        }

        private static double DegreesToRadians(double deg) => deg * Math.PI / 180.0;
    }
}