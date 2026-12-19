using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GuduRehab.Config;
using UnityEngine;

namespace GuduRehab.Data
{
    [Serializable]
    public class UserProfileRecord
    {
        public string user_uid = "xiaoao_001";
        public string nickname = "小奥";
        public string companion_name = "阿狸";
        public int age = 7;
        public string updated_at = "";
    }

    [Serializable]
    public class RehabTaskRecord
    {
        public string session_id;
        public string user_uid = "xiaoao_001";
        public string task_code;
        public string task_name;
        public string status;
        public int help_count;
        public int interaction_count;
        public float duration_sec;
        public string completed_at;
    }

    [Serializable]
    public class DialogueLogRecord
    {
        public string session_id;
        public string user_uid = "xiaoao_001";
        public string source = "unity";
        public string input_mode = "voice";
        public string speaker;
        public string content;
        public string task_context;
        public string created_at;
    }

    [Serializable]
    public class RehabArchiveData
    {
        public string schema_version = "1.0";
        public UserProfileRecord user = new UserProfileRecord();
        public List<RehabTaskRecord> rehab_tasks = new List<RehabTaskRecord>();
        public List<DialogueLogRecord> dialogue_logs = new List<DialogueLogRecord>();
    }

    /// <summary>
    /// 本地结构化康复数据持久化管理器：
    /// 自动保存 rehab_archive.json（供网页端一键导入合并展示）与 rehab_records.sql（标准 SQLite 导入脚本）。
    /// </summary>
    public class RehabDataManager : MonoBehaviour
    {
        public static RehabDataManager Instance { get; private set; }

        public string SessionId { get; private set; }
        public string JsonFilePath { get; private set; }
        public string SqlFilePath { get; private set; }
        public RehabArchiveData Archive { get; private set; }

        public event Action<string> OnDataSaved;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SessionId = "sess_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");

            string dbDir = ResolveDatabaseDirectory();
            Directory.CreateDirectory(dbDir);
            JsonFilePath = Path.Combine(dbDir, "rehab_archive.json");
            SqlFilePath = Path.Combine(dbDir, "rehab_records.sql");

            LoadOrCreateArchive();
        }

        private string ResolveDatabaseDirectory()
        {
            string workspaceRoot = SecretsLoader.ResolveWorkspaceRoot();
            string candidate = Path.Combine(workspaceRoot, "database");
            try
            {
                Directory.CreateDirectory(candidate);
                return candidate;
            }
            catch
            {
                return Path.Combine(Application.persistentDataPath, "database");
            }
        }

        private void LoadOrCreateArchive()
        {
            if (File.Exists(JsonFilePath))
            {
                try
                {
                    string raw = File.ReadAllText(JsonFilePath, Encoding.UTF8);
                    Archive = JsonUtility.FromJson<RehabArchiveData>(raw);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[RehabDataManager] 读取已有档案失败，将重建: {ex.Message}");
                }
            }

            if (Archive == null)
            {
                Archive = new RehabArchiveData();
            }
            if (Archive.user == null) Archive.user = new UserProfileRecord();
            if (Archive.rehab_tasks == null) Archive.rehab_tasks = new List<RehabTaskRecord>();
            if (Archive.dialogue_logs == null) Archive.dialogue_logs = new List<DialogueLogRecord>();

            Archive.user.updated_at = NowString();
            SaveAll();
        }

        public void RecordTaskCompletion(string taskCode, string taskName, int helpCount, int interactionCount, float durationSec)
        {
            Archive.rehab_tasks.Add(new RehabTaskRecord
            {
                session_id = SessionId,
                user_uid = Archive.user.user_uid,
                task_code = taskCode,
                task_name = taskName,
                status = "completed",
                help_count = helpCount,
                interaction_count = interactionCount,
                duration_sec = Mathf.Round(durationSec * 10f) / 10f,
                completed_at = NowString()
            });
            Archive.user.updated_at = NowString();
            SaveAll();
        }

        public void RecordDialogue(string speaker, string content, string inputMode, string taskContext)
        {
            if (string.IsNullOrWhiteSpace(content)) return;
            Archive.dialogue_logs.Add(new DialogueLogRecord
            {
                session_id = SessionId,
                user_uid = Archive.user.user_uid,
                source = "unity",
                input_mode = string.IsNullOrEmpty(inputMode) ? "voice" : inputMode,
                speaker = speaker,
                content = content.Trim(),
                task_context = taskContext ?? "",
                created_at = NowString()
            });
            Archive.user.updated_at = NowString();
            SaveAll();
        }

        public void SaveAll()
        {
            try
            {
                string json = JsonUtility.ToJson(Archive, true);
                File.WriteAllText(JsonFilePath, json, Encoding.UTF8);
                WriteSqlExport();
                OnDataSaved?.Invoke(JsonFilePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[RehabDataManager] 保存康复档案失败: {ex.Message}");
            }
        }

        private void WriteSqlExport()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("-- 由 Unity 3D 农场康复端自动生成的 SQLite 数据同步脚本");
            sb.AppendLine($"-- 生成时间: {NowString()}");
            sb.AppendLine();
            sb.AppendLine(
                $"INSERT OR IGNORE INTO users (user_uid, nickname, companion_name, age) VALUES ('{SqlEsc(Archive.user.user_uid)}', '{SqlEsc(Archive.user.nickname)}', '{SqlEsc(Archive.user.companion_name)}', {Archive.user.age});");
            sb.AppendLine();

            foreach (RehabTaskRecord t in Archive.rehab_tasks)
            {
                sb.AppendLine(
                    $"INSERT INTO rehab_tasks (session_id, user_uid, task_code, task_name, status, help_count, interaction_count, duration_sec, completed_at) " +
                    $"VALUES ('{SqlEsc(t.session_id)}', '{SqlEsc(t.user_uid)}', '{SqlEsc(t.task_code)}', '{SqlEsc(t.task_name)}', '{SqlEsc(t.status)}', {t.help_count}, {t.interaction_count}, {t.duration_sec.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}, '{SqlEsc(t.completed_at)}');");
            }

            sb.AppendLine();
            foreach (DialogueLogRecord d in Archive.dialogue_logs)
            {
                sb.AppendLine(
                    $"INSERT INTO dialogue_logs (session_id, user_uid, source, input_mode, speaker, content, task_context, created_at) " +
                    $"VALUES ('{SqlEsc(d.session_id)}', '{SqlEsc(d.user_uid)}', '{SqlEsc(d.source)}', '{SqlEsc(d.input_mode)}', '{SqlEsc(d.speaker)}', '{SqlEsc(d.content)}', '{SqlEsc(d.task_context)}', '{SqlEsc(d.created_at)}');");
            }

            File.WriteAllText(SqlFilePath, sb.ToString(), Encoding.UTF8);
        }

        private static string SqlEsc(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Replace("'", "''").Replace("\r", " ").Replace("\n", " ");
        }

        private static string NowString()
        {
            return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }
    }
}
