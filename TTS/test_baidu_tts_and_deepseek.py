"""
DeepSeek 对话 + 百度智能云语音合成 (TTS) 联合验证脚本（仅用 Python 标准库）
用法：在根目录 secrets.json 填入密钥后运行：
    python TTS/test_baidu_tts_and_deepseek.py
运行成功后会在 TTS/sample_ali.wav 生成阿狸的 16kHz WAV 语音样本，可供 STT 脚本做闭环测试。
"""

import json
import os
import sys
import urllib.parse
import urllib.request


ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SECRETS_PATH = os.path.join(ROOT_DIR, "secrets.json")


def load_secrets():
    if not os.path.exists(SECRETS_PATH):
        raise FileNotFoundError(f"未找到密钥文件: {SECRETS_PATH}")
    with open(SECRETS_PATH, "r", encoding="utf-8") as f:
        return json.load(f)


def test_deepseek(cfg: dict) -> str:
    api_key = cfg.get("api_key", "").strip()
    if not api_key or "在这里填入" in api_key:
        raise ValueError("请先在 secrets.json 中填入 DeepSeek api_key")

    base_url = cfg.get("base_url", "https://api.deepseek.com").rstrip("/")
    model = cfg.get("model", "deepseek-chat")
    payload = json.dumps(
        {
            "model": model,
            "messages": [
                {
                    "role": "system",
                    "content": "你是农场里的AI小伙伴阿狸，正在陪伴小朋友小奥做采摘苹果的小任务。请用温柔简短的一句话回答（不超过30字）。",
                },
                {"role": "user", "content": "阿狸，我现在不知道该做什么了。"},
            ],
            "temperature": 0.7,
            "max_tokens": 80,
        }
    ).encode("utf-8")

    req = urllib.request.Request(
        f"{base_url}/v1/chat/completions",
        data=payload,
        headers={
            "Content-Type": "application/json",
            "Authorization": f"Bearer {api_key}",
        },
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=25) as resp:
        data = json.loads(resp.read().decode("utf-8"))
    return data["choices"][0]["message"]["content"].strip()


def get_baidu_token(api_key: str, secret_key: str) -> str:
    url = "https://aip.baidubce.com/oauth/2.0/token?" + urllib.parse.urlencode(
        {
            "grant_type": "client_credentials",
            "client_id": api_key,
            "client_secret": secret_key,
        }
    )
    req = urllib.request.Request(url, method="POST")
    with urllib.request.urlopen(req, timeout=15) as resp:
        data = json.loads(resp.read().decode("utf-8"))
    if "access_token" not in data:
        raise RuntimeError(f"获取百度 Token 失败: {data}")
    return data["access_token"]


def synthesize_wav(token: str, text: str, baidu_cfg: dict, out_path: str):
    # aue=6 表示返回 16kHz PCM WAV 格式，Unity 端与 STT 测试脚本可直接读取
    body = urllib.parse.urlencode(
        {
            "tex": urllib.parse.quote(text),
            "tok": token,
            "cuid": "gudu_tts_test_001",
            "ctp": 1,
            "lan": "zh",
            "spd": baidu_cfg.get("tts_spd", 4),
            "pit": baidu_cfg.get("tts_pit", 5),
            "vol": baidu_cfg.get("tts_vol", 7),
            "per": baidu_cfg.get("tts_per", 4),
            "aue": 6,
        }
    ).encode("utf-8")

    req = urllib.request.Request(
        "https://tsn.baidu.com/text2audio",
        data=body,
        headers={"Content-Type": "application/x-www-form-urlencoded"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=25) as resp:
        content_type = resp.headers.get("Content-Type", "")
        raw = resp.read()
        if "audio" not in content_type.lower():
            raise RuntimeError(f"百度 TTS 返回错误 ({content_type}): {raw.decode('utf-8', errors='replace')}")
        with open(out_path, "wb") as f:
            f.write(raw)


def main():
    secrets = load_secrets()
    reply_text = "小奥别着急，我们一起去前面果树下摘三个红苹果吧！"

    print("=== 1. 测试 DeepSeek API ===")
    try:
        reply_text = test_deepseek(secrets.get("deepseek", {}))
        print(f"[成功] 阿狸回复: {reply_text}")
    except Exception as e:
        print(f"[失败] DeepSeek 测试未通过: {e}")

    print("\n=== 2. 测试百度智能云 TTS API ===")
    baidu = secrets.get("baidu_cloud", {})
    api_key = baidu.get("api_key", "").strip()
    secret_key = baidu.get("secret_key", "").strip()
    if not api_key or "在这里填入" in api_key or not secret_key or "在这里填入" in secret_key:
        print("[跳过] 请先在 secrets.json 填入百度云 api_key 和 secret_key。")
        sys.exit(1)

    try:
        token = get_baidu_token(api_key, secret_key)
        out_path = os.path.join(ROOT_DIR, "TTS", "sample_ali.wav")
        synthesize_wav(token, reply_text, baidu, out_path)
        print(f"[成功] 百度 TTS 合成成功！已保存 WAV 音频至: {out_path} ({os.path.getsize(out_path)} bytes)")
        print("       现在可以运行 `python STT/test_baidu_stt.py` 完成 TTS→STT 闭环测试！")
    except Exception as e:
        print(f"[失败] 百度 TTS 测试未通过: {e}")
        sys.exit(1)


if __name__ == "__main__":
    main()
