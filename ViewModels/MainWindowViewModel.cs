using CommunityToolkit.Mvvm.ComponentModel;
using skytech_front.Services;
using System.Threading.Tasks;

namespace skytech_front.ViewModels;

public enum NavPage { Dashboard, Units, Schedules, Reports, Analysis }

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    private ViewModelBase? _currentView;

    [ObservableProperty]
    private string _statusText = "Başlatılıyor...";

    [ObservableProperty]
    private NavPage _activePage = NavPage.Dashboard;

    public bool IsDashboardActive => ActivePage == NavPage.Dashboard;
    public bool IsUnitsActive     => ActivePage == NavPage.Units;
    public bool IsSchedulesActive => ActivePage == NavPage.Schedules;
    public bool IsReportsActive   => ActivePage == NavPage.Reports;
    public bool IsAnalysisActive  => ActivePage == NavPage.Analysis;

    partial void OnActivePageChanged(NavPage value)
    {
        OnPropertyChanged(nameof(IsDashboardActive));
        OnPropertyChanged(nameof(IsUnitsActive));
        OnPropertyChanged(nameof(IsSchedulesActive));
        OnPropertyChanged(nameof(IsReportsActive));
        OnPropertyChanged(nameof(IsAnalysisActive));
    }

    public MainWindowViewModel()
    {
        InitializeAsync();
    }

    private async void InitializeAsync()
    {
        try
        {
            StatusText = "Kimlik Doğrulanıyor...";
            await App.AuthService.EnsureAuthenticated();
            StatusText = "Bağlantı Başarılı";
            NavigateToDashboard();
        }
        catch (System.Exception ex)
        {
            StatusText = $"Hata: {ex.Message}";
        }
    }

    public void NavigateToDashboard() { ActivePage = NavPage.Dashboard; CurrentView = new DashboardViewModel(); }
    public void NavigateToUnits()     { ActivePage = NavPage.Units;     CurrentView = new UnitsViewModel(); }
    public void NavigateToSchedules() { ActivePage = NavPage.Schedules; CurrentView = new SchedulesViewModel(); }
    public void NavigateToReports()   { ActivePage = NavPage.Reports;   CurrentView = new AnalyticsViewModel(); }
    public void NavigateToAnalysis()  { ActivePage = NavPage.Analysis;  CurrentView = new AnalysisViewModel(); }
}
