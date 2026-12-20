from typing import Annotated, Literal
from pydantic import BaseModel, Field

Uid = Annotated[str, Field(pattern=r"^[A-Za-z0-9_-]{1,80}$")]
Score = Annotated[int, Field(ge=0, le=100)]
TASKS = "greet_ali sow_flower_field water_bloom_field pick_apples deliver_basket spin_windmill sort_produce".split()


class Details(BaseModel):
    nickname: str = Field(default="小奥", min_length=1)
    age: int = Field(default=7, ge=0, le=120)
    companion_name: str = "阿狸"
    chat_mode: str = "auto"


class Profile(Details):
    user_uid: Uid
    created_at: str = ""
    updated_at: str = ""


class Create(Details):
    user_uid: Uid | Literal[""] = ""
    set_active: bool = False
    upsert: bool = False


class Active(BaseModel):
    user_uid: Uid


class Event(Details):
    user_uid: Uid
    client_event_id: str = ""
    session_id: str = ""


class Task(Event):
    task_code: str
    task_name: str
    status: str = "completed"
    help_count: int = 0
    interaction_count: int = 0
    mistake_count: int = 0
    self_correction_count: int = 0
    duration_sec: float = Field(default=0, ge=0, allow_inf_nan=False)
    completed_at: str


class Dialogue(Event):
    source: Literal["unity", "web"] = "unity"
    input_mode: str = "voice"
    role: str = ""
    speaker: str
    content: str
    task_context: str = ""
    tag: str = ""
    created_at: str


class Archive(BaseModel):
    user: Profile
    rehab_tasks: list[Task] = []
    dialogue_logs: list[Dialogue] = []


class Scores(BaseModel):
    joy: Score
    calm: Score
    social: Score
    clarity: Score
    safety: Score


class Assessment(BaseModel):
    id: str = Field(min_length=1)
    label: str = ""
    mood_label: str
    emotion_state: str = "calm"
    scores: Scores
    keywords: list[str] = []
    summary: str = ""
    child_suggestion: str = ""
    caregiver_advice: str = ""
    source_badge: str = ""
    is_demo: bool = False
    created_at: str


class Batch(BaseModel):
    replace: bool = False
    bulk: list[Assessment]


class Settings(BaseModel):
    target_apple_count: int = Field(default=3, ge=1)
    enabled_tasks: list[str] = Field(default=TASKS, min_length=1)


class Guidance(BaseModel):
    style: str = "gentle_step"
    style_label: str = "超温柔分步拆解"
    speech_pace: str = "slow"
    hint_mode: str = "proactive"
    caregiver_note: str = ""
    prompt_addon: str = ""


class Prescription(BaseModel):
    schema_version: str = "1.0"
    generated_by: str = "gudu_web_caregiver_studio"
    updated_at: str = ""
    child_profile: Profile
    farm_settings: Settings
    ai_guidance: Guidance = Guidance()
