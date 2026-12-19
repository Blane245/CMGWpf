using CMGWpf.Dialogs.TrackTools;
using CMGWpf.Model;
using CMGWpf.MVVM;
using CMGWpf.PlayFunctions.Utilities;
using CMGWpf.Services;
using CMGWpf.Types;
using CMGWpf.Utilities;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using static CMGWpf.Types.PlayTypes;
using static CMGWpf.Types.TimeLineTypes;

namespace CMGWpf.View
{
    /// <summary>
    /// </summary>
    public class AnalyticsViewModel : ViewModelBase
    {
        private static AnalyticsViewModel? _instance;
        public static AnalyticsViewModel Instance => _instance ??= new AnalyticsViewModel();

        public AnalyticsViewModel()
        {
            // Subscribe to SizeService property changes to redraw timeline when display width changes
            SizeService.Instance.PropertyChanged += (sender, e) =>
            {
                if (e.PropertyName == nameof(SizeService.Instance.DisplayWidth))
                {
                    TimeLine timeLine = new TimeLine(SizeService.Instance.DisplayWidth, SizeService.Instance.TimeLineHeight);
                    NotifyTimeLineChanged(timeLine);
                }
            };
        }
        public string AudioAnalyticsTitle => GlobalService.Instance.AudioAnalyticsTitle;
        public double CompositionHeight => SizeService.Instance.CompositionAnalyticsHeight;
        public double TrackHeight => SizeService.Instance.TrackHeight;
        public double ControlWidth => SizeService.Instance.ControlWidth;
        public double DisplayWidth => SizeService.Instance.DisplayWidth;
        public double PlayAnalyticsWindow => GlobalService.Instance.PlayAnalyticsWindow;
        public double Duration { get; set; }
        private Analytics _compositionAnalytics = new Analytics();
        public Analytics CompositionAnalytics
        {
            get => _compositionAnalytics;
            set { _compositionAnalytics = value; OnPropertyChanged(); }
        }
        private Dictionary<string, Analytics> _tracksAnalytics = [];
        public Dictionary<string, Analytics> TracksAnalytics
        {
            get => _tracksAnalytics;
            set { _tracksAnalytics = value; OnPropertyChanged(); _trackDisplayAnalytics = [.. value.Values]; OnPropertyChanged(nameof(TrackDisplayAnalytics)); }
        }
        // view of the track analytics used by the analytics dialog
        private ObservableCollection<Analytics> _trackDisplayAnalytics = [];
        public ObservableCollection<Analytics> TrackDisplayAnalytics { get => _trackDisplayAnalytics; set { _trackDisplayAnalytics = value; OnPropertyChanged(); } }

