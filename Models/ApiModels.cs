using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace skytech_front.Models
{
    public class Alarm
    {
        [JsonProperty("sno")]
        [JsonPropertyName("sno")]
        public long Sno { get; set; }

        [JsonProperty("name")]
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonProperty("state")]
        [JsonPropertyName("state")]
        public int State { get; set; }

        [JsonProperty("status")]
        [JsonPropertyName("status")]
        public int Status { get; set; }

        [JsonProperty("description")]
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonProperty("timestamp")]
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        [JsonProperty("unitName")]
        [JsonPropertyName("unitName")]
        public string? UnitName { get; set; }

        [JsonProperty("meterName")]
        [JsonPropertyName("meterName")]
        public string? MeterName { get; set; }

        [JsonProperty("branchName")]
        [JsonPropertyName("branchName")]
        public string? BranchName { get; set; }

        [JsonProperty("dataPointName")]
        [JsonPropertyName("dataPointName")]
        public string? DataPointName { get; set; }

        [JsonProperty("dataPointDetailName")]
        [JsonPropertyName("dataPointDetailName")]
        public string? DataPointDetailName { get; set; }

        [JsonProperty("isActive")]
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; }

        // UI helpers
        public string FormattedTime => Timestamp == DateTime.MinValue ? "-" : Timestamp.ToString("dd.MM.yyyy HH:mm");
        public string DisplayUnit  => !string.IsNullOrWhiteSpace(MeterName) ? MeterName.Trim()
                                   : !string.IsNullOrWhiteSpace(UnitName)  ? UnitName.Trim() : "-";
        public string DisplayBranch => BranchName ?? "-";
        public string ShortDesc => Description != null && Description.Length > 80
                                   ? Description[..77] + "..." : Description ?? "-";
    }

    public class ConsumptionData
    {
        [JsonProperty("readingTypeId")]
        [JsonPropertyName("readingTypeId")]
        public int ReadingTypeId { get; set; }

        [JsonProperty("typeName")]
        [JsonPropertyName("typeName")]
        public string? TypeName { get; set; }

        [JsonProperty("dateandValue")]
        [JsonPropertyName("dateandValue")]
        public List<DateValuePair> DateAndValue { get; set; }
    }

    public class SensorData
    {
        [JsonProperty("timestamp")]
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        [JsonProperty("value")]
        [JsonPropertyName("value")]
        public double Value { get; set; }

        [JsonProperty("branchName")]
        [JsonPropertyName("branchName")]
        public string? BranchName { get; set; }
    }

    public class ThingType
    {
        [JsonProperty("sno")]
        [JsonPropertyName("sno")]
        public int Sno { get; set; }

        [JsonProperty("name")]
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonProperty("typeName")]
        [JsonPropertyName("typeName")]
        public string? TypeName { get; set; }
    }

    public class Branch
    {
        [JsonProperty("sno")]
        [JsonPropertyName("sno")]
        public int Sno { get; set; }

        [JsonProperty("name")]
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    public class Thing
    {
        [JsonProperty("sno")]
        [JsonPropertyName("sno")]
        public int Sno { get; set; }

        [JsonProperty("meterName")]
        [JsonPropertyName("meterName")]
        public string? Name { get; set; }
        
        [JsonProperty("typeId")]
        [JsonPropertyName("typeId")]
        public int TypeId { get; set; }

        [JsonProperty("serialNo")]
        [JsonPropertyName("serialNo")]
        public string? SerialNo { get; set; }

        [JsonProperty("dataPointId")]
        [JsonPropertyName("dataPointId")]
        public int DataPointId { get; set; }
    }

    public class CustomData
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("branchName")]
        public string BranchName { get; set; }

        [JsonPropertyName("typeName")]
        public string TypeName { get; set; }

        [JsonPropertyName("unit")]
        public string Unit { get; set; }

        [JsonPropertyName("branchId")]
        public int BranchId { get; set; }

        [JsonPropertyName("readingTypeId")]
        public int ReadingTypeId { get; set; }

        [JsonPropertyName("dateAndValue")]
        public List<DateValuePair> DateAndValue { get; set; }
    }

    public class DateValuePair
    {
        [JsonPropertyName("item1")]
        public DateTime Item1 { get; set; }   // Tarih

        [JsonPropertyName("item2")]
        public double Item2 { get; set; }     // Değer
    }

    public class LocationTree
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; }

        [JsonPropertyName("children")]
        public List<LocationTree> Children { get; set; }
    }

    public class FlatLocationItem
    {
        public int Id { get; set; }
        public string Text { get; set; }
        public string Indent { get; set; }
        public bool IsLeaf { get; set; }
    }

    public class DataPointDetail
    {
        [JsonProperty("sno")]
        [JsonPropertyName("sno")]
        public int Sno { get; set; }

        [JsonProperty("name")]
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }
}

