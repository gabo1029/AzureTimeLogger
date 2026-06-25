namespace AzureLogger.Logics
{
    internal static class EventAggregatorClass
    {
        public class SquadChangedEventArgs : EventArgs
        {
            public string SelectedSquad { get; set; }
        }

        public static class EventAggregator
        {
            public static event EventHandler<SquadChangedEventArgs> SquadChanged;

            public static void PublishSquadChanged(string selectedSquad)
            {
                SquadChanged?.Invoke(null, new SquadChangedEventArgs { SelectedSquad = selectedSquad });
            }
        }
    }
}
