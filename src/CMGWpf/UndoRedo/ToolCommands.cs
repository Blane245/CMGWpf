using CMGWpf.View;
using System;
using System.Collections.Generic;
using System.Text;

namespace CMGWpf.UndoRedo
{
    public class SetDurationsEqualCommand(SetDurationsEqualMemento memento) : Command
    {
        public override void Execute()
        {
            if (memento.PrimaryGenerator is Model.Generators.Generator primaryGenerator)
            {
                double primaryDuration = primaryGenerator.StopTime - primaryGenerator.StartTime;
                foreach (var secondaryGenerator in memento.SecondaryGenerators)
                {
                    double duration = secondaryGenerator.StopTime - secondaryGenerator.StartTime;
                    Model.Generators.Generator newSecondary = secondaryGenerator.Clone(secondaryGenerator.Parent);
                    if (memento.Option == "Start Time")
                    {
                        newSecondary.StopTime = newSecondary.StartTime + primaryDuration;
                    }
                    else
                    {
                        newSecondary.StartTime = newSecondary.StopTime - primaryDuration;
                    }
                    // replace the original secondary generators with the new ones on each parent track
                    int index = secondaryGenerator.Parent.Generators.IndexOf(secondaryGenerator);
                    secondaryGenerator.Parent.Generators[index] = newSecondary;
                }
                ToolsViewModel.Instance.Messages = [new Types.Message { Text = $"Generators' duration made equal to '{primaryGenerator.Name}' maintaining {memento.Option}s.", Error = false }];
                FileViewModel.Instance.IsDirty = true;
                TracksViewModel.Instance.RefreshAllTracks();
            }
        }
        public override void Undo()
        {
            // restore all of the secondary generators to their original state
            foreach (var secondaryGenerator in memento.SecondaryGenerators)
            {
                int index = secondaryGenerator.Parent.Generators.FindIndex((g)=> g.Name == secondaryGenerator.Name);
                secondaryGenerator.Parent.Generators[index] = secondaryGenerator;
                FileViewModel.Instance.IsDirty = UndoRedoManager.CanUndo();
                TracksViewModel.Instance.RefreshAllTracks();
            }
            FileViewModel.Instance.IsDirty = UndoRedoManager.CanUndo();
            TracksViewModel.Instance.RefreshAllTracks();
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Set Generator Durations Equal";
    }
    public class AlignStartOrStopTimeCommand(AlignStartOrStopTimeMemento memento) : Command
    {
        public override void Execute()
        {
            if (memento.PrimaryGenerator is Model.Generators.Generator primaryGenerator)
            {
                foreach (var secondaryGenerator in memento.SecondaryGenerators)
                {
                    double duration = secondaryGenerator.StopTime - secondaryGenerator.StartTime;
                    Model.Generators.Generator newSecondary = secondaryGenerator.Clone(secondaryGenerator.Parent);
                    if (memento.Option == "Start Time")
                    {
                        newSecondary.StartTime = primaryGenerator.StartTime;
                        newSecondary.StopTime = newSecondary.StartTime + duration;
                    }
                    else
                    {
                        newSecondary.StopTime = primaryGenerator.StopTime;
                        newSecondary.StartTime = newSecondary.StopTime - duration;
                    }
                    // replace the original secondary generators with the new ones on each parent track
                    int index = secondaryGenerator.Parent.Generators.FindIndex((g) => g.Name == secondaryGenerator.Name);
                    secondaryGenerator.Parent.Generators[index] = newSecondary;
                }
                ToolsViewModel.Instance.Messages = [new Types.Message { Text = $"Generators' {memento.Option}s aligned to '{primaryGenerator.Name}' {memento.Option}.", Error = false }];
                FileViewModel.Instance.IsDirty = true;
                TracksViewModel.Instance.RefreshAllTracks();
            }
        }
        public override void Undo()
        {
            // restore all of the secondary generators to their original state
            foreach (var secondaryGenerator in memento.SecondaryGenerators)
            {
                int index = secondaryGenerator.Parent.Generators.FindIndex((g) => g.Name == secondaryGenerator.Name);
                secondaryGenerator.Parent.Generators[index] = secondaryGenerator;
                FileViewModel.Instance.IsDirty = UndoRedoManager.CanUndo();
                TracksViewModel.Instance.RefreshAllTracks();
            }
            FileViewModel.Instance.IsDirty = UndoRedoManager.CanUndo();
            TracksViewModel.Instance.RefreshAllTracks();
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => $"Align Generators' {memento.Option}s.";
    }
    public class StaggerStartTimeCommand(StaggerStartTimeMemento memento) : Command
    {
        public override void Execute()
        {
            if (memento.PrimaryGenerator is Model.Generators.Generator primaryGenerator)
            {
                double staggerAmount = memento.StaggerAmount;
                double nextStart = primaryGenerator.StartTime + staggerAmount;
                foreach (var secondaryGenerator in memento.SecondaryGenerators)
                {
                    double duration = secondaryGenerator.StopTime - secondaryGenerator.StartTime;
                    Model.Generators.Generator newSecondary = secondaryGenerator.Clone(secondaryGenerator.Parent);
                        newSecondary.StartTime = nextStart;
                        newSecondary.StopTime = newSecondary.StartTime + duration;
                    // replace the original secondary generators with the new ones on each parent track
                    int index = secondaryGenerator.Parent.Generators.IndexOf(secondaryGenerator);
                    secondaryGenerator.Parent.Generators[index] = newSecondary;
                    nextStart += staggerAmount;
                }
                ToolsViewModel.Instance.Messages = [new Types.Message { Text = $"Generators' start times staggered by {staggerAmount} relative to '{primaryGenerator.Name}'.", Error = false }];
                FileViewModel.Instance.IsDirty = true;
                TracksViewModel.Instance.RefreshAllTracks();
            }
        }
        public override void Undo()
        {
            // restore all of the secondary generators to their original state
            foreach (var secondaryGenerator in memento.SecondaryGenerators)
            {
                int index = secondaryGenerator.Parent.Generators.FindIndex((g) => g.Name == secondaryGenerator.Name);
                secondaryGenerator.Parent.Generators[index] = secondaryGenerator;
                FileViewModel.Instance.IsDirty = UndoRedoManager.CanUndo();
                TracksViewModel.Instance.RefreshAllTracks();
            }
            FileViewModel.Instance.IsDirty = UndoRedoManager.CanUndo();
            TracksViewModel.Instance.RefreshAllTracks();
        }
        public override void Redo()
        {
            Execute();
        }
        public override string Description => "Stagger Generators' Start Times";
    }
}
