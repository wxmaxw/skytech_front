using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using skytech_front.Models;
using System.Threading.Tasks;
using System;
using System.Linq;

namespace skytech_front.ViewModels
{
    public partial class UnitsViewModel : ViewModelBase
    {
        // Tüm cihazlar (ham liste)
        private List<Thing> _allUnits = new();
        private List<ThingType> _unitTypes = new();
        private List<DataPointDetail> _datapoints = new();

        // Filtrelenmiş liste — DataGrid'e bağlı
        public ObservableCollection<Thing> FilteredUnits { get; } = new();

        // Filtreler
        [ObservableProperty] private List<FlatLocationItem> _flatBranches = new();
        [ObservableProperty] private FlatLocationItem? _selectedBranch;
        [ObservableProperty] private List<ThingType> _availableTypes = new();
        [ObservableProperty] private ThingType? _selectedType;

        // Seçili cihaz bilgileri
        [ObservableProperty] private Thing? _selectedUnit;
        [ObservableProperty] private string _selectedUnitSno = "-";
        [ObservableProperty] private string _selectedUnitTypeName = "-";
        [ObservableProperty] private string _selectedUnitDataPointName = "-";
        [ObservableProperty] private string _selectedUnitRealSerialNo = "-";
        [ObservableProperty] private double? _targetTemperature;
        [ObservableProperty] private string? _selectedMode;   // null → UI'da gösterilmez
        [ObservableProperty] private bool _hasModes = false;  // Çalışma Modu paneli visibility
        public ObservableCollection<string> FanSpeeds { get; } = new();

        partial void OnSelectedBranchChanged(FlatLocationItem? value) => ApplyFilter();
        partial void OnSelectedTypeChanged(ThingType? value) => ApplyFilter();

        partial void OnSelectedUnitChanged(Thing? value)
        {
            if (value == null) return;
            SelectedUnitSno = value.Sno.ToString();
            SelectedUnitRealSerialNo = value.SerialNo ?? "-";
            var type = _unitTypes.Find(x => x.Sno == value.TypeId);
            SelectedUnitTypeName = type?.TypeName ?? type?.Name ?? value.TypeId.ToString();
            var dp = _datapoints.Find(x => x.Sno == value.DataPointId);
            SelectedUnitDataPointName = dp?.Name ?? value.DataPointId.ToString();

            // Çalışma Modu: sadece klima tipi cihazlarda (typeId=46 → Hava Perdesi vb.) mod anlamlı
            // typeName içinde ilgili anahtar kelimelere göre modu belirle
            var typeName = SelectedUnitTypeName.ToLowerInvariant();
            if (typeName.Contains("klima") || typeName.Contains("hava") || typeName.Contains("split"))
            {
                HasModes = true;
                SelectedMode = "SOĞUTMA"; // Gerçek uygulamada API'den gelecek
            }
            else
            {
                HasModes = false;
                SelectedMode = null;
            }
        }

        private void ApplyFilter()
        {
            FilteredUnits.Clear();
            var filtered = _allUnits.AsEnumerable();
            if (SelectedType != null)
                filtered = filtered.Where(u => u.TypeId == SelectedType.Sno);
            foreach (var u in filtered)
                FilteredUnits.Add(u);
            if (FilteredUnits.Count > 0) SelectedUnit = FilteredUnits[0];
        }

        [RelayCommand]
        private void ClearTypeFilter() { SelectedType = null; }

        public UnitsViewModel() => LoadDataAsync();

