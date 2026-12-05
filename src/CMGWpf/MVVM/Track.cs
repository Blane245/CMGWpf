using CMGWpf.Dialogs;
using CMGWpf.Dialogs.TrackTools;
using CMGWpf.Model.Generators;
using CMGWpf.Types;
using CMGWpf.UndoRedo;
using CMGWpf.View;
using System.Collections.ObjectModel;
using System.Runtime.Intrinsics.X86;
using System.Windows;

namespace CMGWpf.MVVM
{
    public class TrackCommands(TrackViewModel vm)
    {
        private readonly TrackViewModel vm = vm;
        #region Track Control Commands
        public void Delete()
        {
            if (vm.Track == null) return;

            // need a message here to the user to confirm deletion of the track, as this cannot be undone.
            MessageBoxResult result = MessageBox.Show($"Are you sure you want to delete the track '{vm.Track}'? This action cannot be undone.", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                // User confirmed deletion, proceed with deleting the track
                UndoRedoManager.ExecuteCommand(new DeleteTrackCommand(new DeleteTrackMemento { TrackVM = vm, OldTrack = vm.Track}));
            }
            else
            {
                // User canceled deletion, exit the method
                vm.Status = new ObservableCollection<Message> { new Message { Text = $"Deletion of track '{vm.Track.Name}' canceled.", Error = false } };
                return;
            }

        }
        public void Rename()
        {
            if (vm.Track == null) return;
            if (vm.ActiveRenameDialog != null)
            {
                _ = MessageBox.Show($"Rename already in progress for track '{vm.Track.Name}'", "Duplicate Rename Dialog", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            vm.NewTrackName = vm.Track.Name;
            vm.ActiveRenameDialog = new RenameTrack
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };
            vm.StatusMessages.Clear();
            vm.ActiveRenameDialog.Show();
        }
        public void RenameOK()
        {
            if (vm.Track == null) return;
            string newName = vm.NewTrackName.Trim();
            string oldName = vm.Track.Name;
            if (string.IsNullOrEmpty(newName))
            {
                _ = MessageBox.Show("Track name cannot be empty.", "Invalid Name", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            foreach (TrackViewModel trackVM in TracksViewModel.Instance.Tracks)
            {
                if (vm.Track != trackVM.Track && string.Equals(trackVM.Track.Name, newName, StringComparison.OrdinalIgnoreCase))
                {
                    _ = MessageBox.Show($"Track name '{newName}' already exists. Please choose a different name.", "Duplicate Name", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }
            UndoRedoManager.ExecuteCommand(new RenameTrackCommand(new RenameTrackMemento { TrackVM = vm, OldTrackName = oldName, NewTrackName = newName }));
            vm.ActiveRenameDialog?.Close();
            vm.ActiveRenameDialog = null;
        }
        public void Mute()
        {
            if (vm.Track == null) return;
            UndoRedoManager.ExecuteCommand(new ModifyTrackMuteCommand(new TrackMuteMemento { TrackVM = vm, Mute = vm.Track.Mute }));
        }
        public void Solo()
        {
            if (vm.Track == null) return;
            UndoRedoManager.ExecuteCommand(new ModifyTrackSoloCommand(new TrackSoloMemento { TrackVM = vm, Solo = vm.Track.Solo }));
        }
        public void MoveUp()
        {
            if (vm.Track == null) return;
            UndoRedoManager.ExecuteCommand(new MoveTrackUpCommand(new TrackMoveMemento { TrackVM = vm }));
        }
        public void MoveDown()
        {
            if (vm.Track == null) return;
            UndoRedoManager.ExecuteCommand(new MoveTrackDownCommand(new TrackMoveMemento { TrackVM = vm }));
        }
        // the execution of adding a generator is located in the GeneratorViewModel along side modify generator
        public void AddGenerator(GENERATORTYPE type)
        {
            if (vm.Track == null) return;
            var generator = Generator.GeneratorFactory.Create(type, vm.Track);
            GeneratorViewModel generatorViewModel = new(generator, vm)
            {
                UIGenerator = generator.Clone(vm.Track),
                Mode = GeneratorEditMode.Add,
                NewGeneratorName = generator.Name
            };
            string generatorType = generator.ToString();
            generatorViewModel.GeneratorPanel = generatorType switch
            {
                "Algorithmic" => new Panels.Algorithmic.AlgorithmicPanel(),
                "Stochastic" => new Panels.Stochastic.StochasticPanel(),
                "ChordSequencer" => new Panels.ChordSequencer.ChordSequencerPanel(),
                _ => null
            };
            GeneratorDialog activeDialog = new()
            {
                DataContext = generatorViewModel,
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            generatorViewModel.ActiveGeneratorDialog = activeDialog;
            activeDialog.ShowDialog();
        }
        public void Shift()
        {
            if (vm.Track == null) return;
            // check if a generator on this track is being edited and block if so
            if (vm.CachedGenerators != null)
            {
                foreach (var gVm in vm.CachedGenerators)
                {
                    if (gVm.ActiveGeneratorDialog != null)
                    {
                        _ = MessageBox.Show($"One or more generators on track '{vm.Track.Name}' are being edited. Track cannot be duplicated.", "Track Duplication Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
            }

            // prevent multiple shift dialogs
            if (vm.ActiveShiftDialog != null)
            {
                _ = MessageBox.Show($"Track shift already in progress for track '{vm.Track.Name}'", "Duplicate Shift Dialog", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            vm.ActiveShiftDialog = new TrackShift
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };
            vm.StatusMessages.Clear();
            vm.ActiveShiftDialog.Show();
        }
        public void ShiftOK()
        {
            if (vm.Track == null) return;

            // check that the shift amount will not cause any of the track's generator to have a start time less that 0
            Generator? g = vm.Track.Generators.Find((g) => g.StartTime + vm.ShiftAmount < 0);
            if (g != null)
            {
                _ = MessageBox.Show($"The shift amount will move the start time of at least one generator, '{g.Name}', before zero.", "Track Shift Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            UndoRedoManager.ExecuteCommand(new ShiftTrackCommand(new TrackShiftMemento { TrackVM = vm, ShiftAmount = vm.ShiftAmount }));
            vm.ActiveShiftDialog?.Close();
            vm.ActiveShiftDialog = null;
        }
        public void Duplicate()
        {
            if (vm.Track == null) return;
            // check if a generator on this track is being edited and block if so
            if (vm.CachedGenerators != null)
            {
                foreach (var gVm in vm.CachedGenerators)
                {
                    if (gVm.ActiveGeneratorDialog != null)
                    {
                        _ = MessageBox.Show($"One or more generators on track '{vm.Track.Name}' are being edited. Track cannot be duplicated.", "Track Duplication Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
            }
            MessageBoxResult response = MessageBox.Show($"Press OK to confirm duplication of track '{vm.Track.Name}' or Cancel to abort duplication.", "Track Duplication", MessageBoxButton.OKCancel);
            if (response == MessageBoxResult.Cancel) return;

            UndoRedoManager.ExecuteCommand(new DuplicateTrackCommand(new TrackDuplicateMemento { TrackVM = vm, NewTrack = vm.Track }));
        }
        public void Volume()
        {
            if (vm.Track == null) return;
            if (vm.ActiveVolumeDialog != null)
            {
                _ = MessageBox.Show($"Volume adjustment already in progress for track '{vm.Track.Name}'", "Duplicate Volume Dialog", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            vm.ActiveVolumeDialog = new TrackVolume
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };
            vm.StatusMessages = [];
            vm.ActiveVolumeDialog.Show();
        }
        public void VolumeOK()
        {
            if (vm.Track == null) return;
            UndoRedoManager.ExecuteCommand(new AdjustTrackVolumeCommand(new TrackVolumeMemento { TrackVM = vm, OldVolume = vm.Track.Volume, NewVolume = vm.NewVolume }));
            vm.ActiveVolumeDialog?.Close();
            vm.ActiveVolumeDialog = null;
        }
        #endregion
    }
}
