using System;
using System.Collections.Generic;
using UnityEngine;

namespace DesignLens.Furniture
{
    public interface IDesignCommand
    {
        string Description { get; }
        void Execute();
        void Undo();
    }

    /// <summary>
    /// Generic Command Pattern undo/redo stack for AR Design Studio editing operations.
    /// Supports transform moves, rotations, scales, material changes, placement, duplication, and deletion.
    /// </summary>
    public class UndoRedoManager : MonoBehaviour
    {
        [SerializeField] private int maxHistory = 40;

        private readonly Stack<IDesignCommand> _undoStack = new Stack<IDesignCommand>();
        private readonly Stack<IDesignCommand> _redoStack = new Stack<IDesignCommand>();

        public bool CanUndo => _undoStack.Count > 0;
        public bool CanRedo => _redoStack.Count > 0;

        public event Action OnHistoryChanged;

        public void RecordAndExecute(IDesignCommand command)
        {
            if (command == null) return;
            command.Execute();
            PushUndo(command);
        }

        public void RecordExecuted(IDesignCommand command)
        {
            if (command == null) return;
            PushUndo(command);
        }

        public void Undo()
        {
            if (_undoStack.Count == 0) return;
            IDesignCommand cmd = _undoStack.Pop();
            cmd.Undo();
            _redoStack.Push(cmd);
            OnHistoryChanged?.Invoke();
        }

        public void Redo()
        {
            if (_redoStack.Count == 0) return;
            IDesignCommand cmd = _redoStack.Pop();
            cmd.Execute();
            _undoStack.Push(cmd);
            OnHistoryChanged?.Invoke();
        }

        public void Clear()
        {
            _undoStack.Clear();
            _redoStack.Clear();
            OnHistoryChanged?.Invoke();
        }

        private void PushUndo(IDesignCommand command)
        {
            _undoStack.Push(command);
            _redoStack.Clear();

            if (_undoStack.Count > maxHistory)
            {
                IDesignCommand[] items = _undoStack.ToArray();
                _undoStack.Clear();
                for (int i = maxHistory - 1; i >= 0; i--)
                {
                    _undoStack.Push(items[i]);
                }
            }

            OnHistoryChanged?.Invoke();
        }
    }

    public class TransformCommand : IDesignCommand
    {
        private readonly PlacedFurnitureObject _target;
        private readonly Vector3 _oldPos, _newPos;
        private readonly Quaternion _oldRot, _newRot;
        private readonly float _oldScale, _newScale;
        private readonly Action _onChanged;

        public string Description => "Transform furniture";

        public TransformCommand(
            PlacedFurnitureObject target,
            Vector3 oldPos, Quaternion oldRot, float oldScale,
            Vector3 newPos, Quaternion newRot, float newScale,
            Action onChanged = null)
        {
            _target = target;
            _oldPos = oldPos;
            _oldRot = oldRot;
            _oldScale = oldScale;
            _newPos = newPos;
            _newRot = newRot;
            _newScale = newScale;
            _onChanged = onChanged;
        }

        public void Execute()
        {
            if (_target == null) return;
            _target.transform.SetPositionAndRotation(_newPos, _newRot);
            _target.ApplyUserScale(_newScale);
            _onChanged?.Invoke();
        }

        public void Undo()
        {
            if (_target == null) return;
            _target.transform.SetPositionAndRotation(_oldPos, _oldRot);
            _target.ApplyUserScale(_oldScale);
            _onChanged?.Invoke();
        }
    }

    public class ActionCommand : IDesignCommand
    {
        private readonly Action _execute;
        private readonly Action _undo;

        public string Description { get; }

        public ActionCommand(string description, Action execute, Action undo)
        {
            Description = description;
            _execute = execute;
            _undo = undo;
        }

        public void Execute() => _execute?.Invoke();
        public void Undo() => _undo?.Invoke();
    }
}
