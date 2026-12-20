using System;
using System.Collections.Generic;
using System.IO;
using System.Collections;
using UnityEngine.Networking;
using System.Text;
using GuduRehab.Config;
using UnityEngine;

namespace GuduRehab.Data
{
    [Serializable] public class FarmPrescriptionChildProfile : UserProfileRecord { }
    [Serializable] public class FarmPrescriptionSettings
    {
        public int target_apple_count, total_enabled_count;
        public List<string> enabled_tasks;
    }
    [Serializable] public class FarmPrescriptionAiGuidance
    {
        public string style, style_label, speech_pace, hint_mode, caregiver_note, prompt_addon;
    }
    [Serializable] public class FarmPrescriptionConfig
    {
        public string schema_version, generated_by, updated_at;
        public FarmPrescriptionChildProfile child_profile;
        public FarmPrescriptionSettings farm_settings;
        public FarmPrescriptionAiGuidance ai_guidance;
    }
    [Serializable] public class BackendResponse
    {
        public bool ok, has_prescription;
        public int version, prescription_version;
        public FarmPrescriptionConfig prescription;
    }
    [Serializable] public class CreateProfileRequest : PlayerProfileEntry
    {
        public bool set_active = true, upsert = true;
    }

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
        public string client_event_id = "";
        public string session_id;
        public string user_uid = "xiaoao_001";
        public string task_code;
        public string task_name;
        public string status;
        public int help_count;
        public int interaction_count;
        public int mistake_count;
        public int self_correction_count;
        public float duration_sec;
        public string completed_at;
    }

    [Serializable]
    public class DialogueLogRecord
    {
        public string client_event_id = "";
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

    [Serializable]
    public class PlayerProfileEntry
    {
        public string user_uid;
        public string nickname;
        public int age = 7;
        public string companion_name = "阿狸";
        public string created_at;
        public string updated_at;
    }

    [Serializable]
    public class ProfilesIndexData
    {
        public string active_user_uid = "xiaoao_001";
        public List<PlayerProfileEntry> profiles = new List<PlayerProfileEntry>();
    }

    /// <summary>
    /// 本地多用户独立康复档案持久化管理器：
    /// - 每位儿童拥有完全隔离的 database/profiles/rehab_archive_{user_uid}.json 与 SQL 导出脚本，绝不串档；
    /// - 支持随时切换玩家、新建干净档案、清空当前档案、删除档案以及导出「仅本轮」独立快照；
    /// - 同时同步更新 database/rehab_archive.json 为当前选中玩家档案，无缝兼容网页端一键导入与防串档识别。
    /// </summary>
    public class RehabDataManager : MonoBehaviour
    {
        public static RehabDataManager Instance { get; private set; }

        public string SessionId { get; private set; }
        public void BeginTrainingSession()
        {
            SessionId = "sess_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fffffff");
        }
        public string DatabaseDir { get; private set; }
        public string ProfilesDir { get; private set; }
        public string ExportsDir { get; private set; }
        public string JsonFilePath { get; private set; }
        public string SqlFilePath { get; private set; }
        public RehabArchiveData Archive { get; private set; }
        public PlayerProfileEntry ActiveProfile { get; private set; }

        public string ActiveUserUid => ActiveProfile != null && !string.IsNullOrEmpty(ActiveProfile.user_uid)
            ? ActiveProfile.user_uid
            : "xiaoao_001";

        public string ActiveNickname => ActiveProfile != null && !string.IsNullOrWhiteSpace(ActiveProfile.nickname)
            ? ActiveProfile.nickname
            : "小奥";

        public IReadOnlyList<PlayerProfileEntry> Profiles => _indexData != null ? _indexData.profiles : Array.Empty<PlayerProfileEntry>();

        public event Action<string> OnDataSaved;
        public event Action<PlayerProfileEntry> OnActiveProfileChanged;

        private string _indexFilePath;
        private string _legacyJsonPath;
        private string _legacySqlPath;
        private ProfilesIndexData _indexData;

        [Header("Local SQLite Backend Auto-Sync")]
        public bool enableBackendSync = true;
        public string backendBaseUrl = "http://127.0.0.1:8765";
        public float backendTimeoutSec = 3f;
        public float backendPollIntervalSec = 5f;
        public bool IsBackendConnected { get; private set; }
        public string BackendStatusSummary { get; private set; } = "检测本地数据库服务...";
        public FarmPrescriptionConfig ActivePrescription { get; private set; }
        public int ActivePrescriptionVersion { get; private set; } = -1;
        public event Action<bool, string> OnBackendStatusChanged;
        public event Action<FarmPrescriptionConfig> OnPrescriptionApplied;

        private readonly Queue<(string path, string json, string method)> _pending = new();
        private int _generation;
        private BackendResponse _response;
        private long _httpStatus;

        private void Start()
        {
            if (enableBackendSync) StartCoroutine(BackendSyncLoopCoroutine());
            else SetOnline(false);
        }

        private void SetOnline(bool online)
        {
            IsBackendConnected = online;
            BackendStatusSummary = online ? $"SQLite 实时同步[{ActiveNickname}] · 自动联动网页"
                : $"本地档案[{ActiveNickname}] · 离线 JSON 模式";
            OnBackendStatusChanged?.Invoke(online, BackendStatusSummary);
        }

        private void QueueWrite(string path, object body = null)
        {
            if (enableBackendSync)
                _pending.Enqueue((path, body == null ? null : JsonUtility.ToJson(body), body == null ? "DELETE" : "POST"));
        }

        private IEnumerator Send(string path, string json = null, string method = "GET")
        {
            _response = null;
            using var request = new UnityWebRequest(backendBaseUrl.TrimEnd('/') + "/api/" + path, method);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = Mathf.Max(1, Mathf.CeilToInt(backendTimeoutSec));
            if (json != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            yield return request.SendWebRequest();
            _httpStatus = request.responseCode;
            if (request.result == UnityWebRequest.Result.Success)
            {
                try { _response = JsonUtility.FromJson<BackendResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
                if (_response?.ok != true) _response = null;
            }
            else if (method == "DELETE" && request.responseCode == 404)
                _response = new BackendResponse { ok = true };
            if (_response == null) SetOnline(false);
        }

        // Serialize requests to preserve clear/create order and discard stale profile responses.
        private IEnumerator BackendSyncLoopCoroutine()
        {
            int synced = -1;
            float next = 0;
            while (true)
            {
                int generation = _generation;
                string uid = ActiveUserUid;
                if (!IsBackendConnected)
                {
                    yield return Send("health");
                    if (_response == null)
                    {
                        LoadLocalPrescription();
                        yield return new WaitForSecondsRealtime(backendPollIntervalSec);
                        continue;
                    }
                    synced = -1;
                    SetOnline(true);
                }
                if (_pending.Count > 0)
                {
                    var op = _pending.Peek();
                    yield return Send(op.path, op.json, op.method);
                    if (_response != null || (_httpStatus >= 400 && _httpStatus < 500)) _pending.Dequeue();
                    else yield return new WaitForSecondsRealtime(backendPollIntervalSec);
                    continue;
                }
                if (generation != _generation) continue;
                if (synced != generation)
                {
                    yield return Send("archive/import", JsonUtility.ToJson(Archive), "POST");
                    if (_response == null)
                    {
                        // A deleted or invalid profile must not cause a health/import retry loop.
                        float retryAt = Time.realtimeSinceStartup + backendPollIntervalSec;
                        while (generation == _generation && Time.realtimeSinceStartup < retryAt) yield return null;
                        continue;
                    }
                    if (generation != _generation) continue;
                    yield return Send("profiles/active", JsonUtility.ToJson(ActiveProfile), "POST");
                    if (_response == null || generation != _generation) continue;
                    synced = generation;
                    next = 0;
                }
                if (Time.realtimeSinceStartup >= next)
                {
                    next = Time.realtimeSinceStartup + backendPollIntervalSec;
                    yield return Send("sync/status?user_uid=" + UnityWebRequest.EscapeURL(uid));
                    if (_response == null || generation != _generation) continue;
                    if (_response.prescription_version != ActivePrescriptionVersion)
                    {
                        yield return Send("profiles/" + UnityWebRequest.EscapeURL(uid) + "/prescription");
                        if (_response == null || generation != _generation) continue;
                        ApplyConfig(_response.has_prescription ? _response.prescription : null, _response.version);
                    }
                }
                yield return null;
            }
        }

        private void ApplyConfig(FarmPrescriptionConfig config, int version)
        {
            if (config != null && (config.child_profile?.user_uid != ActiveUserUid || config.farm_settings == null)) return;
            bool changed = ActivePrescription == null || config == null
                ? ActivePrescription != config : JsonUtility.ToJson(ActivePrescription) != JsonUtility.ToJson(config);
            ActivePrescriptionVersion = version;
            ActivePrescription = config;
            if (config != null)
            {
                var child = config.child_profile;
                ActiveProfile.nickname = Archive.user.nickname = child.nickname;
                ActiveProfile.companion_name = Archive.user.companion_name = child.companion_name;
                ActiveProfile.age = Archive.user.age = child.age;
                SaveProfilesIndex();
                SetOnline(IsBackendConnected);
            }
            if (changed) OnPrescriptionApplied?.Invoke(config);
        }

        private void LoadLocalPrescription()
        {
            foreach (string path in new[] { Path.Combine(ProfilesDir, $"farm_config_{SanitizeUid(ActiveUserUid)}.json"),
                                             Path.Combine(DatabaseDir, "farm_config.json") })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    var config = JsonUtility.FromJson<FarmPrescriptionConfig>(File.ReadAllText(path));
                    if (config?.child_profile?.user_uid != ActiveUserUid || config.farm_settings == null) continue;
                    if (config.updated_at != ActivePrescription?.updated_at || ActivePrescription == null)
                        ApplyConfig(config, -1);
                    return;
                }
                catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException) { }
            }
        }

        public void OpenWebDashboard()
        {
            string path = Path.Combine(SecretsLoader.ResolveWorkspaceRoot(), "docs", "index.html");
            string url = IsBackendConnected ? backendBaseUrl.TrimEnd('/') + "/" : new Uri(path).AbsoluteUri;
            Application.OpenURL(url + "?uid=" + UnityWebRequest.EscapeURL(ActiveUserUid));
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            DatabaseDir = ResolveDatabaseDirectory();
            ProfilesDir = Path.Combine(DatabaseDir, "profiles");
            ExportsDir = Path.Combine(DatabaseDir, "exports");
            Directory.CreateDirectory(DatabaseDir);
            Directory.CreateDirectory(ProfilesDir);
            Directory.CreateDirectory(ExportsDir);

            _indexFilePath = Path.Combine(DatabaseDir, "profiles_index.json");
            _legacyJsonPath = Path.Combine(DatabaseDir, "rehab_archive.json");
            _legacySqlPath = Path.Combine(DatabaseDir, "rehab_records.sql");

            LoadOrCreateProfilesIndex();
            ActivateProfileInternal(_indexData.active_user_uid, false);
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

        private void LoadOrCreateProfilesIndex()
        {
            _indexData = null;
            if (File.Exists(_indexFilePath))
            {
                try
                {
                    string raw = File.ReadAllText(_indexFilePath, Encoding.UTF8);
                    _indexData = JsonUtility.FromJson<ProfilesIndexData>(raw);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[RehabDataManager] 读取多档案索引失败，将重建: {ex.Message}");
                }
            }

            if (_indexData == null) _indexData = new ProfilesIndexData();
            if (_indexData.profiles == null) _indexData.profiles = new List<PlayerProfileEntry>();

            // 自动扫描 profiles 目录中已有但未登记的档案文件，避免手动放入的档案丢失
            if (Directory.Exists(ProfilesDir))
            {
                string[] files = Directory.GetFiles(ProfilesDir, "rehab_archive_*.json");
                for (int i = 0; i < files.Length; i++)
                {
                    try
                    {
                        RehabArchiveData arc = JsonUtility.FromJson<RehabArchiveData>(File.ReadAllText(files[i], Encoding.UTF8));
                        if (arc?.user == null || string.IsNullOrWhiteSpace(arc.user.user_uid)) continue;
                        if (FindProfileEntry(arc.user.user_uid) == null)
                        {
                            _indexData.profiles.Add(new PlayerProfileEntry
                            {
                                user_uid = arc.user.user_uid,
                                nickname = string.IsNullOrWhiteSpace(arc.user.nickname) ? arc.user.user_uid : arc.user.nickname,
                                age = arc.user.age > 0 ? arc.user.age : 7,
                                companion_name = string.IsNullOrWhiteSpace(arc.user.companion_name) ? "阿狸" : arc.user.companion_name,
                                created_at = string.IsNullOrWhiteSpace(arc.user.updated_at) ? NowString() : arc.user.updated_at,
                                updated_at = string.IsNullOrWhiteSpace(arc.user.updated_at) ? NowString() : arc.user.updated_at
                            });
                        }
                    }
                    catch
                    {
                        // 忽略损坏的非标准 json
                    }
                }
            }

            if (_indexData.profiles.Count == 0)
            {
                string now = NowString();
                _indexData.profiles.Add(new PlayerProfileEntry
                {
                    user_uid = "xiaoao_001",
                    nickname = "小奥",
                    age = 7,
                    companion_name = "阿狸",
                    created_at = now,
                    updated_at = now
                });
                _indexData.active_user_uid = "xiaoao_001";

                // 首次升级多档案时，平滑迁移原有单人 database/rehab_archive.json 到 xiaoao_001 独立档案
                string defaultProfileFile = GetProfileJsonPath("xiaoao_001");
                if (!File.Exists(defaultProfileFile) && File.Exists(_legacyJsonPath))
                {
                    try
                    {
                        File.Copy(_legacyJsonPath, defaultProfileFile, false);
                    }
                    catch
                    {
                        // 忽略迁移异常
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(_indexData.active_user_uid) || FindProfileEntry(_indexData.active_user_uid) == null)
            {
                _indexData.active_user_uid = _indexData.profiles[0].user_uid;
            }

            SaveProfilesIndex();
        }

        private void SaveProfilesIndex()
        {
            try
            {
                string json = JsonUtility.ToJson(_indexData, true);
                File.WriteAllText(_indexFilePath, json, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[RehabDataManager] 保存多档案索引失败: {ex.Message}");
            }
        }

        private PlayerProfileEntry FindProfileEntry(string userUid)
        {
            if (_indexData?.profiles == null || string.IsNullOrWhiteSpace(userUid)) return null;
            for (int i = 0; i < _indexData.profiles.Count; i++)
            {
                if (_indexData.profiles[i] != null && _indexData.profiles[i].user_uid == userUid)
                {
                    return _indexData.profiles[i];
                }
            }
            return null;
        }

        public string GetProfileJsonPath(string userUid)
        {
            string safe = SanitizeUid(userUid);
            return Path.Combine(ProfilesDir, $"rehab_archive_{safe}.json");
        }

        public string GetProfileSqlPath(string userUid)
        {
            string safe = SanitizeUid(userUid);
            return Path.Combine(ProfilesDir, $"rehab_records_{safe}.sql");
        }

        public string GetArchiveRelativeDisplayPath()
        {
            return $"database/profiles/rehab_archive_{SanitizeUid(ActiveUserUid)}.json";
        }

        public bool SwitchProfile(string userUid)
        {
            PlayerProfileEntry entry = FindProfileEntry(userUid);
            if (entry == null) return false;
            ActivateProfileInternal(entry.user_uid, true);
            return true;
        }

        public PlayerProfileEntry CreateAndSwitchProfile(string nickname, int age = 7)
        {
            string cleanName = string.IsNullOrWhiteSpace(nickname) ? $"小朋友{_indexData.profiles.Count + 1}" : nickname.Trim();
            int clampedAge = Mathf.Clamp(age, 2, 18);

            // 生成唯一 user_uid（简洁可读，兼容网页端防串档检测）
            int seq = _indexData.profiles.Count + 1;
            string uid;
            do
            {
                uid = $"child_{seq:D3}_{DateTime.Now:HHmmss}";
                seq++;
            } while (FindProfileEntry(uid) != null || File.Exists(GetProfileJsonPath(uid)));

            string now = NowString();
            PlayerProfileEntry entry = new PlayerProfileEntry
            {
                user_uid = uid,
                nickname = cleanName,
                age = clampedAge,
                companion_name = "阿狸",
                created_at = now,
                updated_at = now
            };
            _indexData.profiles.Add(entry);
            SaveProfilesIndex();

            QueueWrite("profiles", new CreateProfileRequest { user_uid = entry.user_uid, nickname = entry.nickname,
                companion_name = entry.companion_name, age = entry.age });
            ActivateProfileInternal(entry.user_uid, true);
            return entry;
        }

        public bool DeleteProfile(string userUid)
        {
            if (_indexData?.profiles == null || _indexData.profiles.Count <= 1) return false;
            PlayerProfileEntry entry = FindProfileEntry(userUid);
            if (entry == null) return false;

            bool deletingActive = ActiveProfile != null && ActiveProfile.user_uid == userUid;
            QueueWrite("profiles/" + UnityWebRequest.EscapeURL(userUid));
            _indexData.profiles.Remove(entry);

            try
            {
                string jPath = GetProfileJsonPath(userUid);
                string sPath = GetProfileSqlPath(userUid);
                if (File.Exists(jPath)) File.Delete(jPath);
                if (File.Exists(sPath)) File.Delete(sPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RehabDataManager] 删除档案文件时出现异常: {ex.Message}");
            }

            if (deletingActive)
            {
                _indexData.active_user_uid = _indexData.profiles[0].user_uid;
                SaveProfilesIndex();
                ActivateProfileInternal(_indexData.active_user_uid, true);
            }
            else
            {
                SaveProfilesIndex();
            }
            return true;
        }

        /// <summary>
        /// 清空当前玩家的历史任务与对话记录（保留玩家身份，重新开始一份干净档案）。
        /// </summary>
        public void ResetCurrentProfileArchive()
        {
            BeginTrainingSession();
            QueueWrite("profiles/" + UnityWebRequest.EscapeURL(ActiveUserUid) + "/archive");
            Archive = CreateEmptyArchiveFor(ActiveProfile);
            SaveAll();
            OnActiveProfileChanged?.Invoke(ActiveProfile);
        }

        public string LastExportedFilePath { get; private set; }

        /// <summary>
        /// 导出「仅包含本次体验 Session」的独立快照文件到 database/exports/，
        /// 采用直观中文命名：{昵称}_{yyyy-MM-dd}_{HH点mm分}_本轮农场档案_{N}项任务.json，方便一眼找到并导入网页。
        /// </summary>
        public string ExportCurrentSessionSnapshot()
        {
            if (Archive == null || ActiveProfile == null) return null;

            RehabArchiveData snap = new RehabArchiveData
            {
                schema_version = Archive.schema_version,
                user = new UserProfileRecord
                {
                    user_uid = ActiveProfile.user_uid,
                    nickname = ActiveProfile.nickname,
                    companion_name = ActiveProfile.companion_name,
                    age = ActiveProfile.age,
                    updated_at = NowString()
                },
                rehab_tasks = new List<RehabTaskRecord>(),
                dialogue_logs = new List<DialogueLogRecord>()
            };

            for (int i = 0; i < Archive.rehab_tasks.Count; i++)
            {
                if (Archive.rehab_tasks[i] != null && Archive.rehab_tasks[i].session_id == SessionId)
                {
                    snap.rehab_tasks.Add(Archive.rehab_tasks[i]);
                }
            }
            for (int i = 0; i < Archive.dialogue_logs.Count; i++)
            {
                if (Archive.dialogue_logs[i] != null && Archive.dialogue_logs[i].session_id == SessionId)
                {
                    snap.dialogue_logs.Add(Archive.dialogue_logs[i]);
                }
            }

            string safeName = SanitizeFileNameSegment(ActiveProfile.nickname);
            string datePart = DateTime.Now.ToString("yyyy-MM-dd_HH点mm分");
            int taskCnt = snap.rehab_tasks.Count;
            string baseFileName = $"{safeName}_{datePart}_本轮农场档案_{taskCnt}项任务";
            string outPath = Path.Combine(ExportsDir, baseFileName + ".json");
            if (File.Exists(outPath))
            {
                outPath = Path.Combine(ExportsDir, $"{baseFileName}_{DateTime.Now:ss}秒.json");
            }

            try
            {
                Directory.CreateDirectory(ExportsDir);
                File.WriteAllText(outPath, JsonUtility.ToJson(snap, true), Encoding.UTF8);
                LastExportedFilePath = outPath;
                return outPath;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[RehabDataManager] 导出本轮快照失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 在系统文件资源管理器中打开导出目录（若有刚导出的文件则自动定位选中该文件）。
        /// </summary>
        public void OpenExportsFolder()
        {
            try
            {
                Directory.CreateDirectory(ExportsDir);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if (!string.IsNullOrEmpty(LastExportedFilePath) && File.Exists(LastExportedFilePath))
                {
                    string winPath = LastExportedFilePath.Replace('/', '\\');
                    System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{winPath}\"");
                    return;
                }
                string winDir = ExportsDir.Replace('/', '\\');
                System.Diagnostics.Process.Start("explorer.exe", $"\"{winDir}\"");
#else
                Application.OpenURL("file:///" + ExportsDir.Replace('\\', '/'));
#endif
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RehabDataManager] 打开导出目录失败: {ex.Message}");
            }
        }

        public void GetProfileSummaryCounts(string userUid, out int taskCount, out int dialogueCount)
        {
            taskCount = 0;
            dialogueCount = 0;
            if (ActiveProfile != null && ActiveProfile.user_uid == userUid && Archive != null)
            {
                taskCount = Archive.rehab_tasks != null ? Archive.rehab_tasks.Count : 0;
                dialogueCount = Archive.dialogue_logs != null ? Archive.dialogue_logs.Count : 0;
                return;
            }

            string path = GetProfileJsonPath(userUid);
            if (!File.Exists(path)) return;
            try
            {
                RehabArchiveData arc = JsonUtility.FromJson<RehabArchiveData>(File.ReadAllText(path, Encoding.UTF8));
                if (arc != null)
                {
                    taskCount = arc.rehab_tasks != null ? arc.rehab_tasks.Count : 0;
                    dialogueCount = arc.dialogue_logs != null ? arc.dialogue_logs.Count : 0;
                }
            }
            catch
            {
                // 忽略读取异常
            }
        }

        private void ActivateProfileInternal(string userUid, bool notifyListeners)
        {
            PlayerProfileEntry entry = FindProfileEntry(userUid) ?? _indexData.profiles[0];
            ActiveProfile = entry;
            _indexData.active_user_uid = entry.user_uid;
            BeginTrainingSession();

            JsonFilePath = GetProfileJsonPath(entry.user_uid);
            SqlFilePath = GetProfileSqlPath(entry.user_uid);

            LoadOrCreateActiveArchive();
            _generation++;
            ApplyConfig(null, -1);
            LoadLocalPrescription();
            SetOnline(IsBackendConnected);
            SaveProfilesIndex();

            if (notifyListeners)
            {
                OnActiveProfileChanged?.Invoke(ActiveProfile);
            }
        }

        private void LoadOrCreateActiveArchive()
        {
            Archive = null;
            if (File.Exists(JsonFilePath))
            {
                try
                {
                    string raw = File.ReadAllText(JsonFilePath, Encoding.UTF8);
                    Archive = JsonUtility.FromJson<RehabArchiveData>(raw);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[RehabDataManager] 读取个人档案失败，将重建: {ex.Message}");
                }
            }

            if (Archive == null)
            {
                Archive = CreateEmptyArchiveFor(ActiveProfile);
            }
            if (Archive.user == null) Archive.user = new UserProfileRecord();
            if (Archive.rehab_tasks == null) Archive.rehab_tasks = new List<RehabTaskRecord>();
            if (Archive.dialogue_logs == null) Archive.dialogue_logs = new List<DialogueLogRecord>();

            Archive.user.user_uid = ActiveProfile.user_uid;
            Archive.user.nickname = ActiveProfile.nickname;
            Archive.user.age = ActiveProfile.age;
            Archive.user.companion_name = string.IsNullOrWhiteSpace(ActiveProfile.companion_name) ? "阿狸" : ActiveProfile.companion_name;
            Archive.user.updated_at = NowString();
            ActiveProfile.updated_at = Archive.user.updated_at;

            SaveAll();
        }

        private static RehabArchiveData CreateEmptyArchiveFor(PlayerProfileEntry entry)
        {
            return new RehabArchiveData
            {
                schema_version = "1.0",
                user = new UserProfileRecord
                {
                    user_uid = entry != null ? entry.user_uid : "xiaoao_001",
                    nickname = entry != null ? entry.nickname : "小奥",
                    companion_name = entry != null && !string.IsNullOrWhiteSpace(entry.companion_name) ? entry.companion_name : "阿狸",
                    age = entry != null && entry.age > 0 ? entry.age : 7,
                    updated_at = NowString()
                },
                rehab_tasks = new List<RehabTaskRecord>(),
                dialogue_logs = new List<DialogueLogRecord>()
            };
        }

        public void RecordTaskCompletion(
            string taskCode, string taskName, int helpCount, int interactionCount, float durationSec,
            int mistakeCount = 0, int selfCorrectionCount = 0)
        {
            Archive.rehab_tasks.Add(new RehabTaskRecord
            {
                session_id = SessionId,
                user_uid = ActiveUserUid,
                client_event_id = $"t_{ActiveUserUid}_{SessionId}_{taskCode}_{Archive.rehab_tasks.Count}_{DateTime.Now.Ticks}",
                task_code = taskCode,
                task_name = taskName,
                status = "completed",
                help_count = helpCount,
                interaction_count = interactionCount,
                mistake_count = mistakeCount,
                self_correction_count = selfCorrectionCount,
                duration_sec = Mathf.Round(durationSec * 10f) / 10f,
                completed_at = NowString()
            });
            Archive.user.updated_at = NowString();
            if (ActiveProfile != null) ActiveProfile.updated_at = Archive.user.updated_at;
            SaveAll();
            QueueWrite("tasks", Archive.rehab_tasks[Archive.rehab_tasks.Count - 1]);
        }

        public void RecordDialogue(string speaker, string content, string inputMode, string taskContext)
        {
            if (string.IsNullOrWhiteSpace(content)) return;
            Archive.dialogue_logs.Add(new DialogueLogRecord
            {
                session_id = SessionId,
                user_uid = ActiveUserUid,
                client_event_id = $"d_{ActiveUserUid}_{SessionId}_{Archive.dialogue_logs.Count}_{DateTime.Now.Ticks}",
                source = "unity",
                input_mode = string.IsNullOrEmpty(inputMode) ? "voice" : inputMode,
                speaker = speaker,
                content = content.Trim(),
                task_context = taskContext ?? "",
                created_at = NowString()
            });
            Archive.user.updated_at = NowString();
            if (ActiveProfile != null) ActiveProfile.updated_at = Archive.user.updated_at;
            SaveAll();
            QueueWrite("dialogues", Archive.dialogue_logs[Archive.dialogue_logs.Count - 1]);
        }

        public void SaveAll()
        {
            try
            {
                string json = JsonUtility.ToJson(Archive, true);
                File.WriteAllText(JsonFilePath, json, Encoding.UTF8);
                WriteSqlExport(SqlFilePath);

                // 同时镜像最新一份到 database/rehab_archive.json，兼容旧路径快捷导入（但加载时严格只读个人独立文件）
                if (!string.IsNullOrEmpty(_legacyJsonPath))
                {
                    File.WriteAllText(_legacyJsonPath, json, Encoding.UTF8);
                }
                if (!string.IsNullOrEmpty(_legacySqlPath))
                {
                    WriteSqlExport(_legacySqlPath);
                }

                SaveProfilesIndex();
                OnDataSaved?.Invoke(JsonFilePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[RehabDataManager] 保存康复档案失败: {ex.Message}");
            }
        }

        private void WriteSqlExport(string targetPath)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("-- 由 Unity 3D 农场康复端自动生成的 SQLite 数据同步脚本");
            sb.AppendLine($"-- 玩家: {Archive.user.nickname} ({Archive.user.user_uid}) | 生成时间: {NowString()}");
            sb.AppendLine();
            sb.AppendLine(
                $"INSERT OR IGNORE INTO users (user_uid, nickname, companion_name, age) VALUES ('{SqlEsc(Archive.user.user_uid)}', '{SqlEsc(Archive.user.nickname)}', '{SqlEsc(Archive.user.companion_name)}', {Archive.user.age});");
            sb.AppendLine();

            foreach (RehabTaskRecord t in Archive.rehab_tasks)
            {
                sb.AppendLine(
                    $"INSERT INTO rehab_tasks (session_id, user_uid, task_code, task_name, status, help_count, interaction_count, mistake_count, self_correction_count, duration_sec, completed_at) " +
                    $"VALUES ('{SqlEsc(t.session_id)}', '{SqlEsc(t.user_uid)}', '{SqlEsc(t.task_code)}', '{SqlEsc(t.task_name)}', '{SqlEsc(t.status)}', {t.help_count}, {t.interaction_count}, {t.mistake_count}, {t.self_correction_count}, {t.duration_sec.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}, '{SqlEsc(t.completed_at)}');");
            }

            sb.AppendLine();
            foreach (DialogueLogRecord d in Archive.dialogue_logs)
            {
                sb.AppendLine(
                    $"INSERT INTO dialogue_logs (session_id, user_uid, source, input_mode, speaker, content, task_context, created_at) " +
                    $"VALUES ('{SqlEsc(d.session_id)}', '{SqlEsc(d.user_uid)}', '{SqlEsc(d.source)}', '{SqlEsc(d.input_mode)}', '{SqlEsc(d.speaker)}', '{SqlEsc(d.content)}', '{SqlEsc(d.task_context)}', '{SqlEsc(d.created_at)}');");
            }

            File.WriteAllText(targetPath, sb.ToString(), Encoding.UTF8);
        }

        private static string SanitizeFileNameSegment(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "小奥";
            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder(name.Length);
            string trimmed = name.Trim();
            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                if (Array.IndexOf(invalid, c) >= 0 || char.IsWhiteSpace(c)) continue;
                sb.Append(c);
            }
            return sb.Length > 0 ? sb.ToString() : "小奥";
        }

        private static string SanitizeUid(string uid)
        {
            if (string.IsNullOrWhiteSpace(uid)) return "xiaoao_001";
            StringBuilder sb = new StringBuilder(uid.Length);
            for (int i = 0; i < uid.Length; i++)
            {
                char c = uid[i];
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-') sb.Append(c);
            }
            return sb.Length > 0 ? sb.ToString() : "xiaoao_001";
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
