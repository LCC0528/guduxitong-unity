using System;
using System.IO;
using UnityEngine;

namespace GuduRehab.Config
{
    [Serializable]
    public class DeepSeekConfig
    {
        public string api_key = "";
        public string base_url = "https://api.deepseek.com";
        public string model = "deepseek-chat";
    }

    [Serializable]
    public class BaiduCloudConfig
    {
        public string api_key = "";
        public string secret_key = "";
        public int dev_pid = 1537;
        public int tts_per = 4;
        public int tts_spd = 4;
        public int tts_pit = 5;
        public int tts_vol = 7;
    }

    [Serializable]
    public class SecretsConfig
    {
        public DeepSeekConfig deepseek = new DeepSeekConfig();
        public BaiduCloudConfig baidu_cloud = new BaiduCloudConfig();
    }

    /// <summary>
    /// 从工作区根目录自动读取 secrets.json（绝不将密钥硬编码进 C# 代码）。
    /// </summary>
    public static class SecretsLoader
    {
        public static SecretsConfig Load(string customPath, out string resolvedPath, out string statusMessage)
        {
            resolvedPath = ResolvePath(customPath);
            if (string.IsNullOrEmpty(resolvedPath) || !File.Exists(resolvedPath))
            {
                statusMessage = "未找到 secrets.json（当前使用离线引导模式）";
                return new SecretsConfig();
            }

            try
            {
                string json = File.ReadAllText(resolvedPath);
                SecretsConfig config = JsonUtility.FromJson<SecretsConfig>(json);
                if (config == null) config = new SecretsConfig();
                if (config.deepseek == null) config.deepseek = new DeepSeekConfig();
                if (config.baidu_cloud == null) config.baidu_cloud = new BaiduCloudConfig();

                bool dsOk = IsKeyFilled(config.deepseek.api_key);
                bool bdOk = IsKeyFilled(config.baidu_cloud.api_key) && IsKeyFilled(config.baidu_cloud.secret_key);

                if (dsOk && bdOk)
                {
                    statusMessage = "AI 密钥已就绪（DeepSeek + 百度语音）";
                }
                else if (dsOk)
                {
                    statusMessage = "DeepSeek 已就绪；百度语音密钥未填写";
                }
                else if (bdOk)
                {
                    statusMessage = "百度语音已就绪；DeepSeek 密钥未填写";
                }
                else
                {
                    statusMessage = "secrets.json 尚未填入真实密钥（离线演示模式）";
                }

                return config;
            }
            catch (Exception ex)
            {
                statusMessage = $"读取 secrets.json 失败: {ex.Message}";
                return new SecretsConfig();
            }
        }

        public static bool IsKeyFilled(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            string trimmed = key.Trim();
            if (trimmed.Contains("在这里填入") || trimmed.Contains("YOUR_") || trimmed.Contains("xxxx"))
            {
                return false;
            }
            return trimmed.Length >= 8;
        }

        public static string ResolveWorkspaceRoot()
        {
            // Application.dataPath = <workspace>/unity/gudu/Assets
            DirectoryInfo dir = new DirectoryInfo(Application.dataPath);
            for (int i = 0; i < 6 && dir != null; i++)
            {
                string candidate = Path.Combine(dir.FullName, "secrets.json");
                if (File.Exists(candidate))
                {
                    return dir.FullName;
                }
                dir = dir.Parent;
            }

            // 兜底：向上两级（从 unity/gudu/Assets -> unity/gudu -> unity -> root）
            DirectoryInfo fallback = Directory.GetParent(Application.dataPath);
            if (fallback?.Parent?.Parent != null)
            {
                return fallback.Parent.Parent.FullName;
            }

            return Application.persistentDataPath;
        }

        private static string ResolvePath(string customPath)
        {
            if (!string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
            {
                return customPath;
            }

            string root = ResolveWorkspaceRoot();
            string rootSecrets = Path.Combine(root, "secrets.json");
            if (File.Exists(rootSecrets))
            {
                return rootSecrets;
            }

            string persistentSecrets = Path.Combine(Application.persistentDataPath, "secrets.json");
            if (File.Exists(persistentSecrets))
            {
                return persistentSecrets;
            }

            return rootSecrets;
        }
    }
}
