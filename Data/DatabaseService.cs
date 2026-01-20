using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using 任务记录管理.Models;

namespace 任务记录管理.Data
{
    public class DatabaseService
    {
        private readonly string _dbPath;
        private readonly string _connectionString;

        public DatabaseService()
        {
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TaskRecordManager"
            );
            Directory.CreateDirectory(appDataPath);
            _dbPath = Path.Combine(appDataPath, "tasks.db");
            _connectionString = $"Data Source={_dbPath}";
            
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Tasks (
                    Id TEXT PRIMARY KEY,
                    Name TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Records (
                    Id TEXT PRIMARY KEY,
                    TaskId TEXT NOT NULL,
                    Date TEXT NOT NULL,
                    Executor TEXT NOT NULL,
                    Status TEXT NOT NULL,
                    Content TEXT NOT NULL,
                    FOREIGN KEY (TaskId) REFERENCES Tasks(Id) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS SubRecords (
                    Id TEXT PRIMARY KEY,
                    RecordId TEXT NOT NULL,
                    Content TEXT NOT NULL,
                    FOREIGN KEY (RecordId) REFERENCES Records(Id) ON DELETE CASCADE
                );
            ";
            command.ExecuteNonQuery();
        }

        public List<TaskItem> GetAllTasks()
        {
            var tasks = new List<TaskItem>();

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var taskCommand = connection.CreateCommand();
            taskCommand.CommandText = "SELECT Id, Name FROM Tasks ORDER BY CreatedAt DESC";
            
            using var taskReader = taskCommand.ExecuteReader();
            while (taskReader.Read())
            {
                var task = new TaskItem
                {
                    Id = taskReader.GetString(0),
                    Name = taskReader.GetString(1)
                };
                
                task.Records = GetRecordsForTask(connection, task.Id);
                tasks.Add(task);
            }

            return tasks;
        }

        private List<WorkRecord> GetRecordsForTask(SqliteConnection connection, string taskId)
        {
            var records = new List<WorkRecord>();

            var recordCommand = connection.CreateCommand();
            recordCommand.CommandText = @"
                SELECT Id, Date, Executor, Status, Content 
                FROM Records 
                WHERE TaskId = @taskId
                ORDER BY Date DESC
            ";
            recordCommand.Parameters.AddWithValue("@taskId", taskId);

            using var recordReader = recordCommand.ExecuteReader();
            while (recordReader.Read())
            {
                var record = new WorkRecord
                {
                    Id = recordReader.GetString(0),
                    Date = DateTime.Parse(recordReader.GetString(1)),
                    Executor = recordReader.GetString(2),
                    Status = recordReader.GetString(3),
                    Content = recordReader.GetString(4)
                };

                record.SubRecords = GetSubRecordsForRecord(connection, record.Id);
                records.Add(record);
            }

            return records;
        }

        private List<SubRecord> GetSubRecordsForRecord(SqliteConnection connection, string recordId)
        {
            var subRecords = new List<SubRecord>();

            var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT Id, Content 
                FROM SubRecords 
                WHERE RecordId = @recordId
            ";
            command.Parameters.AddWithValue("@recordId", recordId);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                subRecords.Add(new SubRecord
                {
                    Id = reader.GetString(0),
                    Content = reader.GetString(1)
                });
            }

            return subRecords;
        }

