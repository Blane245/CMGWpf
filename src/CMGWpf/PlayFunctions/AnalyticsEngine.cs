using CMGWpf.Model;
using CMGWpf.Model.Generators;
using CMGWpf.PlayFunctions.DSP;
using CMGWpf.PlayFunctions.Utilities;
using CMGWpf.Utilities;
using CMGWpf.View;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;

namespace CMGWpf.PlayFunctions
{
    public static class AnalyticsEngine
    {
        public static void StartUp()
        {
            DebugLog.Write("Audio Analytics is being executed.");
            if (PlayEngine.CheckActiveGenerators())
            {
                MessageBoxResult response = MessageBox.Show($"One or more generators are currently being edited. Any changes to them will not be reflected in the composition audio or sound roll. Do you wish to continue?", "Generators Being Edited", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (response == MessageBoxResult.No) return;
            }

            // collection all of the generators
            ObservableCollection<Generator> PlayGenerators = [];
            double duration = 0;
            foreach (Track track in FileViewModel.Instance.File.Tracks)
            {
                foreach (Generator generator in track.Generators)
                {
                    PlayGenerators.Add(generator);
                    duration = Math.Max(duration, generator.GetEndTime());
                }
            }
            PlayViewModel.Instance.InstrumentSources = [];
            PlayViewModel.Instance.FinalSignal.Buffer = [];
            PlayViewModel.Instance.TrackSignals = [];
            foreach (Track track in FileViewModel.Instance.File.Tracks)
            {
                PlayViewModel.Instance.TrackSignals.Add(track.Name, new AudioBufferWrapper(new double[0]));
            }
            PlayViewModel.Instance.TimeMidiVoices = [];
            AnalyticsViewModel.Instance.Duration = duration;
            AnalyticsViewModel.Instance.TrackDisplayAnalytics = [];
            AnalyticsViewModel.Instance.CompositionAnalytics = new Analytics();

            if (PlayGenerators.Count == 0)
            {
                MessageBox.Show($"There are not active generators to be analyzed", "No Active Generators", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            // set up for the analytics dialog
            AudioAnalytics analyticsDialog = new AudioAnalytics()
            {
                DataContext = AnalyticsViewModel.Instance,
                Owner = Application.Current.MainWindow
            };

            // create the tasks to get the audio analytics for all of the generators
            List<Task> tasks = [];
            CancellationTokenSource tokenSource = new CancellationTokenSource();
            CancellationToken cancellationToken = tokenSource.Token;
            foreach (Generator gen in PlayGenerators)
            {
                Task aTask = Task.Factory.StartNew(() =>
                {
                    switch (gen)
                    {
                        case Algorithmic:
                            SourcesFromAlgorithmic.Get((gen as Algorithmic)!);
                            break;
                        case Stochastic:
                            SourcesFromStochastic.Get((gen as Stochastic)!);
                            break;
                        case ChordSequencer:
                            SourcesFromChordSequencer.Get((gen as ChordSequencer)!);
                            break;
                    }
                    try
                    {
                        if (cancellationToken.IsCancellationRequested) cancellationToken.ThrowIfCancellationRequested();
                    }
                    catch (OperationCanceledException)
                    {
                        DebugLog.Write($"Operation Canceled Exception Thrown");
                    }
                }, cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);
                tasks.Add(aTask);
            }

            // monitor the progress of the tasks to completion or cancellation once every second
            DispatcherTimer? progressTimer;
            Window? progressDialog;
            InitializeProgress();
            void InitializeProgress()
            {
                // display the progress dialog
                progressDialog = new ProgressWindow()
                {
                    DataContext = PlayViewModel.Instance,
                    Owner = Application.Current.MainWindow
                };
                PlayViewModel.Instance.UserCancelled = false;
                PlayViewModel.Instance.CompletedGenerators = 0;
                PlayViewModel.Instance.TotalGenerators = tasks.Count;
                PlayViewModel.Instance.ProgressMessage = $"Dispatching tasks to process {PlayViewModel.Instance.TotalGenerators} generators...";
                progressDialog.Show();

                progressTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000) };
                progressTimer.Tick += (s, e) => PollProgress();
                progressTimer.Start();
            }

            // Monitor the progress of the tasks to be completed or cancelled every second, and update the progress message in the UI. If the user cancels, stop the tasks and close the progress dialog. If all tasks are completed, close the progress dialog and proceed to play or report generation.
            void PollProgress()
            {
                DebugLog.Write($"Polling progress at {DateTime.Now}, {PlayViewModel.Instance.CompletedGenerators} of {PlayViewModel.Instance.TotalGenerators} generators completed.");
                if (PlayViewModel.Instance.UserCancelled)
                {
                    tokenSource.Cancel();
                    tokenSource.Dispose();
                    progressTimer.Stop();
                    FileViewModel.Instance.StatusMessages = new ObservableCollection<Types.Message>() { new Types.Message() { Text = $"Audio Analytics processing cancelled by user." } };
                    return;
                }
                int completedTasks = tasks.Count(t => t.IsCompleted);
                int totalTasks = tasks.Count;
                PlayViewModel.Instance.ProgressMessage = $"Completed {completedTasks} of {totalTasks} generators.";
                PlayViewModel.Instance.TotalGenerators = totalTasks;
                PlayViewModel.Instance.CompletedGenerators = completedTasks;
                if (completedTasks == totalTasks)
                {
                    progressTimer.Stop();
                    progressDialog.Close();
                    AnalyticsViewModel.Instance.RefreshAnalytics();
                    analyticsDialog!.ShowDialog();
                }
            }
        }
    }
}
