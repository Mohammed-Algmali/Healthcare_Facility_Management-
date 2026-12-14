using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.SubscriptionsAndFinance.Plan
{
    /// <summary>
    /// نموذج العرض (ViewModel) الخاص بنافذة إنشاء باقة جديدة مع أسعارها الثلاثة مباشرة (CreatePlanView).
    /// </summary>
    public class CreatePlanViewModel : ViewModelBase
    {
        private readonly SubscriptionService _subscriptionService;

        /// <summary>الباقة المنشأة المرجعة من الخادم بعد الحفظ بنجاح.</summary>
        public PlanResponseModel? CreatedPlan { get; private set; }

        public ObservableCollection<string> StatusOptions { get; } = new() { "Active", "Inactive" };

        private string _planName = string.Empty;
        public string PlanName { get => _planName; set { _planName = value; OnPropertyChanged(); } }

        private string _planDescription = string.Empty;
        public string PlanDescription { get => _planDescription; set { _planDescription = value; OnPropertyChanged(); } }

        private int _allowedBranches = 3;
        public int AllowedBranches { get => _allowedBranches; set { _allowedBranches = value; OnPropertyChanged(); } }

        private string _planStatus = "Active";
        public string PlanStatus { get => _planStatus; set { _planStatus = value; OnPropertyChanged(); } }

        private string _monthlyPriceText = "49";
        public string MonthlyPriceText { get => _monthlyPriceText; set { _monthlyPriceText = value; OnPropertyChanged(); } }

        private string _quarterlyPriceText = "135";
        public string QuarterlyPriceText { get => _quarterlyPriceText; set { _quarterlyPriceText = value; OnPropertyChanged(); } }

        private string _annuallyPriceText = "490";
        public string AnnuallyPriceText { get => _annuallyPriceText; set { _annuallyPriceText = value; OnPropertyChanged(); } }

        private bool _isLoading;
        public bool IsLoading { get => _isLoading; private set { _isLoading = value; OnPropertyChanged(); } }

        public RelayCommand SaveCommand { get; }
        public RelayCommand CancelCommand { get; }

        public CreatePlanViewModel(SubscriptionService? subscriptionService = null)
        {
            _subscriptionService = subscriptionService ?? new SubscriptionService();
            SaveCommand = new RelayCommand(async param => await ExecuteSaveAsync(param), _ => !IsLoading);
            CancelCommand = new RelayCommand(param => CloseWindow(param, false));
        }

        private async Task ExecuteSaveAsync(object? parameter)
        {
            if (string.IsNullOrWhiteSpace(PlanName))
            {
                MessageBox.Show("يرجى إدخال اسم الباقة.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse((MonthlyPriceText ?? "0").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal monthly) || monthly < 0 ||
                !decimal.TryParse((QuarterlyPriceText ?? "0").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal quarterly) || quarterly < 0 ||
                !decimal.TryParse((AnnuallyPriceText ?? "0").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal annually) || annually < 0)
            {
                MessageBox.Show("يرجى إدخال قيم أسعار صحيحة (0 أو أكبر).", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsLoading = true;
            try
            {
                var model = new PlanCreateModel
                {
                    PlanName = PlanName.Trim(),
                    PlanDescription = string.IsNullOrWhiteSpace(PlanDescription) ? null : PlanDescription.Trim(),
                    AllowedBranches = AllowedBranches,
                    PlanStatus = PlanStatus,
                    Prices = new List<PlanPriceItemCreateModel>
                    {
                        new() { BillingCycle = "Monthly", PriceAmount = monthly, CurrencyCode = "USD", PriceStatus = "Active" },
                        new() { BillingCycle = "Quarterly", PriceAmount = quarterly, CurrencyCode = "USD", PriceStatus = "Active" },
                        new() { BillingCycle = "Annually", PriceAmount = annually, CurrencyCode = "USD", PriceStatus = "Active" }
                    }
                };

                var (success, createdData, error) = await _subscriptionService.CreatePlanAsync(model);
                if (success && createdData != null)
                {
                    CreatedPlan = createdData;
                    MessageBox.Show("تم إنشاء الباقة وأسعارها بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                    CloseWindow(parameter, true);
                }
                else
                {
                    MessageBox.Show(error ?? "تعذر إنشاء الباقة.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        private static void CloseWindow(object? parameter, bool dialogResult)
        {
            if (parameter is Window window)
            {
                window.DialogResult = dialogResult;
                window.Close();
            }
        }
    }
}