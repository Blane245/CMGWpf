using CMGWpf.PlayFunctions.Utilities;
using System.Windows.Controls;
using static CMGWpf.Types.PlayTypes;

namespace CMGWpf.Model
{
    public class Analytics
    {
        public string Name { get; set; } = "";
        public bool Solo { get; set; } = false;
        public bool Mute { get; set; } = false;
        public int Volume { get; set; } = 0;
        public AudioBufferWrapper Signal { get; set; } = new AudioBufferWrapper([]);
        //public double Duration { get; set; } = 0;
        public float[] AdjustedSignal { get; set; } = [];
        public int[] Polyphonics { get; set; } = [];
        public float[][] Volumes { get; set; } = [];
        public TimeMidiVoice[] TimeMidiVoices = [];
        //public SoundFontPresetVoice[] SoundFontPresetVoices = [];
        public Canvas Canvas { get; set; } = new Canvas();
        public Analytics Clone() // note: no deep clone of canvas
        {
            Analytics n = (Analytics)this.MemberwiseClone();
            n.Signal.Buffer = [.. this.Signal.Buffer];
            n.AdjustedSignal = [.. this.AdjustedSignal];
            n.Polyphonics = [.. this.Polyphonics];
            n.Volumes = [.. this.Volumes];
            n.TimeMidiVoices = [.. this.TimeMidiVoices];
            //n.SoundFontPresetVoices = [.. this.SoundFontPresetVoices];
            //n.LeftSignalPoints = [.. this.LeftSignalPoints];
            //n.RightSignalPoints = [.. this.RightSignalPoints];
            //n.LeftVolumePoints = [.. this.LeftVolumePoints];
            //n.RightVolumePoints = [.. this.RightVolumePoints];
            //n.PolyphonyPoints = [.. this.PolyphonyPoints];
            return n;
        }
        public override string ToString() { { return Name; } }
    }
}