        private async void LoadDataAsync()
        {
            try
            {
                await App.AuthService.EnsureAuthenticated();
                try { _unitTypes = await App.Api.GetThingTypes(); } catch { }
                try { _datapoints = await App.Api.GetDatapointDetail(); } catch { }

                // Location Tree
                try
                {
                    var tree = await App.Api.GetLocationTree();
                    if (tree != null)
                    {
                        var flat = new List<FlatLocationItem>();
                        FlattenTree(tree, flat, 0);
                        FlatBranches = flat;
                        SelectedBranch = flat.FirstOrDefault(x => x.IsLeaf) ?? flat.FirstOrDefault();
                    }
                } catch { }

                // Cihazlar
                var units = await App.Api.GetThings();
                if (units != null)
                {
                    _allUnits = units;
                    // Cihaz tipi filtre listesi (tüm benzersiz tipler)
                    var typeIds = units.Select(u => u.TypeId).Distinct();
                    AvailableTypes = _unitTypes.Where(t => typeIds.Contains(t.Sno)).ToList();
                    ApplyFilter();
                }
            }
            catch { }
        }

        private void FlattenTree(List<LocationTree> nodes, List<FlatLocationItem> result, int depth)
        {
            if (nodes == null) return;
            foreach (var node in nodes)
            {
                result.Add(new FlatLocationItem
                {
                    Id = node.Id, Text = node.Text,
                    Indent = new string(' ', depth * 4),
                    IsLeaf = node.Children == null || node.Children.Count == 0
                });
                FlattenTree(node.Children, result, depth + 1);
            }
        }
    }

    public partial class AnalyticsViewModel : ViewModelBase
    {
        // Ham liste (filtreleme için)
        private List<Alarm> _allAlarms = new();

        // DataGrid'e bağlı filtrelenmiş liste
        public ObservableCollection<Alarm> FaultLogs { get; } = new();

        // Özet kartlar
        [ObservableProperty] private int _totalAlarms;
        [ObservableProperty] private int _safeCount;
        [ObservableProperty] private int _criticalCount;
        [ObservableProperty] private int _activeCount;

        // Filtre
        [ObservableProperty] private string _filterText = "";
        [ObservableProperty] private string _selectedStatus = "Tümü";
        public List<string> StatusOptions { get; } = new() { "Tümü", "Güvenli", "Kritik", "Aktif" };

        // Seçili alarm detayı
        [ObservableProperty] private Alarm? _selectedAlarm;
        [ObservableProperty] private bool _hasSelectedAlarm;

        partial void OnFilterTextChanged(string value) => ApplyFilter();
        partial void OnSelectedStatusChanged(string value) => ApplyFilter();
        partial void OnSelectedAlarmChanged(Alarm? value) => HasSelectedAlarm = value != null;

        public AnalyticsViewModel() => LoadDataAsync();

        [RelayCommand]
        private void Refresh() => LoadDataAsync();

        private async void LoadDataAsync()
        {
            try
            {
                await App.AuthService.EnsureAuthenticated();
                var startDate = DateTime.Now.AddMonths(-1).ToString("yyyy-MM-dd");
                var alarms = await App.Api.GetAlarms(startDate);
                if (alarms != null)
                {
                    _allAlarms = alarms;
                    ComputeSummary();
                    ApplyFilter();
                }
            }
            catch { }
        }

        private void ComputeSummary()
        {
            TotalAlarms   = _allAlarms.Count;
            SafeCount     = _allAlarms.Count(a => a.Status == 0);
            CriticalCount = _allAlarms.Count(a => a.Status != 0);
            ActiveCount   = _allAlarms.Count(a => a.IsActive);
        }

        private void ApplyFilter()
        {
            var q = _allAlarms.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(FilterText))
                q = q.Where(a => (a.Name        ?? "").Contains(FilterText, StringComparison.OrdinalIgnoreCase)
                               || (a.DisplayUnit ?? "").Contains(FilterText, StringComparison.OrdinalIgnoreCase)
                               || (a.BranchName  ?? "").Contains(FilterText, StringComparison.OrdinalIgnoreCase)
                               || (a.Description ?? "").Contains(FilterText, StringComparison.OrdinalIgnoreCase));
            if (SelectedStatus == "Güvenli")   q = q.Where(a => a.Status == 0);
            if (SelectedStatus == "Kritik")    q = q.Where(a => a.Status != 0);
            if (SelectedStatus == "Aktif")     q = q.Where(a => a.IsActive);

