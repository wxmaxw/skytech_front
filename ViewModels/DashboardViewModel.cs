using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using skytech_front.Models;
using System.Linq;
using System;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace skytech_front.ViewModels
{
    public partial class DashboardViewModel : ViewModelBase
    {
        [ObservableProperty] private double? _currentTemperature;
        [ObservableProperty] private double? _innerTemperature;
        [ObservableProperty] private double? _targetTemperature;
        [ObservableProperty] private List<FlatLocationItem> _flatBranches = new();
        [ObservableProperty] private FlatLocationItem _selectedBranch;
        [ObservableProperty] private double? _humidity;
        [ObservableProperty] private int? _aqi;
        [ObservableProperty] private string _efficiency = "-";
        [ObservableProperty] private double _efficiencyValue;
        [ObservableProperty] private string _efficiencyStatus = "-";
        [ObservableProperty] private ISeries[] _consumptionSeries = Array.Empty<ISeries>();
[ObservableProperty] private Axis[] _xAxes = new Axis[] { new Axis() };
[ObservableProperty] private Axis[] _yAxes = new Axis[] { new Axis() };
        [ObservableProperty] private DateTime? _selectedDate = DateTime.Today;

        partial void OnSelectedDateChanged(DateTime? value)
        {
            LoadDataAsync();
        }

        partial void OnSelectedBranchChanged(FlatLocationItem value)
        {
            if (value != null)
                LoadDataAsync();
        }

        public ObservableCollection<ConsumptionData> WeeklyConsumption { get; } = new();

        public DashboardViewModel()
        {
            LoadDataAsync();
        }

        private async void LoadDataAsync()
        {
            try
            {
                await App.AuthService.EnsureAuthenticated();

                // Location Tree — sadece ilk seferinde yükle
                if (FlatBranches.Count == 0)
                {
                    try
                    {
                        var tree = await App.Api.GetLocationTree();
                        if (tree != null)
                        {
                            var flat = new List<FlatLocationItem>();
                            FlattenTree(tree, flat, 0);
                            FlatBranches = flat;
                            SelectedBranch = flat.FirstOrDefault(x => x.IsLeaf) ?? flat.FirstOrDefault();
                            return;
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Console.Error.WriteLine($"LocationTree Load Error: {ex.Message}");
                    }
                }

                var selectedDate = SelectedDate ?? DateTime.Today;
                var endDate = selectedDate.ToString("yyyy-MM-dd");
                var startDate = selectedDate.AddDays(-7).ToString("yyyy-MM-dd");

                var locationIds = SelectedBranch != null ? new[] { SelectedBranch.Id } : null;

                System.Console.Error.WriteLine($"[BRANCH] Seçili şube: {SelectedBranch?.Text} (id={SelectedBranch?.Id})");

                // 1. Fetch Air Quality
                try
                {
                    var airData = await App.Api.GetAirQuality(
                        StartDate: startDate,
                        LocationTreeIds: locationIds);

                    Aqi = airData != null && airData.Count > 0
                        ? (int)airData[airData.Count - 1].Value
                        : null;
                }
                catch { Aqi = null; }

                // 2. Fetch Electric Consumption
                // 2. Fetch Electric Consumption
try
{
    var consData = await App.Api.GetElectricConsumption(
        StartDate: startDate,
        EndDate: selectedDate.AddDays(1).ToString("yyyy-MM-dd"), // API exclusive → +1 gün ile seçilen gün dahil edilir
        LocationTreeIds: locationIds);

    if (consData != null)
    {
        // ReadingTypeId=76 → Toplam Tüketim
        var totalCons = consData.FirstOrDefault(x => x.ReadingTypeId == 76);

        if (totalCons?.DateAndValue != null)
        {
            var values = totalCons.DateAndValue.Select(x => x.Item2).ToArray();
            var labels = totalCons.DateAndValue.Select(x =>
                x.Item1.ToString("dd MMM")).ToArray();

            ConsumptionSeries = new ISeries[]
            {
                new LineSeries<double>
                {
                    Values = values,
                    Name = "Toplam Tüketim (kWh)",
                    Stroke = new SolidColorPaint(new SKColor(59, 130, 246), 3),
                    Fill = new SolidColorPaint(new SKColor(59, 130, 246, 40)),
                    GeometrySize = 8,
                    GeometryStroke = new SolidColorPaint(new SKColor(59, 130, 246), 2),
                    GeometryFill = new SolidColorPaint(SKColors.White),
                }
            };

            XAxes = new Axis[]
            {
                new Axis
                {
                    Labels = labels,
                    LabelsRotation = 15,
                    TextSize = 11,
                }
            };
        }
    }
}
catch (Exception ex)
{
    System.Console.Error.WriteLine($"Consumption Error: {ex.Message}");
}

                // 3. Efficiency (API yok)
                Efficiency = "-";
                EfficiencyValue = 0;
                EfficiencyStatus = "-";

                // 4. Fetch Temperature Data
                try
                {
                    var customData = await App.Api.GetCustomData(
                        StartDate: startDate,
                        EndDate: selectedDate.AddDays(1).ToString("yyyy-MM-dd"), // API exclusive → seçilen günü dahil etmek için +1
                        DateRangeType: 1,
                        ReadingTypeIds: new[] { 282, 1141, 739 },
                        LocationTreeIds: locationIds);

                    if (customData != null)
                    {
                        foreach (var d in customData)
                            System.Console.Error.WriteLine($"[CUSTOM] id={d.ReadingTypeId} name={d.TypeName}");

                        var temp = customData.FirstOrDefault(x => x.ReadingTypeId == 282);
                        System.Console.Error.WriteLine($"[282] bulundu mu: {temp != null}");

                        CurrentTemperature = temp?.DateAndValue?.LastOrDefault()?.Item2;

                        var innerTemp = customData.FirstOrDefault(x => x.ReadingTypeId == 1141);
                        InnerTemperature = innerTemp?.DateAndValue?.LastOrDefault()?.Item2;

                        var targetTemp = customData.FirstOrDefault(x => x.ReadingTypeId == 739);
                        TargetTemperature = targetTemp?.DateAndValue?.LastOrDefault()?.Item2;

                        System.Console.Error.WriteLine($"[TEMP] Dış: {CurrentTemperature}, İç: {InnerTemperature}, Hedef: {TargetTemperature}");
                    }
                    else
                    {
                        System.Console.Error.WriteLine("[CUSTOM] customData NULL geldi!");
                    }
                }
                catch (Exception ex)
                {
                    System.Console.Error.WriteLine($"Temperature Load Error: {ex.Message}");
                    CurrentTemperature = null;
                }
            }
            catch (Exception ex)
            {
                System.Console.Error.WriteLine($"Dashboard Load Error: {ex.Message}");
            }
        }

        private void FlattenTree(List<LocationTree> nodes, List<FlatLocationItem> result, int depth)
        {
            if (nodes == null) return;
            foreach (var node in nodes)
            {
                result.Add(new FlatLocationItem
                {
                    Id = node.Id,
                    Text = node.Text,
                    Indent = new string(' ', depth * 4),
                    IsLeaf = node.Children == null || node.Children.Count == 0
                });
                FlattenTree(node.Children, result, depth + 1);
            }
        }
    }
}