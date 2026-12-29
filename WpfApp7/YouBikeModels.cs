using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace WpfApp7
{
    public class TainanApiResponse
    {
        [JsonPropertyName("data")]
        public YouBikeDataWrapper? Data { get; set; }
    }

    public class YouBikeDataWrapper
    {
        [JsonPropertyName("retCode")]
        public int RetCode { get; set; }

        [JsonPropertyName("updated_at")]
        public string UpdatedAt { get; set; } = string.Empty;

        [JsonPropertyName("retVal")]
        public List<YouBikeStation> RetVal { get; set; } = new List<YouBikeStation>();
    }

    public class YouBikeStation
    {
        [JsonPropertyName("sno")]
        public string StationNo { get; set; } = string.Empty;

        [JsonPropertyName("sna")]
        public string StationName { get; set; } = string.Empty;

        [JsonPropertyName("sarea")]
        public string District { get; set; } = string.Empty;

        [JsonPropertyName("ar")]
        public string Address { get; set; } = string.Empty;

        [JsonPropertyName("lat")]
        [JsonConverter(typeof(FlexibleDoubleConverter))]
        public double Latitude { get; set; }

        [JsonPropertyName("lng")]
        [JsonConverter(typeof(FlexibleDoubleConverter))]
        public double Longitude { get; set; }

        [JsonPropertyName("tot")]
        [JsonConverter(typeof(FlexibleIntConverter))]
        public int TotalSpaces { get; set; }

        [JsonPropertyName("sbi")]
        [JsonConverter(typeof(FlexibleIntConverter))]
        public int AvailableBikes { get; set; }

        [JsonPropertyName("bemp")]
        [JsonConverter(typeof(FlexibleIntConverter))]
        public int EmptySpaces { get; set; }

        [JsonPropertyName("act")]
        [JsonConverter(typeof(FlexibleIntConverter))]
        public int Status { get; set; } = 1;

        [JsonPropertyName("mday")]
        public string UpdateTime { get; set; } = string.Empty;

        [JsonPropertyName("sbi_detail")]
        public SbiDetail? Detail { get; set; }

        public int GeneralBikes => Detail?.Yb2 ?? 0;
        public int ElectricBikes => Detail?.Eyb ?? 0;

        /// <summary>
        /// 與使用者定位位置的直線距離（單位：公里）
        /// </summary>
        [JsonIgnore]
        public double? DistanceKm { get; set; }

        /// <summary>
        /// 供 DataGrid 顯示的友善距離文字（小於 1 公里顯示公尺）
        /// </summary>
        [JsonIgnore]
        public string DistanceDisplay
        {
            get
            {
                if (!DistanceKm.HasValue) return "-";
                if (DistanceKm.Value < 1.0) return $"{DistanceKm.Value * 1000:F0} m";
                return $"{DistanceKm.Value:F2} km";
            }
        }

        public string AvailabilityStatus
        {
            get
            {
                if (Status != 1) return "暫停營運";
                if (AvailableBikes <= 0) return "無車可借";
                if (EmptySpaces <= 0) return "無空位可還";
                return "正常有車";
            }
        }
    }

    public class SbiDetail
    {
        [JsonPropertyName("yb2")]
        [JsonConverter(typeof(FlexibleIntConverter))]
        public int Yb2 { get; set; }

        [JsonPropertyName("eyb")]
        [JsonConverter(typeof(FlexibleIntConverter))]
        public int Eyb { get; set; }
    }

    public class FlexibleIntConverter : JsonConverter<int>
    {
        public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int num))
                return num;
            if (reader.TokenType == JsonTokenType.String && int.TryParse(reader.GetString(), out int parsed))
                return parsed;
            return 0;
        }

        public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(value);
        }
    }

    public class FlexibleDoubleConverter : JsonConverter<double>
    {
        public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetDouble(out double num))
                return num;
            if (reader.TokenType == JsonTokenType.String &&
                double.TryParse(reader.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out double parsed))
                return parsed;
            return 0.0;
        }

        public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(value);
        }
    }

    public class UserLocation
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string City { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
    }

    public class ChartFieldOption
    {
        public string FieldKey { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool IsDefaultChecked { get; set; }
        public Brush SeriesColor { get; set; } = Brushes.DodgerBlue;
        public Func<YouBikeStation, double> ValueSelector { get; set; } = _ => 0;
    }
}