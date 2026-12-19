PRAGMA foreign_keys = ON;

-- ============================================================================
-- TOP Workspace (SQLite версия) — полная схема с M:N связями
-- Учебная практика ПМ.01 | Модули: Echo, India, Alfa, Foxtrot, Delta, Hotel
-- ============================================================================

-- 1. МОДУЛЬ ECHO: роли, пользователи, команды, проекты
CREATE TABLE roles (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    code        TEXT NOT NULL UNIQUE,
    name        TEXT NOT NULL,
    description TEXT
);

CREATE TABLE users (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    login         TEXT NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    full_name     TEXT NOT NULL,
    display_name  TEXT NOT NULL,
    email         TEXT UNIQUE,
    phone         TEXT,
    position      TEXT,
    department    TEXT,
    photo_url     TEXT,
    status        TEXT NOT NULL DEFAULT 'active' CHECK (status IN ('active', 'blocked')),
    created_at    TEXT NOT NULL DEFAULT (datetime('now')),
    updated_at    TEXT NOT NULL DEFAULT (datetime('now'))
);

-- M:N связующая таблица: users <-> roles
CREATE TABLE user_roles (
    user_id     INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    role_id     INTEGER NOT NULL REFERENCES roles(id) ON DELETE CASCADE,
    assigned_at TEXT NOT NULL DEFAULT (datetime('now')),
    PRIMARY KEY (user_id, role_id)
);

CREATE TABLE teams (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT NOT NULL UNIQUE,
    description TEXT,
    leader_id   INTEGER REFERENCES users(id) ON DELETE SET NULL,
    created_at  TEXT NOT NULL DEFAULT (datetime('now'))
);

-- M:N связующая таблица: teams <-> users
CREATE TABLE team_members (
    team_id   INTEGER NOT NULL REFERENCES teams(id) ON DELETE CASCADE,
    user_id   INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    team_role TEXT NOT NULL DEFAULT 'member',
    joined_at TEXT NOT NULL DEFAULT (datetime('now')),
    PRIMARY KEY (team_id, user_id)
);

CREATE TABLE projects (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    name          TEXT NOT NULL,
    description   TEXT,
    owner_team_id INTEGER REFERENCES teams(id) ON DELETE SET NULL,
    created_by    INTEGER REFERENCES users(id) ON DELETE SET NULL,
    status        TEXT NOT NULL DEFAULT 'active' CHECK (status IN ('active', 'paused', 'archived')),
    created_at    TEXT NOT NULL DEFAULT (datetime('now'))
);

-- M:N связующая таблица: projects <-> teams (несколько команд могут участвовать в одном проекте)
CREATE TABLE project_teams (
    project_id  INTEGER NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    team_id     INTEGER NOT NULL REFERENCES teams(id) ON DELETE CASCADE,
    access_role TEXT NOT NULL DEFAULT 'contributor' CHECK (access_role IN ('owner', 'contributor', 'observer')),
    assigned_at TEXT NOT NULL DEFAULT (datetime('now')),
    PRIMARY KEY (project_id, team_id)
);

-- 2. МОДУЛЬ INDIA: личные и групповые чаты
CREATE TABLE chats (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    chat_type  TEXT NOT NULL CHECK (chat_type IN ('direct', 'team', 'corporate')),
    title      TEXT,
    team_id    INTEGER REFERENCES teams(id) ON DELETE SET NULL,
    created_by INTEGER REFERENCES users(id) ON DELETE SET NULL,
    created_at TEXT NOT NULL DEFAULT (datetime('now'))
);

-- M:N связующая таблица: chats <-> users
CREATE TABLE chat_members (
    chat_id   INTEGER NOT NULL REFERENCES chats(id) ON DELETE CASCADE,
    user_id   INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    is_admin  INTEGER NOT NULL DEFAULT 0 CHECK (is_admin IN (0, 1)),
    joined_at TEXT NOT NULL DEFAULT (datetime('now')),
    PRIMARY KEY (chat_id, user_id)
);

CREATE TABLE messages (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    chat_id    INTEGER NOT NULL REFERENCES chats(id) ON DELETE CASCADE,
    author_id  INTEGER NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    body       TEXT NOT NULL,
    sent_at    TEXT NOT NULL DEFAULT (datetime('now')),
    edited_at  TEXT,
    is_deleted INTEGER NOT NULL DEFAULT 0 CHECK (is_deleted IN (0, 1))
);

