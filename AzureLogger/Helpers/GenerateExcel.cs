using System.IO;
using System.Windows;
using AzureLogger.Logics;
using OfficeOpenXml;
using OfficeOpenXml.Drawing.Chart;
using LicenseContext = OfficeOpenXml.LicenseContext;

namespace AzureLogger.Helpers
{
    class GenerateExcel
    {
        public static void GenerateExcelReportWithTaskTypeSummaries(string filePath, Dictionary<string, List<SprintData>> quarterlyData)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();

            foreach (var quarter in quarterlyData)
            {
                List<SprintData> sortedSprintData = quarter.Value.OrderByDescending(sprint => int.Parse(sprint.Name)).ToList();

                ExcelWorksheet? worksheet = package.Workbook.Worksheets.Add($"Quarter {quarter.Key}");

                worksheet.Cells[1, 1].Value = "Sprint";
                worksheet.Cells[1, 2].Value = "Task Type";
                worksheet.Cells[1, 3].Value = "Activity Type";
                worksheet.Cells[1, 4].Value = "Hours";
                worksheet.Cells[1, 5].Value = "Percentage (%)";
                worksheet.Row(1).Style.Font.Bold = true;

                int currentRow = 2;

                foreach (var sprint in sortedSprintData)
                {
                    worksheet.Cells[currentRow, 1].Value = sprint.Name;
                    worksheet.Row(currentRow).Style.Font.Bold = true;
                    currentRow++;
                    currentRow++;

                    IEnumerable<IGrouping<string, TaskTypeSummary>> taskTypeGroups = sprint.TaskTypeSummaries.GroupBy(t => t.Type);
                    int chartRow = currentRow - 2;
                    int chartColStart = 6;
                    int rowsWithData = 0;
                    foreach (var taskGroup in taskTypeGroups)
                    {
                        int taskStartRow = currentRow;

                        double totalHours = taskGroup
                            .SelectMany(t => t.ActivityTypeSummary)
                            .Sum(a => a.TotalHours);

                        worksheet.Cells[currentRow, 2].Value = taskGroup.Key;
                        worksheet.Cells[currentRow - 1, 4].Value = "Total Hours";
                        worksheet.Row(currentRow - 1).Style.Font.Bold = true;
                        worksheet.Cells[currentRow, 4].Value = totalHours;
                        worksheet.Row(currentRow).Style.Font.Bold = true;
                        currentRow++;
                        currentRow++;

                        foreach (var taskSummary in taskGroup)
                        {
                                
                            foreach (var activity in taskSummary.ActivityTypeSummary)
                            {
                                double percentage = totalHours > 0 ? (activity.TotalHours / totalHours) : 0;
                                rowsWithData++;
                                worksheet.Cells[currentRow, 3].Value = activity.Name;
                                worksheet.Cells[currentRow, 4].Value = activity.TotalHours;
                                worksheet.Cells[currentRow, 5].Value = percentage;
                                worksheet.Cells[currentRow, 5].Style.Numberformat.Format = "0.00%";
                                currentRow++;
                            }
                        }

                        ExcelChart? chart = worksheet.Drawings.AddChart($"chart_{sprint.Name}_{taskGroup.Key}", eChartType.ColumnClustered);
                        chart.Title.Text = $"{taskGroup.Key} - {sprint.Name} (Percentage)";
                        chart.SetPosition(chartRow, 0, chartColStart, 0);
                        chart.SetSize(400, 300);

                        ExcelRange? activityRange = worksheet.Cells[$"C{taskStartRow + 1}:C{currentRow - 1}"];
                        ExcelRange? percentageRange = worksheet.Cells[$"E{taskStartRow + 1}:E{currentRow - 1}"];

                        ExcelChartSerie? series = chart.Series.Add(percentageRange, activityRange);
                        series.Header = "Percentage (%)";

                        chartColStart += 7;
                        currentRow++;
                        currentRow++;
                    }

                    if (rowsWithData > 10)
                    {
                        currentRow += 0;
                    }
                    else
                    {
                        currentRow += 12 - rowsWithData;
                    }
                }

                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
            }

            bool fileSaved = false;
            while (!fileSaved)
            {
                try
                {
                    File.WriteAllBytes(filePath, package.GetAsByteArray());
                    fileSaved = true;
                }
                catch (IOException ex)
                {
                    var result = MessageBox.Show($"The file '{filePath}' is currently open. Please close the file and click OK to retry, or Cancel to abort.", "File Open Error", MessageBoxButton.OKCancel, MessageBoxImage.Error);
                    if (result == MessageBoxResult.Cancel)
                    {
                        fileSaved = true;
                    }
                }
            }
        }

        public static List<SprintData> GetSprintDataForQuarter(string quarter, List<AzureDevOpsManager.SprintDataForExcel> sprintDataCollection)
        {
            var sprints = new List<SprintData>();

            foreach (var model in sprintDataCollection)
            {
                if (quarter != model.Quarter) continue;

                var taskTypeSummaryList = new List<TaskTypeSummary>();
                foreach (var pbiModel in model.Model)
                {
                    string title = pbiModel.Title;
                    var activityTypesList = new List<ActivityTypes>();
                    foreach (var activityPercentage in pbiModel.ActivityPercentages)
                    {
                        activityTypesList.Add(new ActivityTypes() { Name = activityPercentage.ActivityName, TotalHours = activityPercentage.Hours });
                    }

                    taskTypeSummaryList.Add(new TaskTypeSummary() { ActivityTypeSummary = activityTypesList, Type = title });
                }

                sprints.Add(new SprintData
                {
                    Name = model.SprintNumber,
                    TaskTypeSummaries = taskTypeSummaryList
                });
            }

            return sprints;
        }

        public class SprintData
        {
            public string Name { get; set; }
            public List<TaskTypeSummary> TaskTypeSummaries { get; set; }
        }

        public class TaskTypeSummary
        {
            public string Type { get; set; }
            public List<ActivityTypes> ActivityTypeSummary { get; set; }
        }

        public class ActivityTypes
        {
            public string Name { get; set; }
            public double TotalHours { get; set; }
        }
    }
}

