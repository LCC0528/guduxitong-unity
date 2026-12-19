"""
百度智能云 语音识别 (STT) 独立验证脚本（仅用 Python 标准库，无需 pip 安装）
用法：在根目录 secrets.json 填入密钥后运行：
    python STT/test_baidu_stt.py [可选: test.wav 路径]
不传 wav 文件时，将先测试百度 Token 鉴权，并自动用 TTS 目录的测试音频或生成静音样本测试接口连通性。
"""

import base64
import json
import os
import sys
import urllib.parse
import urllib.request
import wave


ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SECRETS_PATH = os.path.join(ROOT_DIR, "secrets.json")


def load_secrets():
    if not os.path.exists(SECRETS_PATH):
        raise FileNotFoundError(f"未找到密钥文件: {SECRETS_PATH}")
    with open(SECRETS_PATH, "r", encoding="utf-8") as f:
        return json.load(f)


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


def create_silent_wav(path: str, duration_sec: float = 1.0, rate: int = 16000):
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(rate)
        wf.writeframes(b"\x00\x00" * int(rate * duration_sec))


def recognize_wav(token: str, wav_path: str, dev_pid: int = 1537) -> dict:
    with open(wav_path, "rb") as f:
        audio_bytes = f.read()

    payload = json.dumps(
        {
            "format": "wav",
            "rate": 16000,
            "channel": 1,
            "cuid": "gudu_stt_test_001",
            "token": token,
            "dev_pid": dev_pid,
            "speech": base64.b64encode(audio_bytes).decode("ascii"),
            "len": len(audio_bytes),
        }
    ).encode("utf-8")

    req = urllib.request.Request(
        "https://vop.baidu.com/server_api",
        data=payload,
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=20) as resp:
        return json.loads(resp.read().decode("utf-8"))


def main():
    secrets = load_secrets()
    baidu = secrets.get("baidu_cloud", {})
    api_key = baidu.get("api_key", "").strip()
    secret_key = baidu.get("secret_key", "").strip()
    dev_pid = int(baidu.get("dev_pid", 1537))

    if not api_key or "在这里填入" in api_key or not secret_key or "在这里填入" in secret_key:
        print("[提示] 请先在根目录 secrets.json 中填入真实的百度智能云 api_key 和 secret_key。")
        sys.exit(1)

    print("1. 正在验证百度智能云 OAuth Token...")
    token = get_baidu_token(api_key, secret_key)
    print(f"   [成功] Token 获取成功（前缀: {token[:12]}...）")

    if len(sys.argv) > 1 and os.path.exists(sys.argv[1]):
        wav_path = sys.argv[1]
        print(f"2. 使用指定音频进行语音识别: {wav_path}")
    else:
        tts_wav = os.path.join(ROOT_DIR, "TTS", "sample_ali.wav")
        if os.path.exists(tts_wav):
            wav_path = tts_wav
            print(f"2. 检测到 TTS 生成的样本音频，直接用于闭环识别测试: {wav_path}")
        else:
            wav_path = os.path.join(ROOT_DIR, "STT", "_connectivity_test.wav")
            create_silent_wav(wav_path)
            print("2. 未传入音频文件，使用 1 秒静音 WAV 验证 STT 接口权限与连通性...")

    result = recognize_wav(token, wav_path, dev_pid)
    print("3. 百度 STT 返回结果:", json.dumps(result, ensure_ascii=False))
    err_no = result.get("err_no")
    if err_no == 0:
        print("   [成功] 语音识别接口畅通！识别内容:", result.get("result"))
    elif err_no in (3301, 3307):
        print("   [连通正常] 静音样本无语音内容（预期内），说明百度 STT 鉴权与配额已正常开通！")
    else:
        print("   [注意] 请检查百度智能云控制台是否已开通/领取「短语音识别-普通话」额度。")


if __name__ == "__main__":
    main()
