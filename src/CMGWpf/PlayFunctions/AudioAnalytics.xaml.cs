using CMGWpf.View;
using System.Windows;

namespace CMGWpf.PlayFunctions
{
    /// <summary>
    /// Interaction logic for AudioAnalytics.xaml
    /// </summary>
    public partial class AudioAnalytics : Window
    {
        public AudioAnalytics()
        {
            InitializeComponent();
            DataContext = AnalyticsViewModel.Instance;
        }

    }
}