        private Analytics? _selectedTrack = null;
        public Analytics? SelectedTrack { get => _selectedTrack; set { _selectedTrack = value; OnPropertyChanged(); } }
        private TimeLine _timeLine = new(SizeService.Instance.DisplayWidth, SizeService.Instance.TimeLineHeight);
        //when the timeline changes, the timeline and the analytics need to be redrawn. Redrawing the analytics includes rescaling the charts to the new time line
        public TimeLine TimeLine
        {
            get => _timeLine;
            set { _timeLine = value; DrawTimeLine(); DrawAnalytics(_timeLine); OnPropertyChanged(); }
        }
        // notifications coming from MVVM
        public void NotifyTimeLineChanged(TimeLine newTimeLine)
        {
            TimeLine = newTimeLine;
        }
        public void NotifyTracksAnalyticsChanged(Dictionary<string, Analytics> newAnalytics)
        {
            TracksAnalytics = newAnalytics;
        }
        private Canvas? _timeLineCanvas = new Canvas();
        public Canvas? TimeLineCanvas
        {
            get => _timeLineCanvas;
            set { _timeLineCanvas = value; OnPropertyChanged(); }
        }
        private void DrawTimeLine()
        {
            if (_timeLine is not TimeLine timeLine) return;
            Canvas timeLineCanvas = new Canvas();
            timeLineCanvas.ClipToBounds = true;
            double startTime = timeLine.StartTime;
            double width = timeLine.Width;
            double height = timeLine.Height;
            int currentZoomLevel = timeLine.CurrentZoomLevel;
            timeLineCanvas.Children.Clear();
            // draw the timeline box
            Rectangle box = new()
            {
                Width = width,
                Height = height,
                Fill = Brushes.LightBlue,
                Stroke = Brushes.Black,
                StrokeThickness = 1
            };
            Canvas.SetLeft(box, 0);
            Canvas.SetTop(box, 0);
            timeLineCanvas.Children.Add(box);
            // draw the timeline
            Line line = new()
            {
                Stroke = Brushes.Black,
                X1 = 0,
                Y1 = height,
                X2 = width,
                Y2 = height,
                StrokeThickness = 2,
            };
            timeLineCanvas.Children.Add(line);
            // draw time ticks
            TimeLineScale scale = TimeLineScales[currentZoomLevel];
            TimeTicks ticks = new()
            {
                majorTickCount = scale.MajorDivisions,
                scaleExtent = scale.Extent,
                tickCount = scale.MajorDivisions * scale.MinorDivisions,
                tickHeight = height / 3,
                tickSpacing = width / (scale.MajorDivisions * scale.MinorDivisions),
                labelSize = width / scale.MajorDivisions,
                labelFormat = TimeFormats[scale.Format].Value,
                labelSpacing = width / scale.MajorDivisions,
            };
            for (int i = 0; i <= ticks.tickCount; i++)
            {
                Line tick = new()
                {
                    Stroke = Brushes.Black,
                    X1 = i * ticks.tickSpacing,
                    Y1 = height,
                    X2 = i * ticks.tickSpacing,
                    Y2 = height - ticks.tickHeight,
                    StrokeThickness = 2,

                };
                timeLineCanvas.Children.Add(tick);
            }

            // draw the major tick labels
            TimeFormat timeFormat = TimeFormats[scale.Format];
            for (int i = 0; i <= ticks.majorTickCount; i++)
            {
                double timeValue = startTime + i * ticks.scaleExtent / ticks.majorTickCount;
                string labelText;

                if (timeFormat.Type == TIMEFORMATTYPE.Number)
                {
                    // Format as a number (seconds with decimal places)
                    labelText = timeValue.ToString(timeFormat.Value);
                }
                else
                {
                    // Format as time (convert seconds to TimeSpan and format)
                    TimeSpan ts = TimeSpan.FromSeconds(timeValue);
                    labelText = FormatTimeSpan(ts, timeFormat.Value);
                }

                TextBlock label = new()
                {
                    Text = labelText,
                    FontSize = 10,
                    Foreground = Brushes.Black,
                    Width = ticks.labelSize,
                    Height = height / 3,
                };
                Canvas.SetLeft(label, i * ticks.labelSpacing);
                Canvas.SetTop(label, 10);
                timeLineCanvas.Children.Add(label);
            }
            TimeLineCanvas = timeLineCanvas;
        }
        private static string FormatTimeSpan(TimeSpan ts, string format)
        {
            int totalHours = (int)ts.TotalHours;
            int minutes = ts.Minutes;
            int seconds = ts.Seconds;

            return format switch
            {
                "0:00" => $"{(int)ts.TotalMinutes}:{seconds:D2}",           // m:ss
                "00:00" => $"{(int)ts.TotalMinutes:D2}:{seconds:D2}",       // mm:ss
                "0:00:00" => $"{totalHours}:{minutes:D2}:{seconds:D2}",     // h:mm:ss
                "000:00:00" => $"{totalHours:D3}:{minutes:D2}:{seconds:D2}", // hhh:mm:ss
                _ => ts.ToString(@"hh\:mm\:ss")                              // fallback
            };
        }
        private static (double, double) GetMaximums(Analytics compositionAnalytics, Dictionary<string, Analytics> trackAnalytics)
        {
            // determine the maximum composition polyphony and the composition/tracks signal maximums. These are the graph scaling factors
            double polyPhonyMax = compositionAnalytics.Polyphonics.Length == 0? 0: compositionAnalytics.Polyphonics.Max(x => x); ;
            double volumeMax = compositionAnalytics.AdjustedSignal.Length == 0? 0: compositionAnalytics.AdjustedSignal.Max(x => Math.Abs(x));
            foreach (string name in trackAnalytics.Keys)
            {
                polyPhonyMax = trackAnalytics[name].Polyphonics.Length == 0? polyPhonyMax: Math.Max(trackAnalytics[name].Polyphonics.Max(x => x), polyPhonyMax);
                volumeMax = trackAnalytics[name].AdjustedSignal.Length == 0? volumeMax: Math.Max(trackAnalytics[name].AdjustedSignal.Max(x => Math.Abs(x)), volumeMax);
            }
            return (polyPhonyMax, volumeMax);
        }
        private void DrawAnalytics(TimeLine timeLine)
        {
            // when the time line is updated, this function rescales and selects the analytics data and creates the canvases for the composition and tracks analytics

            // scale the analytics and add them to the canvases
            (double polyphonyMax, double volumeMax) = GetMaximums(CompositionAnalytics, TracksAnalytics);
            (float[] scaledSignal, float[] scaledCompositionPolyphony, float[][] scaledCompositionVolumes) = ScaleAnalyticalGraphics(CompositionAnalytics, CompositionHeight, polyphonyMax, volumeMax);
            (var leftCompSignalPoints, var rightCompSignalPoints, var polyphonyCompPoints, var leftCompVolumePoints, var rightCompVolumePoints) = CreateSeriesPoints(scaledSignal, scaledCompositionPolyphony, scaledCompositionVolumes, timeLine, DisplayWidth, CompositionHeight, SampleRate);
            Canvas compCanvas = new Canvas();
            Analytics compAnalytics = CompositionAnalytics.Clone();
            DrawAnalyticsCanvas(compAnalytics.Canvas, leftCompSignalPoints, rightCompSignalPoints, polyphonyCompPoints, leftCompVolumePoints, rightCompVolumePoints);
            CompositionAnalytics = compAnalytics;
            Dictionary<string, Analytics> trackAnalytics = [];
            foreach (string name in TracksAnalytics.Keys)
            {
                trackAnalytics.Add(name, TracksAnalytics[name].Clone());
                (float[] scaledTrackSignal, float[] scaledTrackPolyphony, float[][] scaledTrackVolumes) = ScaleAnalyticalGraphics(TracksAnalytics[name], TrackHeight, polyphonyMax, volumeMax);
                (var leftTrackSignalPoints, var rightTrackSignalPoints, var polyPhonyTrackPoints, var leftTrackVolumePoints, var rightTrackVolumePoints) = CreateSeriesPoints(scaledTrackSignal, scaledTrackPolyphony, scaledTrackVolumes, timeLine, DisplayWidth, TrackHeight, SampleRate);
                DrawAnalyticsCanvas(trackAnalytics[name].Canvas, leftTrackSignalPoints, rightTrackSignalPoints, polyPhonyTrackPoints, leftTrackVolumePoints, rightTrackVolumePoints);
            }
            TracksAnalytics = trackAnalytics;
        }
        private static (float[], float[], float[][]) ScaleAnalyticalGraphics(Analytics analytics, double height, double polyPhonyMax, double volumeMax)
        {
            float[] signal = analytics.AdjustedSignal;
            int[] polyphony = analytics.Polyphonics;
            float[][] volumes = analytics.Volumes;
            // scale the values
            //float volumeFactor = (float)((volumeMax != 0) ? height / (volumeMax * 2) : 1);
            //float polyFactor = (float)((polyPhonyMax != 0) ? height / (polyPhonyMax * 2) : 1);
            float[] scaledSignal = [.. signal.Select(x => x / ((volumeMax == 0)?1:(float)volumeMax))];
            float[] scaledPolyphony = [.. polyphony.Select(x => (float)(x / ((polyPhonyMax == 0) ? 1 : (float)polyPhonyMax)))];
            float[][] scaledVolumes = [[.. volumes[0].Select(x => x / ((volumeMax == 0) ? 1 : (float)volumeMax))], [.. volumes[1].Select(x => x / ((volumeMax == 0) ? 1 : (float)volumeMax))]];
            return (scaledSignal, scaledPolyphony, scaledVolumes);
        }
        private static (float[][], float[][], float[][], float[][], float[][]) CreateSeriesPoints(float[] scaledSignal, float[] scaledPolyphony, float[][] scaledVolumes, TimeLine timeLine, double width, double height, int sampleRate)
        {
            double intervalCount = scaledPolyphony.Length;
            float pixelsPerSecond = (float)(width / TimeLineScales[timeLine.CurrentZoomLevel].Extent);
            float pixelsPerSample = pixelsPerSecond / sampleRate;
            // convert the signal, polyphony, and volumes to polyline points and add to the analytics. Decimate and trim as necessary
            double extent = TimeLineScales[timeLine.CurrentZoomLevel].Extent;
            double startTime = timeLine.StartTime;
            (var LeftSignalPoints, var RightSignalPoints) = SignalToPolyLine(scaledSignal, pixelsPerSample, startTime, extent, height);
            double timeInterval = GlobalService.Instance.PlayAnalyticsWindow;
            float pixelsPerInterval = (float)(pixelsPerSecond * timeInterval);
            var PolyphonyPoints = PolyphonyToPolyLine(scaledPolyphony, pixelsPerInterval, startTime, extent, height);
            (var LeftVolumePoints, var RightVolumePoints) = VolumesToPolyLine(scaledVolumes, pixelsPerInterval, startTime, extent, height);
            return (LeftSignalPoints, RightSignalPoints, PolyphonyPoints, LeftVolumePoints, RightVolumePoints);
        }
        // convert the signal to pixels and decimate it. Only generate points that are visible on the display 
        private static (float[][], float[][]) SignalToPolyLine(float[] signal, float factor, double startTime, double extent, double height)
        {
            float signalHeight = (float)height / 2;
            float signalBase = 0;
            float m = -signalHeight / 2;
            float b = signalBase + signalHeight / 2;
            float[][] left = [[], []];
            float[][] right = [[], []];
            double endTime = startTime + extent;
            bool firstTime = true;
            int startIndex = (int)Math.Round(startTime * SampleRate * 2);
            int currentPixel = 0;
            for (int i = startIndex; i < signal.Length; i += 2)
            {
                double time = i / (double)(SampleRate * 2);
                if (time >= startTime && time <= endTime)
                {
                    int nextPixel = (int)Math.Round((i - startIndex) * factor / 2);
                    if (nextPixel != currentPixel || firstTime)
                    {
                        currentPixel = nextPixel;
                        //left[1] = [.. left[1], m * signal[i] + b];
                        left[1] = [.. left[1], (float)Interpolation.Linear(signal[i], -1, 1, signalHeight + signalBase, signalBase)];
                        left[0] = [.. left[0], currentPixel];
                        //right[1] = [.. right[1], m * signal[i+1] + b];
                        right[1] = [.. right[1], (float)Interpolation.Linear(signal[i+1], -1, 1, signalHeight + signalBase, signalBase)];
                        right[0] = [.. right[0], currentPixel];
                        firstTime = false;
                    }
                }
            }
            return (left, right);
        }
        private static (float[][], float[][]) VolumesToPolyLine(float[][] volumes, float factor, double startTime, double extent, double height)
        {
            float signalHeight = (float)height / 2;
            float signalBase = (float)(height / 2);
            float m = -signalHeight;
            float b = signalBase + signalHeight;

            float[][] left = [[], []];
            float[][] right = [[], []];
            double endTime = startTime + extent;
            int j = 0;
            for (int i = 0; i < volumes[0].Length; i++)
            {
                double time = i * GlobalService.Instance.PlayAnalyticsWindow;
                if (time >= startTime && time <= endTime)
                {
                    left[1] = [.. left[1], (float)Interpolation.Linear(volumes[0][i], 0, 1, signalHeight + signalBase, signalBase)];
                    //left[1] = [.. left[1], m * volumes[0][i] +  b];
                    left[0] = [.. left[0], j * factor];
                    //right[1] = [.. right[1], m * volumes[1][i] + b];
                    right[1] = [.. right[1], (float)Interpolation.Linear(volumes[1][i], 0, 1, signalHeight + signalBase, signalBase)];
                    right[0] = [.. right[0], j * factor];
                    j++;
                }
            }
            return (left, right);
        }
        private static float[][] PolyphonyToPolyLine(float[] polyPhonics, float factor, double startTime, double extent, double height)
        {
            float[][] poly = [[], []];
            double endTime = startTime + extent;
            float signalHeight = (float)height / 2;
            float signalBase = (float)(height / 2);
            float m = -signalHeight;
            float b = signalBase + signalHeight;
            int j = 0;
            for (int i = 0; i < polyPhonics.Length; i++)
            {
                double time = i * GlobalService.Instance.PlayAnalyticsWindow;
                if (time >= startTime && time <= endTime)
                {
                    //poly[1] = [.. poly[1], m * polyPhonics[i] + b];
                    poly[1] = [.. poly[1], (float)Interpolation.Linear(polyPhonics[i], 0, 1, signalHeight + signalBase, signalBase)];
                    poly[0] = [.. poly[0], j * factor];
                    j++;
                }
            }
            return poly;
        }
        private static PointCollection GetPoints(float[][] series)
        {
            PointCollection points = [];
            for (int i = 0; i < series[0].Length; i++)
            {
                points.Add(new Point((double)series[0][i], (double)series[1][i]));
            }
            return points;
        }
        private static void DrawAnalyticsCanvas(Canvas canvas, float[][] leftSignalPoints, float[][] rightSignalPoints, float[][] polyphonyPoints, float[][] leftVolumePoints, float[][] rightVolumePoints)
        {
            canvas.Children.Clear();
            canvas.Children.Add(new Polyline() { Points = GetPoints(leftSignalPoints), Stroke = Brushes.Blue, StrokeThickness = 1, });
            canvas.Children.Add(new Polyline() { Points = GetPoints(rightSignalPoints), Stroke = Brushes.Red, StrokeThickness = 1, });
            canvas.Children.Add(new Polyline() { Points = GetPoints(polyphonyPoints), Stroke = Brushes.BlueViolet, StrokeThickness = 1, });
            canvas.Children.Add(new Polyline() { Points = GetPoints(leftVolumePoints), Stroke = Brushes.Blue, StrokeThickness = 1, });
            canvas.Children.Add(new Polyline() { Points = GetPoints(rightVolumePoints), Stroke = Brushes.Red, StrokeThickness = 1, });
        }

