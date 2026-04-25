using ObservableCollections;

namespace UnitySignals {
    public static class ObservableCollectionsSignalExtensions {
        public static ObservableCollectionSignal<IObservableCollection<TItem>, TItem> ToSignal<TItem>(this IObservableCollection<TItem> collection)
            => new ObservableCollectionSignal<IObservableCollection<TItem>, TItem>(collection);

        public static ObservableCollectionSignal<TCollection, TItem> ToSignal<TCollection, TItem>(this TCollection collection)
            where TCollection : class, IObservableCollection<TItem> => new ObservableCollectionSignal<TCollection, TItem>(collection);
    }
}
