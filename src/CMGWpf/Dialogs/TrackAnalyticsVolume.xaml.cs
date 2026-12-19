using CMGWpf.View;
using System;
using System.Windows;

namespace CMGWpf.Dialogs.TrackTools
{
    /// <summary>
    /// Interaction logic for TrackVolume.xaml
    /// </summary>
    public partial class TrackAnalyticsVolume : Window
    {
        public TrackAnalyticsVolume()
        {
            InitializeComponent();
            DataContext = AnalyticsViewModel.Instance;
            this.Closing += TrackAnalyticsVolume_Closing;
            this.Loaded += TrackAnalyticsVolume_Loaded;
        }

        private void TrackAnalyticsVolume_Loaded(object sender, RoutedEventArgs e)
        {
            Services.GlobalService.Instance.StatusMessages.Clear();
        }

        private void TrackAnalyticsVolume_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            (DataContext as AnalyticsViewModel)!.ActiveVolumeDialog = null;
        }
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
            (DataContext as AnalyticsViewModel)!.ActiveVolumeDialog = null;

        }
    }
}