            FaultLogs.Clear();
            foreach (var a in q.OrderByDescending(a => a.Timestamp))
                FaultLogs.Add(a);
        }
    }

    public partial class SchedulesViewModel : ViewModelBase
    {
        public ObservableCollection<string> Days { get; } = new();
        public SchedulesViewModel() { }
    }

    public partial class AnalysisViewModel : ViewModelBase
    {
        // Filtreler
        [ObservableProperty] private List<FlatLocationItem> _flatBranches = new();
        [ObservableProperty] private FlatLocationItem? _selectedBranch;
        [ObservableProperty] private DateTime? _startDate = DateTime.Today;
        [ObservableProperty] private DateTime? _endDate = DateTime.Today;
        [ObservableProperty] private bool _isHourly = true;

        // Elektrik Sekmesi
        [ObservableProperty] private LiveChartsCore.ISeries[] _consumptionSeries = Array.Empty<LiveChartsCore.ISeries>();
        [ObservableProperty] private LiveChartsCore.ISeries[] _tariffSeries = Array.Empty<LiveChartsCore.ISeries>();
        [ObservableProperty] private LiveChartsCore.ISeries[] _demandSeries = Array.Empty<LiveChartsCore.ISeries>();
        [ObservableProperty] private LiveChartsCore.SkiaSharpView.Axis[] _xAxes = new[] { new LiveChartsCore.SkiaSharpView.Axis() };
        [ObservableProperty] private string _totalConsumption = "-";
        [ObservableProperty] private string _peakDemand = "-";
        [ObservableProperty] private string _t1Sum = "-";
        [ObservableProperty] private string _t2Sum = "-";
        [ObservableProperty] private string _t3Sum = "-";

        // İklim Sekmesi
        [ObservableProperty] private LiveChartsCore.ISeries[] _temperatureSeries = Array.Empty<LiveChartsCore.ISeries>();
        [ObservableProperty] private LiveChartsCore.ISeries[] _co2Series = Array.Empty<LiveChartsCore.ISeries>();
        [ObservableProperty] private LiveChartsCore.SkiaSharpView.Axis[] _xAxesClimate = new[] { new LiveChartsCore.SkiaSharpView.Axis() };
        [ObservableProperty] private string _avgInnerTemp = "-";
        [ObservableProperty] private string _avgTargetTemp = "-";
        [ObservableProperty] private string _avgCo2 = "-";
        [ObservableProperty] private string _avgOuterTemp = "-";

        // Üretim Sekmesi
        [ObservableProperty] private LiveChartsCore.ISeries[] _productionSeries = Array.Empty<LiveChartsCore.ISeries>();
        [ObservableProperty] private LiveChartsCore.ISeries[] _reactiveSeries = Array.Empty<LiveChartsCore.ISeries>();
        [ObservableProperty] private LiveChartsCore.SkiaSharpView.Axis[] _xAxesProduction = new[] { new LiveChartsCore.SkiaSharpView.Axis() };
        [ObservableProperty] private string _totalProduction = "-";
        [ObservableProperty] private string _maxDailyProduction = "-";
        [ObservableProperty] private string _avgInductive = "-";
        [ObservableProperty] private string _avgCapacitive = "-";

        partial void OnSelectedBranchChanged(FlatLocationItem? value) { if (value != null) LoadDataAsync(); }
        // Tarih değişiminde otomatik yükleme KALDIRILDI — kullanıcı Ara butonuna basmalı
        partial void OnIsHourlyChanged(bool value) => LoadDataAsync();

        [RelayCommand]
        private void Search() => LoadDataAsync();

        public AnalysisViewModel() => LoadDataAsync();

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
                            SelectedBranch = flat.Find(x => x.IsLeaf) ?? flat.FirstOrDefault();
                            return; // OnSelectedBranchChanged ile tekrar tetiklenecek
                        }
                    }
                    catch (Exception ex) { System.Console.Error.WriteLine($"[Analysis] Tree Error: {ex.Message}"); }
                }

                var start = StartDate ?? DateTime.Today;
                var end = EndDate ?? DateTime.Today;
                var dateRangeType = IsHourly ? 0 : 1;
                var labelFormat = IsHourly ? "HH:mm" : "dd MMM";
                var locationIds = SelectedBranch != null ? new[] { SelectedBranch.Id } : null;

                // API her iki tarihi de HARIÇ tutar (exclusive). 
                // Kullanıcının seçtiği tarihleri DAHIL etmek için 1 gün kaydırıyoruz.
                var apiStart = start.AddDays(-1).ToString("yyyy-MM-dd");
                var apiEnd = end.AddDays(1).ToString("yyyy-MM-dd");

                var allIds = new[] { 76, 1, 2, 3, 472, 739, 1141, 282, 732, 947, 944, 8, 9, 10, 11 };
                var data = await App.Api.GetCustomData(
                    StartDate: apiStart,
                    EndDate: apiEnd,
                    DateRangeType: dateRangeType,
                    ReadingTypeIds: allIds,
                    LocationTreeIds: locationIds);

                if (data == null) return;

                CustomData? Get(int id) => data.Find(x => x.ReadingTypeId == id);
                double[] Vals(int id) => Get(id)?.DateAndValue?.Select(x => x.Item2).ToArray() ?? Array.Empty<double>();
                string[] Lbls(int id) => Get(id)?.DateAndValue?.Select(x => x.Item1.ToString(labelFormat)).ToArray() ?? Array.Empty<string>();

                var baseLabels = Lbls(76).Length > 0 ? Lbls(76) : (Lbls(1141).Length > 0 ? Lbls(1141) : Lbls(947));

                // Saatlik modda çok fazla etiket olunca sadece her 2. tanesini göster
                string[] SparsifyLabels(string[] labels)
                {
                    if (!IsHourly || labels.Length <= 12) return labels;
                    return labels.Select((lbl, i) => i % 2 == 0 ? lbl : "").ToArray();
                }

                LiveChartsCore.SkiaSharpView.Axis MakeAxis(string[] labels) => new LiveChartsCore.SkiaSharpView.Axis
                {
                    Labels = SparsifyLabels(labels),
                    LabelsRotation = IsHourly ? 90 : 15,
                    TextSize = 9,
                    SeparatorsPaint = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(SkiaSharp.SKColors.Gray.WithAlpha(30))
                };

                // ============ ELEKTRİK ============
                var v76 = Vals(76);
                var v472 = Vals(472);
                TotalConsumption = v76.Length > 0 ? $"{v76.Sum():F1} kWh" : "-";
                PeakDemand = v472.Length > 0 ? $"{v472.Max():F0} kW" : "-";
                T1Sum = Vals(1).Length > 0 ? $"{Vals(1).Sum():F2} kWh" : "-";
                T2Sum = Vals(2).Length > 0 ? $"{Vals(2).Sum():F2} kWh" : "-";
                T3Sum = Vals(3).Length > 0 ? $"{Vals(3).Sum():F2} kWh" : "-";

                ConsumptionSeries = new LiveChartsCore.ISeries[]
                {
                    new LiveChartsCore.SkiaSharpView.LineSeries<double>
                    {
                        Values = v76, Name = "Toplam Tüketim (kWh)",
                        Stroke = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(239, 68, 68), 2),
                        Fill = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(239, 68, 68, 50)),
                        GeometrySize = 0,
                    }
                };
                TariffSeries = new LiveChartsCore.ISeries[]
                {
                    new LiveChartsCore.SkiaSharpView.StackedColumnSeries<double> { Values = Vals(1), Name = "T1", Fill = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(59, 130, 246)), Stroke = null },
                    new LiveChartsCore.SkiaSharpView.StackedColumnSeries<double> { Values = Vals(2), Name = "T2", Fill = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(168, 85, 247)), Stroke = null },
                    new LiveChartsCore.SkiaSharpView.StackedColumnSeries<double> { Values = Vals(3), Name = "T3", Fill = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(245, 158, 11)), Stroke = null },
                };
                DemandSeries = new LiveChartsCore.ISeries[]
                {
                    new LiveChartsCore.SkiaSharpView.LineSeries<double>
                    {
                        Values = v472, Name = "Demand (kW)",
                        Stroke = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(251, 146, 60), 2),
                        Fill = null, GeometrySize = 6,
                        GeometryStroke = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(251, 146, 60), 2),
                        GeometryFill = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(SkiaSharp.SKColors.White),
                    }
                };
                XAxes = new[] { MakeAxis(Lbls(76).Length > 0 ? Lbls(76) : baseLabels) };

                // ============ İKLİM ============
                var v1141 = Vals(1141); var v739 = Vals(739);
                var v282 = Vals(282); var v732 = Vals(732);
                AvgInnerTemp = v1141.Length > 0 ? $"{v1141.Average():F1} °C" : "-";
                AvgTargetTemp = v739.Length > 0 ? $"{v739.Average():F1} °C" : "-";
                AvgOuterTemp = v282.Length > 0 ? $"{v282.Average():F1} °C" : "-";
                AvgCo2 = v732.Length > 0 ? $"{v732.Average():F0} ppm" : "-";
                TemperatureSeries = new LiveChartsCore.ISeries[]
                {
                    new LiveChartsCore.SkiaSharpView.LineSeries<double>
                    {
                        Values = v1141, Name = "İç Sıcaklık (°C)",
                        Stroke = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(59, 130, 246), 2),
                        Fill = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(59, 130, 246, 30)), GeometrySize = 0,
                    },
                    new LiveChartsCore.SkiaSharpView.LineSeries<double>
                    {
                        Values = v739, Name = "Hedef Sıcaklık (°C)",
                        Stroke = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(239, 68, 68), 2),
                        Fill = null, GeometrySize = 0,
                    }
                };
                Co2Series = new LiveChartsCore.ISeries[]
                {
                    new LiveChartsCore.SkiaSharpView.LineSeries<double>
                    {
                        Values = v732, Name = "CO₂ (ppm)",
                        Stroke = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(16, 185, 129), 2),
                        Fill = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(16, 185, 129, 40)), GeometrySize = 0,
                    }
                };
                XAxesClimate = new[] { MakeAxis(Lbls(1141).Length > 0 ? Lbls(1141) : baseLabels) };

                // ============ ÜRETİM ============
                var v947 = Vals(947); var v8 = Vals(8); var v9 = Vals(9);
                TotalProduction = v947.Length > 0 ? $"{v947.Sum():F1} kWh" : "-";
                MaxDailyProduction = v947.Length > 0 ? $"{v947.Max():F1} kWh" : "-";
                AvgInductive = v8.Length > 0 ? $"{v8.Average():F1} kVAr" : "-";
                AvgCapacitive = v9.Length > 0 ? $"{v9.Average():F1} kVAr" : "-";
                ProductionSeries = new LiveChartsCore.ISeries[]
                {
                    new LiveChartsCore.SkiaSharpView.LineSeries<double>
                    {
                        Values = v947, Name = "Delta Üretim (kWh)",
                        Stroke = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(16, 185, 129), 2),
                        Fill = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(16, 185, 129, 50)), GeometrySize = 0,
                    }
                };
                ReactiveSeries = new LiveChartsCore.ISeries[]
                {
                    new LiveChartsCore.SkiaSharpView.ColumnSeries<double>
                        { Values = v8, Name = "İndüktif (kVAr)", Fill = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(168, 85, 247)), Stroke = null },
                    new LiveChartsCore.SkiaSharpView.ColumnSeries<double>
                        { Values = v9, Name = "Kapasitif (kVAr)", Fill = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(245, 158, 11)), Stroke = null }
                };
                XAxesProduction = new[] { MakeAxis(Lbls(947).Length > 0 ? Lbls(947) : baseLabels) };
            }
            catch (Exception ex) { System.Console.Error.WriteLine($"[Analysis] Error: {ex.Message}"); }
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