        // update the analytics initially and after a change
        public void RefreshAnalytics()
        {
            Dictionary<string, Analytics> trackAnalytics = CalculateTrackAnalytics(PlayViewModel.Instance.TrackSignals);
            Analytics compositionAnalytics = CalculateCompositionAnalytics(trackAnalytics);
            CompositionAnalytics = compositionAnalytics;
            TracksAnalytics = trackAnalytics;
            Duration = compositionAnalytics.AdjustedSignal.Length / (2 * SampleRate);
            TimeLine timeLine = FileViewModel.Instance.File.TimeLine.Clone(); // copy the current time line from the main dialog
            TimeLine = timeLine; // this triggers the creation of the composition and track canvases
        }

        // calculate the track analytics
        public Dictionary<string, Analytics> CalculateTrackAnalytics(Dictionary<string, AudioBufferWrapper> trackSignals)
        {
            Dictionary<string, Analytics> trackAnalytics = [];
            // grab the analytical data from the playviewmodel for each track when first starting
            if (trackAnalytics.Count == 0)
            {
                foreach (Track track in FileViewModel.Instance.File.Tracks)
                {
                    AudioBufferWrapper signal = trackSignals[track.Name];
                    signal.Buffer = TrimSignal(signal.Buffer);
                    trackAnalytics.Add(track.Name, new Analytics

                    {
                        Name = track.Name,
                        Solo = track.Solo,
                        Mute = track.Mute,
                        Volume = track.Volume,
                        AdjustedSignal = [],
                        Signal = signal,
                        Polyphonics = [],
                        Volumes = [],
                        TimeMidiVoices = [],
                    });
                    foreach (TimeMidiVoice tmv in PlayViewModel.Instance.TimeMidiVoices)
                    {
                        if (tmv.TrackName == track.Name)
                        {
                            trackAnalytics[track.Name].TimeMidiVoices = [.. trackAnalytics[track.Name].TimeMidiVoices, tmv];
                        }
                    }
                }
            }

            double timeInterval = GlobalService.Instance.PlayAnalyticsWindow;
            foreach (Track track in FileViewModel.Instance.File.Tracks)
            {
                if (!trackAnalytics.ContainsKey(track.Name)) continue;
                // Calculate the adjusted signal for each track based on the original signal and the track volume
                int intervalCount = (int)Math.Ceiling(trackAnalytics[track.Name].Signal.Buffer.Length / (2 * PlayTypes.SampleRate * timeInterval));
                double trackGain = Sf2Units.VolumeDbToGain(trackAnalytics[track.Name].Volume);
                trackAnalytics[track.Name].AdjustedSignal = [.. trackSignals[track.Name].Buffer.Select(x => (float)(x * trackGain))];

                // calculate the polyphony and track volumes over the summary intervals
                int[] trackPolyphony = new int[intervalCount];
                float[][] trackVolumes = [new float[intervalCount], new float[intervalCount]];
                TimeMidiVoice[] tmv = [.. trackAnalytics[track.Name].TimeMidiVoices];
                trackAnalytics[track.Name].TimeMidiVoices = tmv;
                for (int i = 0; i < intervalCount; i++)
                {
                    double startTime = timeInterval * i;
                    double endTime = timeInterval * (i + 1);
                    for (int iVoice = 0; iVoice < tmv.Length; iVoice++)
                    {
                        if (tmv[iVoice].TrackName == track.Name &&
                            tmv[iVoice].Line.Start.Time <= endTime &&
                            tmv[iVoice].Line.End.Time >= startTime)
                        {
                            trackPolyphony[i] += 1;
                            float[] maxVolumes = MaximumChannelVolumes(trackAnalytics[track.Name].AdjustedSignal, startTime, endTime);
                            trackVolumes[0][i] = maxVolumes[0];
                            trackVolumes[1][i] = maxVolumes[1];
                        }
                    }
                }
                trackAnalytics[track.Name].Polyphonics = trackPolyphony;
                trackAnalytics[track.Name].Volumes = trackVolumes;
            }
            return trackAnalytics;
        }
        // calculate the composition analytics. This will be called each time a mute or solo flag is changed
        public static Analytics CalculateCompositionAnalytics(Dictionary<string, Analytics> trackAnalytics)
        {
            // find the tracks that are active by processing the solo and mute properties
            bool soloing = false;
            foreach (string name in trackAnalytics.Keys)
            {
                if (trackAnalytics[name].Solo)
                {
                    soloing = true;
                    break;
                }
            }
            List<string> activeTracks = [];
            foreach (string name in trackAnalytics.Keys)
            {
                if (soloing)
                {
                    if (trackAnalytics[name].Solo) activeTracks.Add(name);

                }
                else
                {
                    if (!trackAnalytics[name].Mute) activeTracks.Add(name);
                }
            }
            // calculate the composition analytics
            Analytics compositionAnalytics = new Analytics()
            {
                Name = "Composition",
                AdjustedSignal = [],
                Signal = new AudioBufferWrapper([]),
                Polyphonics = [],
                Volumes = [],
                TimeMidiVoices = [..PlayViewModel.Instance.TimeMidiVoices],
            };

            // calculate the adjusted signal for the composition from the adjusted track signals. Omit the final signal as that will be handled by PlayDialog when needed.
            float[] adjustedSignal = [];
            foreach (string name in activeTracks)
            {
                float[] adjustedTrackSignal = trackAnalytics[name].AdjustedSignal;
                int signalLength = adjustedTrackSignal.Length;
                // resize the adjusted signal if necessary
                if (adjustedSignal.Length < signalLength)
                {
                    int excessLength = signalLength - adjustedSignal.Length;
                    Array.Resize(ref adjustedSignal, excessLength + adjustedSignal.Length);
                    for (int i = adjustedSignal.Length - excessLength; i < adjustedSignal.Length; i++) { adjustedSignal[i] = 0; }
                    ;
                }
                for (int i = 0; i < signalLength; i++)
                {
                    adjustedSignal[i] += adjustedTrackSignal[i];
                }
            }
            compositionAnalytics.AdjustedSignal = NormalizeSignal(adjustedSignal);

            // deactivate the time/midi/voices for inactive tracks
            TimeMidiVoice[] compTmva = [];
            foreach (var tmv in compositionAnalytics.TimeMidiVoices)
            {
                if (activeTracks.Contains(tmv.TrackName))
                {
                    compTmva = [..compTmva, tmv];
                }
            }

            // calculate the polyphony and volumes for the composition
            double timeInterval = GlobalService.Instance.PlayAnalyticsWindow;
            int intervalCount = (int)Math.Ceiling(compositionAnalytics.AdjustedSignal.Length / (timeInterval * PlayTypes.SampleRate * 2));
            int[] compPolyphony = new int[intervalCount];
            float[][] compVolumes = [new float[intervalCount], new float[intervalCount]];
            for (int i = 0; i < intervalCount; i++)
            {
                double startTime = timeInterval * i;
                double endTime = timeInterval * (i + 1);
                for (int iVoice = 0; iVoice < compTmva.Length; iVoice++)
                {
                    if (compTmva[iVoice].Line.Start.Time <= endTime &&
                        compTmva[iVoice].Line.End.Time >= startTime)
                    {
                        if (compTmva[iVoice].IsActive)
                            compPolyphony[i] += 1;
                        float[] maxVolumes = MaximumChannelVolumes(adjustedSignal, startTime, endTime);
                        compVolumes[0][i] = maxVolumes[0];
                        compVolumes[1][i] = maxVolumes[1];
                    }
                }
            }
            compositionAnalytics.Polyphonics = compPolyphony;
            compositionAnalytics.Volumes = compVolumes;
            return compositionAnalytics;
        }
        public static float[] MaximumChannelVolumes(float[] signal, double startTime, double endTime)
        {
            float[] theMax = [0, 0];
            double sampleRate = PlayTypes.SampleRate;
            int startIndex = (int)Math.Ceiling(startTime * sampleRate) * 2;
            int endIndex = Math.Min((int)Math.Ceiling(endTime * sampleRate) * 2, signal.Length);
            for (int i = startIndex; i < endIndex; i += 2)
            {
                theMax[0] = Math.Max(theMax[0], Math.Abs(signal[i]));
                theMax[1] = Math.Max(theMax[1], Math.Abs(signal[i + 1]));
            }
            return theMax;
        }
        public static float[] NormalizeSignal(float[] buffer)
        {
            double max = 0;
            double rms = 0;
            double sum = 0;
            int count = 0;
            for (int i = 0; i < buffer.Length; i++)
            {
                // ignore zeroes so they don't overload the numbers
                if (buffer[i] != 0)
                {
                    if (double.IsNaN(buffer[i])) throw new Exception($"buffer is undefined at position i={i}");
                    sum += Math.Abs(buffer[i]);
                    max = Math.Max(max, Math.Abs(buffer[i]));
                    rms += buffer[i] * buffer[i];
                    count++;
                }
            }
            float[] floatBuffer = new float[buffer.Length];
            if (count == 0)
            {
                DebugLog.Write($"***** Entire sample buffer is zero. *****");
                return floatBuffer; // return silence
            }
            double average = sum / count;
            rms = (float)Math.Sqrt(rms / count);
            // normalize using rms * 2 so that the samples at the rms value become 0.5, but clip anything outside of -1 and +1
            float maxRMS = 0;
            for (int i = 0; i < buffer.Length; i++)
            {
                floatBuffer[i] = (float)buffer[i] / (float)(rms * 5.0F);
                floatBuffer[i] = Math.Clamp(floatBuffer[i], -1.0F, 1.0F);
                maxRMS = Math.Max(Math.Abs(floatBuffer[i]), maxRMS);
            }
            if (maxRMS != 0) floatBuffer = [..floatBuffer.Select(x => x / maxRMS)];
            DebugLog.Write($"Final audio buffer normalized, average={average}, max={max}, rms={rms}");
            return floatBuffer;
        }
        // trim a signal down to no more than 1 second of dead area at its end
        private static double[] TrimSignal(double[] signal)
        {
            double[] trimmedSignal = signal;
            int maxSilenceSamples = PlayTypes.SampleRate; // allow for up to one second of silence at the end
            int lastNonZero = signal.Length;
            for (int i = signal.Length - 1; i >= 0; i--)
            {
                if (signal[i] != 0) break;
                lastNonZero--;
            }
            int allowedSilenceSamples = Math.Min(lastNonZero + maxSilenceSamples, signal.Length);
            if (allowedSilenceSamples < signal.Length) trimmedSignal = signal.Take(allowedSilenceSamples).ToArray();
            return trimmedSignal;
        }
        private TrackAnalyticsVolume? activeVolumeDialog = null; // only one volume dialog per track can be opened
        public TrackAnalyticsVolume? ActiveVolumeDialog { get => activeVolumeDialog; set { activeVolumeDialog = value; OnPropertyChanged(); } }
        public string VolumeWindowTitle { get => $"Adjust Volume For Track {SelectedTrack?.Name}"; }
        private int _newVolume = 0;
        public int NewVolume { get => _newVolume; set { _newVolume = value; OnPropertyChanged(); } }

