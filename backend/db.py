import hashlib
import json
import sqlite3
from contextlib import contextmanager, closing
from datetime import datetime
from pathlib import Path

from fastapi import HTTPException
from .models import Archive, Profile, Task, Details

ROOT = Path(__file__).resolve().parents[1]


def now():
    return datetime.now().strftime("%Y-%m-%d %H:%M:%S")


@contextmanager
def transaction(folder, write=False):
    with closing(sqlite3.connect(folder / "gudu.db", check_same_thread=False)) as db:
        db.row_factory = sqlite3.Row
        db.execute("PRAGMA foreign_keys=ON")
        db.execute("PRAGMA busy_timeout=5000")
        db.execute("BEGIN IMMEDIATE" if write else "BEGIN")
        with db:
            yield db


def state(db, key):
    row = db.execute("SELECT value FROM app_state WHERE key=?", (key,)).fetchone()
    return row[0] if row else ""


def save(db, key, value):
    db.execute("INSERT OR REPLACE INTO app_state(key,value) VALUES (?,?)", (key, value))


def touch(db, uid):
    save(db, "sync_seq", int(state(db, "sync_seq")) + 1)
    db.execute("UPDATE users SET updated_at=? WHERE user_uid=?", (now(), uid))


def insert(db, table, fields, unique):
    # All identifiers originate from internal constants or validated model fields.
    return db.execute(
        f"INSERT INTO {table} ({','.join(fields)}) VALUES ({','.join('?' for _ in fields)}) "
        f"ON CONFLICT({unique}) DO NOTHING", tuple(fields.values())
    ).rowcount


def ensure(db, profile):
    fields = profile.model_dump(include=set(Profile.model_fields))
    return insert(db, "users", {k: v for k, v in fields.items() if v != ""}, "user_uid")


def record(db, event):
    uid = event.user_uid
    fields = event.model_dump(exclude=set(Details.model_fields))
    if isinstance(event, Task):
        table = "rehab_tasks"
        key = f"task|{uid}|{event.session_id}|{event.task_code}|{event.completed_at}|{event.duration_sec:.1f}"
    else:
        table = "dialogue_logs"
        key = f"dlg|{uid}|{event.session_id}|{event.source}|{event.speaker}|{event.created_at}|{event.content}"
    digest = hashlib.sha1(key.encode()).hexdigest()[:24]
    # Remember both identifiers so legacy snapshots can follow live requests.
    alias = "event:" + table + ":" + digest
    # Distinct live events may have the same second, speaker and content.
    # The digest is only a fallback when one side lacks a client id.
    prior = state(db, alias)
    if prior and (not event.client_event_id or prior in (uid, digest, event.client_event_id)):
        return 0
    fields["client_event_id"] = event.client_event_id or digest
    added = insert(db, table, fields, "client_event_id")
    if added:
        save(db, alias, fields["client_event_id"])
    elif db.execute(f"SELECT user_uid FROM {table} WHERE client_event_id=?",
                    (fields["client_event_id"],)).fetchone()[0] != uid:
        raise HTTPException(409, "事件编号已被其他档案使用")
    return added


def merge(db, archive):
    uid = archive.user.user_uid
    if state(db, "deleted:" + uid):
        raise HTTPException(409, "此档案已删除，请另建编号")
    created = ensure(db, archive.user)
    counts = []
    for events in (archive.rehab_tasks, archive.dialogue_logs):
        if any(e.user_uid != uid for e in events):
            raise HTTPException(400, "记录与档案编号不一致")
        counts.append(sum(record(db, e) for e in events))
    if created or any(counts):
        touch(db, uid)
    return dict(user_uid=uid, inserted_tasks=counts[0], inserted_dialogues=counts[1])


def init_db(folder):
    folder.mkdir(parents=True, exist_ok=True)
    with closing(sqlite3.connect(folder / "gudu.db")) as db:
        db.execute("PRAGMA journal_mode=WAL")
        db.executescript((ROOT / "database/schema.sql").read_text("utf-8-sig"))
    with transaction(folder, True) as db:
        if not state(db, "sync_seq"):
            save(db, "sync_seq", 1)
        index = folder / "profiles_index.json"
        data = json.loads(index.read_text("utf-8-sig")) if index.exists() else {}
        for item in data.get("profiles", []):
            profile = Profile.model_validate(item)
            if not state(db, "deleted:" + profile.user_uid) and ensure(db, profile):
                touch(db, profile.user_uid)
        for path in sorted((folder / "profiles").glob("rehab_archive_*.json")):
            archive = Archive.model_validate_json(path.read_text("utf-8-sig"))
            if not state(db, "deleted:" + archive.user.user_uid):
                merge(db, archive)
        users = [r[0] for r in db.execute("SELECT user_uid FROM users ORDER BY id")]
        if not users:
            ensure(db, Profile(user_uid="xiaoao_001"))
            users.append("xiaoao_001")
        if state(db, "active_user_uid") not in users:
            active = data.get("active_user_uid")
            save(db, "active_user_uid", active if active in users else users[0])
