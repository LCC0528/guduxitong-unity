import json
import os
import sqlite3
from contextlib import asynccontextmanager
from datetime import datetime
from typing import Annotated

from fastapi import FastAPI, Depends, HTTPException, Request
from fastapi.exceptions import RequestValidationError
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse
from fastapi.staticfiles import StaticFiles
from starlette.exceptions import HTTPException as StarletteError

from . import db as store, models as m


@asynccontextmanager
async def lifespan(app):
    store.init_db(app.state.folder)
    yield


app = FastAPI(lifespan=lifespan)
app.state.folder = store.ROOT / "database"
app.add_middleware(CORSMiddleware, allow_origin_regex=r"https?://(localhost|127\.0\.0\.1)(:\d+)?",
                   allow_methods=["GET", "POST", "PUT", "DELETE"], allow_headers=["Content-Type"])


@app.exception_handler(StarletteError)
@app.exception_handler(RequestValidationError)
@app.exception_handler(sqlite3.Error)
@app.exception_handler(OSError)
async def error(request, exc):
    code = 400 if isinstance(exc, RequestValidationError) else getattr(exc, "status_code", 500)
    reason = getattr(exc, "detail", "请求参数错误" if code == 400 else "本地存储失败")
    return JSONResponse({"ok": False, "error": reason}, status_code=code)


def connection(request: Request):
    with store.transaction(app.state.folder, request.method != "GET") as db:
        yield db


DB = Annotated[sqlite3.Connection, Depends(connection, scope="function")]
BASE = "/api/profiles/{uid}"


def reply(db, **data):
    return dict(ok=True, sync_seq=int(store.state(db, "sync_seq")),
                active_user_uid=store.state(db, "active_user_uid"), **data)


def profile(db, uid):
    row = db.execute("SELECT * FROM users WHERE user_uid=?", (uid,)).fetchone()
    if not row:
        raise HTTPException(404, "档案不存在")
    return m.Profile.model_validate(dict(row)).model_dump()


def stats(db, uid):
    row = db.execute("""
        SELECT (SELECT count(*) FROM rehab_tasks WHERE user_uid=:u) unity_task_count,
        (SELECT count(*) FROM dialogue_logs WHERE user_uid=:u AND source='unity') unity_dialogue_count,
        (SELECT count(*) FROM dialogue_logs WHERE user_uid=:u AND source='web') web_chat_count,
        (SELECT count(*) FROM psych_assessments WHERE user_uid=:u) assessment_count,
        coalesce((SELECT version FROM prescriptions WHERE user_uid=:u),0) prescription_version,
        coalesce((SELECT updated_at FROM prescriptions WHERE user_uid=:u),'') prescription_updated_at
    """, {"u": uid}).fetchone()
    return dict(row)


# File pages only discover the local site. Never expose children's records to opaque origins.
@app.get("/api/discover")
def discover():
    return JSONResponse({"ok": True, "service": "gudu-rehab-sqlite-backend"},
                        headers={"Access-Control-Allow-Origin": "null"})


@app.get("/api/health")
def health(db: DB):
    return reply(db, service="gudu-rehab-sqlite-backend", version="1.0.0", db_path="database/gudu.db",
                 profile_count=db.execute("SELECT count(*) FROM users").fetchone()[0])


@app.get("/api/sync/status")
def status(db: DB, user_uid: str = ""):
    uid = user_uid or store.state(db, "active_user_uid")
    return reply(db, user_uid=uid, user_updated_at=profile(db, uid)["updated_at"], **stats(db, uid))


@app.get("/api/profiles")
def profiles(db: DB):
    return reply(db, profiles=[profile(db, uid) | stats(db, uid)
                               for uid, in db.execute("SELECT user_uid FROM users ORDER BY id")])


