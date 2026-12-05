using System;
using System.Collections.Generic;
using System.Text;

namespace CMGWpf.UndoRedo
{
    public abstract class Command: IUndoableCommand
    {
        public abstract void Execute();

        public abstract void Undo();

        public abstract void Redo();

        public abstract string Description { get; }
    }
}
