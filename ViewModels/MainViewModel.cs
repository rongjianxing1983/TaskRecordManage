using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using 任务记录管理.Data;
using 任务记录管理.Models;

namespace 任务记录管理.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _database;
        private TaskItem? _currentTask;
        private string _newTaskName = string.Empty;
        private DateTime _selectedDate = DateTime.Today;
        private string _executor = string.Empty;
        private string _selectedStatus = "待处理";
        private string _recordContent = string.Empty;

        public MainViewModel()
        {
            _database = new DatabaseService();
            LoadData();

            AddTaskCommand = new RelayCommand(AddTask);
            DeleteTaskCommand = new RelayCommand<TaskItem>(DeleteTask);
            SelectTaskCommand = new RelayCommand<TaskItem>(SelectTask);
            EditTaskNameCommand = new RelayCommand(EditTaskName);
            AddRecordCommand = new RelayCommand(AddRecord);
            DeleteRecordCommand = new RelayCommand<WorkRecord>(DeleteRecord);
            AddSubRecordCommand = new RelayCommand<WorkRecord>(AddSubRecord);
            DeleteSubRecordCommand = new RelayCommand<SubRecordItem>(DeleteSubRecord);
            ExportJsonCommand = new RelayCommand(ExportJson);
            ImportJsonCommand = new RelayCommand(ImportJson);
            ExportCsvCommand = new RelayCommand(ExportCsv);
        }

        public ObservableCollection<TaskItem> Tasks { get; } = new ObservableCollection<TaskItem>();
        public ObservableCollection<RecordDisplayItem> DisplayRecords { get; } = new ObservableCollection<RecordDisplayItem>();

        public TaskItem? CurrentTask
        {
            get => _currentTask;
            set { _currentTask = value; OnPropertyChanged(); UpdateDisplayRecords(); }
        }

        public string NewTaskName
        {
            get => _newTaskName;
            set { _newTaskName = value; OnPropertyChanged(); }
        }

        public DateTime SelectedDate
        {
            get => _selectedDate;
            set { _selectedDate = value; OnPropertyChanged(); }
        }

        public string Executor
        {
            get => _executor;
            set { _executor = value; OnPropertyChanged(); }
        }

        public string SelectedStatus
        {
            get => _selectedStatus;
            set { _selectedStatus = value; OnPropertyChanged(); }
        }

        public string RecordContent
        {
            get => _recordContent;
            set { _recordContent = value; OnPropertyChanged(); }
        }

        public string[] StatusOptions => new[] { "待处理", "进行中", "已完成" };

        public ICommand AddTaskCommand { get; }
        public ICommand DeleteTaskCommand { get; }
        public ICommand SelectTaskCommand { get; }
        public ICommand EditTaskNameCommand { get; }
        public ICommand AddRecordCommand { get; }
        public ICommand DeleteRecordCommand { get; }
        public ICommand AddSubRecordCommand { get; }
        public ICommand DeleteSubRecordCommand { get; }
        public ICommand ExportJsonCommand { get; }
        public ICommand ImportJsonCommand { get; }
        public ICommand ExportCsvCommand { get; }

        private void LoadData()
        {
            Tasks.Clear();
            var tasks = _database.GetAllTasks();
            foreach (var task in tasks)
            {
                Tasks.Add(task);
            }
        }

        private void UpdateDisplayRecords()
        {
            DisplayRecords.Clear();
            if (CurrentTask == null) return;

            var sortedRecords = CurrentTask.Records.OrderByDescending(r => r.Date).ToList();
            foreach (var record in sortedRecords)
            {
                var item = new RecordDisplayItem
                {
                    Record = record,
                    Date = record.Date.ToString("yyyy-MM-dd"),
                    Executor = record.Executor,
                    Status = record.Status,
                    Content = record.Content,
                    StatusColor = GetStatusColor(record.Status)
                };
                DisplayRecords.Add(item);
            }
        }

        private string GetStatusColor(string status)
        {
            return status switch
            {
                "已完成" => "#28a745",
                "进行中" => "#f39c12",
                _ => "#dc3545"
            };
        }

        private void AddTask()
        {
            if (string.IsNullOrWhiteSpace(NewTaskName))
            {
                MessageBox.Show("请输入任务名称", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var task = new TaskItem { Name = NewTaskName.Trim() };
            _database.AddTask(task);
            Tasks.Insert(0, task);
            NewTaskName = string.Empty;
            CurrentTask = task;
        }

        private void DeleteTask(TaskItem? task)
        {
            if (task == null) return;
            
            var result = MessageBox.Show("确定要删除这个任务吗？", "确认删除", 
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                _database.DeleteTask(task.Id);
                Tasks.Remove(task);
                if (CurrentTask?.Id == task.Id)
                {
                    CurrentTask = null;
                }
            }
        }

        private void SelectTask(TaskItem? task)
        {
            CurrentTask = task;
        }

        private void EditTaskName()
        {
            if (CurrentTask == null) return;

            var newName = PromptDialog.Show("修改任务名称", "请输入新的任务名称:", CurrentTask.Name);
            if (!string.IsNullOrWhiteSpace(newName))
            {
                CurrentTask.Name = newName.Trim();
                _database.UpdateTask(CurrentTask.Id, CurrentTask.Name);
                OnPropertyChanged(nameof(Tasks));
            }
        }

        private void AddRecord()
        {
            if (CurrentTask == null) return;
            if (string.IsNullOrWhiteSpace(RecordContent))
            {
                MessageBox.Show("请填写记录内容", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var record = new WorkRecord
            {
                Date = SelectedDate,
                Executor = string.IsNullOrWhiteSpace(Executor) ? "未指定" : Executor.Trim(),
                Status = SelectedStatus,
                Content = RecordContent.Trim(),
                SubRecords = new List<SubRecord>()
            };

            _database.AddRecord(CurrentTask.Id, record);
            CurrentTask.Records.Add(record);
            UpdateDisplayRecords();

            RecordContent = string.Empty;
            Executor = string.Empty;
        }

        private void DeleteRecord(WorkRecord? record)
        {
            if (record == null || CurrentTask == null) return;

            var result = MessageBox.Show("确定要删除这条记录吗？", "确认删除", 
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                _database.DeleteRecord(record.Id);
                CurrentTask.Records.Remove(record);
                UpdateDisplayRecords();
            }
        }

        private void AddSubRecord(WorkRecord? record)
        {
            if (record == null) return;

            var content = PromptDialog.Show("添加次级记录", "请输入次级记录内容:", "");
            if (!string.IsNullOrWhiteSpace(content))
            {
                var subRecord = new SubRecord { Content = content.Trim() };
                _database.AddSubRecord(record.Id, subRecord);
                record.SubRecords.Add(subRecord);
                UpdateDisplayRecords();
            }
        }

        private void DeleteSubRecord(SubRecordItem? item)
        {
            if (item == null || CurrentTask == null) return;

            var result = MessageBox.Show("确定要删除这条次级记录吗？", "确认删除", 
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                var record = CurrentTask.Records.FirstOrDefault(r => r.Id == item.ParentRecordId);
                if (record != null)
                {
                    var subRecord = record.SubRecords.FirstOrDefault(s => s.Id == item.SubRecordId);
                    if (subRecord != null)
                    {
                        _database.DeleteSubRecord(subRecord.Id);
                        record.SubRecords.Remove(subRecord);
                        UpdateDisplayRecords();
                    }
                }
            }
        }

        private void ExportJson()
        {
            var saveDialog = new SaveFileDialog
            {
                Filter = "JSON文件|*.json",
                FileName = $"backup_{DateTime.Now:yyyy-MM-dd}.json"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    var json = _database.ExportToJson();
                    System.IO.File.WriteAllText(saveDialog.FileName, json);
                    MessageBox.Show("导出成功!", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"导出失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ImportJson()
        {
            var openDialog = new OpenFileDialog
            {
                Filter = "JSON文件|*.json"
            };

            if (openDialog.ShowDialog() == true)
            {
                try
                {
                    var json = System.IO.File.ReadAllText(openDialog.FileName);
                    _database.ImportFromJson(json);
                    LoadData();
                    CurrentTask = null;
                    MessageBox.Show("导入成功!", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"导入失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportCsv()
        {
            var saveDialog = new SaveFileDialog
            {
                Filter = "CSV文件|*.csv",
                FileName = $"tasks_{DateTime.Now:yyyy-MM-dd}.csv"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    var csv = "\uFEFF任务名称,日期,执行人,状态,记录内容,次级记录\n";
                    foreach (var task in Tasks)
                    {
                        if (task.Records.Count == 0)
                        {
                            csv += $"\"{task.Name}\",\"\",\"\",\"\",\"\",\"\"\n";
                        }
                        else
                        {
                            foreach (var record in task.Records)
                            {
                                var subStr = string.Join(" | ", record.SubRecords.Select(s => s.Content));
                                csv += $"\"{task.Name}\",\"{record.Date:yyyy-MM-dd}\",\"{record.Executor}\",\"{record.Status}\",\"{record.Content.Replace("\"", "\"\"")}\",\"{subStr.Replace("\"", "\"\"")}\"\n";
                            }
                        }
                    }
                    System.IO.File.WriteAllText(saveDialog.FileName, csv, new System.Text.UTF8Encoding(true));
                    MessageBox.Show("导出成功!", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"导出失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class RecordDisplayItem
    {
        public WorkRecord Record { get; set; } = null!;
        public string Date { get; set; } = string.Empty;
        public string Executor { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string StatusColor { get; set; } = string.Empty;
    }

    public class SubRecordItem
    {
        public string ParentRecordId { get; set; } = string.Empty;
        public string SubRecordId { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        public void Execute(object? parameter) => _execute();
    }

    public class RelayCommand<T> : ICommand
    {
        private readonly Action<T?> _execute;
        private readonly Func<T?, bool>? _canExecute;

        public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => _canExecute?.Invoke((T?)parameter) ?? true;

        public void Execute(object? parameter) => _execute((T?)parameter);
    }

    public static class PromptDialog
    {
        public static string? Show(string title, string prompt, string defaultValue = "")
        {
            var window = new Window
            {
                Title = title,
                Width = 400,
                Height = 200,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize,
                Owner = Application.Current?.MainWindow
            };

            var panel = new System.Windows.Controls.StackPanel { Margin = new Thickness(20) };

            var label = new System.Windows.Controls.TextBlock { Text = prompt, Margin = new Thickness(0, 0, 0, 10) };
            var textBox = new System.Windows.Controls.TextBox { Text = defaultValue, Margin = new Thickness(0, 0, 0, 10) };

            var buttonPanel = new System.Windows.Controls.StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var okButton = new System.Windows.Controls.Button { Content = "确定", Width = 80, Margin = new Thickness(5) };
            var cancelButton = new System.Windows.Controls.Button { Content = "取消", Width = 80, Margin = new Thickness(5) };

            string? result = null;

            okButton.Click += (s, e) => { result = textBox.Text; window.Close(); };
            cancelButton.Click += (s, e) => window.Close();

            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);

            panel.Children.Add(label);
            panel.Children.Add(textBox);
            panel.Children.Add(buttonPanel);

            window.Content = panel;
            window.ShowDialog();

            return result;
        }
    }
}