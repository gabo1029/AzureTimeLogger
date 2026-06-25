using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Windows;
using AzureLogger.Helpers;
using AzureLogger.Models;
using AzureLogger.UI;
using Newtonsoft.Json;
using Application = System.Windows.Application;
using WorkItemRelation = AzureLogger.Models.WorkItemRelation;

namespace AzureLogger.Logics
{
    public class AzureDevOpsManager : IAzureDevOpsManager
    {
        private readonly object _workByAssigneeLock = new();
        const string DEVOPS_ORG_URL = "https://dev.azure.com/test115";
        private readonly string _personalAccessToken = SecureStorage.LoadPat();
        private ObservableCollection<PbiModel> _datas = [];
        private List<SprintDataForExcel> _excelData = [];
        private string _selectedSprintPath = CombineString(Properties.Settings.Default.SelectedYear, Properties.Settings.Default.SelectedQuarter, Properties.Settings.Default.SelectedIteration);

        public class SprintDataForExcel
        {
            public ObservableCollection<PbiModel> Model { get; set; }
            public string SprintNumber { get; set; }
            public string Quarter { get; set; }
        }

        private static string GetProjectNameConfig() => "DG";

        private string GetSquadNameUrlFormat() => Properties.Settings.Default.LastSelectedSquad.Replace(" ", "%20");

        private string GetSquadNameUrlFormatForExcel() => Properties.Settings.Default.SelectedSquadForExcelGen.Replace(" ", "%20");

        public ObservableCollection<string> GetTeamMembers()
        {
            using var client = CreateHttpClient();

            HttpResponseMessage response = client.GetAsync($"_apis/projects/{GetProjectNameConfig()}/teams/{GetSquadNameUrlFormat()}/members?api-version=7.1").Result;
            var jsonResult = response.Content.ReadAsStringAsync().Result;
            TeamMemberEntity teamMemberEntity = CustomJsonHelper.GetDeserializedJson<TeamMemberEntity>(jsonResult);

            ObservableCollection<string> teamMembersList = new ObservableCollection<string>();

            teamMemberEntity.TeamMembers.Select(x => x.Identity.Name);

            return teamMembersList;
        }

        private static void ValidatePat(HttpResponseMessage response)
        {
            if (response.ReasonPhrase != "Unauthorized") return;

            MessageBox.Show("The PAT is invalid or expired. Please provide a new one.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Application.Current.Dispatcher.Invoke(() =>
            {
                var tokenWindow = new TokenInputWindow();
                tokenWindow.ShowDialog();
            });
        }

        public SprintEntity GetAllSprint()
        {
            using var client = CreateHttpClient($"{GetProjectNameConfig()}/{GetSquadNameUrlFormat()}/");

            HttpResponseMessage response = client.GetAsync("_apis/work/teamsettings/iterations?api-version=7.1").Result;
            ValidatePat(response);

            if (!response.IsSuccessStatusCode) return null;

            var jsonResult = response.Content.ReadAsStringAsync().Result;
            SprintEntity sprintEntity = CustomJsonHelper.GetDeserializedJson<SprintEntity>(jsonResult);
            sprintEntity.SprintPaths = new List<SprintPath>();
            foreach (var sprint in sprintEntity.Sprints)
            {
                sprintEntity.SprintNames.Add(sprint.Path.Replace("\\\\", "\\"));
                (string year, string quarter, string iteration) splittedPath = SplitString(sprint.Path);
                sprintEntity.SprintPaths.Add(new SprintPath()
                {
                    Year = splittedPath.year,
                    Quarter = splittedPath.quarter,
                    Iteration = splittedPath.iteration
                });
            }

            return sprintEntity;

        }

        private (string year, string quarter, string iteration) SplitString(string input)
        {
            string[] parts = input.Split('\\');

            if (parts.Length != 4)
            {
                throw new ArgumentException("The input string is not in the correct format.");
            }
            string year = parts[1];

            string quarter = parts[2];

            string iteration = parts[3];

            return (year, quarter, iteration);
        }

        private static string CombineString(string year, string quarter, string iteration)
        {
            if (string.IsNullOrWhiteSpace(year) || string.IsNullOrWhiteSpace(quarter) || string.IsNullOrWhiteSpace(iteration))
            {
                
            }

            return $@"DG\{year}\{quarter}\{iteration}";
        }

