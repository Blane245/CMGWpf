using CMGWpf.Dialogs;
using CMGWpf.Model;
using CMGWpf.Model.Generators;
using CMGWpf.PlayFunctions;
using CMGWpf.Types;
using CMGWpf.UndoRedo;
using CMGWpf.Utilities;
using CMGWpf.View;
using System.Windows;

namespace CMGWpf.MVVM
{
    public class GeneratorCommands(GeneratorViewModel vm, Generator generator)
    {
        private readonly GeneratorViewModel vm = vm;
        private readonly Generator generator = generator;
        #region Generator Control Commands
        // handle add generator initiated from the track context menu and modify (edit) initiated from the generator context menu.
        public void Submit()
        {
            if (generator == null) return;
            // perform validation and update generator properties
            vm.Messages = generator.Validate();
            if (vm.Messages.Count == 0) // the UI generator is error free, so add it to the parent track
            {
                // either add the generator or modify an existing generator based on the mode
                UndoRedoManager.ExecuteCommand(new AddModifyGeneratorCommand(new AddModifyGeneratorMemento { GeneratorVM = vm, Mode = vm.Mode, NewGeneratorName = vm.NewGeneratorName, NewGenerator = generator, OldGenerator = vm.Generator }));
                if (vm.ActiveGeneratorDialog is GeneratorDialog gd) gd.userCancel = false;
                vm.ActiveGeneratorDialog?.Close();
                vm.ActiveGeneratorDialog = null;
            }

        }
        public void Delete()
        {
            if (generator == null) return;
            vm.Status = [];
            if (vm.ActiveGeneratorDialog != null)
            {
                _ = MessageBox.Show($"Generator '{generator.Name}' cannot be deleted while being edited.", "Generator Delete Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBoxResult result = MessageBox.Show($"Are you sure you want to delete the generator '{generator.Name}'? This action cannot be undone.", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                UndoRedoManager.ExecuteCommand(new DeleteGeneratorCommand(new DeleteGeneratorMemento { GeneratorVM = vm, OldGenerator = generator }));
            }
        }
        public void Mute()
        {
            if (generator == null) return;
            UndoRedoManager.ExecuteCommand(new ModifyMuteGeneratorCommand(new ModifyMuteGeneratorMemento { GeneratorVM = vm, Mute = generator.Mute }));
        }
        public void Edit()
        {
            if (generator == null) return;
            vm.Status = [];
            if (vm.ActiveGeneratorDialog != null)
            {
                _ = MessageBox.Show($"Generator {vm.Generator.Name} is already being edited.'", "Duplicate Generator Edit", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            vm.Mode = GeneratorEditMode.Modify;
            vm.NewGeneratorName = generator.Name;

            // Set the appropriate panel based on generator type
            string generatorType = generator.ToString();
            vm.GeneratorPanel = generatorType switch
            {
                "Algorithmic" => new Panels.Algorithmic.AlgorithmicPanel(),
                "Stochastic" => new Panels.Stochastic.StochasticPanel(),
                "ChordSequencer" => new Panels.ChordSequencer.ChordSequencerPanel(),
                _ => null
            };

            vm.ActiveGeneratorDialog = new GeneratorDialog()
            {
                DataContext = vm,
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            vm.ActiveGeneratorDialog.Show();
        }
        public void Move()
        {
            vm.MoveCopyMode = MoveCopyMode.Move;
            MoveCopy();
        }
        public void Copy()
        {
            vm.MoveCopyMode = MoveCopyMode.Copy;
            MoveCopy();
        }
        public void MoveCopy()
        {
            if (generator == null) return;
            vm.Messages = [];
            if (vm.ActiveGeneratorDialog != null)
            {
                _ = MessageBox.Show($"Cannot move or copy '{vm.Generator.Name}' while generator is being edited.", "Generator Move/Copy error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            vm.ActiveGeneratorDialog = new MoveCopyGeneratorDialog()
            {
                DataContext = vm,
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            vm.ActiveGeneratorDialog.ShowDialog();
        }
        public void MoveCopyAction()
        {
            if (generator == null) return;
            Track? targetTrack = vm.SelectedTrack;
            if (targetTrack == null)
            {
                _ = MessageBox.Show("No target track selected.", "Move/copy Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string newGeneratorName = "G" + Uid.Get("generator", FileViewModel.Instance.File.Tracks).ToString();
            Generator newGenerator = generator.Clone(targetTrack);
            newGenerator.Name = newGeneratorName;
            UndoRedoManager.ExecuteCommand(new MoveCopyGeneratorCommand(new MoveCopyGeneratorMemento { GeneratorVM = vm, Mode = vm.MoveCopyMode, OldGenerator = generator, NewGenerator = newGenerator }));
            vm.ActiveGeneratorDialog?.Close();
            vm.ActiveGeneratorDialog = null;
        }
        // This command causes the PlayEngine to startup with the current generator
        public void Play()
        {
            PlayEngine.StartUp(generator, true, false);
        }
        #endregion
    }
}

    