def edit(db, uid, body):
    fields = body.model_dump(include=set(m.Details.model_fields), exclude_unset=True)
    if fields:
        assignments = ",".join(f"{key}=?" for key in fields)
        db.execute(f"UPDATE users SET {assignments} WHERE user_uid=?", (*fields.values(), uid))
    store.touch(db, uid)
    return reply(db, profile=profile(db, uid))


@app.post("/api/profiles")
def create(body: m.Create, db: DB):
    seq = db.execute("SELECT coalesce(max(id),0)+1 FROM users").fetchone()[0]
    uid = body.user_uid or f"child_{seq:03d}_{datetime.now():%H%M%S}"
    if store.state(db, "deleted:" + uid):
        raise HTTPException(409, "档案编号已删除，请换用新编号")
    if not store.ensure(db, body.model_copy(update={"user_uid": uid})) and not body.upsert:
        raise HTTPException(409, "档案已存在")
    if body.set_active:
        store.save(db, "active_user_uid", uid)
    return edit(db, uid, body)


@app.put(BASE)
def update(uid: str, body: m.Details, db: DB):
    return edit(db, uid, body)


@app.post("/api/profiles/active")
def activate(body: m.Active, db: DB):
    profile(db, body.user_uid)
    store.save(db, "active_user_uid", body.user_uid)
    store.touch(db, body.user_uid)
    return reply(db)


@app.delete(BASE)
def remove(uid: str, db: DB):
    profile(db, uid)
    other = db.execute("SELECT user_uid FROM users WHERE user_uid<>? ORDER BY id", (uid,)).fetchone()
    if not other:
        raise HTTPException(400, "请保留至少一份档案")
    db.execute("DELETE FROM users WHERE user_uid=?", (uid,))
    store.save(db, "deleted:" + uid, 1)
    if store.state(db, "active_user_uid") == uid:
        store.save(db, "active_user_uid", other[0])
    store.touch(db, store.state(db, "active_user_uid"))
    return reply(db)


def log(db, event):
    if store.state(db, "deleted:" + event.user_uid):
        raise HTTPException(409, "档案已删除")
    created = store.ensure(db, event)
    added = store.record(db, event)
    if created or added:
        store.touch(db, event.user_uid)
    return reply(db, inserted=bool(added))


@app.post("/api/tasks")
def task(body: m.Task, db: DB):
    return log(db, body)


@app.post("/api/dialogues")
def dialogue(body: m.Dialogue, db: DB):
    return log(db, body)


@app.post("/api/archive/import")
def upload(body: m.Archive, db: DB):
    return reply(db, **store.merge(db, body))


def rows(db, uid, table, condition=""):
    query = f"SELECT * FROM {table} WHERE user_uid=? {condition} ORDER BY id"
    return [dict(row) for row in db.execute(query, (uid,))]


@app.get(BASE + "/archive")
def archive(uid: str, db: DB):
    return reply(db, schema_version="1.0", user=profile(db, uid),
                 rehab_tasks=rows(db, uid, "rehab_tasks"),
                 dialogue_logs=rows(db, uid, "dialogue_logs", "AND source='unity'"))


@app.delete(BASE + "/archive")
def clear_farm(uid: str, db: DB):
    profile(db, uid)
    db.execute("DELETE FROM rehab_tasks WHERE user_uid=?", (uid,))
    db.execute("DELETE FROM dialogue_logs WHERE user_uid=? AND source='unity'", (uid,))
    store.touch(db, uid)
    return reply(db)


@app.delete(BASE + "/web-chat")
def clear_chat(uid: str, db: DB):
    profile(db, uid)
    db.execute("DELETE FROM dialogue_logs WHERE user_uid=? AND source='web'", (uid,))
    store.touch(db, uid)
    return reply(db)


