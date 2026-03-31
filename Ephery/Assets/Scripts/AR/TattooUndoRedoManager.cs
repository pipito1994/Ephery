using System;
using System.Collections.Generic;
using UnityEngine;

namespace AR.TattooPreview
{
    [Serializable]
    public class TattooTransformState
    {
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 localScale;

        public TattooTransformState(Vector3 pos, Quaternion rot, Vector3 scale)
        {
            position = pos;
            rotation = rot;
            localScale = scale;
        }

        public static TattooTransformState FromGameObject(GameObject obj)
        {
            return new TattooTransformState(
                obj.transform.position,
                obj.transform.rotation,
                obj.transform.localScale
            );
        }

        public void ApplyTo(GameObject obj)
        {
            obj.transform.position = position;
            obj.transform.rotation = rotation;
            obj.transform.localScale = localScale;
        }
    }

    public class TattooUndoRedoManager : MonoBehaviour
    {
        private Stack<TattooTransformState> undoStack = new Stack<TattooTransformState>();
        private Stack<TattooTransformState> redoStack = new Stack<TattooTransformState>();

        private const int MAX_HISTORY_SIZE = 20;

        public event Action OnUndoStackChanged;
        public event Action OnRedoStackChanged;

        public bool CanUndo => undoStack.Count > 0;
        public bool CanRedo => redoStack.Count > 0;

        public void SaveState(GameObject tattoo)
        {
            if (tattoo == null) return;

            TattooTransformState state = TattooTransformState.FromGameObject(tattoo);
            undoStack.Push(state);

            redoStack.Clear();

            while (undoStack.Count > MAX_HISTORY_SIZE)
            {
                Stack<TattooTransformState> temp = new Stack<TattooTransformState>();
                for (int i = 0; i < MAX_HISTORY_SIZE - 1; i++)
                {
                    temp.Push(undoStack.Pop());
                }
                undoStack = temp;
            }

            OnUndoStackChanged?.Invoke();
            OnRedoStackChanged?.Invoke();
        }

        public bool Undo(GameObject tattoo)
        {
            if (!CanUndo || tattoo == null) return false;

            TattooTransformState currentState = TattooTransformState.FromGameObject(tattoo);
            redoStack.Push(currentState);

            TattooTransformState previousState = undoStack.Pop();
            previousState.ApplyTo(tattoo);

            OnUndoStackChanged?.Invoke();
            OnRedoStackChanged?.Invoke();

            return true;
        }

        public bool Redo(GameObject tattoo)
        {
            if (!CanRedo || tattoo == null) return false;

            TattooTransformState currentState = TattooTransformState.FromGameObject(tattoo);
            undoStack.Push(currentState);

            TattooTransformState nextState = redoStack.Pop();
            nextState.ApplyTo(tattoo);

            OnUndoStackChanged?.Invoke();
            OnRedoStackChanged?.Invoke();

            return true;
        }

        public void ClearHistory()
        {
            undoStack.Clear();
            redoStack.Clear();
            OnUndoStackChanged?.Invoke();
            OnRedoStackChanged?.Invoke();
        }

        public int GetUndoCount() => undoStack.Count;
        public int GetRedoCount() => redoStack.Count;
    }
}
