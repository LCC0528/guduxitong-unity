import json
import shutil
import tempfile
import unittest
from pathlib import Path

from fastapi.testclient import TestClient
from .server import app, store


class BackendTest(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.addCleanup(setattr, app.state, "folder", app.state.folder)
        self.folder = app.state.folder = Path(temp.name)

    def test_migration(self):
        src = store.ROOT / "database"
        shutil.copy(src / "profiles_index.json", self.folder)
        dest = self.folder / "profiles"
        dest.mkdir()
        for file in (src / "profiles").glob("rehab_archive_*.json"):
            shutil.copy(file, dest)
        with TestClient(app) as c:
            initial = c.get("/api/profiles").json()
            self.assertGreaterEqual(len(initial["profiles"]), 2)
            for item in initial["profiles"]:
                uid = item["user_uid"]
                file = dest / f"rehab_archive_{uid}.json"
                if file.exists():
                    data = json.loads(file.read_text("utf-8-sig"))
                    self.assertEqual(item["unity_task_count"], len(data["rehab_tasks"]))
                    self.assertEqual(item["unity_dialogue_count"], len(data["dialogue_logs"]))
            for _ in range(10):
                store.init_db(self.folder)
            self.assertEqual(c.get("/api/profiles").json(), initial)
            base = "/api/profiles/" + initial["active_user_uid"]
            self.assertTrue(c.delete(base+"/archive").json()["ok"])
            store.init_db(self.folder)
            self.assertFalse(c.get(base+"/archive").json()["rehab_tasks"])

    def test_workflow(self):
        with TestClient(app) as c:
            for path in ("/", "/docs", "/openapi.json"):
                self.assertEqual(c.get(path).status_code, 200)
            self.assertEqual(c.get("/secrets.json").status_code, 404)
            self.assertEqual(c.get("/api/health").json()["profile_count"], 1)
            root = "/api/profiles"
            self.assertEqual(c.delete(root+"/xiaoao_001").status_code, 400)
            uid = c.post(root, json={"nickname":"测试"}).json()["profile"]["user_uid"]
            base = root+"/"+uid
            user = {"user_uid":uid}
            self.assertEqual(c.post(root+"/active", json=user).json()["active_user_uid"], uid)
            self.assertEqual(c.put(base, json={"age":8}).json()["profile"]["age"], 8)
            task = dict(user, task_code="sort_produce", task_name="分类", mistake_count=1,
                        completed_at=store.now(), client_event_id="test")
            self.assertTrue(c.post("/api/tasks", json=task).json()["inserted"])
            self.assertFalse(c.post("/api/tasks", json=task).json()["inserted"])
            task.pop("client_event_id")
            archive = dict(user=user, rehab_tasks=[task])
            self.assertEqual(c.post("/api/archive/import", json=archive).json()["inserted_tasks"], 0)
            task["user_uid"] = "other"
            self.assertEqual(c.post("/api/archive/import", json=archive).status_code, 400)
            task["user_uid"] = uid
            for source in ("unity", "web"):
                msg = dict(user, source=source, speaker="测试", content="你好", created_at=store.now())
                self.assertTrue(c.post("/api/dialogues", json=msg).json()["inserted"])
            reports = base+"/assessments"
            report = dict(id="a", mood_label="测试", created_at=store.now(),
                          scores=dict(joy=80, calm=90, social=70, clarity=60, safety=80))
            self.assertTrue(c.post(reports, json=report).json()["ok"])
            self.assertTrue(c.post(reports, json={"bulk":[dict(report,id="b")]}).json()["ok"])
            state = c.get(base+"/web-state").json()
            self.assertEqual(len(state["archive"]["dialogue_logs"]), 1)
            self.assertEqual(len(state["web_chat_messages"]), 1)
            self.assertEqual(state["assessments"][0]["scores"], report["scores"])
            rx = base+"/prescription"
            default = c.get(rx).json()
            self.assertEqual(default["prescription"]["farm_settings"]["total_enabled_count"], 7)
            for i in (1, 2):
                result = c.put(rx, json=default["prescription"]).json()
                self.assertEqual(result["version"], i)
            for file in ("farm_config.json", f"profiles/farm_config_{uid}.json"):
                self.assertEqual(json.loads((self.folder/file).read_text("utf8")), result["prescription"])
            replacement = {"bulk": [report, dict(report, id="b")], "replace": True}
            self.assertTrue(c.post(reports, json=replacement).json()["ok"])
            self.assertTrue(c.delete(reports+"/a").json()["ok"])
            self.assertEqual(c.get("/api/sync/status").json()["assessment_count"], 1)
            self.assertTrue(c.delete(base+"/archive").json()["ok"])
            self.assertFalse(c.post("/api/tasks", json=dict(task, client_event_id="test")).json()["inserted"])
            self.assertEqual(c.get("/api/sync/status").json()["web_chat_count"], 1)
            for path in (reports, base+"/web-chat", base):
                self.assertTrue(c.delete(path).json()["ok"])
            self.assertEqual(c.get(base+"/archive").status_code, 404)
            self.assertEqual(c.post("/api/tasks", json=task).status_code, 409)
            self.assertEqual(c.post("/api/archive/import", json=archive).status_code, 409)
            self.assertEqual(c.get("/api/health").json()["active_user_uid"], "xiaoao_001")


if __name__ == "__main__":
    unittest.main()