@app.post(BASE + "/assessments")
def assess(uid: str, body: m.Assessment | m.Batch | list[m.Assessment], db: DB):
    profile(db, uid)
    if isinstance(body, m.Batch) and body.replace:
        db.execute("DELETE FROM psych_assessments WHERE user_uid=?", (uid,))
    reports = body.bulk if isinstance(body, m.Batch) else body
    for report in [reports] if isinstance(reports, m.Assessment) else reports:
        data = report.model_dump()
        data.update({k+"_score": v for k, v in data.pop("scores").items()})
        data.update(user_uid=uid, eval_uid=data.pop("id"), keywords_json=json.dumps(data.pop("keywords")))
        if not store.insert(db, "psych_assessments", data, "eval_uid"):
            raise HTTPException(409, "评估编号已存在")
    store.touch(db, uid)
    return reply(db)


@app.delete(BASE + "/assessments")
@app.delete(BASE + "/assessments/{eval_uid}")
def clear_reports(uid: str, db: DB, eval_uid: str = ""):
    profile(db, uid)
    db.execute("DELETE FROM psych_assessments WHERE user_uid=? AND (?='' OR eval_uid=?)",
               (uid, eval_uid, eval_uid))
    store.touch(db, uid)
    return reply(db)


def config(body):
    data = body.model_dump()
    tasks = body.farm_settings.enabled_tasks
    if len(set(tasks)) != len(tasks) or set(tasks) - set(m.TASKS):
        raise HTTPException(400, "任务编号重复或未知")
    data["farm_settings"]["total_enabled_count"] = len(tasks)
    return data


@app.get(BASE + "/prescription")
def prescription(uid: str, db: DB):
    child = profile(db, uid)
    row = db.execute("SELECT * FROM prescriptions WHERE user_uid=?", (uid,)).fetchone()
    data = json.loads(row["config_json"]) if row else config(
        m.Prescription(child_profile=child, farm_settings=m.Settings()))
    return reply(db, has_prescription=bool(row), version=row["version"] if row else 0, prescription=data)


@app.put(BASE + "/prescription")
def prescribe(uid: str, body: m.Prescription, db: DB):
    if body.child_profile.user_uid != uid:
        raise HTTPException(400, "处方与档案编号不一致")
    profile(db, uid)
    child = body.child_profile
    edit(db, uid, m.Details(nickname=child.nickname, age=child.age, companion_name=child.companion_name))
    body.updated_at = store.now()
    payload = json.dumps(config(body), ensure_ascii=False, indent=2)
    db.execute("""INSERT INTO prescriptions(user_uid,config_json,updated_at) VALUES (?,?,?)
                  ON CONFLICT(user_uid) DO UPDATE SET version=version+1,
                  config_json=excluded.config_json,updated_at=excluded.updated_at""",
               (uid, payload, body.updated_at))
    folder = app.state.folder
    (folder / "profiles").mkdir(exist_ok=True)
    for path in (folder / "profiles" / f"farm_config_{uid}.json", folder / "farm_config.json"):
        temp = path.with_suffix(".json.tmp")
        temp.write_text(payload, encoding="utf-8")
        temp.replace(path)
    return prescription(uid, db)


@app.get(BASE + "/web-state")
def web_state(uid: str, db: DB):
    farm = archive(uid, db)
    chats = rows(db, uid, "dialogue_logs", "AND source='web'")
    for chat in chats:
        chat["time"] = chat["created_at"][11:16]
    reports = rows(db, uid, "psych_assessments")
    for report in reports:
        report["id"] = report.pop("eval_uid")
        report["keywords"] = json.loads(report.pop("keywords_json"))
        report["scores"] = {k: report.pop(k+"_score") for k in m.Scores.model_fields}
        report["is_demo"] = bool(report["is_demo"])
    rx = prescription(uid, db)
    return reply(db, profile=farm["user"], archive=farm, web_chat_messages=chats, assessments=reports,
                 prescription=rx["prescription"], prescription_version=rx["version"])


app.mount("/", StaticFiles(directory=store.ROOT / "docs", html=True))

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host=os.getenv("GUDU_HOST", "127.0.0.1"), port=int(os.getenv("GUDU_PORT", "8765")))
