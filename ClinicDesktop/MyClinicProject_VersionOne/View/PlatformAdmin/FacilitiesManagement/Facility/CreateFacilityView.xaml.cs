
using System.Windows;


namespace MyClinicProject_VersionOne.View.PlatformAdmin.FacilitiesManagement.Facility
{
    /// <summary>
    /// Interaction logic for CreateFacilityView.xaml
    /// </summary>
    public partial class CreateFacilityView : Window
    {
        public CreateFacilityView()
        {
            InitializeComponent();
            this.DataContext = new CreateFacilityViewModel();
        }

       
    }
}
