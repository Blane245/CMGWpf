using CMGWpf.Model;
using CMGWpf.PlayFunctions;
using CMGWpf.Services;
using CMGWpf.Types;
using CMGWpf.View;
using System.IO;
using System.Windows.Forms;

namespace CMGWpf.MVVM
{
    public class AnalyticsCommands(AnalyticsViewModel vm, object? data)
    {
        private readonly AnalyticsViewModel vm = vm;
        private readonly object? data = data;
        
        // code adopted from PlayEngine after DSP complete
        public void Play()
        {
            PlayViewModel playVm = PlayViewModel.Instance;

            PlayDialog? playDialog = null;
            playDialog = new()
            {
                DataContext = playVm,
                Owner = System.Windows.Application.Current.MainWindow
            };
            playVm.AudioBuffer = vm.CompositionAnalytics.AdjustedSignal;  // this signal has been normalized by analytics
            SoundRollBuilder.TimeMidiVoices = [..playVm.TimeMidiVoices.Where(tmv => tmv.IsActive)];
            playVm.VoiceColors = SoundRollBuilder.DefineVoicePalette(SoundRollBuilder.TimeMidiVoices);
            if (playVm.AudioBuffer!.Length > 0)
            {
                PlayEngine.InitializePositionTimer();
                PlayEngine.InitializeSignalLevelTimer();
                var provider = new AudioBufferProvider(
                    playVm.AudioBuffer,
                    PlayTypes.SampleRate);
                playVm.AudioProvider = provider;

                // Use WaveOut - AudioBufferProvider implements IWaveProvider directly
                playVm.AudioOutput = new NAudio.Wave.WaveOut();
                playVm.AudioOutput.Init(provider);

                // Set up playback stopped event
                playVm.AudioOutput.PlaybackStopped += (s, e) =>
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        playVm.IsPlaying = false;
                    });
                };
                playDialog!.ShowDialog();
                // Clean up when dialog closes
                PlayEngine.StopTimers();
                playVm.AudioOutput?.Stop();
                playVm.AudioOutput?.Dispose();
                playVm.AudioOutput = null;
            }
        }
        public void Export()
        {
            // prompt for an output file name
            string fileNameRoot = string.IsNullOrWhiteSpace(FileViewModel.Instance.FileName) ? "Composition" : Path.GetFileNameWithoutExtension(FileViewModel.Instance.FileName);
            SaveFileDialog saveFileDialog = new()
            {
                Filter = "CSV files (*.csv)|*.csv",
                DefaultExt = "csv",
                AddExtension = true,
                Title = "Save Analytics",
                OverwritePrompt = true,
                FileName = $"{fileNameRoot}.csv"
            };
            DialogResult openResult = saveFileDialog.ShowDialog();
            if (openResult == DialogResult.Cancel) return; // user cancelled

            string fileName = saveFileDialog.FileName;
            try
            {
                string content = "";
                int trackCount = vm.TrackDisplayAnalytics.Count;
                content = "Time,Composition,Composition,Composition,";
                foreach (Analytics ta in vm.TrackDisplayAnalytics)
                {
                    content += $"Track '{ta.Name}',Track '{ta.Name}',Track '{ta.Name}',";
                }
                content += "\n";
                content += ",Polyphony,Left Volume,Right Volume,";
                foreach (Analytics ta in vm.TrackDisplayAnalytics)
                {
                    content += "Polyphony,Left Volume, Right Volume,";
                }
                content += "\n";
                int intervalCount = vm.CompositionAnalytics.Polyphonics.Length;
                for (int i = 0; i < intervalCount; i++)
                {
                    string time = (i * GlobalService.Instance.PlayAnalyticsWindow).ToString("F2");
                    content += time + ",";
                    if (i < vm.CompositionAnalytics.Polyphonics.Length)
                    {
                        content += vm.CompositionAnalytics.Polyphonics[i].ToString() + "," +
                            vm.CompositionAnalytics.Volumes[0][i].ToString("F3") + "," +
                            vm.CompositionAnalytics.Volumes[1][i].ToString("F3") + ",";
                    }
                    else content += ",,,";
                    foreach (Analytics ta in vm.TrackDisplayAnalytics)
                    {
                        if (i < ta.Polyphonics.Length)
                        {
                            content += ta.Polyphonics[i].ToString() + "," +
                                ta.Volumes[0][i].ToString("F3") + "," +
                                ta.Volumes[1][i].ToString("F3") + ",";
                        }
                        else content += ",,,";
                    }
                    content += "\n";
                }
                File.WriteAllText(fileName, content);

            } catch (Exception ex)
            {
                Console.WriteLine($"Error writing report: {ex.Message}");
                throw;
            }


        }
        public void ZoomInCommand()
        {
            if (data is not TimeLine timeLine) return;
            TimeLine newModel = timeLine.Clone();
            newModel.ZoomIn();
            vm.NotifyTimeLineChanged(newModel);
        }
        public void ZoomOutCommand()
        {
            if (data is not TimeLine timeLine) return;
            TimeLine newModel = timeLine.Clone();
            newModel.ZoomOut();
            vm.NotifyTimeLineChanged(newModel);
        }
        public void PanLeftCommand()
        {
            if (data is not TimeLine timeLine) return;
            TimeLine newModel = timeLine.Clone();
            newModel.ShiftLeft();
            vm.NotifyTimeLineChanged(newModel);
        }
        public void PanRightCommand()
        {
            if (data is not TimeLine timeLine) return;
            TimeLine newModel = timeLine.Clone();
            newModel.ShiftRight();
            vm.NotifyTimeLineChanged(newModel);
        }
    }
}