        public void AddTask(TaskItem task)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO Tasks (Id, Name, CreatedAt)
                VALUES (@id, @name, @createdAt)
            ";
            command.Parameters.AddWithValue("@id", task.Id);
            command.Parameters.AddWithValue("@name", task.Name);
            command.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("o"));
            command.ExecuteNonQuery();
        }

        public void UpdateTask(string taskId, string newName)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "UPDATE Tasks SET Name = @name WHERE Id = @id";
            command.Parameters.AddWithValue("@name", newName);
            command.Parameters.AddWithValue("@id", taskId);
            command.ExecuteNonQuery();
        }

        public void DeleteTask(string taskId)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Tasks WHERE Id = @id";
            command.Parameters.AddWithValue("@id", taskId);
            command.ExecuteNonQuery();
        }

        public void AddRecord(string taskId, WorkRecord record)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO Records (Id, TaskId, Date, Executor, Status, Content)
                VALUES (@id, @taskId, @date, @executor, @status, @content)
            ";
            command.Parameters.AddWithValue("@id", record.Id);
            command.Parameters.AddWithValue("@taskId", taskId);
            command.Parameters.AddWithValue("@date", record.Date.ToString("o"));
            command.Parameters.AddWithValue("@executor", record.Executor);
            command.Parameters.AddWithValue("@status", record.Status);
            command.Parameters.AddWithValue("@content", record.Content);
            command.ExecuteNonQuery();
        }

        public void UpdateRecord(WorkRecord record)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                UPDATE Records 
                SET Date = @date, Executor = @executor, Status = @status, Content = @content
                WHERE Id = @id
            ";
            command.Parameters.AddWithValue("@date", record.Date.ToString("o"));
            command.Parameters.AddWithValue("@executor", record.Executor);
            command.Parameters.AddWithValue("@status", record.Status);
            command.Parameters.AddWithValue("@content", record.Content);
            command.Parameters.AddWithValue("@id", record.Id);
            command.ExecuteNonQuery();
        }

        public void DeleteRecord(string recordId)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Records WHERE Id = @id";
            command.Parameters.AddWithValue("@id", recordId);
            command.ExecuteNonQuery();
        }

        public void AddSubRecord(string recordId, SubRecord subRecord)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO SubRecords (Id, RecordId, Content)
                VALUES (@id, @recordId, @content)
            ";
            command.Parameters.AddWithValue("@id", subRecord.Id);
            command.Parameters.AddWithValue("@recordId", recordId);
            command.Parameters.AddWithValue("@content", subRecord.Content);
            command.ExecuteNonQuery();
        }

        public void DeleteSubRecord(string subRecordId)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM SubRecords WHERE Id = @id";
            command.Parameters.AddWithValue("@id", subRecordId);
            command.ExecuteNonQuery();
        }

        public string ExportToJson()
        {
            var tasks = GetAllTasks();
            return JsonSerializer.Serialize(tasks, new JsonSerializerOptions { WriteIndented = true });
        }

        public void ImportFromJson(string json)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            // 清空现有数据
            var deleteCmd = connection.CreateCommand();
            deleteCmd.CommandText = "DELETE FROM Tasks";
            deleteCmd.ExecuteNonQuery();

            var tasks = JsonSerializer.Deserialize<List<TaskItem>>(json);
            if (tasks != null)
            {
                foreach (var task in tasks)
                {
                    var taskCmd = connection.CreateCommand();
                    taskCmd.CommandText = @"
                        INSERT INTO Tasks (Id, Name, CreatedAt)
                        VALUES (@id, @name, @createdAt)
                    ";
                    taskCmd.Parameters.AddWithValue("@id", task.Id);
                    taskCmd.Parameters.AddWithValue("@name", task.Name);
                    taskCmd.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("o"));
                    taskCmd.ExecuteNonQuery();

                    foreach (var record in task.Records)
                    {
                        var recCmd = connection.CreateCommand();
                        recCmd.CommandText = @"
                            INSERT INTO Records (Id, TaskId, Date, Executor, Status, Content)
                            VALUES (@id, @taskId, @date, @executor, @status, @content)
                        ";
                        recCmd.Parameters.AddWithValue("@id", record.Id);
                        recCmd.Parameters.AddWithValue("@taskId", task.Id);
                        recCmd.Parameters.AddWithValue("@date", record.Date.ToString("o"));
                        recCmd.Parameters.AddWithValue("@executor", record.Executor);
                        recCmd.Parameters.AddWithValue("@status", record.Status);
                        recCmd.Parameters.AddWithValue("@content", record.Content);
                        recCmd.ExecuteNonQuery();

                        foreach (var subRecord in record.SubRecords)
                        {
                            var subCmd = connection.CreateCommand();
                            subCmd.CommandText = @"
                                INSERT INTO SubRecords (Id, RecordId, Content)
                                VALUES (@id, @recordId, @content)
                            ";
                            subCmd.Parameters.AddWithValue("@id", subRecord.Id);
                            subCmd.Parameters.AddWithValue("@recordId", record.Id);
                            subCmd.Parameters.AddWithValue("@content", subRecord.Content);
                            subCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }
    }
}