-- M:N связующая таблица: messages <-> users (статус прочтения каждым участником)
CREATE TABLE message_read_status (
    message_id INTEGER NOT NULL REFERENCES messages(id) ON DELETE CASCADE,
    user_id    INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    is_read    INTEGER NOT NULL DEFAULT 0 CHECK (is_read IN (0, 1)),
    read_at    TEXT,
    PRIMARY KEY (message_id, user_id)
);

-- 3. МОДУЛИ ALFA и FOXTROT: Kanban-доски, статусы, задачи, доли, теги, комментарии, история
CREATE TABLE task_statuses (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    code       TEXT NOT NULL UNIQUE,
    name       TEXT NOT NULL,
    sort_order INTEGER NOT NULL DEFAULT 0,
    is_done    INTEGER NOT NULL DEFAULT 0 CHECK (is_done IN (0, 1))
);

CREATE TABLE boards (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    project_id INTEGER NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    name       TEXT NOT NULL,
    board_type TEXT NOT NULL DEFAULT 'kanban' CHECK (board_type IN ('kanban', 'scrum')),
    created_at TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE board_columns (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    board_id   INTEGER NOT NULL REFERENCES boards(id) ON DELETE CASCADE,
    status_id  INTEGER NOT NULL REFERENCES task_statuses(id) ON DELETE RESTRICT,
    name       TEXT NOT NULL,
    sort_order INTEGER NOT NULL DEFAULT 0,
    wip_limit  INTEGER CHECK (wip_limit IS NULL OR wip_limit > 0)
);

CREATE TABLE tasks (
    id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    project_id          INTEGER NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    board_column_id     INTEGER REFERENCES board_columns(id) ON DELETE SET NULL,
    status_id           INTEGER NOT NULL REFERENCES task_statuses(id) ON DELETE RESTRICT,
    title               TEXT NOT NULL,
    description         TEXT,
    reporter_id         INTEGER NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    primary_assignee_id INTEGER REFERENCES users(id) ON DELETE SET NULL,
    priority            TEXT NOT NULL DEFAULT 'medium' CHECK (priority IN ('low', 'medium', 'high', 'critical')),
    due_date            TEXT,
    created_at          TEXT NOT NULL DEFAULT (datetime('now')),
    updated_at          TEXT NOT NULL DEFAULT (datetime('now'))
);

-- M:N связующая таблица: tasks <-> users (основной исполнитель, соисполнители, наблюдатели и % вклада)
CREATE TABLE task_participants (
    task_id          INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    user_id          INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    participant_role TEXT NOT NULL CHECK (participant_role IN ('primary', 'co_executor', 'watcher')),
    contribution_pct REAL CHECK (contribution_pct IS NULL OR (contribution_pct >= 0 AND contribution_pct <= 100)),
    PRIMARY KEY (task_id, user_id, participant_role)
);

-- Гарантия: не более одного основного исполнителя (primary) на задачу
CREATE UNIQUE INDEX ux_task_single_primary
ON task_participants(task_id)
WHERE participant_role = 'primary';

-- Справочник тегов для фильтрации и поиска задач
CREATE TABLE tags (
    id        INTEGER PRIMARY KEY AUTOINCREMENT,
    name      TEXT NOT NULL UNIQUE,
    color_hex TEXT NOT NULL DEFAULT '#64748B'
);

-- M:N связующая таблица: tasks <-> tags
CREATE TABLE task_tags (
    task_id INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    tag_id  INTEGER NOT NULL REFERENCES tags(id) ON DELETE CASCADE,
    PRIMARY KEY (task_id, tag_id)
);

CREATE TABLE task_comments (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    task_id    INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    author_id  INTEGER NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    body       TEXT NOT NULL,
    created_at TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE task_history (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    task_id    INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    changed_by INTEGER REFERENCES users(id) ON DELETE SET NULL,
    field_name TEXT NOT NULL,
    old_value  TEXT,
    new_value  TEXT,
    changed_at TEXT NOT NULL DEFAULT (datetime('now'))
);

-- 4. МОДУЛЬ DELTA: Scrum-проект, Product Backlog, спринты, Sprint Backlog
CREATE TABLE scrum_projects (
    project_id         INTEGER PRIMARY KEY REFERENCES projects(id) ON DELETE CASCADE,
    sprint_length_days INTEGER NOT NULL DEFAULT 14 CHECK (sprint_length_days > 0),
    methodology_note   TEXT,
    created_at         TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE product_backlog_items (
    id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    scrum_project_id    INTEGER NOT NULL REFERENCES scrum_projects(project_id) ON DELETE CASCADE,
    title               TEXT NOT NULL,
    user_story          TEXT,
    priority            TEXT NOT NULL DEFAULT 'medium' CHECK (priority IN ('low', 'medium', 'high', 'critical')),
    story_points        INTEGER NOT NULL DEFAULT 0 CHECK (story_points >= 0),
    acceptance_criteria TEXT,
    status_id           INTEGER NOT NULL REFERENCES task_statuses(id) ON DELETE RESTRICT,
    rank_order          INTEGER NOT NULL DEFAULT 0,
    created_at          TEXT NOT NULL DEFAULT (datetime('now')),
    updated_at          TEXT NOT NULL DEFAULT (datetime('now'))
);

-- M:N связующая таблица: product_backlog_items <-> tasks
-- (один элемент бэклога можно разбить на несколько задач, и задача может покрывать несколько историй)
CREATE TABLE backlog_item_tasks (
    backlog_item_id INTEGER NOT NULL REFERENCES product_backlog_items(id) ON DELETE CASCADE,
    task_id         INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    linked_at       TEXT NOT NULL DEFAULT (datetime('now')),
    PRIMARY KEY (backlog_item_id, task_id)
);

CREATE TABLE sprints (
    id               INTEGER PRIMARY KEY AUTOINCREMENT,
    scrum_project_id INTEGER NOT NULL REFERENCES scrum_projects(project_id) ON DELETE CASCADE,
    name             TEXT NOT NULL,
    goal             TEXT,
    start_date       TEXT NOT NULL,
    end_date         TEXT NOT NULL,
    state            TEXT NOT NULL DEFAULT 'planned' CHECK (state IN ('planned', 'active', 'completed', 'cancelled')),
    created_at       TEXT NOT NULL DEFAULT (datetime('now')),
    CHECK (end_date >= start_date)
);

-- M:N связующая таблица: sprints <-> product_backlog_items
CREATE TABLE sprint_backlog_items (
    id                          INTEGER PRIMARY KEY AUTOINCREMENT,
    sprint_id                   INTEGER NOT NULL REFERENCES sprints(id) ON DELETE CASCADE,
    backlog_item_id             INTEGER NOT NULL REFERENCES product_backlog_items(id) ON DELETE CASCADE,
    status_id                   INTEGER NOT NULL REFERENCES task_statuses(id) ON DELETE RESTRICT,
    is_active_assignment        INTEGER NOT NULL DEFAULT 1 CHECK (is_active_assignment IN (0, 1)),
    added_at                    TEXT NOT NULL DEFAULT (datetime('now')),
    removed_at                  TEXT,
    carried_over_from_sprint_id INTEGER REFERENCES sprints(id) ON DELETE SET NULL,
    carried_over_to_sprint_id   INTEGER REFERENCES sprints(id) ON DELETE SET NULL,
    UNIQUE (sprint_id, backlog_item_id)
);

-- 5. МОДУЛЬ HOTEL: выполнение спринта, Burndown, снимки результатов, история статусов
CREATE TABLE sprint_burndown_log (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    sprint_id    INTEGER NOT NULL REFERENCES sprints(id) ON DELETE CASCADE,
    log_date     TEXT NOT NULL,
    planned_sp   INTEGER NOT NULL CHECK (planned_sp >= 0),
    completed_sp INTEGER NOT NULL CHECK (completed_sp >= 0),
    remaining_sp INTEGER NOT NULL CHECK (remaining_sp >= 0),
    UNIQUE (sprint_id, log_date)
);

CREATE TABLE sprint_snapshots (
    id                     INTEGER PRIMARY KEY AUTOINCREMENT,
    sprint_id              INTEGER NOT NULL UNIQUE REFERENCES sprints(id) ON DELETE CASCADE,
    snapshot_at            TEXT NOT NULL DEFAULT (datetime('now')),
    planned_sp             INTEGER NOT NULL DEFAULT 0,
    completed_sp           INTEGER NOT NULL DEFAULT 0,
    incomplete_items_count INTEGER NOT NULL DEFAULT 0,
    velocity_note          TEXT
);

CREATE TABLE sprint_item_status_history (
    id                     INTEGER PRIMARY KEY AUTOINCREMENT,
    sprint_backlog_item_id INTEGER NOT NULL REFERENCES sprint_backlog_items(id) ON DELETE CASCADE,
    old_status_id          INTEGER REFERENCES task_statuses(id) ON DELETE SET NULL,
    new_status_id          INTEGER NOT NULL REFERENCES task_statuses(id) ON DELETE RESTRICT,
    changed_by             INTEGER REFERENCES users(id) ON DELETE SET NULL,
    comment                TEXT,
    changed_at             TEXT NOT NULL DEFAULT (datetime('now'))
);

-- ============================================================================
-- ТРИГГЕР ОГРАНИЧЕНИЯ: элемент бэклога не может одновременно быть в нескольких активных спринтах
-- ============================================================================
CREATE TRIGGER trg_prevent_multi_active_sprint_insert
BEFORE INSERT ON sprint_backlog_items
WHEN NEW.is_active_assignment = 1
 AND (SELECT state FROM sprints WHERE id = NEW.sprint_id) = 'active'
 AND EXISTS (
     SELECT 1
     FROM sprint_backlog_items sbi
     JOIN sprints s ON s.id = sbi.sprint_id
     WHERE sbi.backlog_item_id = NEW.backlog_item_id
       AND sbi.is_active_assignment = 1
       AND s.state = 'active'
 )
BEGIN
    SELECT RAISE(ABORT, 'Элемент бэклога уже включен в другой активный спринт');
END;

-- ============================================================================
-- ПРОВЕРОЧНЫЕ ПРЕДСТАВЛЕНИЯ (VIEWS)
-- ============================================================================
CREATE VIEW v_task_contribution_check AS
SELECT
    t.id AS task_id,
    t.title,
    ROUND(COALESCE(SUM(CASE WHEN tp.participant_role IN ('primary', 'co_executor') THEN tp.contribution_pct ELSE 0 END), 0), 2) AS total_pct,
    CASE
        WHEN ABS(COALESCE(SUM(CASE WHEN tp.participant_role IN ('primary', 'co_executor') THEN tp.contribution_pct ELSE 0 END), 0) - 100.0) < 0.01
        THEN 'OK'
        ELSE 'INVALID'
    END AS check_status
FROM tasks t
LEFT JOIN task_participants tp ON tp.task_id = t.id
GROUP BY t.id, t.title;

CREATE VIEW v_sprint_summary AS
SELECT
    s.id AS sprint_id,
    s.name AS sprint_name,
    s.state,
    s.start_date,
    s.end_date,
    COUNT(sbi.id) AS total_items,
    COALESCE(SUM(pbi.story_points), 0) AS planned_sp,
    COALESCE(SUM(CASE WHEN ts.is_done = 1 THEN pbi.story_points ELSE 0 END), 0) AS completed_sp,
    COALESCE(SUM(CASE WHEN ts.is_done = 0 THEN pbi.story_points ELSE 0 END), 0) AS remaining_sp
FROM sprints s
LEFT JOIN sprint_backlog_items sbi ON sbi.sprint_id = s.id AND sbi.is_active_assignment = 1
LEFT JOIN product_backlog_items pbi ON pbi.id = sbi.backlog_item_id
LEFT JOIN task_statuses ts ON ts.id = sbi.status_id
GROUP BY s.id, s.name, s.state, s.start_date, s.end_date;

-- Индексы
CREATE INDEX ix_tasks_project ON tasks(project_id);
CREATE INDEX ix_tasks_status ON tasks(status_id);
CREATE INDEX ix_tasks_assignee ON tasks(primary_assignee_id);
CREATE INDEX ix_tasks_due_date ON tasks(due_date);
CREATE INDEX ix_messages_chat_time ON messages(chat_id, sent_at);
CREATE INDEX ix_pbi_project ON product_backlog_items(scrum_project_id);