        // commands from the analytics dialog
        private RelayCommand<TimeLine>? _zoomInCommand;
        public RelayCommand<TimeLine> ZoomInCommand =>
            _zoomInCommand ??= new RelayCommand<TimeLine>(timeLine => new AnalyticsCommands(this, timeLine).ZoomInCommand());
        private RelayCommand<TimeLine>? _zoomOutCommand;
        public RelayCommand<TimeLine> ZoomOutCommand =>
            _zoomOutCommand ??= new RelayCommand<TimeLine>(timeLine => new AnalyticsCommands(this, timeLine).ZoomOutCommand());
        private RelayCommand<TimeLine>? _panLeftCommand;
        public RelayCommand<TimeLine> PanLeftCommand =>
            _panLeftCommand ??= new RelayCommand<TimeLine>(timeLine => new AnalyticsCommands(this, timeLine).PanLeftCommand());
        private RelayCommand<TimeLine>? _panRightCommand;
        public RelayCommand<TimeLine> PanRightCommand =>
            _panRightCommand ??= new RelayCommand<TimeLine>(timeLine => new AnalyticsCommands(this, timeLine).PanRightCommand());
        private RelayCommand<object>? _playCommand;
        public RelayCommand<object> PlayCommand =>
            _playCommand ??= new RelayCommand<object>(execute => new AnalyticsCommands(this, null).Play());
        private RelayCommand<Analytics>? _exportCommand;
        public RelayCommand<Analytics> ExportCommand =>
            _exportCommand ??= new RelayCommand<Analytics>(analytics => new AnalyticsCommands(this, null).Export());
        private RelayCommand<object>? _mouseEnterCommand;
        public RelayCommand<object> MouseEnterCommand =>
            _mouseEnterCommand ??= new RelayCommand<object>(analytics =>
            {
                SelectedTrack = (Analytics)analytics;
            });

