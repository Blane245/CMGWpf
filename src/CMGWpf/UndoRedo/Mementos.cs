using CMGWpf.Model.Generators;
using CMGWpf.Types;
using CMGWpf.Utilities;
using CMGWpf.View;
using System;
using System.Collections.Generic;
using System.Security.Policy;
using System.Text;

namespace CMGWpf.UndoRedo
{
    // These mementos are used to execute, undo, and redo various transactions. Each accesses the FileViewModel, TracksViewModel, and ToolsViewModel as singletons. The TrackViewModel and GeneratorViewModel are accessed by instance.
    public class Memento
    {
    }
    public enum FileMementos
    {
        Comment,
    }
    public class CommentMemento:Memento
    {
        public string OldComment { get; set; } = "";
        public string NewComment { get; set; } = "";
    }
    public class AddTrackMemento:Memento
    {
        public Model.Track? Track { get; set; } = null!;
    }

    public class PreferencesMemento:Memento
    {
        public bool OldIsSnap { get; set; } = false;
        public string OldRecordFormat { get; set; } = "";
        public double OldSnapIncrement { get; set; } = 0;
        public string OldSoundFontFileLocation { get; set; } = "";
        public double OldPlayAnalyticsWindow { get; set; } = 1;
        public bool NewIsSnap { get; set; } = false;
        public string NewRecordFormat { get; set; } = "";
        public double NewSnapIncrement { get; set; } = 0;
        public string NewSoundFontFileLocation { get; set; } = "";
        public double NewPlayAnalyticsWindow { get; set; } = 1;

    }
    public class  DeleteTrackMemento:Memento 
    {
        public TrackViewModel? TrackVM = null;
        public Model.Track? OldTrack = null;
        public int OldTrackLocation { get; set; } = -1;
    }
    public class  RenameTrackMemento:Memento 
    {
        public TrackViewModel? TrackVM = null;
        public string OldTrackName { get; set; } = "";
        public string NewTrackName { get; set; } = "";
    }
    public class TrackSoloMemento : Memento
    {
        public TrackViewModel? TrackVM = null;
        public bool Solo { get; set; } = false;
    }
    public class TrackMuteMemento : Memento
    {
        public TrackViewModel? TrackVM = null;
        public bool Mute { get; set; } = false;
    }
    public class TrackMoveMemento : Memento
    {
        public TrackViewModel? TrackVM = null;
    }
    public class TrackShiftMemento : Memento
    {
        public TrackViewModel? TrackVM = null;
        public double ShiftAmount { get; set; } = 0;
    }
    public class TrackDuplicateMemento : Memento
    {
        public TrackViewModel? TrackVM = null;
        public Model.Track? NewTrack { get; set; } = null;
    }
    public class TrackVolumeMemento : Memento
    {
        public TrackViewModel? TrackVM = null;
        public int OldVolume { get; set; } = 0;
        public int NewVolume { get; set; } = 0;
    }
    public class  AddModifyGeneratorMemento : Memento
    {
        public GeneratorViewModel? GeneratorVM = null;
        public GeneratorEditMode Mode { get; set; } = GeneratorEditMode.Add;
        public string NewGeneratorName { get; set; } = "";
        public Generator? NewGenerator { get; set; } = null;
        public Generator? OldGenerator { get; set; } = null;
        public int OldGeneratorLocation { get; set; } = -1;
    }
    public class DeleteGeneratorMemento : Memento
    {
        public GeneratorViewModel? GeneratorVM = null;
        public Generator? OldGenerator { get; set; } = null;
    }
    public class MoveCopyGeneratorMemento : Memento
    {
        public GeneratorViewModel? GeneratorVM = null;
        public MoveCopyMode Mode { get; set; } = MoveCopyMode.Move;
        public Generator? OldGenerator { get; set; } = null;
        public Generator? NewGenerator { get; set; } = null;
    }
    public class ModifyMuteGeneratorMemento : Memento
    {
        public GeneratorViewModel? GeneratorVM = null;
        public bool Mute { get; set; } = false;
    }
    public class MoveGeneratorPositionMemento : Memento
    {
        public GeneratorViewModel? GeneratorVM = null;
        public Generator? Generator { get; set; } = null;
        public int OldPosition { get; set; } = 0;
        public int NewPosition { get; set; } = 0;
    }
    public class MoveGeneratorStopTimeMemento : Memento
    {
        public GeneratorViewModel? GeneratorVM = null;
        public Generator? Generator { get; set; } = null;
        public double OldStopTime { get; set; } = 0;
        public double NewStopTime { get; set; } = 0;
    }
    public class MoveGeneratorStartTimeMemento : Memento
    {
        public GeneratorViewModel? GeneratorVM = null;
        public Generator? Generator { get; set; } = null;
        public double OldStartTime { get; set; } = 0;
        public double NewStartTime { get; set; } = 0;
    }
    public class SetDurationsEqualMemento : Memento
    {
        public Generator? PrimaryGenerator = null;
        public List<Generator> SecondaryGenerators = [];
        public string Option = "Start Time";
    }
    public class AlignStartOrStopTimeMemento : Memento
    {
        public Generator? PrimaryGenerator = null;
        public List<Generator> SecondaryGenerators = [];
        public string Option = "Start Time";
    }
    public class StaggerStartTimeMemento : Memento
    {
        public GeneratorViewModel? GeneratorVM = null;
        public Generator? PrimaryGenerator = null;
        public List<Generator> SecondaryGenerators = [];
        public double StaggerAmount = 0;
    }

}
