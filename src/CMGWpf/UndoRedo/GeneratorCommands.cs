using CMGWpf.Dialogs;
using CMGWpf.Model.Generators;
using CMGWpf.Types;
using CMGWpf.View;
using System.Collections.ObjectModel;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace CMGWpf.UndoRedo
{
    public class AddModifyGeneratorCommand (AddModifyGeneratorMemento memento) : Command
    {
        public override void Execute()
        {
            GeneratorEditMode mode = memento.Mode;
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.NewGeneratorName != "" && memento.NewGenerator is Generator newGenerator)
            {
                string newGeneratorName = memento.NewGeneratorName;
                newGenerator = newGenerator.Clone(newGenerator.Parent);
                    // either add the generator or modify an existing generator based on the mode
                    if (mode == GeneratorEditMode.Modify)
                    {
                        if (memento.OldGenerator is Generator oldGenerator)
                        {
                            // find the generator in the parent track and update its properties based on the UI generator
                            int index = oldGenerator.Parent.Generators.FindIndex((Generator g) => g.Name == oldGenerator.Name);
                            if (index < 0) // this should not happen
                            {
                                vm.Messages.Add(new Message { Text = $"SYSTEM ERROR: Generator '{oldGenerator.Name}' not found in track '{oldGenerator.Parent.Name}'.", Error = true });
                                return;
                            }
                            else
                            {
                                memento.OldGeneratorLocation = index;
                                newGenerator.Name = newGeneratorName;
                                oldGenerator.Parent.Generators[index] = newGenerator;
                                vm.UpdateGenerator(newGenerator);
                                vm.Messages.Add(new Message { Text = $"Generator '{oldGenerator.Name}' on track '{oldGenerator.Parent.Name}' updated successfully.", Error = false });
                                vm.IsDirty = true;
                            }
                        }
                }
                else if (vm.Mode == GeneratorEditMode.Add)
                {
                    newGenerator.Name = newGeneratorName;
                    newGenerator.Parent.Generators.Add(newGenerator);
                    memento.OldGeneratorLocation = newGenerator.Parent.Generators.Count - 1;
                    vm.UpdateGenerator(newGenerator);
                    vm.IsDirty = true;
                    vm.Messages.Add(new Message { Text = $"Generator '{newGenerator.Name}' on track '{newGenerator.Parent.Name}' added successfully.", Error = false });
                }
                else // this should not happen
                {
                    vm.Messages.Add(new Message { Text = $"SYSTEM ERROR: Invalid generator edit mode '{vm.Mode}'.", Error = true });
                    return;
                }
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
                vm.NotifyTrackChanged();
            }
        }
        public override void Undo()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.OldGenerator is Generator oldGenerator) 
            {
                int index = memento.OldGeneratorLocation;
                GeneratorEditMode mode = memento.Mode;
                if (mode == GeneratorEditMode.Add)
                {
                    oldGenerator.Parent.Generators.RemoveAt(index);
                }
                else if (mode == GeneratorEditMode.Modify)
                {
                    oldGenerator.Parent.Generators[index] = oldGenerator.Clone(oldGenerator.Parent);
                    vm.UpdateGenerator(oldGenerator);
                }
                else
                {
                    vm.Messages.Add(new Message { Text = $"SYSTEM ERROR: Invalid generator edit mode '{mode}' for undo operation.", Error = true });
                    return;
                }
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
                vm.NotifyTrackChanged();
                vm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => $"{(memento.Mode == GeneratorEditMode.Add ? "Add" : "Modify")} Generator";
    }
    public class  DeleteGeneratorCommand (DeleteGeneratorMemento memento) : Command 
    {
        public override void Execute()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.OldGenerator is Generator generator)
            {
                // User confirmed deletion, proceed with deleting the generator from the parent track
                Model.Track parentTrack = generator.Parent;
                List<Generator> generators = parentTrack.Generators;
                List<Generator> newGenerators = [];
                foreach (Generator theGenerator in generators)
                {
                    if (generator.Name != theGenerator.Name)
                        newGenerators.Add(theGenerator);
                }
                parentTrack.Generators = newGenerators;
                vm.IsDirty = true;
                vm.NotifyTrackChanged();
                vm.Status = [new Message { Text = $"Generator '{generator.Name}' deleted from track '{parentTrack.Name}'.", Error = false }];
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();

            }
        }
        public override void Undo()
        {
            // add the old generator back to the parent track at the end of the list of generator
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.OldGenerator is Generator oldGenerator)
            {
                oldGenerator.Parent.Generators.Add(oldGenerator);
                vm.IsDirty = true;
                vm.NotifyTrackChanged();
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
                vm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Delete Generator";
    }
    public class MoveCopyGeneratorCommand (MoveCopyGeneratorMemento memento) : Command
    {
        public override void Execute()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.OldGenerator is Generator generator && memento.NewGenerator is Generator newGenerator)
            {
                // Use TracksViewModel to handle the operation - it will handle status, dialog closing, and refresh
                vm.Status = MoveOrCopyGenerator(
                    generator,
                    generator.Parent,
                    newGenerator.Parent,
                    memento.Mode,
                    newGenerator.Name
                );
                // Refresh all track view models to reflect the changes
                TracksViewModel.Instance?.RefreshAllTracks();
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
                vm.IsDirty = true;
            }
        }
        public override void Undo()
        {
            // If move, move the generator back to the original track and remove new generator. If copy, remove the copied generator from the target track.
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.OldGenerator is Generator generator && memento.NewGenerator is Generator newGenerator)
            {
                if (memento.Mode == MoveCopyMode.Move)
                {
                    // Move the generator back to the original track
                    newGenerator.Parent.Generators.RemoveAll((Generator g) => g.Name == generator.Name);
                    generator.Parent.Generators.Add(generator);
                }
                else if (memento.Mode == MoveCopyMode.Copy)
                {
                    // Remove the copied generator from the target track
                    newGenerator.Parent.Generators.RemoveAll((Generator g) => g.Name == newGenerator.Name);
                    vm.IsDirty = true;
                    vm.NotifyTrackChanged();
                }
                // Refresh all track view models to reflect the changes
                TracksViewModel.Instance?.RefreshAllTracks();
                ToolsViewModel.Instance?.NotifyGeneratorListChanged();
                vm.IsDirty = UndoRedoManager.CanUndo();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => $"{(memento.Mode == MoveCopyMode.Move ? "Move" : "Copy")} Generator";
        private static ObservableCollection<Message> MoveOrCopyGenerator(Generator generator, Model.Track sourceTrack, Model.Track targetTrack, MoveCopyMode mode, string newGeneratorName)
        {
            if (mode == MoveCopyMode.Copy)
            {
                // Create a copy of the generator and add it to the target track
                Generator copiedGenerator = generator.Clone(targetTrack);
                copiedGenerator.Name = newGeneratorName;
                targetTrack.Generators.Add(copiedGenerator);
                return [new Message { Text = $"Generator '{generator.Name}' copied to track '{targetTrack.Name}' as '{newGeneratorName}'.", Error = false }];
            }
            else if (mode == MoveCopyMode.Move)
            {
                Generator thisGenerator = generator.Clone(targetTrack);
                // Remove the generator from the source track
                sourceTrack.Generators.RemoveAll((Generator g) => g.Name == generator.Name);
                // add to target track
                targetTrack.Generators.Add(thisGenerator);
                return [new Message { Text = $"Generator '{generator.Name}' moved from track '{sourceTrack.Name}' to track '{targetTrack.Name}'.", Error = false }];
            }
            else
            {
                return [new Message { Text = $"SYSTEM ERROR: Invalid move/copy mode '{mode}'.", Error = true }];
            }

        }
    }
    public class ModifyMuteGeneratorCommand (ModifyMuteGeneratorMemento memento) : Command
    {
        public override void Execute()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm)
            {
                vm.Status = [];
                vm.Generator.Mute = !vm.Generator.Mute;
                vm.IsDirty = true;
                vm.Status = [new Message { Text = $"Generator '{vm.Generator.Name}' is now {((vm.Generator.Mute) ? "muted" : "unmuted")}.", Error = false }];
                vm.NotifyGeneratorChanged();
                vm.NotifyTrackChanged();
            }
        }
        public override void Undo()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm)
            {
                vm.Generator.Mute = vm.Generator.Mute;
                vm.IsDirty = UndoRedoManager.CanUndo();
                vm.NotifyGeneratorChanged();
                vm.NotifyTrackChanged();
            }
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Modify Mute Generator";
    }
    public class MoveGeneratorPositionCommand(MoveGeneratorPositionMemento memento) : Command
    {
        public override void Execute()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.Generator is Generator generator)
            {
                generator.Position = memento.NewPosition;
                vm.IsDirty = true;
                vm.Status = [new Message { Text = $"Generator '{generator.Name}' position moved to {generator.Position}.", Error = false }];
            }
        }
        public override void Undo()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.Generator is Generator generator)
            {
                generator.Position = memento.OldPosition;
                vm.IsDirty = UndoRedoManager.CanUndo();
                vm.NotifyGeneratorChanged();
                vm.NotifyTrackChanged();
            }
        }
        public override void Redo()
        {
            Execute();
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.Generator is Generator generator)
            {
                vm.NotifyGeneratorChanged();
                vm.NotifyTrackChanged();
            }
        }
        public override string Description => "Move Generator Position";
    }
    public class MoveGeneratorStopTimeCommand(MoveGeneratorStopTimeMemento memento) : Command
    {
        public override void Execute()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.Generator is Generator generator)
            {
                generator.StopTime = memento.NewStopTime;
                vm.IsDirty = true;
                vm.Status = [new Message { Text = $"Generator '{generator.Name}' stop time moved to {generator.StopTime}.", Error = false }];
            }
        }
        public override void Undo()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.Generator is Generator generator)
            {
                generator.StopTime = memento.OldStopTime;
                vm.IsDirty = UndoRedoManager.CanUndo();
                vm.NotifyGeneratorChanged();
                vm.NotifyTrackChanged();
            }
        }
        public override void Redo()
        {
            Execute();
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.Generator is Generator generator)
            {
                vm.NotifyGeneratorChanged();
                vm.NotifyTrackChanged();
            }
        }
        public override string Description => "Move Generator Stop Time";
    }
    public class MoveGeneratorStartTimeCommand(MoveGeneratorStartTimeMemento memento) : Command
    {
        public override void Execute()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.Generator is Generator generator)
            {
                double delta = generator.StopTime - generator.StartTime;
                generator.StartTime = memento.NewStartTime;
                generator.StopTime = memento.NewStartTime + delta;
                FileViewModel.Instance.IsDirty = true;
                FileViewModel.Instance.Messages = [new Message { Text = $"Generator '{generator.Name}' start time moved to {generator.StartTime}.", Error = false }];
            }
        }
        public override void Undo()
        {
            if (memento.GeneratorVM is GeneratorViewModel vm && memento.Generator is Generator generator)
            {
                double delta = generator.StopTime - generator.StartTime;
                generator.StartTime = memento.OldStartTime;
                generator.StopTime = memento.OldStartTime + delta;
                FileViewModel.Instance.IsDirty = UndoRedoManager.CanUndo();
                vm.NotifyGeneratorChanged();
                vm.NotifyTrackChanged();
            }
        }
        public override void Redo()
        {
            Execute();
            if (memento.GeneratorVM is GeneratorViewModel vm)
            {
                vm.NotifyGeneratorChanged();
                vm.NotifyTrackChanged();
            }
        }
        public override string Description => "Move Generator Start Time";
    }
}
