-- ============================================================================
-- TOP Workspace (MS SQL Server / T-SQL) — полная схема с M:N связями
-- Учебная практика ПМ.01 | Модули: Echo, India, Alfa, Foxtrot, Delta, Hotel
-- ============================================================================

-- 1. МОДУЛЬ ECHO
CREATE TABLE roles (
    id          INT IDENTITY(1,1) PRIMARY KEY,
    code        NVARCHAR(50)  NOT NULL UNIQUE,
    name        NVARCHAR(100) NOT NULL,
    description NVARCHAR(500) NULL
);

CREATE TABLE users (
    id            INT IDENTITY(1,1) PRIMARY KEY,
    login         NVARCHAR(100) NOT NULL UNIQUE,
    password_hash NVARCHAR(255) NOT NULL,
    full_name     NVARCHAR(200) NOT NULL,
    display_name  NVARCHAR(100) NOT NULL,
    email         NVARCHAR(200) NULL UNIQUE,
    phone         NVARCHAR(50)  NULL,
    position      NVARCHAR(150) NULL,
    department    NVARCHAR(150) NULL,
    photo_url     NVARCHAR(500) NULL,
    status        NVARCHAR(20)  NOT NULL DEFAULT 'active' CHECK (status IN ('active', 'blocked')),
    created_at    DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    updated_at    DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

-- M:N: users <-> roles
CREATE TABLE user_roles (
    user_id     INT       NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    role_id     INT       NOT NULL REFERENCES roles(id) ON DELETE CASCADE,
    assigned_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_user_roles PRIMARY KEY (user_id, role_id)
);

CREATE TABLE teams (
    id          INT IDENTITY(1,1) PRIMARY KEY,
    name        NVARCHAR(150) NOT NULL UNIQUE,
    description NVARCHAR(500) NULL,
    leader_id   INT NULL REFERENCES users(id) ON DELETE SET NULL,
    created_at  DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

-- M:N: teams <-> users
CREATE TABLE team_members (
    team_id   INT          NOT NULL REFERENCES teams(id) ON DELETE CASCADE,
    user_id   INT          NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    team_role NVARCHAR(50) NOT NULL DEFAULT 'member',
    joined_at DATETIME2    NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_team_members PRIMARY KEY (team_id, user_id)
);

CREATE TABLE projects (
    id            INT IDENTITY(1,1) PRIMARY KEY,
    name          NVARCHAR(200)  NOT NULL,
    description   NVARCHAR(1000) NULL,
    owner_team_id INT NULL REFERENCES teams(id) ON DELETE SET NULL,
    created_by    INT NULL REFERENCES users(id) ON DELETE SET NULL,
    status        NVARCHAR(20)   NOT NULL DEFAULT 'active' CHECK (status IN ('active', 'paused', 'archived')),
    created_at    DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME()
);

-- M:N: projects <-> teams
CREATE TABLE project_teams (
    project_id  INT          NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    team_id     INT          NOT NULL REFERENCES teams(id) ON DELETE CASCADE,
    access_role NVARCHAR(30) NOT NULL DEFAULT 'contributor' CHECK (access_role IN ('owner', 'contributor', 'observer')),
    assigned_at DATETIME2    NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_project_teams PRIMARY KEY (project_id, team_id)
);

-- 2. МОДУЛЬ INDIA
CREATE TABLE chats (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    chat_type  NVARCHAR(20)  NOT NULL CHECK (chat_type IN ('direct', 'team', 'corporate')),
    title      NVARCHAR(200) NULL,
    team_id    INT NULL REFERENCES teams(id) ON DELETE SET NULL,
    created_by INT NULL REFERENCES users(id) ON DELETE SET NULL,
    created_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

-- M:N: chats <-> users
CREATE TABLE chat_members (
    chat_id   INT       NOT NULL REFERENCES chats(id) ON DELETE CASCADE,
    user_id   INT       NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    is_admin  BIT       NOT NULL DEFAULT 0,
    joined_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_chat_members PRIMARY KEY (chat_id, user_id)
);

CREATE TABLE messages (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    chat_id    INT           NOT NULL REFERENCES chats(id) ON DELETE CASCADE,
    author_id  INT           NOT NULL REFERENCES users(id),
    body       NVARCHAR(MAX) NOT NULL,
    sent_at    DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    edited_at  DATETIME2     NULL,
    is_deleted BIT           NOT NULL DEFAULT 0
);

-- M:N: messages <-> users
CREATE TABLE message_read_status (
    message_id INT       NOT NULL REFERENCES messages(id) ON DELETE CASCADE,
    user_id    INT       NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    is_read    BIT       NOT NULL DEFAULT 0,
    read_at    DATETIME2 NULL,
    CONSTRAINT PK_message_read_status PRIMARY KEY (message_id, user_id)
);

-- 3. МОДУЛИ ALFA и FOXTROT
CREATE TABLE task_statuses (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    code       NVARCHAR(50)  NOT NULL UNIQUE,
    name       NVARCHAR(100) NOT NULL,
    sort_order INT           NOT NULL DEFAULT 0,
    is_done    BIT           NOT NULL DEFAULT 0
);

CREATE TABLE boards (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    project_id INT           NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    name       NVARCHAR(200) NOT NULL,
    board_type NVARCHAR(20)  NOT NULL DEFAULT 'kanban' CHECK (board_type IN ('kanban', 'scrum')),
    created_at DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE board_columns (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    board_id   INT           NOT NULL REFERENCES boards(id) ON DELETE CASCADE,
    status_id  INT           NOT NULL REFERENCES task_statuses(id),
    name       NVARCHAR(100) NOT NULL,
    sort_order INT           NOT NULL DEFAULT 0,
    wip_limit  INT NULL CHECK (wip_limit IS NULL OR wip_limit > 0)
);

CREATE TABLE tasks (
    id                  INT IDENTITY(1,1) PRIMARY KEY,
    project_id          INT            NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    board_column_id     INT NULL REFERENCES board_columns(id) ON DELETE SET NULL,
    status_id           INT            NOT NULL REFERENCES task_statuses(id),
    title               NVARCHAR(300)  NOT NULL,
    description         NVARCHAR(MAX)  NULL,
    reporter_id         INT            NOT NULL REFERENCES users(id),
    primary_assignee_id INT NULL REFERENCES users(id) ON DELETE SET NULL,
    priority            NVARCHAR(20)   NOT NULL DEFAULT 'medium' CHECK (priority IN ('low', 'medium', 'high', 'critical')),
    due_date            DATE           NULL,
    created_at          DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
    updated_at          DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME()
);

-- M:N: tasks <-> users
CREATE TABLE task_participants (
    task_id          INT          NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    user_id          INT          NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    participant_role NVARCHAR(20) NOT NULL CHECK (participant_role IN ('primary', 'co_executor', 'watcher')),
    contribution_pct DECIMAL(5,2) NULL CHECK (contribution_pct IS NULL OR (contribution_pct >= 0 AND contribution_pct <= 100)),
    CONSTRAINT PK_task_participants PRIMARY KEY (task_id, user_id, participant_role)
);
GO

CREATE UNIQUE INDEX UX_task_single_primary
ON task_participants(task_id)
WHERE participant_role = 'primary';
GO

CREATE TABLE tags (
    id        INT IDENTITY(1,1) PRIMARY KEY,
    name      NVARCHAR(80) NOT NULL UNIQUE,
    color_hex NVARCHAR(10) NOT NULL DEFAULT '#64748B'
);

-- M:N: tasks <-> tags
CREATE TABLE task_tags (
    task_id INT NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    tag_id  INT NOT NULL REFERENCES tags(id) ON DELETE CASCADE,
    CONSTRAINT PK_task_tags PRIMARY KEY (task_id, tag_id)
);

CREATE TABLE task_comments (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    task_id    INT           NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    author_id  INT           NOT NULL REFERENCES users(id),
    body       NVARCHAR(MAX) NOT NULL,
    created_at DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE task_history (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    task_id    INT           NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    changed_by INT NULL REFERENCES users(id) ON DELETE SET NULL,
    field_name NVARCHAR(100) NOT NULL,
    old_value  NVARCHAR(MAX) NULL,
    new_value  NVARCHAR(MAX) NULL,
    changed_at DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

-- 4. МОДУЛЬ DELTA
CREATE TABLE scrum_projects (
    project_id         INT PRIMARY KEY REFERENCES projects(id) ON DELETE CASCADE,
    sprint_length_days INT           NOT NULL DEFAULT 14 CHECK (sprint_length_days > 0),
    methodology_note   NVARCHAR(500) NULL,
    created_at         DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE product_backlog_items (
    id                  INT IDENTITY(1,1) PRIMARY KEY,
    scrum_project_id    INT           NOT NULL REFERENCES scrum_projects(project_id) ON DELETE CASCADE,
    title               NVARCHAR(300) NOT NULL,
    user_story          NVARCHAR(MAX) NULL,
    priority            NVARCHAR(20)  NOT NULL DEFAULT 'medium' CHECK (priority IN ('low', 'medium', 'high', 'critical')),
    story_points        INT           NOT NULL DEFAULT 0 CHECK (story_points >= 0),
    acceptance_criteria NVARCHAR(MAX) NULL,
    status_id           INT           NOT NULL REFERENCES task_statuses(id),
    rank_order          INT           NOT NULL DEFAULT 0,
    created_at          DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    updated_at          DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

-- M:N: product_backlog_items <-> tasks
CREATE TABLE backlog_item_tasks (
    backlog_item_id INT       NOT NULL REFERENCES product_backlog_items(id) ON DELETE CASCADE,
    task_id         INT       NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    linked_at       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_backlog_item_tasks PRIMARY KEY (backlog_item_id, task_id)
);

CREATE TABLE sprints (
    id               INT IDENTITY(1,1) PRIMARY KEY,
    scrum_project_id INT           NOT NULL REFERENCES scrum_projects(project_id) ON DELETE CASCADE,
    name             NVARCHAR(200) NOT NULL,
    goal             NVARCHAR(500) NULL,
    start_date       DATE          NOT NULL,
    end_date         DATE          NOT NULL,
    state            NVARCHAR(20)  NOT NULL DEFAULT 'planned' CHECK (state IN ('planned', 'active', 'completed', 'cancelled')),
    created_at       DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    CHECK (end_date >= start_date)
);

-- M:N: sprints <-> product_backlog_items
CREATE TABLE sprint_backlog_items (
    id                          INT IDENTITY(1,1) PRIMARY KEY,
    sprint_id                   INT       NOT NULL REFERENCES sprints(id) ON DELETE CASCADE,
    backlog_item_id             INT       NOT NULL REFERENCES product_backlog_items(id) ON DELETE CASCADE,
    status_id                   INT       NOT NULL REFERENCES task_statuses(id),
    is_active_assignment        BIT       NOT NULL DEFAULT 1,
    added_at                    DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    removed_at                  DATETIME2 NULL,
    carried_over_from_sprint_id INT NULL REFERENCES sprints(id),
    carried_over_to_sprint_id   INT NULL REFERENCES sprints(id),
    CONSTRAINT UQ_sprint_backlog_item UNIQUE (sprint_id, backlog_item_id)
);

-- 5. МОДУЛЬ HOTEL
CREATE TABLE sprint_burndown_log (
    id           INT IDENTITY(1,1) PRIMARY KEY,
    sprint_id    INT  NOT NULL REFERENCES sprints(id) ON DELETE CASCADE,
    log_date     DATE NOT NULL,
    planned_sp   INT  NOT NULL CHECK (planned_sp >= 0),
    completed_sp INT  NOT NULL CHECK (completed_sp >= 0),
    remaining_sp INT  NOT NULL CHECK (remaining_sp >= 0),
    CONSTRAINT UQ_sprint_burndown_date UNIQUE (sprint_id, log_date)
);

CREATE TABLE sprint_snapshots (
    id                     INT IDENTITY(1,1) PRIMARY KEY,
    sprint_id              INT NOT NULL UNIQUE REFERENCES sprints(id) ON DELETE CASCADE,
    snapshot_at            DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    planned_sp             INT           NOT NULL DEFAULT 0,
    completed_sp           INT           NOT NULL DEFAULT 0,
    incomplete_items_count INT           NOT NULL DEFAULT 0,
    velocity_note          NVARCHAR(500) NULL
);

CREATE TABLE sprint_item_status_history (
    id                     INT IDENTITY(1,1) PRIMARY KEY,
    sprint_backlog_item_id INT NOT NULL REFERENCES sprint_backlog_items(id) ON DELETE CASCADE,
    old_status_id          INT NULL REFERENCES task_statuses(id),
    new_status_id          INT NOT NULL REFERENCES task_statuses(id),
    changed_by             INT NULL REFERENCES users(id) ON DELETE SET NULL,
    comment                NVARCHAR(500) NULL,
    changed_at             DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE VIEW v_task_contribution_check AS
SELECT
    t.id AS task_id,
    t.title,
    CAST(COALESCE(SUM(CASE WHEN tp.participant_role IN ('primary', 'co_executor') THEN tp.contribution_pct ELSE 0 END), 0) AS DECIMAL(6,2)) AS total_pct,
    CASE
        WHEN ABS(COALESCE(SUM(CASE WHEN tp.participant_role IN ('primary', 'co_executor') THEN tp.contribution_pct ELSE 0 END), 0) - 100.0) < 0.01
        THEN 'OK'
        ELSE 'INVALID'
    END AS check_status
FROM tasks t
LEFT JOIN task_participants tp ON tp.task_id = t.id
GROUP BY t.id, t.title;
GO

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
GO