        private HttpClient CreateHttpClient(string devOpsUrl = "")
        {
            string tokenFormat = string.Format("{0}:{1}", "", _personalAccessToken);
            string credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes(tokenFormat));

            var client = new HttpClient
            {
                BaseAddress = new Uri(DEVOPS_ORG_URL + "/" + devOpsUrl)
            };
            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            return client;
        }

        public async Task<SprintEntity> GetSprintDataWithWorkItemsAsync(MethodControl methodControl)
        {
            using HttpClient client = CreateHttpClient($"{GetProjectNameConfig()}/{GetSquadNameUrlFormat()}/");

            HttpResponseMessage response = await client.GetAsync("_apis/work/teamsettings/iterations?api-version=7.1");
                
            ValidatePat(response);

            if (!response.IsSuccessStatusCode) return null;

            string jsonResult = await response.Content.ReadAsStringAsync();
            SprintEntity sprintEntity = CustomJsonHelper.GetDeserializedJson<SprintEntity>(jsonResult);

            GetSelectedSprintPath(sprintEntity);

            switch (methodControl)
            {
                case MethodControl.CompletedWorkChart:
                    await GetCompletedHoursChartDataAsync(sprintEntity);
                    break;
                case MethodControl.WorkItemList:
                    await GetWorkItemsForSelectedSprintAsync(sprintEntity);
                    break;
            }

            return sprintEntity;
        }

        private void GetSelectedSprintPath(SprintEntity sprintEntity)
        {
            if (Properties.Settings.Default.IsCurrentIteration)
            {
                _selectedSprintPath = sprintEntity.Sprints.Where(x => x.Attributes.TimeFrame == "current").Select(x => x.Path).First();
            }
            else
            {
                _selectedSprintPath = GetProjectNameConfig() + "\\" + Properties.Settings.Default.SelectedYear + "\\" + Properties.Settings.Default.SelectedQuarter + "\\" + Properties.Settings.Default.SelectedIteration;
            }
        }

        public async Task<ObservableCollection<PbiModel>> GetSprintDataAsync(
            Func<SprintEntity, Task<ObservableCollection<PbiModel>>> customProcessor = null)
        {
            var sprintDataCollection = new ObservableCollection<PbiModel>();
            using HttpClient client = CreateHttpClient($"{GetProjectNameConfig()}/{GetSquadNameUrlFormat()}/");

            HttpResponseMessage response = await client.GetAsync("_apis/work/teamsettings/iterations?api-version=7.1");
            ValidatePat(response);

            if (!response.IsSuccessStatusCode) return sprintDataCollection;

            string jsonResult = await response.Content.ReadAsStringAsync();
            SprintEntity sprintEntity = CustomJsonHelper.GetDeserializedJson<SprintEntity>(jsonResult);
            GetSelectedSprintPath(sprintEntity);
            if (customProcessor != null)
            {
                sprintDataCollection = await customProcessor(sprintEntity);
            }

            return sprintDataCollection;
        }

        public async Task<List<SprintDataForExcel>> GetSprintDataForExcelGenAsync(
            List<string> quarters = null,
            string year = null,
            Func<SprintEntity, List<string>, string, Task<List<SprintDataForExcel>>> customProcessor = null)
        {
            var sprintDataCollection = new List<SprintDataForExcel>();

            using HttpClient client = CreateHttpClient($"{GetProjectNameConfig()}/{GetSquadNameUrlFormat()}/");

            HttpResponseMessage response = await client.GetAsync("_apis/work/teamsettings/iterations?api-version=7.1");
            ValidatePat(response);

            if (!response.IsSuccessStatusCode) return sprintDataCollection;

            string jsonResult = await response.Content.ReadAsStringAsync();
            SprintEntity sprintEntity = CustomJsonHelper.GetDeserializedJson<SprintEntity>(jsonResult);

            sprintDataCollection = await customProcessor(sprintEntity, quarters, year);

            return sprintDataCollection;
        }

        public async Task<List<SprintDataForExcel>> GetPbisAndBugsForExcelGenAsync(SprintEntity sprintEntity,  List<string> quarters, string year)
        {
            using HttpClient client = CreateHttpClient($"{GetSquadNameUrlFormatForExcel()}//");

            var tasks = new List<Task>();

            foreach (Sprint sprintItem in sprintEntity.Sprints)
            {
                foreach (var quarter in quarters)
                {
                    if (sprintItem.Path.Contains(quarter) && sprintItem.Path.Contains(year))
                    {
                        tasks.Add(ProcessSprintItemAsync(client, sprintItem));
                    }
                }
            }

            await Task.WhenAll(tasks);

            return _excelData;
        }

