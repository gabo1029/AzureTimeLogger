using ScottPlot;
using ScottPlot.WPF;

namespace AzureLogger.Models
{
    public class PersonViewModel
    {
        private string Name { get; set; }
        private List<(string Iteration, double Engineering, double Development, double Meeting, double Investigation, double Documentation, double Testing, double Deployment, double Learning, double Vacation)> CompletedData { get; set; }
        private List<(string Iteration, double Engineering, double Development, double Meeting, double Investigation, double Documentation, double Testing, double Deployment, double Learning, double Vacation)> EstimatedData { get; set; }
        private List<(string Iteration, double Engineering, double Development, double Meeting, double Investigation, double Documentation, double Testing, double Deployment, double Learning, double Vacation)> RemainingData { get; set; }

        public PersonViewModel(string name, List<(string Iteration, double Engineering, double Development, double Meeting, double Investigation, double Documentation, double Testing, double Deployment, double Learning, double Vacation)> completedData,
            List<(string Iteration, double Engineering, double Development, double Meeting, double Investigation, double Documentation, double Testing, double Deployment, double Learning, double Vacation)> estimatedData,
            List<(string Iteration, double Engineering, double Development, double Meeting, double Investigation, double Documentation, double Testing, double Deployment, double Learning, double Vacation)> remainingData)
        {
            Name = name;
            CompletedData = completedData;
            EstimatedData = estimatedData;
            RemainingData = remainingData;
        }

        public bool GenerateChart(WpfPlot plotCompleted, WpfPlot plotEstimated, WpfPlot plotRemaining)
        {
            bool hasData = true;

            if (plotCompleted != null)
                GenerateSingleChart(plotCompleted, CompletedData, "Completed Hours by");
            if (plotEstimated != null)
                GenerateSingleChart(plotEstimated, EstimatedData, "Estimated Hours by");
            if (plotRemaining != null)
                GenerateSingleChart(plotRemaining, RemainingData, "Remaining Hours by");

            return hasData;
        }

        private bool GenerateSingleChart(WpfPlot plot, List<(string Iteration, double Engineering, double Development, double Meeting, double Investigation, double Documentation, double Testing, double Deployment, double Learning, double Vacation)> data, string title)
        {
            var plt = plot.Plot;
            plt.Clear();

            var (positions, values) = ExtractValues(data);

            ScottPlot.Palettes.Category10 palette = new();

            for (int x = 0; x < data.Count; x++)
            {
                List<Bar> bars = new();
                double valueBase = 0;

                for (int i = 0; i < values.Count; i++)
                {
                    double categoryValue = values[i][x];

                    Bar bar = new()
                    {
                        FillColor = palette.GetColor(i),
                        Position = x,
                        ValueBase = valueBase,
                        Value = valueBase + categoryValue,
                        Label = categoryValue == 0 ? "" : $"{Math.Round(categoryValue, 1)}",
                        CenterLabel = true
                    };

                    bars.Add(bar);
                    valueBase += categoryValue;
                }

                var barPlot = plt.Add.Bars(bars);
                barPlot.ValueLabelStyle.Bold = true;
            }

            ConfigurePlot(plt, data, title, values);
            plot.UserInputProcessor.IsEnabled = false;
            plot.Refresh();

            return true;
        }

        private (List<double> positions, List<List<double>> values) ExtractValues(List<(string Iteration, double Engineering, double Development, double Meeting, double Investigation, double Documentation, double Testing, double Deployment, double Learning, double Vacation)> data)
        {
            int count = data.Count;
            List<double> positions = new List<double>(count);
            List<List<double>> values = new List<List<double>>();
            for (int i = 0; i < 9; i++)
                values.Add(new List<double>(count));

            for (int i = 0; i < count; i++)
            {
                positions.Add(i);
                values[0].Add(data[i].Engineering);
                values[1].Add(data[i].Development);
                values[2].Add(data[i].Meeting);
                values[3].Add(data[i].Investigation);
                values[4].Add(data[i].Documentation);
                values[5].Add(data[i].Testing);
                values[6].Add(data[i].Deployment);
                values[7].Add(data[i].Learning);
                values[8].Add(data[i].Vacation);
            }

            return (positions, values);
        }

        private void ConfigurePlot(Plot plt, List<(string Iteration, double Engineering, double Development, double Meeting, double Investigation, double Documentation, double Testing, double Deployment, double Learning, double Vacation)> data, string title, List<List<double>> values)
        {
            ScottPlot.TickGenerators.NumericManual tickGen = new();
            for (int x = 0; x < data.Count; x++)
            {
                tickGen.AddMajor(x, data[x].Iteration);
            }
            plt.Axes.Bottom.TickGenerator = tickGen;

            string[] categoryNames = { "Engineering", "Development", "Meeting", "Investigation", "Documentation", "Testing", "Deployment", "Learning", "Vacation"};
            Color[] categoryColors = { Colors.C0, Colors.C1, Colors.C2, Colors.C3, Colors.C4, Colors.C5, Colors.C6, Colors.C7, Colors.C8 };

            for (int i = 0; i < categoryNames.Length; i++)
            {
                if (values[i].Any(v => v > 0))
                {
                    LegendItem item = new()
                    {
                        LabelText = categoryNames[i],
                        FillColor = categoryColors[i]
                    };
                    plt.Legend.ManualItems.Add(item);
                }
            }
            plt.Legend.Orientation = Orientation.Horizontal;
            plt.Legend.SetBestFontOnEachRender = true;
            plt.Font.Automatic();
            plt.ShowLegend(Edge.Right);

            // tell the plot to autoscale with no padding beneath the bars
            plt.Axes.Margins(bottom: 0, top: .5); // Increased top margin to 0.5
            plt.XLabel($"{title} - {Name}");
        }
    }
}
