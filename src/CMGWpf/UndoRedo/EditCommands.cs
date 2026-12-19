using CMGWpf.Properties;
using CMGWpf.Services;
using CMGWpf.Utilities;
using CMGWpf.View;

namespace CMGWpf.UndoRedo
{
    public class ModifyFileCommentCommand(CommentMemento memento) : Command
    {
        public override void Execute()
        {
            FileViewModel vm = FileViewModel.Instance;
            if (vm != null)
            {
                vm.StatusMessages = [new Types.Message { Text = "Comment has changed.", Error = false }];
                vm.File.Comment = memento.NewComment;
                vm.IsDirty = true;
            }
        }
        public override void Undo()
        {
            FileViewModel vm = FileViewModel.Instance;
            if (vm != null)
            {
                vm.File.Comment = memento.OldComment;
                vm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "File comment";
    }
    public class AddTrackCommand(AddTrackMemento memento) : Command
    {
        public override void Execute()
        {
            FileViewModel vm = FileViewModel.Instance;
            if (vm != null)
            {
                int uid = Uid.Get("Track", vm.File.Tracks);
                Model.Track newTrack = new(uid);
                List<Model.Track> newTracks = [.. vm.File.Tracks];
                newTracks.Add(newTrack);
                memento.Track = newTrack;
                vm.NotifyTracksChanged(newTracks);
                vm.StatusMessages = [new Types.Message { Text = $"new Track named T{uid} added.", Error = false }];
                vm.IsDirty = true;
            }
        }
        public override void Undo()
        {
            FileViewModel vm = FileViewModel.Instance;
            if (vm != null && memento.Track != null)
            {
                vm.File.Tracks.Remove(memento.Track);
                vm.NotifyTracksChanged(vm.File.Tracks);
                vm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Add Track";
    }
    public class ModifyPreferencesCommand(PreferencesMemento memento) : Command
    {
        public override void Execute()
        {
            FileViewModel vm = FileViewModel.Instance;
            if (vm != null)
            {
                Settings.Default.CMGIsSnap = memento.NewIsSnap ? "true" : "false";
                Settings.Default.CMGRecordFormat = memento.NewRecordFormat;
                Settings.Default.CMGSnapIncrement = memento.NewSnapIncrement.ToString();
                Settings.Default.CMGSoundFontLocation = memento.NewSoundFontFileLocation;
                Settings.Default.CMGAnalyticsWindow = memento.NewPlayAnalyticsWindow.ToString();
                vm.StatusMessages = [new Types.Message { Text = $"Preferences Updated.", Error = false }];
            }
        }
        public override void Undo()
        {
            FileViewModel vm = FileViewModel.Instance;
            if (vm != null)
            {
                GlobalService.Instance.IsSnap = memento.OldIsSnap;
                GlobalService.Instance.RecordFormat = memento.OldRecordFormat;
                GlobalService.Instance.SnapIncrement = memento.OldSnapIncrement;
                GlobalService.Instance.SoundFontFileLocation = memento.OldSoundFontFileLocation;
                GlobalService.Instance.PlayAnalyticsWindow = memento.OldPlayAnalyticsWindow;
                Settings.Default.CMGIsSnap = memento.OldIsSnap ? "true" : "false";
                Settings.Default.CMGRecordFormat = memento.OldRecordFormat;
                Settings.Default.CMGSnapIncrement = memento.OldSnapIncrement.ToString();
                Settings.Default.CMGSoundFontLocation = memento.OldSoundFontFileLocation;
                Settings.Default.CMGAnalyticsWindow = memento.OldPlayAnalyticsWindow.ToString();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Edit Preferences";
    }
}
