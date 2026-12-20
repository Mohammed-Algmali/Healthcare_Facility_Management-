
using System.Windows.Controls;


namespace MyClinicProject_VersionOne.View.HealthCareSystem.HumanResources.Shifts
{
    /// <summary>
    /// Interaction logic for ShiftListView.xaml
    /// </summary>
    public partial class ShiftListView : UserControl
    {
        public ShiftListView()
        {
            InitializeComponent();

            this.DataContext = new ShiftListViewModel();
        }

       
    }
}
