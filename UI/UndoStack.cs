using System.Collections.Generic;

namespace LrcSyncEditor.UI
{
    /// <summary>
    /// 復原/重做堆疊。只管快照進出，不碰文件與介面，快照擷取與套用由主表單負責。
    /// </summary>
    public sealed class UndoStack
    {
        private readonly Stack<Snapshot> _undo = new Stack<Snapshot>();
        private readonly Stack<Snapshot> _redo = new Stack<Snapshot>();

        public bool CanUndo { get { return _undo.Count > 0; } }

        /// <summary>
        /// 清除全部復原與重做記錄。
        /// </summary>
        public void Clear()
        {
            _undo.Clear();
            _redo.Clear();
        }

        public bool CanRedo
        {
            get { return _redo.Count > 0; }
        }

        /// <summary>
        /// 記錄一步復原點，並清除重做堆疊。
        /// </summary>
        public void Record(Snapshot snapshot)
        {
            _undo.Push(snapshot);
            _redo.Clear();
        }

        /// <summary>
        /// 復原，目前狀態推入重做堆疊，傳回要套用的快照。
        /// </summary>
        public Snapshot Undo(Snapshot current)
        {
            _redo.Push(current);
            return _undo.Pop();
        }

        /// <summary>
        /// 重做，目前狀態推入復原堆疊，傳回要套用的快照。
        /// </summary>
        public Snapshot Redo(Snapshot current)
        {
            _undo.Push(current);
            return _redo.Pop();
        }
    }

    public sealed class Snapshot
    {
        public string DocumentText;
        public string EditorText;
        public double[] Times;
        public double?[] Deltas;
        public bool[] Flags;
        public int SelectedIndex;
        public bool WasDirty;
    }
}