        private RelayCommand<object>? _mouseLeaveCommand;
        public RelayCommand<object> MouseLeaveCommand =>
            _mouseLeaveCommand ??= new RelayCommand<object>(execute =>
            {
                SelectedTrack = null;
            });
        private RelayCommand<object>? _soloCommand;
        public RelayCommand<object> SoloCommand =>
            _soloCommand ??= new RelayCommand<object>(execute =>
            {
                if (SelectedTrack is Analytics trackAnalytics)
                {
                    int index = FileViewModel.Instance.File.Tracks.FindIndex(t => t.Name == trackAnalytics.Name);
                    if (index < 0) return;
                    List<Track> newTracks = [.. FileViewModel.Instance.File.Tracks];
                    newTracks[index].Solo = !trackAnalytics.Solo;
                    FileViewModel.Instance.NotifyTracksChanged(newTracks);
                    TracksAnalytics[trackAnalytics.Name].Solo = !trackAnalytics.Solo;
                    OnPropertyChanged(nameof(TracksAnalytics));
                    RefreshAnalytics();
                    DrawAnalytics(TimeLine);
                }
            });
        private RelayCommand<object>? _muteCommand;
        public RelayCommand<object> MuteCommand =>
            _muteCommand ??= new RelayCommand<object>(execute =>
            {
                if (SelectedTrack is Analytics trackAnalytics)
                {
                    int index = FileViewModel.Instance.File.Tracks.FindIndex(t => t.Name == trackAnalytics.Name);
                    if (index < 0) return;
                    List<Track> newTracks = [.. FileViewModel.Instance.File.Tracks];
                    newTracks[index].Mute = !trackAnalytics.Mute;
                    FileViewModel.Instance.NotifyTracksChanged(newTracks);
                    TracksAnalytics[trackAnalytics.Name].Mute = !trackAnalytics.Mute;
                    OnPropertyChanged(nameof(TracksAnalytics));
                    RefreshAnalytics();
                    DrawAnalytics(TimeLine);
                }
            });
        private Analytics? _volumeTrack;
        private RelayCommand<object>? _volumeCommand;
        public RelayCommand<object> VolumeCommand =>
            _volumeCommand ??= new RelayCommand<object>(execute =>
            {
                // display the track volume dialog and update the volume value
                if (SelectedTrack is Analytics trackAnalytics)
                {
                    _volumeTrack = SelectedTrack;
                    TrackAnalyticsVolume dialog = new TrackAnalyticsVolume();
                    activeVolumeDialog = dialog;
                    NewVolume = trackAnalytics.Volume;
                    dialog.ShowDialog();
                }
            });
        private RelayCommand<object>? _volumeOKCommand;
        public RelayCommand<object> VolumeOKCommand =>
            _volumeOKCommand ??= new RelayCommand<object>(execute =>
        {
            if (_volumeTrack == null) return;
            int index = FileViewModel.Instance.File.Tracks.FindIndex(t => t.Name == _volumeTrack.Name);
            if (index < 0) return;
            List<Track> newTracks = [.. FileViewModel.Instance.File.Tracks];
            if (newTracks[index].Volume != NewVolume)
            {
                newTracks[index].Volume = NewVolume;
                FileViewModel.Instance.NotifyTracksChanged(newTracks);
                TracksAnalytics[_volumeTrack.Name].Volume = NewVolume;
                OnPropertyChanged(nameof(TracksAnalytics));
                RefreshAnalytics();
                DrawAnalytics(TimeLine);
            }
            activeVolumeDialog?.Close();
            activeVolumeDialog = null;
        });
    }
}
