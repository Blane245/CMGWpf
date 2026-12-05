using CMGWpf.Model;
using CMGWpf.Types;
using CMGWpf.View;
using System.Collections.ObjectModel;

namespace CMGWpf.UndoRedo
{
    public class DeleteTrackCommand(DeleteTrackMemento memento) : Command
    {
        public override void Execute()
        {
            TrackViewModel? vm = memento.TrackVM;
            if (vm != null)
            {
                // User confirmed deletion, proceed with deleting the track
                ObservableCollection<TrackViewModel> newTrackVMs = [];
                // find the track in the tracks collection with the name of the old track
                int location = -1;
                for (int i = 0; i < TracksViewModel.Instance.Tracks.Count; i++)
                {
                    if (vm.Track.Name == TracksViewModel.Instance.Tracks[i].Track.Name)
                    {
                        location = i;
                    }
                    else newTrackVMs.Add(TracksViewModel.Instance.Tracks[i]);
                }
                if (location < 0) return;
                memento.OldTrackLocation = location;

                // remove the track 
                vm.Status = [new Message { Text = $"Deleted track: '{vm.Track.Name}'", Error = false }];
                TracksViewModel.Instance.Tracks = newTrackVMs;
                TracksViewModel.Instance.NotifyTracksChanged(newTrackVMs);
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
            }
        }
        public override void Undo()
        {
            // add the track back from the memento. It should contain the old track's generators and other properties.
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel ? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null && memento.OldTrack != null)
            {
                fileVm.File.Tracks.Insert(memento.OldTrackLocation, memento.OldTrack);
                fileVm.NotifyTracksChanged(fileVm.File.Tracks);
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
                fileVm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Delete Track";
    }
    public class RenameTrackCommand(RenameTrackMemento memento) : Command
    {
        public override void Execute()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null && memento.NewTrackName != "")
            {
                trackVm.Track.Name = memento.NewTrackName;
                trackVm.NotifyTrackChanged(trackVm.Track);
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
                fileVm.IsDirty = true;
                trackVm.Status = [new Message { Text = $"Renamed track: '{memento.OldTrackName}' to '{memento.NewTrackName}'", Error = false }];
            }
        }
        public override void Undo()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null && memento.OldTrackName != "")
            {
                trackVm.Track.Name = memento.OldTrackName;
                trackVm.NotifyTrackChanged(trackVm.Track);
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
                fileVm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Rename Track";
    }
    public class ModifyTrackSoloCommand(TrackSoloMemento memento) : Command
    {
        public override void Execute()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null)
            {
                trackVm.Track.Solo = !memento.Solo;
                trackVm.NotifyTrackChanged(trackVm.Track);
                fileVm.IsDirty = true;
                trackVm.Status = [new Message { Text = $"Track '{trackVm.Track.Name}' is now {(trackVm.Track.Solo ? "soloed" : "unsoloed")}.", Error = false }];
            }
        }
        public override void Undo()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null)
            {
                trackVm.Track.Solo = memento.Solo;
                trackVm.NotifyTrackChanged(trackVm.Track);
                fileVm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Modify Track Solo";
    }
    public class ModifyTrackMuteCommand(TrackMuteMemento memento) : Command
    {
        public override void Execute()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null)
            {
                trackVm.Track.Mute = !memento.Mute;
                trackVm.NotifyTrackChanged(trackVm.Track);
                fileVm.IsDirty = true;
                trackVm.Status = [new Message { Text = $"Track '{trackVm.Track.Name}' is now {(trackVm.Track.Mute ? "muted" : "unmuted")}.", Error = false }];
            }
        }
        public override void Undo()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null)
            {
                trackVm.Track.Mute = memento.Mute;
                trackVm.NotifyTrackChanged(trackVm.Track);
                fileVm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Modify Track Mute";
    }
    public class MoveTrackUpCommand(TrackMoveMemento memento) : Command
    {
        public override void Execute()
        {
            MoveTrackUp.Execute(memento);
        }
        public override void Undo() // reverse move up by moving down
        {
            MoveTrackDown.Execute(memento);
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Move Track Up";
    }
    public class MoveTrackDownCommand(TrackMoveMemento memento) : Command
    {
        public override void Execute()
        {
            MoveTrackDown.Execute(memento);
        }
        public override void Undo() // reverse move up by moving up
        {
            MoveTrackUp.Execute(memento);
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Move Track Down";
    }
    public class MoveTrackUp
    {
        public static void Execute(TrackMoveMemento memento)
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null)
            {
                int index = -1;
                var tracks = TracksViewModel.Instance.Tracks;
                for (int i = 0; i < tracks.Count; i++)
                {
                    if (tracks[i].Track == trackVm.Track)
                    {
                        index = i;
                        break;
                    }
                }
                if (index > 0)
                {
                    ObservableCollection<TrackViewModel> newTracks = new(tracks);
                    (newTracks[index], newTracks[index - 1]) = (newTracks[index - 1], newTracks[index]);
                    TracksViewModel.Instance.Tracks = newTracks;
                    TracksViewModel.Instance.NotifyTracksChanged(newTracks);
                    fileVm.IsDirty = true;
                    trackVm.Status = [new Message { Text = $"Moved track '{trackVm.Track.Name}' up.", Error = false }];
                }
            }
        }
    }
    public static class MoveTrackDown
    {
        public static void Execute(TrackMoveMemento memento)
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null)
            {
                int index = -1;
                var tracks = TracksViewModel.Instance.Tracks;
                for (int i = 0; i < tracks.Count; i++)
                {
                    if (tracks[i].Track == trackVm.Track)
                    {
                        index = i;
                        break;
                    }
                }
                if (index < tracks.Count - 1)
                {
                    ObservableCollection<TrackViewModel> newTracks = new(tracks);
                    (newTracks[index], newTracks[index + 1]) = (newTracks[index + 1], newTracks[index]);
                    TracksViewModel.Instance.Tracks = newTracks;
                    TracksViewModel.Instance.NotifyTracksChanged(newTracks);
                    fileVm.IsDirty = UndoRedoManager.CanUndo();
                    trackVm.Status = [new Message { Text = $"Moved track '{trackVm.Track.Name}' down.", Error = false }];
                }
            }
        }
    }
    public class ShiftTrackCommand(TrackShiftMemento memento) : Command
    {
        public override void Execute()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null)
            {
                Track newTrack = trackVm.Track.Clone();
                // Shift the track's generators by the specified amount
                foreach (var generator in newTrack.Generators)
                {
                    generator.StartTime += trackVm.ShiftAmount;
                    generator.StopTime += trackVm.ShiftAmount;
                }
                trackVm.NotifyTrackChanged(newTrack);
                fileVm.IsDirty = true;
                trackVm.Status = [new Message { Text = $"Shifted track '{trackVm.Track.Name}' by {trackVm.ShiftAmount} seconds.", Error = false }];
            }

        }
        public override void Undo()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null)
            {
                // Reverse the shift
                Track newTrack = trackVm.Track.Clone();
                foreach (var generator in newTrack.Generators)
                {
                    generator.StartTime -= trackVm.ShiftAmount;
                    generator.StopTime -= trackVm.ShiftAmount;
                }
                trackVm.NotifyTrackChanged(newTrack);
                fileVm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Shift Track";
    }
    public class DuplicateTrackCommand(TrackDuplicateMemento memento) : Command
    {
        public override void Execute()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null && memento.NewTrack != null)
            {
                // Create new file first
                CMGFile newFile = fileVm.File.Clone();

                // Clone the track - this already clones all generators with the correct parent reference
                Track newTrack = trackVm.Track.Clone();
                int uid = Utilities.Uid.Get("Track", newFile.Tracks);
                newTrack.Name = "T" + uid.ToString();
                memento.NewTrack.Name = newTrack.Name;

                // ADD the track to the file BEFORE renaming generators
                // so Uid.Get can see all generators when generating unique names
                newFile.Tracks.Add(newTrack);
                memento.NewTrack = newTrack;

                // NOW rename generators to have unique names (Uid.Get can see them in newFile.Tracks)
                foreach (var g in newTrack.Generators)
                {
                    int gUid = Utilities.Uid.Get("Generator", newFile.Tracks);
                    g.Name = "G" + gUid.ToString();
                }
                fileVm.IsDirty = true;

                // Set the new file - this automatically triggers TracksViewModel to refresh
                FileViewModel.Instance.File = newFile;

                trackVm.Status = [new Message() { Text = $"Track '{trackVm.Track.Name}' duplicated to Track '{newTrack.Name}'.", Error = false }];
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
            }

        }
        public override void Undo()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null && memento.NewTrack != null)
            {
                // Create new file first
                CMGFile newFile = FileViewModel.Instance.File.Clone();

                // delete the duplicated track from the file
                newFile.Tracks = [];
                foreach (Track track in FileViewModel.Instance.File.Tracks)
                {
                    if (track.Name != memento.NewTrack.Name)
                    {
                        newFile.Tracks.Add(track);
                    }
                }
                fileVm.File = newFile;
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
                fileVm.NotifyTracksChanged(newFile.Tracks);
                fileVm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Duplicate Track";
    }
    public class AdjustTrackVolumeCommand(TrackVolumeMemento memento) : Command
    {
        public override void Execute()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null)
            {
                Track newTrack = trackVm.Track.Clone();
                newTrack.Volume = memento.NewVolume;
                trackVm.NewVolume = memento.NewVolume; // refresh the dialog newVolume value on a redo
                trackVm.NotifyTrackChanged(newTrack);
                fileVm.IsDirty = true;
                trackVm.Status = [new Message { Text = $"Volume for track '{trackVm.Track.Name}' set to {memento.NewVolume}dB", Error = false }];
            }
        }
        public override void Undo()
        {
            TrackViewModel? trackVm = memento.TrackVM;
            FileViewModel? fileVm = FileViewModel.Instance;
            if (trackVm != null && fileVm != null)
            {
                Track newTrack = trackVm.Track.Clone();
                newTrack.Volume = memento.OldVolume;
                trackVm.NotifyTrackChanged(newTrack);
                trackVm.NewVolume = memento.OldVolume;
                fileVm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Adjust Track Volume";
    }

}
