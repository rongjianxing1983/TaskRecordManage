using System;
using System.Collections.Generic;

namespace 任务记录管理.Models
{
    public class TaskItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = string.Empty;
        public List<WorkRecord> Records { get; set; } = new List<WorkRecord>();
    }

    public class WorkRecord
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public DateTime Date { get; set; }
        public string Executor { get; set; } = string.Empty;
        public string Status { get; set; } = "待处理";
        public string Content { get; set; } = string.Empty;
        public List<SubRecord> SubRecords { get; set; } = new List<SubRecord>();
    }

    public class SubRecord
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Content { get; set; } = string.Empty;
    }
}