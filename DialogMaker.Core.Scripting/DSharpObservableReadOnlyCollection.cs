using System.Collections;
using System.Collections.Specialized;

namespace DialogMaker.Core.Scripting
{
    /// <summary>
    /// Read only collection with chanching notifying
    /// </summary>
    /// <typeparam name="T">Collection items type</typeparam>
    public sealed class DSharpObservableReadOnlyCollection<T> : IReadOnlyList<T>, INotifyCollectionChanged
    {
        public DSharpObservableReadOnlyCollection(IList<T> list)
        {
            _list = list;

            if (list is INotifyCollectionChanged observableCollection)
            {
                observableCollection.CollectionChanged += OnCollectionChanged;
            }
        }
        ~DSharpObservableReadOnlyCollection()
        {
            if (_list is INotifyCollectionChanged observableCollection)
            {
                observableCollection.CollectionChanged -= OnCollectionChanged;
            }
        }

        public event NotifyCollectionChangedEventHandler? CollectionChanged;

        public T this[int index] => _list[index];
        public int Count => _list.Count;

        private readonly IList<T> _list;

        #region Enumerable

        public IEnumerator<T> GetEnumerator() => _list.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion

        #region Events

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            CollectionChanged?.Invoke(this, e);
        }

        #endregion
    }
}
