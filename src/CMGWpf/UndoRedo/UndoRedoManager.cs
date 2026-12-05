using CMGWpf.Utilities;
using CMGWpf.View;

namespace CMGWpf.UndoRedo
{
    public static class UndoRedoManager
    {
        const int MaxStackSize = 500;
        public static readonly Stack<IUndoableCommand> UndoStack = new Stack<IUndoableCommand>(MaxStackSize);
        public static readonly Stack<IUndoableCommand> RedoStack = new Stack<IUndoableCommand>(MaxStackSize);
        public static void ExecuteCommand(IUndoableCommand command)
        {
            command.Execute();
            if (UndoStack.Count >= MaxStackSize)
            {
                RemoveBottom(UndoStack);
            }
            UndoStack.Push(command);
            RedoStack.Clear();
            FileViewModel.Instance.UpdateUndoRedoMenuItems();
        }
        public static void Undo()
        {
            if (UndoStack.Count > 0)
            {
                IUndoableCommand command = UndoStack.Pop();
                command.Undo();
                if (RedoStack.Count >= MaxStackSize)
                {
                    RemoveBottom(RedoStack);
                }
                RedoStack.Push(command);
                FileViewModel.Instance.UpdateUndoRedoMenuItems();
            }
        }
        public static void Redo()
        {
            if (RedoStack.Count > 0)
            {
                IUndoableCommand command = RedoStack.Pop();
                command.Redo();
                if (UndoStack.Count >= MaxStackSize)
                {
                    RemoveBottom(UndoStack);
                }
                UndoStack.Push(command);
                FileViewModel.Instance.UpdateUndoRedoMenuItems();
            }
        }
        public static void ClearHistory()
        {
            UndoStack.Clear(); // disables the Undo menu item and resets its text to "Undo"
            RedoStack.Clear(); // disables the Redo menu item and resets its text to "Redo"
            FileViewModel.Instance.UpdateUndoRedoMenuItems();
        }
        private static void RemoveBottom(Stack<IUndoableCommand> stack)
        {
            Stack<IUndoableCommand> tempStack = new Stack<IUndoableCommand>(MaxStackSize);
            while (stack.Count > 1)
            {
                tempStack.Push(stack.Pop());
            }
            stack.Pop();
            while (tempStack.Count > 0)
            {
                stack.Push(tempStack.Pop());
            }
        }
        public static bool CanUndo() => UndoStack.Count > 0;
        public static bool CanRedo() => RedoStack.Count > 0;

        // update the Edit Menu Undo item text to reflect the top command description and enable/Disable the menu item.
        public static string GetUndoDescription() => CanUndo() ? "Undo " + UndoStack.Peek().Description : "Undo";
        // update the Edit Menu Redo item text to reflect the top command description and enable/Disable the menu item.
        public static string GetRedoDescription() => CanRedo() ? "Redo " + RedoStack.Peek().Description : "Redo";

    }
}