        private async Task ProcessSprintItemAsync(HttpClient client, Sprint sprintItem)
        {
            string workItemsUrl = sprintItem.Url + "/workitems";
            HttpResponseMessage response = await client.GetAsync(workItemsUrl);

            if (!response.IsSuccessStatusCode) return;
            
            string workItemRelationsJsonResult = await response.Content.ReadAsStringAsync();
            WorkItemRelationsEntity workItemRelationsEntity = CustomJsonHelper.GetDeserializedJson<WorkItemRelationsEntity>(workItemRelationsJsonResult);

            var pbiList = new List<int>();
            var bugList = new List<int>();
            var userStoryList = new List<int>();
            var projectIssueList = new List<int>();

            var workItemDictionary = new ConcurrentDictionary<WorkItemEntity, int>();

            var pbiTasks = new ObservableCollection<TaskModel>();
            var bugTasks = new ObservableCollection<TaskModel>();
            var userStoryTasks = new ObservableCollection<TaskModel>();
            var projectIssueTasks = new ObservableCollection<TaskModel>();

            List<Task> itemTasks = workItemRelationsEntity.WorkItemRelations.Select(item => ProcessWorkItemAsync(client, item, pbiList, bugList, userStoryList, projectIssueList, workItemDictionary))
                .ToList();

            await Task.WhenAll(itemTasks);

            foreach (var workItem in workItemDictionary)
            {
                if (bugList.Contains(workItem.Value))
                {
                    bugTasks.Add(new TaskModel
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
                else if (pbiList.Contains(workItem.Value))
                {
                    pbiTasks.Add(new TaskModel
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
                else if (userStoryList.Contains(workItem.Value))
                {
                    userStoryTasks.Add(new TaskModel
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
                else if (projectIssueList.Contains(workItem.Value))
                {
                    projectIssueTasks.Add(new TaskModel
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
            }

            var observableCollection = new SprintDataForExcel
            {
                Model = new ObservableCollection<PbiModel>(),
                SprintNumber = SplitString(sprintItem.Path).iteration,
                Quarter = SplitString(sprintItem.Path).quarter
            };

            AddModelIfNotEmptyToExcel("PBI", pbiTasks, observableCollection);
            AddModelIfNotEmptyToExcel("BUG", bugTasks, observableCollection);
            AddModelIfNotEmptyToExcel("User Story", userStoryTasks, observableCollection);
            AddModelIfNotEmptyToExcel("Project Issue", projectIssueTasks, observableCollection);

            if (observableCollection.Model.Count != 0)
            {
                _excelData.Add(observableCollection);
            }
            
        }

        private async Task ProcessWorkItemAsync(HttpClient client, WorkItemRelation item, List<int> pbiList, List<int> bugList, List<int> userStoryList, List<int> projectIssueList, ConcurrentDictionary<WorkItemEntity, int> workItemDictionary)
        {
            HttpResponseMessage workItemResponse = await client.GetAsync(item.Target.Url);
            string workItemJsonResult = await workItemResponse.Content.ReadAsStringAsync();
            WorkItemEntity workItemEntity = CustomJsonHelper.GetDeserializedJson<WorkItemEntity>(workItemJsonResult);

            switch (workItemEntity.fields.SystemWorkItemType)
            {
                case "Product Backlog Item":
                    pbiList.Add(workItemEntity.id);
                    break;
                case "Bug":
                    bugList.Add(workItemEntity.id);
                    break;
                case "User Story":
                    userStoryList.Add(workItemEntity.id);
                    break;
                case "Project Issue":
                    projectIssueList.Add(workItemEntity.id);
                    break;
                default:
                    if (workItemEntity.fields.SystemWorkItemType.Contains("Task") && item.Source != null)
                    {
                        WorkItemRelationSource workItemRelationSource = CustomJsonHelper.GetDeserializedJson<WorkItemRelationSource>(item.Source.ToString());
                        workItemDictionary.TryAdd(workItemEntity, workItemRelationSource.Id);
                    }
                    break;
            }
        }

        private void AddModelIfNotEmptyToExcel(string title, ObservableCollection<TaskModel> tasks, SprintDataForExcel observableCollection )
        {
            if (tasks == null || !tasks.Any()) return;

            var pbiModel = new PbiModel()
            {
                Title = title,
                Tasks = tasks
            };
            observableCollection.Model.Add(pbiModel);
        }

        public async Task GetCompletedHoursChartDataAsync(SprintEntity sprintEntity)
        {
            var completedWorkByAssignee = new Dictionary<string, double>();
            Sprint sprint = sprintEntity.Sprints.First(x => x.Path == _selectedSprintPath);

            using HttpClient client = CreateHttpClient($"{GetProjectNameConfig()}/");

            string workItemsUrl = sprint.Url + "/workitems";

            HttpResponseMessage response = await client.GetAsync(workItemsUrl);
            ValidatePat(response);

            if (!response.IsSuccessStatusCode) return;
            
            string workItemRelationsJsonResult = await response.Content.ReadAsStringAsync();
            WorkItemRelationsEntity workItemRelationsEntity = CustomJsonHelper.GetDeserializedJson<WorkItemRelationsEntity>(workItemRelationsJsonResult);

            IEnumerable<Task> workItemTasks = workItemRelationsEntity.WorkItemRelations.Select(async item =>
            {
                response = await client.GetAsync(item.Target.Url);
                string workItemJsonResult = await response.Content.ReadAsStringAsync();
                WorkItemEntity workItemEntity = CustomJsonHelper.GetDeserializedJson<WorkItemEntity>(workItemJsonResult);
                workItemEntity.SprintName = sprint.Name;

                sprintEntity.SprintWorkItems.Add(workItemEntity);

                if (workItemEntity.fields != null && workItemEntity.fields.AssignedTo != null)
                {
                    string assignee = workItemEntity.fields.AssignedTo.displayName;
                    double completedWork = workItemEntity.fields.CompletedWork;

                    lock (completedWorkByAssignee)
                    {
                        if (completedWorkByAssignee.ContainsKey(assignee))
                        {
                            completedWorkByAssignee[assignee] += completedWork;
                        }
                        else
                        {
                            completedWorkByAssignee[assignee] = completedWork;
                        }
                    }
                }
            });

            await Task.WhenAll(workItemTasks);
            
            sprintEntity.SprintLoggedHours = completedWorkByAssignee;
        }

        private string TrimSprintPath(string input)
        {
            string[] parts = input.Split('\\');
            if (parts.Length != 4)
            {
                throw new ArgumentException("The input string is not in the correct format.");
            }

            return $"{parts[1]}\\{parts[2]}";
        }

        public async Task<Dictionary<string, Dictionary<string, Dictionary<string, double>>>> GetHoursForActivityChartDataAsync(SprintEntity sprintEntity)
        {
            var workByAssignee = new Dictionary<string, Dictionary<string, Dictionary<string, double>>>();
            IEnumerable<Sprint> sprintList = sprintEntity.Sprints.Where(x => x.Path.Contains(TrimSprintPath(_selectedSprintPath)));
            
            using HttpClient client = CreateHttpClient($"{GetProjectNameConfig()}/");

            IEnumerable<Task> tasks = sprintList.Select(async sprint =>
            {
                string workItemsUrl = sprint.Url + "/workitems";
                HttpResponseMessage response = await client.GetAsync(workItemsUrl);
                ValidatePat(response);

                if (!response.IsSuccessStatusCode) return;

                string workItemRelationsJsonResult = await response.Content.ReadAsStringAsync();
                WorkItemRelationsEntity workItemRelationsEntity = CustomJsonHelper.GetDeserializedJson<WorkItemRelationsEntity>(workItemRelationsJsonResult);

                IEnumerable<Task> workItemTasks = workItemRelationsEntity.WorkItemRelations.Select(async item =>
                {
                    response = await client.GetAsync(item.Target.Url);
                    string workItemJsonResult = await response.Content.ReadAsStringAsync();
                    WorkItemEntity workItemEntity = CustomJsonHelper.GetDeserializedJson<WorkItemEntity>(workItemJsonResult);
                    workItemEntity.SprintName = sprint.Name;

                    if (workItemEntity.fields == null || workItemEntity.fields.AssignedTo == null) return;

                    if (workItemEntity.fields.SystemWorkItemType != "Task" && workItemEntity.fields.SystemWorkItemType != "Testing Task") return;

                    string assignee = workItemEntity.fields.AssignedTo.displayName;
                    double completedWork = Math.Round(workItemEntity.fields.CompletedWork, 2);
                    double estimatedWork = Math.Round(workItemEntity.fields.CustomEstimatedWork, 2);
                    double remainingWork = Math.Round(workItemEntity.fields.MicrosoftVSTSSchedulingRemainingWork, 2);

                    UpdateWorkByAssignee(workByAssignee, assignee, "Q4\\" + sprint.Name, "Completed", workItemEntity.fields.Activity, completedWork);
                    UpdateWorkByAssignee(workByAssignee, assignee, "Q4\\" + sprint.Name, "Estimated", workItemEntity.fields.Activity, estimatedWork);
                    UpdateWorkByAssignee(workByAssignee, assignee, "Q4\\" + sprint.Name, "Remaining", workItemEntity.fields.Activity, remainingWork);
                });

                await Task.WhenAll(workItemTasks);
            });

            await Task.WhenAll(tasks);

            var sortedWorkByAssignee = workByAssignee
                .OrderBy(kvp => kvp.Key)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value
                        .OrderBy(innerKvp => innerKvp.Key)
                        .ToDictionary(innerKvp => innerKvp.Key, innerKvp => innerKvp.Value)
                );

            return sortedWorkByAssignee;
        }

        private void UpdateWorkByAssignee(Dictionary<string, Dictionary<string, Dictionary<string, double>>> workByAssignee, string assignee, string sprint, string workType, string activity, double work)
        {
            lock (_workByAssigneeLock)
            {
                if (!workByAssignee.ContainsKey(assignee))
                {
                    workByAssignee[assignee] = new Dictionary<string, Dictionary<string, double>>();
                }

                if (!workByAssignee[assignee].ContainsKey(sprint))
                {
                    workByAssignee[assignee][sprint] = new Dictionary<string, double>();
                }

                string key = $"{workType}_{activity}";

                if (workByAssignee[assignee][sprint].ContainsKey(key))
                {
                    workByAssignee[assignee][sprint][key] += Math.Round(work, 2);
                }
                else
                {
                    workByAssignee[assignee][sprint][key] = Math.Round(work, 2);
                }
            }
        }

        private async Task GetWorkItemsForSelectedSprintAsync(SprintEntity sprintEntity)
        {
            var tasks = new List<Task>();
            Sprint sprint;
            try
            {
                sprint = sprintEntity.Sprints.First(x => x.Path == _selectedSprintPath);
            }
            catch
            {
                return;
            }

            using HttpClient client = CreateHttpClient($"{GetProjectNameConfig()}/");

            var workItemsUrl = sprint.Url + "/workitems";

            HttpResponseMessage response = await client.GetAsync(workItemsUrl);

            var workItemDictionary = new ConcurrentDictionary<WorkItemEntity, int>();

            if (!response.IsSuccessStatusCode) return;
            
            string workItemRelationsJsonResult = await response.Content.ReadAsStringAsync();
            WorkItemRelationsEntity workItemRelationsEntity = CustomJsonHelper.GetDeserializedJson<WorkItemRelationsEntity>(workItemRelationsJsonResult);

            var pbiDictionary = new ConcurrentDictionary<int, WorkItemEntity>();

            foreach (WorkItemRelation item in workItemRelationsEntity.WorkItemRelations)
            {
                Task task = Task.Run(async () =>
                {
                    HttpResponseMessage workItemResponse = await client.GetAsync(item.Target.Url);
                    string workItemJsonResult = await workItemResponse.Content.ReadAsStringAsync();
                    WorkItemEntity workItemEntity = CustomJsonHelper.GetDeserializedJson<WorkItemEntity>(workItemJsonResult);

                    if (workItemEntity.fields.SystemWorkItemType is "Product Backlog Item" or "Bug" or "User Story" or "Project Issue")
                    {
                        pbiDictionary[workItemEntity.id] = workItemEntity;
                        workItemDictionary.TryAdd(workItemEntity, 0);
                    }
                    else if (workItemEntity.fields.SystemWorkItemType.Contains("Task") && item.Source != null)
                    {
                        WorkItemRelationSource workItemRelationSource = CustomJsonHelper.GetDeserializedJson<WorkItemRelationSource>(item.Source.ToString());
                        if (workItemRelationSource != null)
                        {
                            workItemDictionary.TryAdd(workItemEntity, workItemRelationSource.Id);
                        }
                    }
                });

                tasks.Add(task);
            }

            await Task.WhenAll(tasks);
            var sprintWorkItemsList = new List<WorkItemEntity>();
            foreach (var workItem in workItemDictionary)
            {
                if (workItem.Key.fields.SystemWorkItemType is "Product Backlog Item" or "Bug" or "User Story" or "Project Issue")
                {
                    workItem.Key.SprintName = sprint.Name;
                    sprintWorkItemsList.Add(workItem.Key);
                }
                else
                {
                    try
                    {
                        pbiDictionary[workItem.Value].Tasks.Add(workItem.Key);
                    }
                    catch
                    {
                        return;
                    }
                }
            }

            sprintEntity.SprintWorkItems = sprintWorkItemsList.OrderByDescending(x => x.id).ToList();
            
        }

        public async Task<ObservableCollection<PbiModel>> GetGroupedPbisAndBugsAsync(SprintEntity sprintEntity)
        {
            using HttpClient client = CreateHttpClient($"{GetProjectNameConfig()}/");
            Sprint sprint = sprintEntity.Sprints.First(x => x.Path == _selectedSprintPath);
            string workItemsUrl = sprint.Url + "/workitems";

            HttpResponseMessage response = await client.GetAsync(workItemsUrl);

            if (!response.IsSuccessStatusCode) return _datas;

            string workItemRelationsJsonResult = await response.Content.ReadAsStringAsync();
            WorkItemRelationsEntity workItemRelationsEntity = CustomJsonHelper.GetDeserializedJson<WorkItemRelationsEntity>(workItemRelationsJsonResult);

            var pbiList = new List<int>();
            var bugList = new List<int>();
            var userStoryList = new List<int>();
            var projectIssueList = new List<int>();
            var unparentedList = new List<int>();


            var workItemDictionary = new ConcurrentDictionary<WorkItemEntity, int>();

            var pbiTasks = new ObservableCollection<TaskModel>();
            var bugTasks = new ObservableCollection<TaskModel>();
            var userStoryTasks = new ObservableCollection<TaskModel>();
            var projectIssueTasks = new ObservableCollection<TaskModel>();
            var unparentedTasks = new ObservableCollection<TaskModel>();

            var itemTasks = new List<Task>();
            foreach (WorkItemRelation? item in workItemRelationsEntity.WorkItemRelations)
            {
                WorkItemRelation item1 = item;
                itemTasks.Add(Task.Run(async () =>
                {
                    HttpResponseMessage workItemResponse = await client.GetAsync(item1.Target.Url);
                    var workItemJsonResult = await workItemResponse.Content.ReadAsStringAsync();
                    WorkItemEntity workItemEntity = CustomJsonHelper.GetDeserializedJson<WorkItemEntity>(workItemJsonResult);
                    
                    switch (workItemEntity.fields.SystemWorkItemType)
                    {
                        case "Product Backlog Item":
                            pbiList.Add(workItemEntity.id);
                            break;
                        case "Bug":
                            bugList.Add(workItemEntity.id);
                            break;
                        case "User Story":
                            userStoryList.Add(workItemEntity.id);
                            break;
                        case "Project Issue":
                            projectIssueList.Add(workItemEntity.id);
                            break;
                        default:
                        {
                            if (workItemEntity.fields.SystemWorkItemType.Contains("Task") && item1.Source != null)
                            {
                                    WorkItemRelationSource workItemRelationSource = CustomJsonHelper.GetDeserializedJson<WorkItemRelationSource>(item1.Source.ToString());

                                workItemDictionary.TryAdd(workItemEntity, workItemRelationSource.Id);
                            }else if (workItemEntity.fields.SystemWorkItemType.Contains("Task"))
                            {
                                    unparentedList.Add(workItemEntity.id);
                                    workItemDictionary.TryAdd(workItemEntity, workItemEntity.id);
                            }

                            break;
                        }
                    }
                }));
            }

            await Task.WhenAll(itemTasks);

            foreach (var workItem in workItemDictionary)
            {
                if (bugList.Contains(workItem.Value))
                {
                    bugTasks.Add(new TaskModel()
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
                else if (pbiList.Contains(workItem.Value))
                {
                    pbiTasks.Add(new TaskModel()
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
                else if (userStoryList.Contains(workItem.Value))
                {
                    userStoryTasks.Add(new TaskModel()
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
                else if (projectIssueList.Contains(workItem.Value))
                {
                    projectIssueTasks.Add(new TaskModel()
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
                else if (unparentedList.Contains(workItem.Value))
                {
                    unparentedTasks.Add(new TaskModel()
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }

            }

            AddModelIfNotEmpty("PBI", pbiTasks);
            AddModelIfNotEmpty("BUG", bugTasks);
            AddModelIfNotEmpty("User Story", userStoryTasks);
            AddModelIfNotEmpty("Unparented", unparentedTasks);
            AddModelIfNotEmpty("Project Issue", projectIssueTasks);

            return _datas;
        }

        public async Task<ObservableCollection<PbiModel>> GetUngroupedPbisAndBugsAsync(SprintEntity sprintEntity)
        {
            using HttpClient client = CreateHttpClient($"{GetProjectNameConfig()}/");
            Sprint sprint = sprintEntity.Sprints.First(x => x.Path == _selectedSprintPath);

            string workItemsUrl = sprint.Url + "/workitems";

            HttpResponseMessage response = await client.GetAsync(workItemsUrl);

            if (!response.IsSuccessStatusCode) return _datas;

            string workItemRelationsJsonResult = await response.Content.ReadAsStringAsync();
            WorkItemRelationsEntity workItemRelationsEntity = CustomJsonHelper.GetDeserializedJson<WorkItemRelationsEntity>(workItemRelationsJsonResult);

            var pbiDict = new ConcurrentDictionary<int, WorkItemEntity>();
            var bugDict = new ConcurrentDictionary<int, WorkItemEntity>();
            var userStoryDict = new ConcurrentDictionary<int, WorkItemEntity>();
            var projectIssueDict = new ConcurrentDictionary<int, WorkItemEntity>();
            var unparentedTasks = new ObservableCollection<TaskModel>();

            var workItemDictionary = new ConcurrentDictionary<WorkItemEntity, int>();

            var itemTasks = new List<Task>();

            foreach (WorkItemRelation? item in workItemRelationsEntity.WorkItemRelations)
            {
                WorkItemRelation item1 = item;
                itemTasks.Add(Task.Run(async () =>
                {
                    HttpResponseMessage workItemResponse = await client.GetAsync(item1.Target.Url);
                    var workItemJsonResult = await workItemResponse.Content.ReadAsStringAsync();
                    WorkItemEntity workItemEntity = CustomJsonHelper.GetDeserializedJson<WorkItemEntity>(workItemJsonResult);

                    switch (workItemEntity.fields.SystemWorkItemType)
                    {
                        case "Product Backlog Item":
                            pbiDict.TryAdd(workItemEntity.id, workItemEntity);
                            break;
                        case "Bug":
                            bugDict.TryAdd(workItemEntity.id, workItemEntity);
                            break;
                        case "User Story":
                            userStoryDict.TryAdd(workItemEntity.id, workItemEntity);
                            break;
                        case "Project Issue":
                            projectIssueDict.TryAdd(workItemEntity.id, workItemEntity);
                            break;
                        default:
                            {
                                if (workItemEntity.fields.SystemWorkItemType.Contains("Task") && item1.Source != null)
                                {
                                    WorkItemRelationSource workItemRelationSource = CustomJsonHelper.GetDeserializedJson<WorkItemRelationSource>(item1.Source.ToString());
                                    workItemDictionary.TryAdd(workItemEntity, workItemRelationSource.Id);
                                }
                                else if (workItemEntity.fields.SystemWorkItemType.Contains("Task"))
                                {
                                    workItemDictionary.TryAdd(workItemEntity, workItemEntity.id);
                                    unparentedTasks.Add(new TaskModel
                                    {
                                        Name = workItemEntity.fields.SystemTitle,
                                        Activity = workItemEntity.fields.Activity,
                                        Hours = workItemEntity.fields.CompletedWork
                                    });
                                }

                                break;
                            }
                    }
                }));
            }

            await Task.WhenAll(itemTasks);

            var dict = new Dictionary<WorkItemEntity, ObservableCollection<TaskModel>>();

            foreach (var workItem in workItemDictionary)
            {
                if (bugDict.Keys.Contains(workItem.Value))
                {
                    if (!dict.ContainsKey(bugDict.Values.First(x => x.id == workItem.Value)))
                    {
                        dict[bugDict.Values.First(x => x.id == workItem.Value)] = new ObservableCollection<TaskModel>();
                    }

                    dict[bugDict.Values.First(x => x.id == workItem.Value)].Add(new TaskModel()
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
                else if (pbiDict.Keys.Contains(workItem.Value))
                {
                    if (!dict.ContainsKey(pbiDict.Values.First(x => x.id == workItem.Value)))
                    {
                        dict[pbiDict.Values.First(x => x.id == workItem.Value)] = new ObservableCollection<TaskModel>();
                    }

                    dict[pbiDict.Values.First(x => x.id == workItem.Value)].Add(new TaskModel()
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
                else if (userStoryDict.Keys.Contains(workItem.Value))
                {
                    if (!dict.ContainsKey(userStoryDict.Values.First(x => x.id == workItem.Value)))
                    {
                        dict[userStoryDict.Values.First(x => x.id == workItem.Value)] = new ObservableCollection<TaskModel>();
                    }

                    dict[userStoryDict.Values.First(x => x.id == workItem.Value)].Add(new TaskModel()
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
                else if (projectIssueDict.Keys.Contains(workItem.Value))
                {
                    if (!dict.ContainsKey(projectIssueDict.Values.First(x => x.id == workItem.Value)))
                    {
                        dict[projectIssueDict.Values.First(x => x.id == workItem.Value)] = new ObservableCollection<TaskModel>();
                    }

                    dict[projectIssueDict.Values.First(x => x.id == workItem.Value)].Add(new TaskModel()
                    {
                        Name = workItem.Key.fields.SystemTitle,
                        Activity = workItem.Key.fields.Activity,
                        Hours = workItem.Key.fields.CompletedWork
                    });
                }
            }

            if (unparentedTasks.Any())
            {
                var unparentedWorkItem = new WorkItemEntity
                {
                    fields = new Fields
                    {
                        SystemTitle = "Unparented Tasks"
                    }
                };
                dict[unparentedWorkItem] = unparentedTasks;
            }

            foreach (var workItemEntity in dict.Keys)
            {
                AddModelIfNotEmpty(workItemEntity.fields.SystemTitle, dict[workItemEntity]);
            }

            return _datas;
        }

        void AddModelIfNotEmpty(string title, ObservableCollection<TaskModel> tasks)
        {
            if (tasks != null && tasks.Any())
            {
                _datas.Add(new PbiModel
                {
                    Title = title,
                    Tasks = tasks
                });
            }
        }

        private class WorkItemRelationSource
        {
            public int Id { get; set; }
        }

        public WorkItemEntity UpdateWorkItem(WorkItemEntity workItem)
        {
            using var client = CreateHttpClient($"{GetProjectNameConfig()}/");

            string uri = $"_apis/wit/workitems/{workItem.id}?api-version=7.1-preview.3";

            var patchOperation = new List<JsonPatchOperation>
            {
                new() {
                    Op = "add",
                    Path = "/fields/Microsoft.VSTS.Scheduling.CompletedWork",
                    Value = Math.Round(workItem.fields.CompletedWork, 2)
                }
            };

            var remainingWorkPatch = new JsonPatchOperation()
            {

                Op = "add",
                Path = "/fields/Microsoft.VSTS.Scheduling.RemainingWork",
                Value = Math.Round(workItem.fields.MicrosoftVSTSSchedulingRemainingWork, 2)
            };

            if (workItem.fields.CustomEstimatedWork > 0)
            {
                patchOperation.Add(remainingWorkPatch);
            }

            var jsonContent = JsonConvert.SerializeObject(patchOperation);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json-patch+json");

            HttpResponseMessage response = client.PatchAsync(uri, content).Result;

            if (!response.IsSuccessStatusCode) return null;

            string responseBody = response.Content.ReadAsStringAsync().Result;
            WorkItemEntity workItemEntity = JsonConvert.DeserializeObject<WorkItemEntity>(responseBody);
            return workItemEntity;

        }
    }
}
